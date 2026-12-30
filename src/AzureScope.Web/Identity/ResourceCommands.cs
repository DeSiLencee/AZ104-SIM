using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using AzureScope.Simulation.Iam;
using AzureScope.Simulation.Identity;
using AzureScope.Simulation.Management;
using AzureScope.Simulation.Networking;
using Microsoft.EntityFrameworkCore;
using Outcome = AzureScope.Simulation.Iam.Outcome;

namespace AzureScope.Web.Identity;

public sealed class ResourceAccessError(string code, string detail, int status, Guid? correlation = null) : Exception(detail)
{
    public string Code => code;
    public int Status => status;
    public Guid Correlation { get; } = correlation ?? Guid.NewGuid();
    internal static ResourceAccessError Limited() => new("Simulation limitation",
        "AzureScope has not verified all authorization requirements for this operation. Use Training Operator to continue.", 403);
    internal static ResourceAccessError Invalid() => new("Invalid request", "The selected scope or resource is unavailable.", 400);
}

// Web application service. Each method owns both the operation plan and its corresponding mutation.
public sealed class ResourceCommands(AppDbContext db, ICurrentIdentityContext actor, IAuthorizationDecisionService decisions,
    ComputeService compute, Networks networks, ResourceGroups groups, IamService iam, IComputeStore assets,
    INetworkStore topology, IHttpContextAccessor http, ExecutionBoundary boundary)
{
    private const string Net = "Microsoft.Network/";
    private static OperationRequest Atomic(Guid id, string action) => new(Workflow.Atomic, id, action);
    private static OperationRequest Proposed(Guid parent, string action, string name) =>
        new(Workflow.ProposedResource, parent, action, Name: name);

    private async Task<T> Run<T>(Func<Task> authorize, Func<Task<T>> change, bool review = false)
    {
        if (actor.Current.Mode == IdentityMode.TrainingOperator)
        {
            db.SavingChanges += AttributeEvents;
            try { return await change(); }
            finally { db.SavingChanges -= AttributeEvents; }
        }
        if (actor.Current.Mode != IdentityMode.Preview) throw SessionUnavailable();
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.ChangeTracker.Clear();
        ValidateSession();
        try
        {
            await authorize();
            ValidateSession();
            db.SavingChanges += AttributeEvents;
            var result = await boundary.ExecuteApproved(change);
            if (!review)
            {
                ValidateSession();
                await transaction.CommitAsync();
            }
            return result;
        }
        catch (PermissionFailure failure)
        {
            db.ChangeTracker.Clear();
            db.ManagementEvents.Add(failure.Entry);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            throw failure.Error;
        }
        finally
        {
            db.SavingChanges -= AttributeEvents;
            db.ChangeTracker.Clear();
        }
    }

    private void ValidateSession()
    {
        var context = http.HttpContext;
        if (context == null || !IdentitySessionMiddleware.IsCurrent(context))
            throw SessionUnavailable();
    }

    private static ResourceAccessError SessionUnavailable() =>
        new("Recovery required", "The active training session is unavailable. Open the training account to recover.", 403);
    private string Caller => actor.Current.Mode == IdentityMode.TrainingOperator ? "Training Operator" : $"{actor.Current.Name} ({actor.Current.User!.Id})";
    private void AttributeEvents(object? sender, SavingChangesEventArgs args)
    {
        foreach (var entry in db.ChangeTracker.Entries<ManagementEvent>().Where(e => e.State == EntityState.Added))
            entry.Property(e => e.Caller).CurrentValue = Caller;
    }

    private sealed class PermissionFailure(ManagementEvent entry, ResourceAccessError error) : Exception
    {
        public ManagementEvent Entry => entry;
        public ResourceAccessError Error => error;
    }

    private async Task Require(OperationRequest request, bool linked = false)
    {
        var result = await decisions.Decide(request);
        if (result.Execution == ExecutionStatus.IdentityUnavailable) throw SessionUnavailable();
        if (result.Plan.Invalid != null || result.Entitlement == Outcome.InvalidRequest) throw ResourceAccessError.Invalid();
        var failure = result.Results.FirstOrDefault(r => r.Alternatives.All(a => a.Result == Outcome.NotGranted));
        if (failure != null)
        {
            var required = failure.Group.Alternatives[0];
            var scope = required.Target.Scope;
            var code = linked || required.Target.Anchor != request.Target ? "LinkedAuthorizationFailed" : "AuthorizationFailed";
            var error = new ResourceAccessError(code, $"The active identity lacks permission to perform '{required.Operation}' at the requested scope.", 403);
            throw new PermissionFailure(new ManagementEvent
            {
                Caller = Caller, GroupName = scope.Group?.Name ?? "", SubscriptionId = scope.Subscription.Id,
                ResourceId = scope.ArmId, Operation = required.Operation, Status = "Failed",
                Detail = "AzureScope authorization check · " + code, CorrelationId = error.Correlation
            }, error);
        }
        if (result.Entitlement != Outcome.Granted || result.Plan.Unresolved.Count != 0 || result.Results.Count == 0)
            throw ResourceAccessError.Limited();
    }

    public Task<OperationResult> CreateGroup(GroupRequest input, bool review) =>
        Run(() => Require(Proposed(input.SubscriptionId, ResourceGroups.Write, input.Name)),
            async () => review ? new OperationResult(await groups.Review(input)) : await groups.Create(input), review);
    public Task<OperationResult> GroupTags(Guid id, Guid version, IReadOnlyList<TagInput> tags) =>
        Run(() => Require(Atomic(id, ResourceGroups.TagWrite)), () => groups.UpdateTags(id, version, tags));
    private async Task<Guid[]> ChildVersions(Guid group) =>
        (await db.Set<ComputeResource>().Where(r => r.GroupId == group).Select(r => r.Version).ToListAsync())
        .Concat(await db.Set<NetworkResource>().Where(r => r.GroupId == group).Select(r => r.Version).ToListAsync())
        .Order().ToArray();

    // Fixed-size confirmation marker covers unreadable children without exporting their IDs or versions.
    private static string Contents(Guid group, Guid version, Guid[] children)
    {
        var bytes = new[] { group, version }.Concat(children).SelectMany(id => id.ToByteArray()).ToArray();
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
    }

    internal async Task<string> DeletionMarker(Guid group, Guid version) =>
        Contents(group, version, await ChildVersions(group));

    public Task<OperationResult> DeleteGroup(Guid id, Guid version, string? confirmation, Guid[] versions, string? marker) =>
        Run(() => Require(new(Workflow.DeleteGroup, id)), async () =>
        {
            if (actor.Current.Mode != IdentityMode.TrainingOperator)
            {
                versions = await ChildVersions(id);
                if (marker != Contents(id, version, versions))
                    return new OperationResult("The group contents changed. Reopen the confirmation blade.");
            }
            return versions.Length == 0 ? await groups.Delete(id, version, confirmation) :
                await networks.DeleteGroup(id, version, confirmation, versions);
        });

    public Task<NetworkResource> CreateNetwork(Creation input, bool review) =>
        Run(() => Require(Proposed(input.Group, Net + (input.Vnet ? "virtualNetworks" : "networkSecurityGroups") + "/write", input.Name)),
            () => networks.Create(input, review), review);

    private async Task RequireSubnet(Guid? child, string action, bool linked)
    {
        var parent = (await topology.Load()).SingleOrDefault(n => n.Subnets.Any(s => s.Id == child))
            ?? throw ResourceAccessError.Invalid();
        await Require(new(Workflow.NetworkChild, parent.Id, Net + "virtualNetworks/subnets/" + action, Child: child), linked);
    }

    private async Task RequireStorageLinks(ComputeInput input)
    {
        if (input.AddSubnets.Count == 0) return;
        var loadedNetworks = await topology.Load();
        foreach (var subnet in input.AddSubnets)
        {
            var parent = loadedNetworks.SingleOrDefault(n => n.IsVnet && n.Subnets.Any(s => s.Id == subnet))
                ?? throw ResourceAccessError.Invalid();
            await Require(Atomic(parent.Id, Net + "virtualNetworks/read"), true);
            if (input.SubnetParents.GetValueOrDefault(subnet) != parent.Id ||
                input.SubnetSubscriptions.GetValueOrDefault(subnet) != parent.Group.SubscriptionId ||
                !input.SubnetVersions.ContainsKey(subnet)) throw ResourceAccessError.Invalid();
            await RequireSubnet(subnet, "read", true);
            await RequireSubnet(subnet, "joinViaServiceEndpoint/action", true);
        }
    }

    // Reserve the SQLite writer before inspecting linked VM resources and cross-scope references.
    private async Task<T> ComputeTransaction<T>(Func<Task<T>> change, bool review = false)
    {
        if (db.Database.CurrentTransaction != null) return await change();
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.ChangeTracker.Clear();
        try
        {
            var result = await change();
            if (!review) await transaction.CommitAsync();
            return result;
        }
        finally { db.ChangeTracker.Clear(); }
    }

    public Task<ComputeResource> CreateCompute(string kind, ComputeInput input, bool review) => Run(async () =>
    {
        if (kind == "storage-accounts")
        {
            StorageAccount.ValidateAccountName(input.Name);
            if (input.RemoveSubnets.Count != 0) throw ResourceAccessError.Invalid();
            await RequireStorageLinks(input);
            if (input.Account.ShareDays.HasValue)
                await Require(new(Workflow.CreateStorage, input.Group, StorageAccount.ResourceType + "/fileServices/write", Name: input.Name));
            var verb = input.Account.NeedsBlobWrite ? "/blobServices/write" : "/write";
            await Require(new(Workflow.CreateStorage, input.Group, StorageAccount.ResourceType + verb, Name: input.Name));
            return;
        }
        if (Hosting.IsService(kind) || kind is ("snapshots" or "scale-sets") || input.SnapshotId.HasValue || input.PrimaryNic.HasValue || input.EncryptionAtHost)
            throw ResourceAccessError.Limited();
        if (kind == "virtual-machines") { await Require(new(Workflow.CreateVm, input.Group, Vm: input)); return; }
        var op = ApplicationOperations.Primary("CreateCompute", kind) ?? throw ResourceAccessError.Limited();
        await Require(Proposed(input.Group, op, input.Name));
        if (kind != "network-interfaces") return;
        await RequireSubnet(input.Subnet, "join/action", true);
        if (input.Nsg is Guid sg) await Require(Atomic(sg, Net + "networkSecurityGroups/join/action"), true);
        if (input.Public is Guid ip) await Require(Atomic(ip, Net + "publicIPAddresses/join/action"), true);
        if (input.NewPublic)
        {
            await Require(Proposed(input.Group, Net + "publicIPAddresses/write", input.Name + "-ip"), true);
            await Require(Proposed(input.Group, Net + "publicIPAddresses/join/action", input.Name + "-ip"), true);
        }
    }, () => Hosting.IsService(kind) || kind is "scale-sets" or "snapshots" || input.SnapshotId.HasValue
        ? ComputeTransaction(() => compute.Create(kind,input,review),review)
        : compute.Create(kind,input,review), review);

    public Task ApplyCompute(Guid id, string action, ComputeInput input) => Run(async () =>
    {
        var items = await assets.Load();
        var item = items.SingleOrDefault(r => r.Id == id) ?? throw ResourceAccessError.Invalid();
        if (item is VmScaleSet or DiskSnapshot or Hosting || input.RetainDependencies ||
            action is "Move" or "HostEncryption" or "SwapOs" or "Caching" or "Scale" or "Evaluate" or "Rules" or "Pool")
            throw ResourceAccessError.Limited();
        switch (item, action)
        {
            case (StorageAccount account, "Protect"):
                var old = account.Settings;
                var support = StoragePolicy.Capabilities(old);
                if (input.ProtectionScope != ProtectionScope.Files && support.Blobs)
                    await Require(new(Workflow.StorageService, id, item.Provider + "/blobServices/read"));
                if (input.ProtectionScope != ProtectionScope.Blobs && support.Files)
                    await Require(new(Workflow.StorageService, id, item.Provider + "/fileServices/read"));
                input.Account = StoragePolicy.MergeProtection(old, input.Account, input.ProtectionScope);
                var next = StoragePolicy.Protection(old, input.Account);
                if (old.ShareDays != next.ShareDays)
                    await Require(new(Workflow.StorageService, id, item.Provider + "/fileServices/write"));
                if ((next with { ShareDays = old.ShareDays }) != old)
                    await Require(new(Workflow.StorageService, id, item.Provider + "/blobServices/write"));
                break;
            case (StorageAccount, "Networking"):
                await Require(Atomic(id, item.Provider + "/write"));
                await RequireStorageLinks(input);
                break;
            case (StorageAccount, "GeoReplication"):
            case (StorageAccount, "Redundancy"):
            case (StorageAccount, "Configure"):
            case (_, "Tags"): await Require(Atomic(id, item.Provider + "/write")); break;
            case (VirtualMachine, "AttachNic"):
                await Require(Atomic(id, item.Provider + "/write"));
                await Require(Atomic(input.Target ?? throw ResourceAccessError.Invalid(), Net + "networkInterfaces/join/action"), true);
                break;
            case (VirtualMachine, "Resize"): await Require(new(Workflow.ResizeVm, id)); break;
            case (VirtualMachine, "Delete"): await Require(new(Workflow.DeleteVm, id)); break;
            case (VirtualMachine, "Start" or "Restart" or "Shutdown" or "Stop"):
            case (ManagedDisk, "Expand"):
                await Require(Atomic(id, ApplicationOperations.Primary("Compute", action)!)); break;
            case (StorageAccount or ManagedDisk or PublicIp or AvailabilitySet or Nic { PublicId: null }, "Delete"):
                await Require(Atomic(id, item.Provider + "/delete")); break;
            case (Nic, "Security") when input.Nsg != null:
                await Require(new(Workflow.AssociateNsg, id, Related: input.Nsg)); break;
            case (Nic, "Security"): await Require(Atomic(id, item.Provider + "/write")); break;
            case (Nic, "Ip"):
                await Require(Atomic(id, item.Provider + "/write"));
                await RequireSubnet(input.Subnet, "join/action", true);
                if (input.Public is Guid address) await Require(Atomic(address, Net + "publicIPAddresses/join/action"), true);
                break;
            case (PublicIp, "Associate" or "Disassociate"):
                var nic = action == "Associate" ? input.Target : items.OfType<Nic>().SingleOrDefault(n => n.PublicId == id)?.Id;
                await Require(Atomic(nic ?? throw ResourceAccessError.Invalid(), Net + "networkInterfaces/write"), true);
                if (action == "Associate") await Require(Atomic(id, item.Provider + "/join/action"));
                break;
            default: throw ResourceAccessError.Limited();
        }
    }, async () =>
    {
        if (action.StartsWith("Hosting", StringComparison.Ordinal) || action is "Move" or "Scale" or "Evaluate" or "Rules" or "Pool" or "SwapOs" or "Caching" or "Delete")
            return await ComputeTransaction(async () => { await compute.Apply(id,action,input); return true; });
        await compute.Apply(id,action,input);
        return true;
    });

    public Task ChangeNetwork(Guid id, string action, Change input) => Run(async () =>
    {
        var all = await topology.Load();
        var item = all.SingleOrDefault(n => n.Id == id) ?? throw ResourceAccessError.Invalid();
        var type = Net + item.Provider;
        switch (action)
        {
            case "Tags": case "Spaces" when item.IsVnet:
                await Require(Atomic(id, type + "/write")); break;
            case "Delete": await Require(Atomic(id, type + "/delete")); break;
            case "Associate" when !item.IsVnet:
                var parent = all.SingleOrDefault(n => n.Subnets.Any(s => s.Id == input.Child)) ?? throw ResourceAccessError.Invalid();
                await Require(new(Workflow.AssociateNsg, parent.Id, Related: id, Child: input.Child)); break;
            case "Dissociate" when !item.IsVnet:
                await RequireSubnet(input.Child, "write", true); break;
            case "Subnet" or "DeleteSubnet" when item.IsVnet:
                await Require(new(Workflow.NetworkChild, id, type + "/subnets/" + (action == "Subnet" ? "write" : "delete"),
                    Child: input.Child, Name: input.Name));
                if (action == "Subnet" && input.Target is Guid target)
                    await Require(Atomic(target, Net + "networkSecurityGroups/join/action"), true);
                break;
            case "Rule" or "DeleteRule" when !item.IsVnet:
                await Require(new(Workflow.NetworkChild, id, type + "/securityRules/" + (action == "Rule" ? "write" : "delete"),
                    Child: input.Child, Name: input.Rule.Name)); break;
            case "Peer" when item.IsVnet && input.Child == null:
                await Require(new(Workflow.PeerNetworks, id, Related: input.Target, Reciprocal: true,
                    Name: input.Name, ReverseName: input.RemoteName)); break;
            case "Peer" or "DeletePeer" when item.IsVnet:
                await Require(new(Workflow.NetworkChild, id, type + "/virtualNetworkPeerings/" + (action == "Peer" ? "write" : "delete"), Child: input.Child)); break;
            default: throw ResourceAccessError.Limited();
        }
    }, async () => { await networks.Change(id, action, input); return true; });

    public Task Assign(Guid id, string arm, Guid role, Guid[] principals, string? description, bool unrestricted) =>
        Run(() => Require(Atomic(id, IamService.Write)), async () =>
        { await iam.Assign(id, arm, role, principals, description, unrestricted); return true; });
    public Task Remove(Guid id, string arm, IReadOnlyDictionary<Guid, Guid> selected) =>
        Run(() => Require(Atomic(id, IamService.Delete)), async () => { await iam.Remove(id, arm, selected); return true; });

    public Task<CustomRole> SaveRole(Guid id, string json, Guid? role, Guid? version, bool delete, bool review) =>
        Run(async () =>
        {
            await Require(Atomic(id, delete ? IamService.DefinitionDelete : IamService.DefinitionWrite));
            var existing = role == null ? null : (await iam.Definitions()).SingleOrDefault(d => d.Id == role && d.Custom);
            if (role != null && existing == null) throw ResourceAccessError.Invalid();
            if (delete)
            {
                if (existing == null) throw ResourceAccessError.Invalid();
                var scopes = await iam.Choices();
                foreach (var arm in existing.Scopes)
                {
                    if (!scopes.ContainsKey(arm)) throw ResourceAccessError.Limited();
                    var parsed = ArmResourceId.Parse(arm) ?? throw ResourceAccessError.Invalid();
                    var target = parsed.Scope == ArmScope.Subscription ? parsed.SubscriptionId!.Value :
                        (await db.ResourceGroups.AsNoTracking().Where(g => g.SubscriptionId == parsed.SubscriptionId).ToListAsync())
                            .Single(g => g.ArmId.Equals(arm, StringComparison.OrdinalIgnoreCase)).Id;
                    await Require(Atomic(target, IamService.DefinitionDelete));
                }
                return;
            }
            var doc = PortalRole.Parse(json);
            if (existing != null && !existing.Scopes.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(doc.Properties.AssignableScopes))
                throw ResourceAccessError.Limited();
            await Require(new(Workflow.SaveRole, id, Role: role, Definition: doc.Properties));
        }, () => iam.SaveRole(id, json, role, version, delete, review), review);
}
