using AzureScope.Core.Management;

namespace AzureScope.Simulation.Management;

public sealed record GroupRequest(Guid SubscriptionId, string Name, string Location, IReadOnlyList<TagInput> Tags);
public sealed record OperationResult(string? Error, Guid? GroupId = null)
{
    public bool Success => Error is null;
}

public sealed class ResourceGroups(IManagementStore store, AzureScope.Core.Management.IExecutionBoundary? boundary = null)
{
    public const string Write = "Microsoft.Resources/subscriptions/resourceGroups/write";
    public const string DeleteOperation = "Microsoft.Resources/subscriptions/resourceGroups/delete";
    public const string TagWrite = "Microsoft.Resources/tags/write";
    private const string Duplicate = "A resource group with this name already exists in this subscription.";
    private const string Stale = "The resource group changed. Reload before retrying.";
    private const string Dependencies = "Deletion is blocked because the group contains resources or unsupported dependencies.";

    public static string? ValidateTags(IReadOnlyList<TagInput> tags)
    {
        if (tags.Count > 50) return "A resource group can have at most 50 tags.";
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var tag in tags)
        {
            if (tag.Name is not { Length: >= 1 and <= 512 } ||
                tag.Name.Any(c => char.IsControl(c) || "<>%&\\?/".Contains(c)))
                return "Tag names must contain 1–512 characters and cannot contain < > % & \\ ? / or control characters.";
            if (tag.Value is { Length: > 256 }) return "Tag values can have at most 256 characters.";
            if (!names.Add(tag.Name)) return "Tag names must be unique, ignoring case.";
        }
        return null;
    }

    public async Task<string?> Review(GroupRequest input)
    {
        boundary?.RequireResourceCommand();
        if (!AzureNames.IsResourceGroup(input.Name))
            return "Use 1–90 letters, digits, underscores, hyphens, periods or parentheses. Do not end the name with a period.";
        if (!RegionCatalog.All.Any(region => region.Id == input.Location)) return "Select a supported training region.";
        if ((await store.Subscription(input.SubscriptionId))?.State != SubscriptionState.Enabled)
            return "Select an enabled training subscription.";
        return ValidateTags(input.Tags) ??
            (await store.GroupNameExists(input.SubscriptionId, AzureNames.Key(input.Name)) ? Duplicate : null);
    }

    public async Task<OperationResult> Create(GroupRequest input)
    {
        boundary?.RequireResourceCommand();
        var error = await Review(input);
        if (error is not null)
        {
            if (AzureNames.IsResourceGroup(input.Name) && await store.Subscription(input.SubscriptionId) is not null)
                return await Failure(input.SubscriptionId, input.Name, Write, error);
            return new(error);
        }

        var group = new ResourceGroup
        {
            Name = input.Name, NameKey = AzureNames.Key(input.Name),
            Location = input.Location, SubscriptionId = input.SubscriptionId
        };
        ApplyTags(group, input.Tags);
        store.Add(group);
        Record(group.SubscriptionId, group.Name, Write, "Succeeded", "Resource group created.");
        if (await store.Save() == WriteResult.Saved) return new(null, group.Id);
        return await Failure(group.SubscriptionId, group.Name, Write, Duplicate);
    }

    public async Task<OperationResult> UpdateTags(Guid id, Guid version, IReadOnlyList<TagInput> tags)
    {
        boundary?.RequireResourceCommand();
        var group = await store.Group(id);
        if (group is null) return new("Resource group not found.");
        if (version != group.Version) return new(Stale);
        var error = ValidateTags(tags);
        if (error is not null) return new(error);
        if ((await store.Subscription(group.SubscriptionId))?.State != SubscriptionState.Enabled)
            return new("The subscription is not enabled.");

        ApplyTags(group, tags);
        group.UpdatedUtc = DateTime.UtcNow;
        group.Version = Guid.NewGuid();
        Record(group.SubscriptionId, group.Name, TagWrite, "Succeeded", "Resource group tags updated.");
        return await store.Save() == WriteResult.Saved ? new(null, id) : new(Stale);
    }

    public async Task<OperationResult> Delete(Guid id, Guid version, string? confirmation)
    {
        boundary?.RequireResourceCommand();
        var group = await store.Group(id);
        if (group is null) return new("Resource group not found.");
        if (!string.Equals(group.Name, confirmation, StringComparison.Ordinal))
            return new("Enter the resource group name exactly as displayed.");
        if (version != group.Version)
            return await Failure(group.SubscriptionId, group.Name, DeleteOperation, Stale);
        if ((await store.Subscription(group.SubscriptionId))?.State != SubscriptionState.Enabled)
            return await Failure(group.SubscriptionId, group.Name, DeleteOperation, "The subscription is not enabled.");
        if (await store.HasDependencies(id))
            return await Failure(group.SubscriptionId, group.Name, DeleteOperation, Dependencies);

        store.Delete(group);
        Record(group.SubscriptionId, group.Name, DeleteOperation, "Succeeded", "Resource group deleted.");
        var result = await store.Save();
        return result == WriteResult.Saved ? new(null) :
            await Failure(group.SubscriptionId, group.Name, DeleteOperation,
                result == WriteResult.Dependency ? Dependencies : Stale);
    }

    private static void ApplyTags(ResourceGroup group, IReadOnlyList<TagInput> tags)
    {
        var incoming = tags.ToDictionary(tag => AzureNames.Key(tag.Name));
        group.Tags.RemoveAll(tag => !incoming.ContainsKey(tag.NameKey));
        foreach (var (key, tag) in incoming)
        {
            var existing = group.Tags.Find(item => item.NameKey == key);
            if (existing is null)
                group.Tags.Add(new() { GroupId = group.Id, NameKey = key, Name = tag.Name, Value = tag.Value ?? "" });
            else
                (existing.Name, existing.Value) = (tag.Name, tag.Value ?? "");
        }
    }

    private async Task<OperationResult> Failure(Guid subscription, string name, string operation, string error)
    {
        Record(subscription, name, operation, "Failed", error);
        await store.Save();
        return new(error);
    }

    private void Record(Guid subscription, string name, string operation, string status, string detail) =>
        store.AddEvent(new()
        {
            SubscriptionId = subscription, GroupName = name, ResourceId = ArmResourceId.Group(subscription, name).Value,
            Operation = operation, Status = status, Detail = detail
        });
}
