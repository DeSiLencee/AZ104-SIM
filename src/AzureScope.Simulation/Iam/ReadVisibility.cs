using AzureScope.Core.Management;
using AzureScope.Simulation.Identity;

namespace AzureScope.Simulation.Iam;

public sealed record ReadCandidate(AssignmentScope Scope, Decision Decision, Access? Entitlements = null);
public sealed record VisibilityPreview(IdentityMode Mode, IReadOnlyList<ReadCandidate> Candidates);
public interface IResourceVisibilityPlanner
{
    Task<VisibilityPreview> Inspect();
}

// A bounded number of store reads for a collection. The portal projects only granted candidates into responses.
public sealed class ResourceVisibilityPlanner(ICurrentIdentityContext current, ITrainingIdentityService accounts,
    IamService iam) : IResourceVisibilityPlanner
{
    public Task<VisibilityPreview> Inspect() => iam.InReadSnapshot(Evaluate);

    private async Task<VisibilityPreview> Evaluate()
    {
        var actor = current.Current;
        if (actor.Mode != IdentityMode.Preview || actor.User == null) return new(actor.Mode, []);
        var identity = await accounts.Resolve(actor.Mode, actor.User.Id);
        if (identity.Mode != IdentityMode.Preview || identity.TenantId != actor.TenantId)
            return new(IdentityMode.RecoveryRequired, []);
        return new(identity.Mode, await iam.ReadCandidates(identity.TenantId, actor.User.Id));
    }
}

public sealed partial class IamService
{
    internal async Task<IReadOnlyList<ReadCandidate>> ReadCandidates(Guid tenant, Guid user)
    {
        var info = await resolver.Resolve(tenant, user);
        if (!info.SupportedAssignmentTarget) return [];
        var membership = await resolver.SecurityMembershipFor(tenant, user, true);
        var subs = (await management.Subscriptions()).Where(s => s.TenantId == tenant && s.State != SubscriptionState.Deleted)
            .ToDictionary(s => s.Id);
        if (subs.Count == 0) return [];
        var groups = (await management.Groups(subs.Keys.ToArray())).Where(g => subs.ContainsKey(g.SubscriptionId))
            .ToDictionary(g => g.Id);
        var contexts = subs.Values.Select(s => new AssignmentScope(s.Id, s, null, s.Name, "Subscription",
            "/subscriptions/" + s.Id, "/subscriptions/" + s.Id, "Subscription"))
            .Concat(groups.Values.Select(g => new AssignmentScope(g.Id, subs[g.SubscriptionId], g, g.Name,
                "Resource group", g.ArmId, "/resource-groups/" + g.Id, "Group")))
            .Concat((await networks.Load()).Where(n => groups.ContainsKey(n.GroupId)).Select(n =>
                new AssignmentScope(n.Id, subs[groups[n.GroupId].SubscriptionId], groups[n.GroupId],
                    n.Name, n.Type, n.ArmId, n.Route, "Network")))
            .Concat((await compute.Load()).Where(r => groups.ContainsKey(r.GroupId)).Select(r =>
                new AssignmentScope(r.Id, subs[groups[r.GroupId].SubscriptionId], groups[r.GroupId],
                    r.Name, r.Type, r.ArmId, r.Route, "Compute")))
            .ToDictionary(x => x.Id);
        foreach (var service in await assignments.StorageServices())
            if (contexts.TryGetValue(service.AccountId, out var serviceAccount))
                contexts.Add(service.Id, ServiceScope(service,serviceAccount));
        foreach (var collection in await assignments.StorageCollections())
            if (contexts.TryGetValue(collection.AccountId, out var account))
                contexts.Add(collection.Id, CollectionScope(collection, account));
        var definitions = (await Definitions()).ToDictionary(r => r.Id);
        var relevant = (await assignments.ForTenant(tenant))
            .Where(row => row.PrincipalId == user || row.PrincipalType == "Group" && membership.Groups.Contains(row.PrincipalId))
            .ToLookup(row => row.CollectionId ?? row.ServiceScopeId ?? row.ComputeId ?? row.NetworkId ?? row.GroupId ?? row.SubscriptionId);
        var state = await assignments.Governance(tenant);
        var candidates = new List<ReadCandidate>();
        foreach (var target in contexts.Values.OrderBy(r => r.ArmId, StringComparer.OrdinalIgnoreCase))
        {
            var path = new[] { target.Id, target.ServiceScopeId ?? target.Id, target.StorageAccountId ?? target.Id, target.Group?.Id ?? target.Id, target.Subscription.Id }.Distinct();
            var grants = new List<Origin>();
            foreach (var id in path)
            {
                var source = contexts[id];
                foreach (var record in relevant[id].OrderBy(r => r.Id))
                {
                    if (record.SubscriptionId != target.Subscription.Id || !source.Matches(record.Scope)) continue;
                    var role = definitions.GetValueOrDefault(record.RoleId);
                    grants.Add(new(record, source, target){ Role = role?.Available(source.ArmId) == true ? role : null });
                }
            }
            grants.AddRange(InheritedRoles(state,target,definitions).Where(g => g.Row.PrincipalId == user ||
                g.Row.PrincipalType == "Group" && membership.Groups.Contains(g.Row.PrincipalId)));
            var operation = target.Kind switch
            {
                "Subscription" => "Microsoft.Resources/subscriptions/read",
                "StorageCollection" or "StorageService" => target.Type + "/read",
                "Group" => "Microsoft.Resources/subscriptions/resourceGroups/read",
                _ => string.Join("/", target.ArmId.Split('/').TakeLast(3).Take(2)) + "/read"
            };
            var access = new Access(target, info, membership.Groups, grants, membership.Edges);
            candidates.Add(new(target, access.Evaluate(operation), access));
        }
        return candidates;
    }
}
