using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Identity;
using AzureScope.Simulation.Iam;

namespace AzureScope.Web.Portal;

// Request-scoped projection. Persistence and the entitlement evaluator keep their full, trusted stores.
public sealed class PortalInventory(ICurrentIdentityContext identity, IResourceVisibilityPlanner planner,
    IManagementStore management, IComputeStore compute, INetworkStore network)
{
    private Task<Dictionary<Guid, ReadCandidate>>? candidates;
    public bool Operator => identity.Current.Mode == IdentityMode.TrainingOperator;
    private Task<Dictionary<Guid, ReadCandidate>> Candidates() => candidates ??= LoadCandidates();
    private async Task<Dictionary<Guid, ReadCandidate>> LoadCandidates() =>
        (await planner.Inspect()).Candidates.ToDictionary(c => c.Scope.Id);

    public const string InstanceView = "Microsoft.Compute/virtualMachines/instanceView/read";
    public async Task<IReadOnlySet<Guid>?> RuntimeScopes() => Operator ? null :
        (await Candidates()).Values.Where(c => c.Entitlements?.Evaluate(InstanceView).Result == Outcome.Granted)
            .Select(c => c.Scope.Id).ToHashSet();
    public async Task<bool> Can(Guid id, string operation) => Operator ||
        (await Candidates()).GetValueOrDefault(id)?.Entitlements?.Evaluate(operation).Result == Outcome.Granted;
    public async Task<Dictionary<Guid, NetworkResource>> StorageParents()
    {
        var enabled = (await Subscriptions()).Where(s => s.State == SubscriptionState.Enabled)
            .Select(s => s.Id).ToHashSet();
        var parents = new Dictionary<Guid, NetworkResource>();
        foreach (var parent in await Networks())
        {
            if (!parent.IsVnet || !enabled.Contains(parent.Group.SubscriptionId) ||
                !await Can(parent.Id, "Microsoft.Network/virtualNetworks/read")) continue;
            var access = Operator ? null : (await Candidates()).GetValueOrDefault(parent.Id)?.Entitlements;
            foreach (var child in parent.Subnets)
            {
                if (!Operator)
                {
                    if (access == null) continue;
                    var target = AuthorizationTarget.ForSubnet(access.Target, child);
                    if ((access with { Target = target.Scope }).Evaluate(target.Scope.Type + "/read").Result != Outcome.Granted)
                        continue;
                }
                parents.Add(child.Id, parent);
            }
        }
        return parents;
    }

    public async Task<bool> CanBelow(Guid parent, string operation)
    {
        if (Operator) return true;
        var access = (await Candidates()).GetValueOrDefault(parent)?.Entitlements;
        var op = Permissions.Operations.SingleOrDefault(o => o.Id == operation && !o.Data);
        if (access == null || op == null) return false;
        if (op.Target is "Microsoft.Storage/storageAccounts/blobServices" or "Microsoft.Storage/storageAccounts/fileServices")
        {
            var child = (await Candidates()).Values.SingleOrDefault(c => c.Scope.Kind == "StorageService" &&
                c.Scope.StorageAccountId == parent && c.Scope.Type == op.Target);
            if (child != null) return child.Entitlements?.Evaluate(operation).Result == Outcome.Granted;
        }
        // Presentation of a child or proposed write. ResourceCommands resolves its exact path at execution.
        return (access with { Target = access.Target with { Kind = "Analysis", Type = op.Target } })
            .Evaluate(operation).Result == Outcome.Granted;
    }

    public async Task<bool> CanCreate(string page, string kind)
    {
        if (Operator) return true;
        if (kind == "virtual-machines") return false;
        var op = ApplicationOperations.Primary(page, kind);
        if (op == null) return false;
        var parent = page == "CreateGroup" ? "Subscription" : "Group";
        foreach (var candidate in (await Candidates()).Values)
            if (candidate.Scope.Kind == parent && candidate.Decision.Result == Outcome.Granted &&
                await CanBelow(candidate.Scope.Id, op)) return true;
        return false;
    }

    public async Task<bool> Read(Guid id) => Operator ||
        (await Candidates()).GetValueOrDefault(id)?.Decision.Result == Outcome.Granted;

    private async Task<List<T>> Visible<T>(IEnumerable<T> rows, Func<T, Guid> key)
    {
        if (Operator) return rows.ToList();
        var map = await Candidates();
        return rows.Where(r => map.GetValueOrDefault(key(r))?.Decision.Result == Outcome.Granted).ToList();
    }

    public Task<Dictionary<Guid,string>> Balancers() => Operator ? compute.Balancers() :
        Task.FromResult(new Dictionary<Guid,string>());

    public async Task<List<ComputeResource>> Compute() => await Visible(await compute.Load(), r => r.Id);
    public async Task<List<NetworkResource>> Networks() => await Visible(await network.Load(), r => r.Id);
    public async Task<List<ResourceGroup>> Groups(IReadOnlyList<Guid>? subs = null) =>
        await Visible(await management.Groups(subs), r => r.Id);
    public async Task<List<Subscription>> Subscriptions() => await Visible(await management.Subscriptions(), r => r.Id);

    // A descendant ARM identifier contains its subscription GUID, even without subscription read.
    public async Task<string> SubscriptionLabel(Guid id) => await Read(id)
        ? (await management.Subscription(id))?.Name ?? id.ToString() : id.ToString();

    public async Task<List<ManagementEvent>> Events(Guid? sub, string? group, DateTime? since, string? operation, string? status)
    {
        if (Operator) return (await management.Events(sub, group, since, operation, status)).ToList();
        var scopes = (await Candidates()).Values.Where(r => r.Scope.Kind == "Subscription" &&
            (sub == null || sub == r.Scope.Id) &&
            r.Entitlements?.Evaluate("Microsoft.Insights/eventtypes/values/Read").Result == Outcome.Granted);
        var events = new List<ManagementEvent>();
        foreach (var scope in scopes)
            events.AddRange(await management.Events(scope.Scope.Id, group, since, operation, status));
        return events.OrderByDescending(e => e.TimestampUtc).Take(200).ToList();
    }

    public async Task<List<Subscription>> PlacementSubscriptions()
    {
        var choices = await Subscriptions();
        if (Operator) return choices;
        var known = choices.Select(s => s.Id).ToHashSet();
        foreach (var group in await Groups())
            if (known.Add(group.SubscriptionId)) choices.Add(new() { Id = group.SubscriptionId, Name = group.SubscriptionId.ToString() });
        return choices;
    }

    public async Task<Dictionary<string,string>> RoleScopes()
    {
        var scopes = (await Subscriptions()).ToDictionary(s => "/subscriptions/" + s.Id, s => s.Name);
        foreach (var group in await Groups()) scopes[group.ArmId] = group.Name;
        return scopes;
    }

    public async Task<List<ArmDeployment>> History(ResourceGroup group)
    {
        if (!await Can(group.Id, "Microsoft.Resources/deployments/read") ||
            !await Can(group.Id, "Microsoft.Resources/deployments/operations/read")) return [];
        var rows = await network.History(group.ArmId);
        if (Operator) return rows;
        var visible = (await Candidates()).Values.Where(c => c.Decision.Result == Outcome.Granted)
            .Select(c => c.Scope.ArmId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return rows.Where(d => d.Operations.All(o => visible.Contains(o.TargetId))).ToList();
    }
}
