using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Compute;
using AzureScope.Simulation.Identity;

namespace AzureScope.Simulation.Iam;

public enum Workflow
{
    Atomic, CreateVm, AttachDisk, DetachDisk, ResizeVm, AssociateNsg, PeerNetworks,
    AssignRole, SaveRole, StorageService, CreateStorage, DeleteGroup, DeleteVm, ProposedResource, NetworkChild
}

public sealed record OperationRequest(Workflow Workflow, Guid Target, string? Operation = null,
    Guid? Related = null, Guid? Child = null, ComputeInput? Vm = null, Guid? Role = null,
    Guid? Principal = null, RoleProperties? Definition = null, bool Reciprocal = false, string? Name = null, string? ReverseName = null, bool ExplicitArmTemplate = false);

public sealed record AuthorizationTarget(AssignmentScope Scope, Guid Anchor, bool Derived)
{
    internal static AuthorizationTarget Existing(AssignmentScope scope) => new(scope, scope.Id, false);
    public static AuthorizationTarget ForSubnet(AssignmentScope parent, Subnet child) =>
        Below(parent, "Microsoft.Network/virtualNetworks/subnets", "subnets/" + child.Name, child.Name);

    internal static AuthorizationTarget Below(AssignmentScope parent, string type, string suffix, string name) =>
        new(parent with { Id = Guid.Empty, ArmId = parent.ArmId + "/" + suffix, Name = name, Type = type, Kind = "Analysis" },
            parent.Id, true);
}

public sealed record Requirement(string Operation, AuthorizationTarget Target);
public sealed record RequirementGroup(string Reason, IReadOnlyList<Requirement> Alternatives);
public sealed record AuthorizationPlan(IReadOnlyList<RequirementGroup> Requirements, IReadOnlyList<string> Unresolved,
    string? Invalid = null);

public interface IAuthorizationRequirementResolver
{
    Task<AuthorizationPlan> Resolve(Guid tenant, OperationRequest request);
}

