using AzureScope.Core.Networking;
using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Simulation.Management;

namespace AzureScope.Simulation.Networking;

public record NewSubnet(string Name, string Prefix);
public record Creation(bool Vnet, Guid Subscription, Guid Group, string Name, string Location, string Spaces, List<NewSubnet> Subnets, List<TagInput> Tags);
public sealed class Change
{
    public Guid Version { get; set; }
    public Guid? Child { get; set; }
    public Guid? Target { get; set; }
    public string? Name { get; set; }
    public string? RemoteName { get; set; }
    public string? Prefix { get; set; }
    public bool Access { get; set; }
    public bool Forward { get; set; }
    public bool RemoteAccess { get; set; }
    public bool RemoteForward { get; set; }
    public string? StorageEndpoint { get; set; }
    public bool EditEndpoint { get; set; }
    public string? Confirm { get; set; }
    public SecurityRule Rule { get; set; } = new();
    public List<TagInput> Tags { get; set; } = [];
}

public sealed class Networks(INetworkStore store, IManagementStore management, IComputeStore? compute = null, AzureScope.Core.Management.IExecutionBoundary? boundary = null)
{
    static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    static void Require(bool ok, string error)
    {
        if (!ok) throw new NetworkError(error);
    }
    static void Tags(NetworkResource n, List<TagInput> tags)
    {
        if (ResourceGroups.ValidateTags(tags) is string error) throw new NetworkError(error);
        n.Tags = tags;
    }
    static void Spaces(NetworkResource n, string? input)
    {
        var values = (input ?? "").Split([',', ' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        Require(values.Length > 0, "Specify at least one address space.");
        var ranges = new List<Cidr>();
        foreach (var value in values)
        {
            var range = Cidr.Network(value);
            Require(!ranges.Any(range.Overlaps), "Address spaces overlap.");
            ranges.Add(range);
        }
        Require(n.Subnets.All(s => ranges.Any(r => r.Contains(new(s.Prefix)))), "Existing subnets must remain inside the address space.");
        n.Spaces.RemoveAll(s => !values.Contains(s.Prefix));
        foreach (var prefix in values.Where(p => !n.Spaces.Any(s => s.Prefix == p))) n.Spaces.Add(new() { Prefix = prefix });
    }
    static Subnet SubnetRange(NetworkResource n, Guid? id, string? name, string? prefix)
    {
        var subnet = id == null ? new Subnet { Name = NetworkResource.Validate(name) } :
            n.Subnets.SingleOrDefault(s => s.Id == id) ?? throw new NetworkError("Subnet not found.");
        Require(!new[] { "GatewaySubnet", "AzureFirewallSubnet", "AzureFirewallManagementSubnet", "RouteServerSubnet" }.Any(x => Same(x, subnet.Name)),
            "Special service subnets are unsupported.");
        var range = Cidr.Network(prefix);
        if (Same(subnet.Name,"AzureBastionSubnet"))
            Require(subnet.Name == "AzureBastionSubnet" && range.Prefix <= 26,"Use AzureBastionSubnet and /26 or larger.");
        Require(n.Spaces.Any(s => new Cidr(s.Prefix).Contains(range)), "Subnet must be contained within a virtual network address space.");
        Require(!n.Subnets.Any(s => s != subnet && (Same(s.Name, subnet.Name) || range.Overlaps(new(s.Prefix)))), "Duplicate subnet name or overlapping subnet.");
        subnet.Prefix = range.ToString();
        if (id == null) n.Subnets.Add(subnet);
        return subnet;
    }
    public async Task<NetworkResource> Create(Creation request, bool review = false)
    {
        boundary?.RequireResourceCommand();
        var group = await management.Group(request.Group) ?? throw new NetworkError("Select a resource group.");
        Require(group.SubscriptionId == request.Subscription && (await management.Subscription(request.Subscription))?.State == SubscriptionState.Enabled, "Select an enabled subscription containing that group.");
        Require(RegionCatalog.All.Any(x => x.Id == request.Location), "Select a region.");
        var n = new NetworkResource { Group = group, GroupId = group.Id, Name = NetworkResource.Validate(request.Name, request.Vnet), IsVnet = request.Vnet, Location = request.Location };
        Require(!(await store.Load()).Any(x => x.GroupId == group.Id && x.IsVnet == n.IsVnet && Same(x.Name, n.Name)), "This name is already used in that resource group.");
        Tags(n, request.Tags);
        if (n.IsVnet)
        {
            Spaces(n, request.Spaces);
            Require(request.Subnets.Count > 0, "Define a subnet during portal creation.");
            foreach (var s in request.Subnets) SubnetRange(n, null, s.Name, s.Prefix);
        }
        else n.Rules.AddRange(Policy.Defaults());
        if (review) return n;
        var correlation = Guid.NewGuid();
        Stage(n, correlation);
        store.Deploy(n, correlation);
        await Commit();
        return n;
    }
    internal void Stage(NetworkResource n, Guid correlation)
    {
        store.Add(n);
        Audit(n, correlation, "Create");
        foreach (var s in n.Subnets) Audit(n, correlation, "Create subnet", s);
        foreach (var rule in n.Rules.Where(r => !r.Default)) Audit(n, correlation, "Create security rule", rule);
    }
    void Audit(NetworkResource n, Guid correlation, string detail, NetworkChild? child = null, bool delete = false, string status = "Succeeded")
    {
        management.AddEvent(new()
        {
            SubscriptionId = n.Group.SubscriptionId,
            GroupName = n.Group.Name,
            CorrelationId = correlation,
            ResourceId = child?.ArmId(n) ?? n.ArmId,
            Status = status,
            Detail = detail,
            Operation = $"Microsoft.Network/{n.Provider}{(child == null ? "" : "/" + child.Segment)}/{(delete ? "delete" : "write")}"
        });
    }
    async Task Commit()
    {
        var result = await management.Save();
        Require(result == WriteResult.Saved, "Configuration changed or a dependency conflicts. Refresh before retrying.");
    }
    static void Touch(NetworkResource n)
    {
        n.UpdatedUtc = DateTime.UtcNow; n.Version = Guid.NewGuid();
    }
    // Require the exact set of versions that the learner saw on the confirmation blade.
    public async Task<OperationResult> DeleteGroup(Guid id, Guid version, string? confirmation, Guid[] versions)
    {
        boundary?.RequireResourceCommand();
        var group = await management.Group(id);
        if (group == null || group.Name != confirmation || group.Version != version)
            return new("Confirm the current group name and version.");
        var all = await store.Load();
        var assets = compute == null ? new List<ComputeResource>() : await compute.Load();
        var owned = assets.Where(x => x.GroupId == id).ToList();
        var ownedIds = owned.Select(x => x.Id).ToHashSet();
        var inside = all.Where(x => x.GroupId == id).ToList();
        var ids = inside.Select(x => x.Id).ToHashSet();
        string? error = null;
        if (inside.Count + owned.Count == 0 || !inside.Select(x => x.Version).Concat(owned.Select(x => x.Version)).Order().SequenceEqual(versions.Order()))
            error = "The contents changed. Reopen the confirmation blade.";
        else if ((await management.Subscription(group.SubscriptionId))?.State != SubscriptionState.Enabled ||
            await store.HasOtherDependencies(id)) error = "Disabled subscription or unsupported dependency.";
        else if (assets.Any(r => r.ParentId is Guid parent && ownedIds.Contains(parent) != ownedIds.Contains(r.Id)) ||
            assets.OfType<Hosting>().Any(x => !ownedIds.Contains(x.Id) &&
                (ownedIds.Contains(x.RegistryId ?? Guid.Empty) || ownedIds.Contains(x.DestinationId ?? Guid.Empty) ||
                 inside.Any(v => v.Subnets.Any(s => s.Id == x.HostingSubnet)))) ||
            assets.OfType<Nic>().Any(a => !ownedIds.Contains(a.Id) && (inside.Any(v => v.Subnets.Any(s => s.Id == a.SubnetId)) ||
                a.NsgId is Guid sg && ids.Contains(sg) || a.PublicId is Guid ip && ownedIds.Contains(ip))))
            error = "Detach cross-group compute dependencies first.";
        else if (all.Any(x => x.Links.Any(l => ids.Contains(x.Id) != ids.Contains(l.RemoteId)) ||
            !ids.Contains(x.Id) && x.Subnets.Any(s => s.NsgId is Guid sg && ids.Contains(sg))))
            error = "Remove cross-group peering or external subnet associations first.";
        var correlation = Guid.NewGuid();
        management.AddEvent(new()
        {
            SubscriptionId = group.SubscriptionId,
            GroupName = group.Name,
            ResourceId = group.ArmId,
            Operation = ResourceGroups.DeleteOperation,
            Status = error == null ? "Succeeded" : "Failed",
            Detail = error ?? "Group and confirmed resources deleted.",
            CorrelationId = correlation
        });
        if (error == null)
        {
            foreach (var asset in owned.OrderBy(x => x is Nic or ManagedDisk ? 0 : x is VirtualMachine ? 1 : 2))
            {
                management.AddEvent(new()
                {
                    SubscriptionId = group.SubscriptionId,
                    GroupName = group.Name,
                    ResourceId = asset.ArmId,
                    Operation = asset.Provider + "/delete",
                    CorrelationId = correlation,
                    Status = "Succeeded",
                    Detail = "Resource group deletion"
                });
                compute!.Delete(asset);
            }
            store.RemoveGroupChildren(inside);
            foreach (var resource in inside)
            {
                Audit(resource, correlation, "Resource group deletion", delete: true);
                store.Remove(resource);
            }
            management.Delete(group);
        }
        if (await management.Save() != WriteResult.Saved) return new("Dependency or version changed. Refresh and retry.");
        return new(error);
    }

    public async Task Change(Guid id, string operation, Change input)
    {
        boundary?.RequireResourceCommand();
        var all = await store.Load();
        var n = all.SingleOrDefault(x => x.Id == id) ?? throw new NetworkError("Resource not found.");
        var correlation = Guid.NewGuid();
        try
        {
            Require(n.Version == input.Version, "Resource changed. Refresh before retrying.");
            Require((await management.Subscription(n.Group.SubscriptionId))?.State == SubscriptionState.Enabled, "Subscription is not enabled.");
            var assets = compute == null ? new List<ComputeResource>() : await compute.Load();
            var adapters = assets.OfType<Nic>().ToArray();
            var reserved = assets.OfType<Hosting>().Where(x => x.HostingSubnet.HasValue)
                .Select(x => x.HostingSubnet!.Value).ToHashSet();
            if (n.IsVnet && n.Subnets.Any(s => reserved.Contains(s.Id) &&
                (operation == "Delete" || s.Id == input.Child && (operation == "DeleteSubnet" || s.Prefix != input.Prefix))))
                throw new NetworkError("Disconnect hosting integration before deleting or resizing the subnet.");
            Touch(n);
            NetworkChild? child = null;
            bool delete = operation.StartsWith("Delete", StringComparison.Ordinal);
            void Confirm(string name) => Require(input.Confirm == name, "Enter the exact name to confirm deletion.");
            bool HasPeer() => n.Links.Count != 0 || all.Any(x => x.Links.Any(l => l.RemoteId == n.Id));
            void Associate(NetworkResource v, Subnet s, Guid? target)
            {
                if (target != null) Require(all.Any(x => x.Id == target && !x.IsVnet && x.Location == v.Location && x.Group.SubscriptionId == v.Group.SubscriptionId),
                    "Select an NSG in the same subscription and region.");
                if (s.NsgId != target)
                {
                    s.NsgId = target;
                    s.UpdatedUtc = DateTime.UtcNow;
                    Audit(v, correlation, target == null ? "Disassociate NSG" : "Associate NSG " + target, s);
                }
            }
            switch (operation)
            {
                case "Tags": Tags(n, input.Tags); break;
                case "Spaces" when n.IsVnet:
                    Require(!HasPeer(), "Remove peering links first. Peering synchronization is unsupported.");
                    Spaces(n, input.Prefix); break;
                case "Subnet" when n.IsVnet:
                    Require(!adapters.Any(a => a.SubnetId == input.Child && n.Subnets.Any(s => s.Id == a.SubnetId && s.Prefix != input.Prefix)),
                        "Cannot resize a subnet with allocated NIC addresses in this simulator.");
                    var sub = SubnetRange(n, input.Child, input.Name, input.Prefix);
                    if (input.EditEndpoint)
                    {
                        if (sub.StorageEndpoint != input.StorageEndpoint)
                            Require(input.Confirm == sub.Name, "Confirm the endpoint change with the subnet name.");
                        sub.SetStorageEndpoint(input.StorageEndpoint);
                    }
                    child = sub; Associate(n, sub, input.Target); break;
                case "DeleteSubnet" when n.IsVnet:
                    var old = n.Subnets.SingleOrDefault(x => x.Id == input.Child) ?? throw new NetworkError("Subnet not found.");
                    Require(!adapters.Any(a => a.SubnetId == old.Id), "Subnet contains network interfaces.");
                    Confirm(old.Name); child = old; n.Subnets.Remove(old); break;
                case "Associate" or "Dissociate" when !n.IsVnet:
                    var v = all.SingleOrDefault(x => x.Subnets.Any(s => s.Id == input.Child)) ?? throw new NetworkError("Select a subnet.");
                    var subnet = v.Subnets.Single(s => s.Id == input.Child);
                    Require(operation == "Associate" ? subnet.NsgId == null : subnet.NsgId == n.Id, "Association changed. Use subnet settings to replace an NSG.");
                    Touch(v); Associate(v, subnet, operation == "Associate" ? n.Id : null); break;
                case "Rule" or "DeleteRule" when !n.IsVnet:
                    var rule = input.Child == null ? new SecurityRule() : n.Rules.SingleOrDefault(r => r.Id == input.Child && !r.Default)
                        ?? throw new NetworkError("Default or missing rules cannot be changed.");
                    child = rule;
                    if (delete)
                    {
                        Require(input.Child != null, "Select a custom rule."); Confirm(rule.Name); n.Rules.Remove(rule); break;
                    }
                    var r = input.Rule;
                    Policy.Validate(r);
                    Require(input.Child == null || rule.Name == r.Name && rule.Direction == r.Direction, "Rule name and direction cannot change.");
                    Require(!n.Rules.Any(x => x != rule && (Same(x.Name, r.Name) || x.Direction == r.Direction && x.Priority == r.Priority)),
                        "Use a unique name and a unique priority within this direction.");
                    rule.Name = r.Name; rule.Priority = r.Priority; rule.Direction = r.Direction; rule.Action = r.Action; rule.Source = r.Source;
                    rule.Destination = r.Destination; rule.SourcePorts = r.SourcePorts; rule.DestinationPorts = r.DestinationPorts;
                    rule.Protocol = r.Protocol; rule.Description = r.Description;
                    if (input.Child == null) n.Rules.Add(rule);
                    break;
                case "Peer" when n.IsVnet && input.Child == null:
                    var remote = all.SingleOrDefault(x => x.Id == input.Target && x.IsVnet && x != n && x.Group.SubscriptionId == n.Group.SubscriptionId)
                        ?? throw new NetworkError("Choose another virtual network in the same subscription.");
                    Require(!n.Spaces.Any(a => remote.Spaces.Any(b => new Cidr(a.Prefix).Overlaps(new(b.Prefix)))), "Peered address spaces cannot overlap.");
                    Peering Link(NetworkResource owner, NetworkResource other, string? name, bool access, bool forward)
                    {
                        Require(!owner.Links.Any(l => l.RemoteId == other.Id || Same(l.Name, name!)), "Duplicate link. Remove any disconnected link before reconnecting.");
                        var link = new Peering { Name = NetworkResource.Validate(name), RemoteId = other.Id, Access = access, Forward = forward };
                        owner.Links.Add(link); return link;
                    }
                    var local = Link(n, remote, input.Name, input.Access, input.Forward);
                    var inverse = Link(remote, n, input.RemoteName, input.RemoteAccess, input.RemoteForward);
                    local.State = inverse.State = "Connected"; Touch(remote); child = local;
                    Audit(remote, correlation, "Peer", inverse); break;
                case "Peer" or "DeletePeer" when n.IsVnet:
                    var link = n.Links.SingleOrDefault(l => l.Id == input.Child) ?? throw new NetworkError("Peering not found.");
                    child = link;
                    if (!delete) { link.Access = input.Access; link.Forward = input.Forward; break; }
                    Confirm(link.Name); n.Links.Remove(link);
                    var other = all.Single(x => x.Id == link.RemoteId);
                    if (other.Links.SingleOrDefault(l => l.RemoteId == id) is Peering back)
                    {
                        back.State = "Disconnected"; back.UpdatedUtc = DateTime.UtcNow; Touch(other); Audit(other, correlation, "Disconnected", back);
                    }
                    break;
                case "Delete":
                    Require(!adapters.Any(a => a.NsgId == id || n.Subnets.Any(s => s.Id == a.SubnetId)), "Remove network interface dependencies first.");
                    Confirm(n.Name);
                    Require(!HasPeer(), "Remove peering links on both sides first.");
                    Require(!all.Any(x => x.Subnets.Any(s => s.NsgId == id)), "Dissociate the NSG before deleting it.");
                    store.Remove(n); break;
                default: throw new NetworkError("Unsupported operation.");
            }
            if (child != null) child.UpdatedUtc = DateTime.UtcNow;
            Audit(n, correlation, operation, child, delete);
            await Commit();
        }
        catch (NetworkError error)
        {
            store.Reset();
            Audit(n, correlation, error.Message, null, operation.StartsWith("Delete", StringComparison.Ordinal), "Failed");
            await management.Save();
            throw;
        }
    }
}
