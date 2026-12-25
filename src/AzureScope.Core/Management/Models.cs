using System.Text;

namespace AzureScope.Core.Management;

public enum SubscriptionState { Enabled, Warned, PastDue, Disabled, Deleted }

public sealed class TrainingTenant
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; init; } = "AzureScope Training Directory";
}

public sealed class Subscription
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public string Name { get; init; } = "";
    public string TrainingKey { get; init; } = "";
    public SubscriptionState State { get; init; } = SubscriptionState.Enabled;
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
}

public sealed class ResourceGroup
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid SubscriptionId { get; init; }
    public string Name { get; init; } = "";
    public string NameKey { get; init; } = "";
    public string Location { get; init; } = "";
    public string ProvisioningState { get; init; } = "Succeeded";
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
    public Guid Version { get; set; } = Guid.NewGuid();
    public List<GroupTag> Tags { get; } = [];
    public string ArmId => ArmResourceId.Group(SubscriptionId, Name).Value;
}

public record TagInput(string Name, string? Value);

public sealed class GroupTag
{
    public Guid GroupId { get; init; }
    public string NameKey { get; init; } = "";
    public string Name { get; set; } = "";
    public string Value { get; set; } = "";
}

public sealed class ManagementEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid CorrelationId { get; init; } = Guid.NewGuid();
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public Guid SubscriptionId { get; init; }
    public string GroupName { get; init; } = "";
    public string ResourceId { get; init; } = "";
    public string Operation { get; init; } = "";
    public string Status { get; init; } = "";
    public string Detail { get; init; } = "";
    public string Caller { get; init; } = "Azure Lab Administrator";
    public string Category { get; init; } = "Administrative";
}

public sealed class RecentGroup
{
    public Guid GroupId { get; init; }
    public DateTime ViewedUtc { get; set; }
    public ResourceGroup Group { get; init; } = null!;
}

// A restrictive guard, not a generic resource store. Future typed resources register containment here.
public sealed class GroupDependency
{
    public Guid GroupId { get; init; }
    public string ResourceId { get; init; } = "";
}

public sealed class ArmDeployment
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string ScopeId { get; init; } = "";
    public string ProvisioningState { get; init; } = "";
    public DateTime TimestampUtc { get; init; }
    public Guid CorrelationId { get; init; }
    public string? Error { get; init; }
    public List<DeploymentOperation> Operations { get; } = [];
}

public sealed class DeploymentOperation
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string DeploymentId { get; init; } = "";
    public string TargetId { get; init; } = "";
    public string? Error { get; init; }
}

public static class AzureNames
{
    public static bool IsResourceGroup(string? name) =>
        name is { Length: >= 1 and <= 90 } && !name.EndsWith('.') &&
        name.EnumerateRunes().All(r => Rune.IsLetterOrDigit(r) || r.Value is '_' or '-' or '.' or '(' or ')');

    public static string Key(string name) => name.ToUpperInvariant();
}

public enum ArmScope { Tenant, Subscription, ResourceGroup, Resource }

public sealed class ArmResourceId : IEquatable<ArmResourceId>
{
    private ArmResourceId(string value, ArmScope scope, Guid? subscription, string? group, string? parent)
        => (Value, Scope, SubscriptionId, ResourceGroupName, Parent) = (value, scope, subscription, group, parent);

    public string Value { get; }
    public ArmScope Scope { get; }
    public Guid? SubscriptionId { get; }
    public string? ResourceGroupName { get; }
    public string? Parent { get; }

    public static ArmResourceId Group(Guid subscription, string name)
    {
        if (subscription == Guid.Empty || !AzureNames.IsResourceGroup(name))
            throw new ArgumentException("Invalid resource group scope.");
        return Parse($"/subscriptions/{subscription:D}/resourceGroups/{name}")!;
    }

    public static ArmResourceId? Parse(string value)
    {
        if (value == "/") return new(value, ArmScope.Tenant, null, null, null);
        if (!value.StartsWith('/') || value.Contains('?') || value.Contains('#') || value.Contains('\\'))
            return null;
        var parts = value[1..].Split('/');
        if (parts.Any(string.IsNullOrWhiteSpace)) return null;
        var index = 0;
        var scope = ArmScope.Tenant;
        Guid? subscription = null;
        string? group = null;
        string? parent = null;
        bool At(int i, string keyword) => i < parts.Length &&
            parts[i].Equals(keyword, StringComparison.OrdinalIgnoreCase);
        string Path(int count) => count == 0 ? "/" : "/" + string.Join('/', parts.Take(count));
        if (At(index, "subscriptions"))
        {
            if (parts.Length < 2 || !Guid.TryParseExact(parts[1], "D", out var id) || id == Guid.Empty) return null;
            index = 2;
            subscription = id;
            scope = ArmScope.Subscription;
            parent = "/";
            if (At(index, "resourceGroups"))
            {
                if (parts.Length < 4 || !AzureNames.IsResourceGroup(parts[3])) return null;
                parent = Path(index);
                index += 2;
                group = parts[3];
                scope = ArmScope.ResourceGroup;
            }
        }

        while (index < parts.Length)
        {
            if (!At(index, "providers") || index + 3 >= parts.Length || !parts[index + 1].Contains('.'))
                return null;
            parent = Path(index);
            scope = ArmScope.Resource;
            index += 4;
            while (index < parts.Length && !At(index, "providers"))
            {
                if (index + 1 >= parts.Length) return null;
                parent = Path(index);
                index += 2;
            }
        }
        return new(value, scope, subscription, group, parent);
    }

    public bool Equals(ArmResourceId? other) =>
        other is not null && StringComparer.OrdinalIgnoreCase.Equals(Value, other.Value);
    public override bool Equals(object? obj) => Equals(obj as ArmResourceId);
    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Value);
}