public sealed class RequirementResolver(IamService iam, IComputeStore compute, INetworkStore network,
    AzureScope.Core.Identity.IMembershipResolver principals) : IAuthorizationRequirementResolver
{
    private const string Vm = "Microsoft.Compute/virtualMachines";
    private const string Disk = "Microsoft.Compute/disks";
    private const string Nic = "Microsoft.Network/networkInterfaces";
    private const string Ip = "Microsoft.Network/publicIPAddresses";
    private const string Vnet = "Microsoft.Network/virtualNetworks";
    private const string Subnet = Vnet + "/subnets";
    private const string Nsg = "Microsoft.Network/networkSecurityGroups";
    private const string Peering = Vnet + "/virtualNetworkPeerings";

    public async Task<AuthorizationPlan> Resolve(Guid tenant, OperationRequest request)
    {
        var required = new List<RequirementGroup>();
        var unresolved = new List<string>();
        try
        {
            var root = await Scope(request.Target);
            void Need(string op, AuthorizationTarget target, string reason) =>
                required.Add(new(reason, [new(op, target)]));
            void On(string op, AssignmentScope scope, string reason) => Need(op, AuthorizationTarget.Existing(scope), reason);

            async Task<AssignmentScope> Scope(Guid id)
            {
                var item = await iam.Scope(id);
                if (item.Subscription.TenantId != tenant) throw new IamError("Target is outside this tenant.");
                return item;
            }
            async Task<AssignmentScope> Related(Guid? id, string providerType)
            {
                if (!id.HasValue) throw new IamError("Select a related resource.");
                var related = await Scope(id.Value);
                if (!related.ArmId.Split('/').SkipLast(1).TakeLast(2).SequenceEqual(providerType.Split('/'), StringComparer.OrdinalIgnoreCase))
                    throw new IamError("Invalid related resource type.");
                return related;
            }
            async Task<(AssignmentScope Scope, Subnet Child)> FindSubnet(Guid? id)
            {
                var parent = (await network.Load()).SingleOrDefault(n => n.Subnets.Any(s => s.Id == id));
                if (parent == null) throw new IamError("Subnet unavailable.");
                return (await Scope(parent.Id), parent.Subnets.Single(s => s.Id == id));
            }
            static AuthorizationTarget SubnetTarget(AssignmentScope parent, Subnet child) =>
                AuthorizationTarget.ForSubnet(parent, child);

            switch (request.Workflow)
            {
                case Workflow.Atomic:
                    if (!Permissions.Valid(request.Operation)) throw new IamError("Use an Azure operation identifier.");
                    On(request.Operation!, root, "Selected scope");
                    break;
                case Workflow.StorageService:
                {
                    await Related(root.Id, StorageAccount.ResourceType);
                    var service = request.Operation switch
                    {
                        StorageAccount.ResourceType + "/blobServices/write" or StorageAccount.ResourceType + "/blobServices/read" => "blobServices",
                        StorageAccount.ResourceType + "/fileServices/write" or StorageAccount.ResourceType + "/fileServices/read" => "fileServices",
                        _ => throw new IamError("Invalid service operation.")
                    };
                    var persisted = await iam.StorageService(root,service == "fileServices");
                    var serviceTarget = persisted == null ? AuthorizationTarget.Below(root, StorageAccount.ResourceType + "/" + service,
                        service + "/default", "default") : AuthorizationTarget.Existing(persisted);
                    Need(request.Operation!, serviceTarget, "Configure service properties");
                    break;
                }
                case Workflow.CreateStorage:
                {
                    if (root.Kind != "Group" || request.Name == null) throw new IamError("Select a resource group.");
                    StorageAccount.ValidateAccountName(request.Name);
                    const string provider = StorageAccount.ResourceType;
                    var account = AuthorizationTarget.Below(root, provider, "providers/" + provider + "/" + request.Name, request.Name);
                    Need(provider + "/write", account, "Create storage account");
                    if (request.Operation == provider + "/blobServices/write")
                        Need(request.Operation, AuthorizationTarget.Below(root, provider + "/blobServices",
                            "providers/" + provider + "/" + request.Name + "/blobServices/default", "default"), "Configure blob service");
                    else if (request.Operation == provider + "/fileServices/write")
                        Need(request.Operation, AuthorizationTarget.Below(root, provider + "/fileServices",
                            "providers/" + provider + "/" + request.Name + "/fileServices/default", "default"), "Configure file service");
                    else if (request.Operation != provider + "/write") throw new IamError("Invalid storage operation.");
                    break;
                }
                case Workflow.ProposedResource:
                {
                    var op = Permissions.Operations.SingleOrDefault(o => o.Id == request.Operation && !o.Data);
                    if (op == null || (op.Category != "write" && op.Id != Ip + "/join/action") || string.IsNullOrWhiteSpace(request.Name) ||
                        request.Name.Contains('/') || request.Name.Contains('\\'))
                        throw new IamError("Invalid proposed resource.");
                    var group = op.Target == "Microsoft.Resources/subscriptions/resourceGroups";
                    if (root.Kind != (group ? "Subscription" : "Group"))
                        throw new IamError("Invalid parent scope.");
                    if (group && !AzureNames.IsResourceGroup(request.Name)) throw new IamError("Invalid group name.");
                    if (!group)
                    {
                        if (op.Target == Disk) new ManagedDisk { Name = request.Name }.ValidateName();
                        else NetworkResource.Validate(request.Name, op.Target == Vnet);
                    }
                    var suffix = group ? "resourceGroups/" : "providers/" + op.Target + "/";
                    Need(op.Id, AuthorizationTarget.Below(root, op.Target, suffix + request.Name, request.Name), "Create resource");
                    break;
                }
                case Workflow.NetworkChild:
                {
                    var model = (await network.Load()).SingleOrDefault(n => n.Id == root.Id)
                        ?? throw new IamError("Network unavailable.");
                    var op = Permissions.Operations.SingleOrDefault(o => o.Id == request.Operation && !o.Data);
                    if (op == null || !op.Target.StartsWith("Microsoft.Network/" + model.Provider + "/", StringComparison.Ordinal))
                        throw new IamError("Invalid network child operation.");
                    var segment = op.Target.Split('/').Last();
                    IEnumerable<NetworkChild> children = segment switch
                    {
                        "subnets" => model.Subnets, "securityRules" => model.Rules.Where(r => !r.Default),
                        "virtualNetworkPeerings" => model.Links, _ => throw new IamError("Unsupported child.")
                    };
                    var name = request.Child.HasValue
                        ? children.SingleOrDefault(c => c.Id == request.Child)?.Name ?? throw new IamError("Child unavailable.")
                        : NetworkResource.Validate(request.Name);
                    Need(op.Id, AuthorizationTarget.Below(root, op.Target, segment + "/" + name, name), "Network child operation");
                    break;
                }
                case Workflow.ResizeVm:
                    await Related(root.Id, Vm);
                    On(Vm + "/write", root, "Update the VM size");
                    break;
                case Workflow.DeleteGroup:
                    if (root.Kind != "Group") throw new IamError("Select a resource group.");
                    On("Microsoft.Resources/subscriptions/resourceGroups/delete", root, "Delete the group at its own scope");
                    break;
                case Workflow.AttachDisk:
                case Workflow.DetachDisk:
                {
                    await Related(root.Id, Vm);
                    var disk = await Related(request.Related, Disk);
                    var assets = await compute.Load();
                    var selected = assets.OfType<ManagedDisk>().Single(r => r.Id == disk.Id);
                    var machine = assets.OfType<VirtualMachine>().Single(r => r.Id == root.Id);
                    var validLink = request.Workflow == Workflow.AttachDisk ? selected.ParentId == null : selected.ParentId == machine.Id;
                    if (!validLink || selected.Os != null || disk.Subscription.Id != root.Subscription.Id ||
                        selected.Location != machine.Location || selected.Zone != machine.Zone)
                        throw new IamError("Invalid managed disk relationship.");
                    On(Vm + "/write", root, "Update VM storage profile");
                    if (request.Workflow == Workflow.AttachDisk)
                        On(Disk + "/read", disk, "Resolve the existing disk");
                    unresolved.Add("Confirm linked disk authorization for the attachment or detachment path.");
                    break;
                }
                case Workflow.AssociateNsg:
                {
                    var nsg = await Related(request.Related, Nsg);
                    if (nsg.Subscription.Id != root.Subscription.Id) throw new IamError("Use the same subscription.");
                    if (request.Child != null)
                    {
                        var (parent, child) = await FindSubnet(request.Child);
                        if (parent.Id != root.Id) throw new IamError("The subnet is outside the selected VNet.");
                        var vnets = await network.Load();
                        if (vnets.Single(x => x.Id == parent.Id).Location != vnets.Single(x => x.Id == nsg.Id).Location)
                            throw new IamError("Select an NSG in the subnet region.");
                        Need(Subnet + "/write", SubnetTarget(parent, child), "Update subnet association");
                    }
                    else
                    {
                        await Related(root.Id, Nic);
                        var adapter = (await compute.Load()).OfType<Nic>().Single(x => x.Id == root.Id);
                        if ((await network.Load()).Single(x => x.Id == nsg.Id).Location != adapter.Location)
                            throw new IamError("Select an NSG in the interface region.");
                        On(Nic + "/write", root, "Update NIC association");
                    }
                    On(Nsg + "/join/action", nsg, "Join the selected network security group");
                    break;
                }
                case Workflow.PeerNetworks:
                {
                    await Related(root.Id, Vnet);
                    var remote = await Related(request.Related, Vnet);
                    if (root.Id == remote.Id || root.Subscription.Id != remote.Subscription.Id)
                        throw new IamError("Choose a different VNet in the same subscription.");
                    var localName = NetworkResource.Validate(request.Name);
                    var models = (await network.Load()).Where(n => n.Id == root.Id || n.Id == remote.Id).ToDictionary(n => n.Id);
                    var local = models[root.Id];
                    var peer = models[remote.Id];
                    if (local.Spaces.Any(a => peer.Spaces.Any(b => new Cidr(a.Prefix).Overlaps(new Cidr(b.Prefix)))))
                        throw new IamError("Peered address spaces cannot overlap.");
                    if (local.Links.Any(x => x.RemoteId == peer.Id || x.Name.Equals(localName, StringComparison.OrdinalIgnoreCase)))
                        throw new IamError("A local peering already exists.");
                    var name = localName;
                    Need(Peering + "/write", AuthorizationTarget.Below(root, Peering, "virtualNetworkPeerings/" + name, name),
                        "Create the local peering");
                    On(Vnet + "/peer/action", remote, "Peer with the remote VNet");
                    if (request.Reciprocal)
                    {
                        var reverseName = NetworkResource.Validate(request.ReverseName);
                        if (peer.Links.Any(x => x.RemoteId == local.Id || x.Name.Equals(reverseName, StringComparison.OrdinalIgnoreCase)))
                            throw new IamError("A reciprocal peering already exists.");
                        Need(Peering + "/write", AuthorizationTarget.Below(remote, Peering, "virtualNetworkPeerings/" + reverseName, reverseName),
                            "Create the reciprocal peering");
                        On(Vnet + "/peer/action", root, "Peer with the original VNet");
                    }
                    break;
                }
                case Workflow.AssignRole:
                {
                    var role = (await iam.Definitions()).SingleOrDefault(r => r.Id == request.Role && r.Available(root.ArmId));
                    if (role == null || request.Principal == null ||
                        !(await principals.Resolve(tenant, request.Principal.Value)).SupportedAssignmentTarget)
                        throw new IamError("Invalid role, assignable scope or assignment principal.");
                    On(IamService.Write, root, "Write the assignment at its actual scope");
                    break;
                }
                case Workflow.SaveRole:
                {
                    if (request.Definition == null || root.Kind is not ("Subscription" or "Group"))
                        throw new IamError("Choose a subscription or resource group and a role definition.");
                    var choices = await iam.Choices();
                    new PortalRole(request.Definition).Validate(choices.Keys);
                    var scopes = request.Definition.AssignableScopes.AsEnumerable();
                    if (request.Role is Guid id)
                    {
                        var definition = (await iam.Definitions()).SingleOrDefault(r => r.Custom && r.Id == id && r.Visible(root))
                            ?? throw new IamError("Custom role unavailable.");
                        var dependencies = await iam.DefinitionDependencies(tenant, id);
                        if (dependencies.Any(arm => !CustomRole.Covers(request.Definition.AssignableScopes, arm)))
                            throw new IamError("Existing role assignments would fall outside the proposed assignable scopes.");
                        scopes = scopes.Concat(definition.Scopes);
                    }
                    foreach (var arm in scopes.Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        var parsed = ArmResourceId.Parse(arm)!;
                        var sub = await Scope(parsed.SubscriptionId!.Value);
                        var context = parsed.Scope == ArmScope.Subscription ? sub : await FindScope(arm);
                        On(IamService.DefinitionWrite, context, "Manage the definition at an assignable scope");
                    }
                    break;
                }
                case Workflow.DeleteVm:
                {
                    await Related(root.Id, Vm);
                    On(Vm + "/delete", root, "Delete the selected VM");
                    var assets = await compute.Load();
                    var children = assets.Where(x => x.ParentId == root.Id).ToArray();
                    foreach (var child in children)
                    {
                        if (child.DeleteWithVm)
                            On(child.Provider + "/delete", await Scope(child.Id), "Delete a selected dependent resource");
                        if (child is Nic { PublicId: Guid publicId })
                        {
                            var address = assets.OfType<PublicIp>().SingleOrDefault(x => x.Id == publicId)
                                ?? throw new IamError("Associated public IP unavailable.");
                            if (child.DeleteWithVm && address.DeleteWithVm)
                            {
                                if (assets.OfType<Nic>().Any(other => other.Id != child.Id && other.PublicId == publicId))
                                    throw new IamError("A public IP selected for deletion has another interface association.");
                                On(Ip + "/delete", await Scope(address.Id), "Delete attached public IP");
                            }
                        }
                    }
                    if (children.Length != 0) unresolved.Add("Verify provider-managed deletion and detach versus separate dependent API calls.");
                    break;
                }
                case Workflow.CreateVm:
                    await PlanCreate(root, request.Vm ?? throw new IamError("VM configuration required."));
                    break;
                default:
                    return new([], [], "Unsupported workflow.");
            }
            return new(required, unresolved);

            async Task<AssignmentScope> FindScope(string arm)
            {
                var parsed = ArmResourceId.Parse(arm)!;
                var group = (await iam.GroupsIn(parsed.SubscriptionId!.Value)).SingleOrDefault(g =>
                    g.ArmId.Equals(arm, StringComparison.OrdinalIgnoreCase)) ?? throw new IamError("Assignable scope unavailable.");
                return await Scope(group.Id);
            }

            async Task PlanCreate(AssignmentScope parent, ComputeInput config)
            {
                if (parent.Kind != "Group" || config.Group != parent.Id || config.Subscription != parent.Subscription.Id)
                    throw new IamError("VM configuration does not match the group and subscription.");
                var image = ComputeCatalog.Images.SingleOrDefault(i => i.Urn == config.Image)
                    ?? throw new IamError("Unsupported image.");
                new VirtualMachine { Name = config.Name }.ValidateName(image.Os == "Windows");
                var existing = await compute.Load();
                if (existing.OfType<VirtualMachine>().Any(v => v.GroupId == parent.Id &&
                    v.Name.Equals(config.Name, StringComparison.OrdinalIgnoreCase)))
                    throw new IamError("The proposed VM name already exists.");
                void Proposed(string type, string name, string reason) => Need(type + "/write",
                    AuthorizationTarget.Below(parent, type, "providers/" + type + "/" + name, name), reason);

                if (request.ExplicitArmTemplate)
                {
                    On("Microsoft.Resources/deployments/write", parent, "Submit an explicit ARM deployment at its resource group");
                    unresolved.Add("Verify the full deployment operations and nested template manifest for this explicit ARM submission.");
                }
                Proposed(Vm, config.Name, "Create the virtual machine");
                Proposed(Nic, NetworkResource.Validate(config.Name + "-nic"), "Create its network interface");
                if (config.CreateVnet)
                {
                    var name = NetworkResource.Validate(config.NetworkName, true);
                    var child = NetworkResource.Validate(config.SubnetName);
                    Proposed(Vnet, name, "Create the inline VNet");
                    Need(Subnet + "/join/action", AuthorizationTarget.Below(parent, Subnet,
                        "providers/" + Vnet + "/" + name + "/subnets/" + child, child), "Join the proposed subnet");
                }
                else
                {
                    var (vnet, subnet) = await FindSubnet(config.Subnet);
                    var existingVnet = (await network.Load()).Single(x => x.Id == vnet.Id);
                    if (vnet.Subscription.Id != parent.Subscription.Id || existingVnet.Location != config.Location)
                        throw new IamError("Subnet must match the VM subscription and region.");
                    Need(Subnet + "/join/action", SubnetTarget(vnet, subnet), "Join the selected subnet");
                }
                async Task<AssignmentScope> SameSubscription(Guid? id, string type)
                {
                    var related = await Related(id, type);
                    if (related.Subscription.Id != parent.Subscription.Id) throw new IamError("Dependency subscription mismatch.");
                    return related;
                }
                if (config.Security is not ("None" or "Basic" or "Advanced") ||
                    (config.Port != 0 && (config.Security != "Basic" || config.Port is not (22 or 80 or 443 or 3389))))
                    throw new IamError("Unsupported NIC security configuration.");
                if (config.Security == "Advanced")
                {
                    var security = await SameSubscription(config.Nsg, Nsg);
                    if ((await network.Load()).Single(x => x.Id == security.Id).Location != config.Location)
                        throw new IamError("Network security group must match the VM region.");
                    On(Nsg + "/join/action", security, "Use selected network security group");
                }
                if (config.Security == "Basic")
                {
                    var name = NetworkResource.Validate(config.Name + "-nsg");
                    Proposed(Nsg, name, "Create the generated network security group");
                    if (config.Port != 0)
                        unresolved.Add("The inbound rule is generated inline in the NSG. A separate rule write is only known for a separate child request.");
                }
                if (config.NewPublic && config.Public != null) throw new IamError("Choose either a new or an existing public IP.");
                if (config.Public != null)
                {
                    var address = await SameSubscription(config.Public, Ip);
                    var model = existing.OfType<PublicIp>().Single(x => x.Id == address.Id);
                    if (model.Location != config.Location || (model.Zone != 0 && model.Zone != config.Zone) ||
                        existing.OfType<Nic>().Any(n => n.PublicId == address.Id))
                        throw new IamError("Select an unassociated public IP in a compatible region and zone.");
                    On(Ip + "/join/action", address, "Use existing public IP");
                }
                if (config.NewPublic) Proposed(Ip, NetworkResource.Validate(config.Name + "-nic-ip"), "Create a public IP");
                if (config.Data == "Existing")
                {
                    var disk = await SameSubscription(config.Target, Disk);
                    var model = existing.OfType<ManagedDisk>().Single(x => x.Id == disk.Id);
                    if (model.Location != config.Location || model.Zone != config.Zone || model.ParentId != null || model.Os != null)
                        throw new IamError("Select an unattached data disk in the VM region and zone.");
                    On(Disk + "/read", disk, "Discover the selected disk");
                    unresolved.Add("The exact linked disk permission for an existing disk reference remains unverified.");
                }
                else if (config.Data == "New")
                {
                    var disk = new ManagedDisk { Name = config.DiskName ?? "" };
                    disk.ValidateName();
                    Proposed(Disk, disk.Name, "Create a data disk");
                }
                else if (config.Data != "None") throw new IamError("Unsupported data disk configuration.");
                if ((config.Set != null) != (config.Availability == "Set") ||
                    (config.Zone != 0) != (config.Availability == "Zone") ||
                    config.Availability is not ("None" or "Set" or "Zone"))
                    throw new IamError("Choose compatible availability settings.");
                if (config.Set != null)
                {
                    var set = await SameSubscription(config.Set, "Microsoft.Compute/availabilitySets");
                    if (existing.OfType<AvailabilitySet>().Single(x => x.Id == set.Id).Location != config.Location)
                        throw new IamError("Availability set must match the VM region.");
                }
                unresolved.Add("No independent OS disk write is inferred from a provider-generated disk. The exact provider-managed authorization path remains unverified.");
                if (config.Set != null) unresolved.Add("Availability set authorization needs verification for this deployment path.");
            }
        }
        catch (Exception e) when (e is IamError or NetworkError)
        {
            return new([], [], e.Message);
        }
    }
}

public enum ExecutionStatus { TrainingOperator, PreviewOnly, IdentityUnavailable, PlanUnavailable }
public sealed record RequirementResult(RequirementGroup Group, IReadOnlyList<Decision> Alternatives);
public sealed record AuthorizationResult(Outcome Entitlement, ExecutionStatus Execution,
    TrainingIdentity Identity, AuthorizationPlan Plan, IReadOnlyList<RequirementResult> Results);

public interface IAuthorizationDecisionService
{
    Task<AuthorizationResult> Decide(OperationRequest request, bool unsupportedRestriction = false);
}

public sealed class AuthorizationDecisionService(ICurrentIdentityContext current, ITrainingIdentityService accounts,
    IAuthorizationRequirementResolver resolver, IamService iam) : IAuthorizationDecisionService
{
    public Task<AuthorizationResult> Decide(OperationRequest request, bool unsupportedRestriction = false) =>
        iam.InReadSnapshot(() => Evaluate(request, unsupportedRestriction));

    private async Task<AuthorizationResult> Evaluate(OperationRequest request, bool unsupportedRestriction)
    {
        var active = current.Current;
        if (active.Mode == IdentityMode.TrainingOperator)
            return new(Outcome.Indeterminate, ExecutionStatus.TrainingOperator, active,
                await resolver.Resolve(active.TenantId, request), []);
        var identity = active.Mode == IdentityMode.Preview
            ? await accounts.Resolve(active.Mode, active.User?.Id) : active;
        if (identity.Mode != IdentityMode.Preview || identity.User == null || identity.TenantId != active.TenantId)
            return new(Outcome.InvalidRequest, ExecutionStatus.IdentityUnavailable, identity, new([], [], "Active user unavailable."), []);
        var plan = await resolver.Resolve(identity.TenantId, request);
        if (plan.Invalid != null) return new(Outcome.InvalidRequest, ExecutionStatus.PlanUnavailable, identity, plan, []);

        var snapshots = new Dictionary<Guid, Access>();
        var results = new List<RequirementResult>();
        foreach (var group in plan.Requirements)
        {
            var alternatives = new List<Decision>();
            foreach (var item in group.Alternatives)
            {
                try
                {
                    if (!snapshots.TryGetValue(item.Target.Anchor, out var access))
                        snapshots[item.Target.Anchor] = access = await iam.Check(item.Target.Anchor, identity.User.Id);
                    var scope = item.Target.Scope;
                    var target = item.Target.Derived
                        ? access with { Target = scope, Assignments = access.Assignments.Select(a => a with { Target = scope }).ToArray() }
                        : access;
                    alternatives.Add(target.Evaluate(item.Operation, unsupportedRestriction));
                }
                catch (Exception e) when (e is IamError or AzureScope.Core.Identity.DirectoryError)
                {
                    alternatives.Add(new(Outcome.InvalidRequest, item.Operation, item.Target.Scope.Id, identity.User.Id,
                        AzureScope.Core.Identity.PrincipalState.Missing, [], "Identity or target changed during evaluation."));
                }
            }
            results.Add(new(group, alternatives));
        }

        var entitlement = results.Count != 0 && results.All(r => r.Alternatives.Any(a => a.Result == Outcome.Granted)) &&
            plan.Unresolved.Count == 0 && !unsupportedRestriction ? Outcome.Granted : Outcome.Indeterminate;
        if (results.Any(r => r.Alternatives.Count != 0 && r.Alternatives.All(a => a.Result == Outcome.NotGranted)))
            entitlement = Outcome.NotGranted;
        if (results.Any(r => r.Alternatives.Any(a => a.Result == Outcome.InvalidRequest) &&
            !r.Alternatives.Any(a => a.Result == Outcome.Granted))) entitlement = Outcome.InvalidRequest;
        return new(entitlement, ExecutionStatus.PreviewOnly, identity, plan, results);
    }
}
