using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Management;
using AzureScope.Simulation.Networking;
using static AzureScope.Simulation.Compute.ComputeCatalog;

namespace AzureScope.Simulation.Compute;

public sealed partial class ComputeService(IComputeStore store, INetworkStore networks, IManagementStore management, Networks? networkService = null, AzureScope.Core.Management.IExecutionBoundary? boundary = null)
{
    readonly Networks networkManager = networkService ?? new Networks(networks, management, store);
    public const string Free = "Stopped (deallocated)";
    List<ComputeResource> items = [];
    List<NetworkResource> topology = [];
    Guid correlation;
    readonly List<string> targets = [];
    static void Check(bool valid, string error)
    {
        if (!valid) throw new NetworkError(error);
    }
    async Task Load()
    {
        items = await store.Load(); topology = await networks.Load();
        correlation = Guid.NewGuid(); targets.Clear();
    }
    static void Touch(ComputeResource r)
    {
        r.Version = Guid.NewGuid(); r.UpdatedUtc = DateTime.UtcNow;
    }
    void Log(ComputeResource r, string detail, string verb = "write", bool failed = false)
    {
        management.AddEvent(new()
        {
            SubscriptionId = r.Group.SubscriptionId,
            GroupName = r.Group.Name,
            ResourceId = verb is "blobServices/write" or "fileServices/write" ? r.ArmId + "/" + verb.Split('/')[0] + "/default" : r.ArmId,
            Operation = r.Provider + "/" + verb,
            Status = failed ? "Failed" : "Succeeded",
            Detail = detail,
            CorrelationId = correlation
        });
    }
    static void Tags(ComputeResource r, List<TagInput> tags)
    {
        if (ResourceGroups.ValidateTags(tags) is string error) throw new NetworkError(error);
        r.Tags = tags;
    }
    T Find<T>(Guid? id, ComputeResource owner) where T : ComputeResource
    {
        return items.OfType<T>().SingleOrDefault(x => x.Id == id && x.Location == owner.Location && x.Group.SubscriptionId == owner.Group.SubscriptionId)
            ?? throw new NetworkError("Select a compatible resource in the same subscription and region.");
    }
    NetworkResource Vnet(Guid? subnet) => topology.SingleOrDefault(v => v.Subnets.Any(s => s.Id == subnet)) ?? throw new NetworkError("Choose a subnet.");
    static void CheckNetwork(ComputeResource owner, NetworkResource network)
    {
        Check(network.Location == owner.Location && network.Group.SubscriptionId == owner.Group.SubscriptionId, "Network resources must match subscription and region.");
    }
    void Add(ComputeResource r, ResourceGroup group, string name, string location, int zone)
    {
        r.Group = group; r.GroupId = group.Id; r.Name = name ?? ""; r.Location = location; r.Zone = zone;
        r.ValidateName(r is VirtualMachine vm && GetImage(vm.Image).Os == "Windows");
        Check(!items.Any(x => x.GroupId == group.Id && x.ResourceFamily == r.ResourceFamily && x.Name.Equals(r.Name, StringComparison.OrdinalIgnoreCase)), "Resource name already in use in this group.");
        Check(Regions.Contains(location) && zone >= 0 && zone <= Zones(location), "Unsupported offline region or zone.");
        items.Add(r); store.Add(r); targets.Add(r.ArmId); Log(r, "Create " + r.Type);
    }
    static void DiskLimits(int size, string type, bool os = false)
    {
        Check(Storage.Contains(type) && size >= 1 && size <= (os ? 4095 : 32767), "Choose a supported disk type and size (OS up to 4095 GiB, data up to 32767 GiB).");
    }
    PublicIp NewIp(ResourceGroup group, string name, string location, int zone)
    {
        var ip = new PublicIp { Address = Allocation.Public(items.OfType<PublicIp>()) };
        Add(ip, group, name, location, zone); return ip;
    }
    void AssignIp(Nic nic, Guid? publicId)
    {
        if (publicId != null)
        {
            var ip = Find<PublicIp>(publicId, nic);
            Check(!items.OfType<Nic>().Any(x => x != nic && x.PublicId == ip.Id), "Public IP is already associated.");
            if (nic.ParentId != null) Check(ip.Zone == 0 || ip.Zone == Find<VirtualMachine>(nic.ParentId, nic).Zone, "Incompatible public IP zone.");
            Touch(ip); Log(ip, "Associate with " + nic.Name);
        }
        if (nic.PublicId != null && nic.PublicId != publicId)
        {
            var old = Find<PublicIp>(nic.PublicId, nic);
            Touch(old); old.DeleteWithVm = false; Log(old, "Disassociate from " + nic.Name);
        }
        nic.PublicId = publicId; Touch(nic);
    }
    void NetworkSecurity(Nic nic, Guid? id)
    {
        if (id != null)
        {
            var sg = topology.SingleOrDefault(x => x.Id == id && !x.IsVnet) ?? throw new NetworkError("Choose a network security group.");
            CheckNetwork(nic, sg);
        }
        nic.NsgId = id;
    }
    void Private(Nic nic, ComputeInput p)
    {
        var v = Vnet(p.Subnet); CheckNetwork(nic, v);
        Check(!Hosted.Any(x => x.HostingSubnet == p.Subnet && p.Subnet.HasValue), "Choose a subnet outside the delegated hosting network.");
        if (nic.SubnetId != Guid.Empty)
        {
            Check(v.Id == Vnet(nic.SubnetId).Id, "Interfaces must stay in their virtual network.");
            Check(nic.SubnetId == p.Subnet || !nic.Static && !p.Static, "Use dynamic allocation before changing subnets.");
        }
        var subnet = v.Subnets.Single(s => s.Id == p.Subnet);
        Check(subnet.Name != "AzureBastionSubnet","Select a workload subnet.");
        if (p.Static || subnet.Id != nic.SubnetId)
            nic.PrivateIp = Allocation.Private(subnet, items.OfType<Nic>().Where(x => x != nic), p.Static ? p.Address ?? "" : null);
        nic.Static = p.Static; nic.SubnetId = subnet.Id;
        // Serialize IP changes against concurrent subnet range changes.
        v.Version = Guid.NewGuid();
    }
    Nic NewNic(ResourceGroup group, string name, ComputeInput p, VirtualMachine? vm)
    {
        var nic = new Nic { Accelerated = p.Accelerated, Primary = vm != null, ParentId = vm?.Id, DeleteWithVm = vm != null && p.DeleteNic };
        Add(nic, group, name, p.Location, 0);
        Private(nic, p);
        Check(!(p.NewPublic && p.Public != null), "Choose a new or existing public IP.");
        if (p.NewPublic)
        {
            var ip = NewIp(group, name + "-ip", p.Location, vm?.Zone ?? 0);
            ip.DeleteWithVm = nic.DeleteWithVm;
            AssignIp(nic, ip.Id);
        }
        else if (p.Public != null) AssignIp(nic, p.Public);
        if (vm == null || p.Security == "Advanced") NetworkSecurity(nic, p.Nsg);
        if (vm != null)
        {
            Check(p.Security is "None" or "Advanced" or "Basic", "Invalid NIC security mode.");
            Check(p.Security != "Advanced" || p.Nsg != null, "Choose an existing NSG.");
            Check(p.Port == 0 || p.Security == "Basic" && p.Port is 22 or 3389 or 80 or 443, "Selected inbound ports require Basic NIC security.");
            if (p.Security == "Basic")
            {
                var sgName = vm.Name + "-nsg";
                Check(!topology.Any(x => !x.IsVnet && x.GroupId == group.Id && x.Name.Equals(sgName, StringComparison.OrdinalIgnoreCase)), "Generated NSG name already exists.");
                var sg = new NetworkResource { Group = group, GroupId = group.Id, Location = p.Location, Name = NetworkResource.Validate(sgName) };
                sg.Rules.AddRange(Policy.Defaults());
                if (p.Port != 0)
                {
                    var rule = new SecurityRule { Name = "Allow-TCP-" + p.Port, Direction = "Inbound", Priority = 300, DestinationPorts = p.Port.ToString(), Protocol = "TCP" };
                    Policy.Validate(rule); sg.Rules.Add(rule);
                }
                topology.Add(sg); networkManager.Stage(sg, correlation); targets.Add(sg.ArmId); nic.NsgId = sg.Id;
            }
        }
        return nic;
    }
    void CheckSize(VirtualMachine vm, string name)
    {
        var size = GetSize(name, vm.Location, vm.Zone);
        HostSupport(name,vm.EncryptionAtHost);
        var attached = items.Where(x => x.ParentId == vm.Id);
        Check(attached.OfType<Nic>().Count() <= size.Nics && attached.OfType<ManagedDisk>().Count(x => x.Os == null) <= size.Disks, "Attached devices exceed the size limits.");
        Check(!size.RequiresAcceleration || attached.OfType<Nic>().All(x => x.Accelerated), "This size requires accelerated networking.");
        Check(GetImage(vm.Image).Os is "Windows" or "Linux", "Unsupported image.");
    }
    void DataDisk(VirtualMachine vm, ComputeInput p)
    {
        ManagedDisk disk;
        if (p.Data == "New")
        {
            DiskLimits(p.DiskGiB, p.DiskStorage);
            disk = new() { Storage = p.DiskStorage, GiB = p.DiskGiB };
            Add(disk, vm.Group, p.DiskName ?? "", vm.Location, vm.Zone);
        }
        else
        {
            Check(p.Data == "Existing", "Select a data disk.");
            disk = Find<ManagedDisk>(p.Target, vm);
        }
        Check(disk.Zone == vm.Zone && disk.ParentId == null && disk.Os == null, "Choose an unattached data disk in the VM zone.");
        Check(p.Cache is "None" or "Read-only" or "Read/write" && (p.Cache == "None" || disk.GiB < 4096), "Invalid host cache. Use None at 4096 GiB or larger.");
        var used = items.OfType<ManagedDisk>().Where(d => d.ParentId == vm.Id).Select(d => d.Lun).ToHashSet();
        int lun = p.Lun ?? Enumerable.Range(0, 64).FirstOrDefault(i => !used.Contains(i), -1);
        Check(lun is >= 0 and <= 63 && !used.Contains(lun), "Choose an unused LUN from 0 to 63.");
        disk.ParentId = vm.Id; disk.Lun = lun; disk.Cache = p.Cache; disk.DeleteWithVm = p.DeleteData;
        Touch(disk); Log(disk, "Attach to " + vm.Name); CheckSize(vm, vm.Size);
    }
    public async Task<ComputeResource> Create(string service, ComputeInput p, bool review = false)
    {
        if (Hosting.IsService(service) || service is ("scale-sets" or "snapshots") || p.SnapshotId.HasValue || p.PrimaryNic.HasValue || p.EncryptionAtHost)
            boundary?.RequireTrainingOperator();
        boundary?.RequireResourceCommand();
        await Load();
        var group = await management.Group(p.Group) ?? throw new NetworkError("Select a resource group.");
        Check(group.SubscriptionId == p.Subscription && (await management.Subscription(p.Subscription))?.State == SubscriptionState.Enabled, "Select the group's enabled subscription.");
        try
        {
            ComputeResource resource;
            switch (service)
            {
                case "container-registries" or "container-instances" or "container-apps" or "app-service-plans" or "app-services":
                    resource = CreateHosting(service, group, p); break;
                case "storage-accounts":
                    StorageAccount.ValidateAccountName(p.Name);
                    StoragePolicy.Validate(p.Account, p.Location);
                    Check(!items.OfType<StorageAccount>().Any(x => x.Name == p.Name), "This storage account name is unavailable in AzureScope.");
                    resource = new StorageAccount { Settings = p.Account.WithPractice(null) };
                    Add(resource, group, p.Name, p.Location, 0);
                    break;
                case "virtual-machines":
                    var image = GetImage(p.Image);
                    Check(p.Availability is "None" or "Zone" or "Set" && (p.Availability == "Zone") == (p.Zone != 0) && (p.Availability == "Set") == p.Set.HasValue, "Choose either an availability zone, an availability set or neither.");
                    Check(p.Authentication == "Password" || image.Os == "Linux" && p.Authentication == "SSH public key", "Unsupported authentication method.");
                    Check(p.Username is "laboperator" or "labstudent", "Use one of the fictional lab accounts.");
                    var vm = new VirtualMachine { EncryptionAtHost = p.EncryptionAtHost, Image = p.Image, Size = p.Size, Authentication = p.Authentication, Username = p.Username, ParentId = p.Set };
                    Add(vm, group, p.Name, p.Location, p.Zone);
                    if (p.Set != null)
                    {
                        var placement = Find<AvailabilitySet>(p.Set, vm);
                        Check(placement.GroupId == vm.GroupId, "Use an availability set in this resource group.");
                        Touch(placement);
                    }
                    DiskLimits(p.GiB, p.Storage, true);
                    Check(p.GiB >= image.TrainingDiskGiB, $"Training image requires at least {image.TrainingDiskGiB} GiB.");
                    Add(new ManagedDisk { Storage = p.Storage, GiB = p.GiB, Os = image.Os, DeleteWithVm = p.DeleteOs, ParentId = vm.Id, Cache = "Read/write" }, group, p.Name + "-OS", p.Location, p.Zone);
                    if (p.PrimaryNic.HasValue)
                    {
                        Check(!p.CreateVnet && !p.NewPublic && p.Public == null && p.Port == 0 &&
                            p.Nsg == null && p.Security == "None" && !p.Static,
                            "Use the selected NIC's existing network settings. Clear new public IP, inbound ports and security overrides.");
                        var existing = Find<Nic>(p.PrimaryNic,vm);
                        Check(existing.ParentId == null && (p.Subnet == null || p.Subnet == existing.SubnetId),
                            "Choose an unattached NIC and its current subnet.");
                        CheckNetwork(vm,Vnet(existing.SubnetId));
                        if (existing.PublicId.HasValue)
                        {
                            var associated = Find<PublicIp>(existing.PublicId,vm);
                            Check(associated.Zone == 0 || associated.Zone == vm.Zone,"Incompatible public IP zone.");
                        }
                        existing.ParentId = vm.Id;
                        existing.Primary = true;
                        existing.DeleteWithVm = p.DeleteNic;
                        Touch(existing);
                        Log(existing,"Attach primary interface to " + vm.Name);
                    }
                    else if (p.CreateVnet)
                    {
                        var vnet = await networkManager.Create(new(true, p.Subscription, p.Group, p.NetworkName ?? "", p.Location, p.NetworkPrefix ?? "",
                            [new(p.SubnetName ?? "", p.SubnetPrefix ?? "")], []), review: true);
                        networkManager.Stage(vnet, correlation); targets.Add(vnet.ArmId); topology.Add(vnet);
                        p.Subnet = vnet.Subnets.Single().Id;
                    }
                    if (!p.PrimaryNic.HasValue) NewNic(group, p.Name + "-nic", p, vm);
                    if (p.Data != "None") DataDisk(vm, p);
                    CheckSize(vm, p.Size); resource = vm; break;
                case "scale-sets":
                    resource = await CreateScaleSet(group,p);
                    break;
                case "snapshots":
                    resource = Capture(group,p);
                    break;
                case "disks" when p.SnapshotId.HasValue:
                    resource = Restore(group,p);
                    break;
                case "disks":
                    DiskLimits(p.GiB, p.Storage);
                    resource = new ManagedDisk { Storage = p.Storage, GiB = p.GiB };
                    Add(resource, group, p.Name, p.Location, p.Zone); break;
                case "network-interfaces": resource = NewNic(group, p.Name, p, null); break;
                case "public-ip-addresses": resource = NewIp(group, p.Name, p.Location, p.Zone); break;
                case "availability-sets":
                    Check(p.Faults >= 1 && p.Faults <= Domains(p.Location) && p.Updates is >= 1 and <= 20, "Unsupported domain counts for this training region.");
                    resource = new AvailabilitySet { FaultDomains = p.Faults, UpdateDomains = p.Updates };
                    Add(resource, group, p.Name, p.Location, 0); break;
                default: throw new NetworkError("Unsupported service.");
            }
            if (resource is StorageAccount createdAccount)
                await UpdateRules(createdAccount, p);
            Tags(resource, p.Tags);
            if (!review)
            {
                var name = (resource is StorageAccount ? "storage-" : "compute-") + correlation.ToString("N");
                var deployment = new ArmDeployment
                {
                    Id = group.ArmId + "/providers/Microsoft.Resources/deployments/" + name,
                    ScopeId = group.ArmId,
                    Name = name,
                    TimestampUtc = DateTime.UtcNow,
                    CorrelationId = correlation,
                    ProvisioningState = "Succeeded"
                };
                foreach (var target in targets) deployment.Operations.Add(new() { DeploymentId = deployment.Id, TargetId = target });
                store.Deploy(deployment);
                if (resource is StorageAccount { Settings.ShareDays: not null })
                    Log(resource, "Configure file share soft delete", "fileServices/write");
                if (resource is StorageAccount { Settings.NeedsBlobWrite: true })
                    Log(resource, "Configure blob service properties", "blobServices/write");
                await Commit();
            }
            return resource;
        }
        catch (NetworkError e)
        {
            networks.Reset();
            if (!review)
            {
                management.AddEvent(new()
                {
                    SubscriptionId = group.SubscriptionId,
                    GroupName = group.Name,
                    ResourceId = group.ArmId,
                    Operation = "Microsoft.Resources/deployments/write",
                    Status = "Failed",
                    Detail = e.Message,
                    CorrelationId = correlation
                });
                await management.Save();
            }
            throw;
        }
        finally { if (review) networks.Reset(); }
    }
    async Task Commit() => Check(await management.Save() == WriteResult.Saved, "Allocation, version or dependency conflict. Refresh and retry.");
    bool IsModelMember(Guid? id) => id.HasValue && items.OfType<VirtualMachine>()
        .Any(v => v.Id == id && items.OfType<VmScaleSet>().Any(set => set.Id == v.ParentId));

    void Delete(ComputeResource resource, ComputeInput p)
    {
        Check(p.Confirm == resource.Name, "Enter the resource name exactly.");
        var children = items.Where(x => x.ParentId == resource.Id).ToArray();
        if (resource is VirtualMachine)
        {
            if (p.RetainDependencies)
            {
                foreach (var retained in children) retained.DeleteWithVm = false;
            }
            foreach (var child in children)
            {
                if (child is Nic nic)
                {
                    nic.Primary = false;
                    if (nic.PublicId != null)
                    {
                        var ip = Find<PublicIp>(nic.PublicId, nic);
                        if (p.RetainDependencies)
                        {
                            ip.DeleteWithVm = false;
                            Touch(ip);
                        }
                        if (ip.DeleteWithVm && nic.DeleteWithVm)
                        {
                            Log(ip, "Delete with VM", "delete"); store.Delete(ip);
                        }
                    }
                }
                if (child.DeleteWithVm) { Log(child, "Delete with VM", "delete"); store.Delete(child); }
                else
                {
                    child.ParentId = null;
                    if (child is ManagedDisk disk) { disk.Lun = null; disk.Cache = "None"; }
                    Touch(child); Log(child, "Retain after VM deletion");
                }
            }
        }
        else
        {
            Check((resource is Hosting || resource.ParentId == null) && children.Length == 0 && !items.OfType<Nic>().Any(x => x.PublicId == resource.Id), "Resource is in use. Remove dependencies first.");
            if (resource is Nic { PublicId: not null } nic) AssignIp(nic, null);
        }
        Check(!items.OfType<Hosting>().Any(x => x.RegistryId == resource.Id || x.DestinationId == resource.Id),
            "Remove image or backup dependencies first.");
        store.Delete(resource);
    }
    async Task UpdateRules(StorageAccount account, ComputeInput input)
    {
        var rules = account.NetworkRules;
        Check((input.AddSubnets.Count == 0 && input.RemoveSubnets.Count == 0) ||
            (input.Account.PublicAccess == "Enabled" && input.Account.Firewall.DefaultAction == "Deny"),
            "Choose selected networks before editing subnet rules.");
        var remaining = rules.Select(rule => rule.SubnetId).ToHashSet();
        foreach (var id in input.RemoveSubnets)
            Check(remaining.Remove(id), "Refresh the network rules.");
        foreach (var id in input.AddSubnets)
            Check(remaining.Add(id) && !input.RemoveSubnets.Contains(id), "Duplicate subnet rule.");
        Check(remaining.Count <= 400, "A storage account supports up to 400 virtual network rules.");
        var source = await management.Subscription(account.Group.SubscriptionId);
        foreach (var id in input.AddSubnets)
        {
            var parent = Vnet(id);
            Check(input.SubnetVersions.TryGetValue(id, out var version) && version == parent.Version,
                "Virtual network changed. Refresh your subnet selection.");
            var subnet = parent.Subnets.Single(x => x.Id == id);

            var linked = await management.Subscription(parent.Group.SubscriptionId);
            Check(parent.IsVnet && source?.State == SubscriptionState.Enabled && linked?.State == SubscriptionState.Enabled &&
                linked.TenantId == source.TenantId, "Select a virtual network in an enabled subscription in this directory.");
            Check(StorageNetworkPolicy.Compatible(account.Location, parent.Location, subnet.StorageEndpoint),
                StorageNetworkPolicy.EndpointStatus(account.Location, parent.Location, subnet.StorageEndpoint));
        }
        rules.RemoveAll(rule => input.RemoveSubnets.Contains(rule.SubnetId));
        foreach (var id in input.AddSubnets)
        {
            rules.Add(new() { AccountId = account.Id, SubnetId = id });
        }
    }

    public async Task Apply(Guid id, string action, ComputeInput p)
    {
        boundary?.RequireResourceCommand();
        await Load();
        var r = items.SingleOrDefault(x => x.Id == id) ?? throw new NetworkError("Resource not found.");
        var verb = action switch { "Delete" => "delete", "Start" => "start/action", "Stop" => "deallocate/action", "Restart" => "restart/action", "Shutdown" => "powerOff/action", _ => "write" };
        try
        {
            Check(r.Version == p.Version, "Resource changed. Refresh and retry.");
            Check((await management.Subscription(r.Group.SubscriptionId))?.State == SubscriptionState.Enabled, "Subscription disabled.");
            Touch(r);
            if (r is VirtualMachine && action == "Delete" && p.RetainDependencies) boundary?.RequireTrainingOperator();
            if (r is VmScaleSet or DiskSnapshot or Hosting) boundary?.RequireTrainingOperator();
            if (r is PublicIp && action == "Disassociate" &&
                items.OfType<Nic>().Any(n => n.PublicId == r.Id && IsModelMember(n.ParentId)))
                throw new NetworkError("Model-managed interfaces cannot be reconfigured individually.");
            if (r is DiskSnapshot && action is not ("Delete" or "Tags"))
                throw new NetworkError("Snapshots are immutable. Create a disk to make changes.");
            if (r is VirtualMachine instance && items.OfType<VmScaleSet>().SingleOrDefault(set => set.Id == instance.ParentId) is { } model)
            {
                boundary?.RequireTrainingOperator();
                var flexibleResize = model.Profile.Mode == "Flexible" && action == "Resize";
                Check(flexibleResize || action is "Start" or "Stop" or "Restart" or "Shutdown" or "Tags",
                    "Use scale set capacity to manage membership. This exercise allows individual size changes only for Flexible instances.");
            }
            if (IsModelMember(r.ParentId))
                Check(action == "Tags","Scale set disks and interfaces are model-managed.");
            if (r is Hosting hosted && action is not ("Tags" or "Delete"))
                await ConfigureHosting(hosted, action, p.Hosting);
            else switch (r, action)
            {
                case (StorageAccount protectedAccount, "Protect"):
                    var current = protectedAccount.Settings;
                    var submitted = StoragePolicy.MergeProtection(current, p.Account, p.ProtectionScope);
                    var next = StoragePolicy.Protection(current, submitted);
                    var filesChanged = next.ShareDays != current.ShareDays;
                    var blobsChanged = (next with { ShareDays = current.ShareDays }) != current;
                    protectedAccount.Settings = next;
                    if (filesChanged && blobsChanged)
                        Log(r, "Configure file share soft delete", "fileServices/write");
                    verb = blobsChanged ? "blobServices/write" : "fileServices/write";
                    break;
                case (StorageAccount storage, "Networking"):
                    await UpdateRules(storage, p);
                    StorageNetworkPolicy.Save(storage, p.Account, p.AddSubnets.Count + p.RemoveSubnets.Count > 0);
                    break;
                case (StorageAccount geoAccount, "GeoReplication"):
                    geoAccount.Settings = StoragePolicy.GeographicChange(geoAccount.Settings, p.Account.Redundancy, p.Account.ReadAccess, geoAccount.Location);
                    break;
                case (StorageAccount replica, "Redundancy"):
                    replica.Settings = StoragePolicy.SecondaryRead(replica.Settings, p.Account.ReadAccess, replica.Location);
                    break;
                case (StorageAccount account, "Configure"):
                    StoragePolicy.Configure(account, p.Account);
                    break;
                case (_, "Tags"): Tags(r, p.Tags); break;
                case (VirtualMachine machine, "Move"):
                    boundary?.RequireTrainingOperator();
                    await Move(machine,p);
                    break;
                case (VirtualMachine machine, "HostEncryption"):
                    boundary?.RequireTrainingOperator();
                    Check(machine.Power == Free,"Deallocate before changing encryption at host. Start to reallocate.");
                    HostSupport(machine.Size,p.EncryptionAtHost);
                    machine.EncryptionAtHost = p.EncryptionAtHost;
                    break;
                case (VirtualMachine machine, "SwapOs"):
                    boundary?.RequireTrainingOperator();
                    SwapOs(machine,p);
                    break;
                case (VmScaleSet set, "Scale" or "Evaluate" or "Rules" or "Pool"):
                    boundary?.RequireTrainingOperator();
                    await Scale(set,action,p);
                    break;
                case (VmScaleSet set, "Delete"):
                    boundary?.RequireTrainingOperator();
                    Check(p.Confirm == set.Name,"Enter the scale set name exactly.");
                    await SetCapacity(set,0);
                    store.Delete(set);
                    break;
                case (_, "Delete"): Delete(r, p); break;
                case (VirtualMachine vm, "Start") when vm.Power is "Stopped" or Free:
                    CheckSize(vm,vm.Size);
                    vm.Power = "Running"; break;
                case (VirtualMachine vm, "Restart") when vm.Power == "Running": break;
                case (VirtualMachine vm, "Stop") when vm.Power != Free: vm.Power = Free; break;
                case (VirtualMachine vm, "Shutdown") when vm.Power == "Running": vm.Power = "Stopped"; break;
                case (VirtualMachine vm, "Resize"):
                    Check(vm.Power == Free, "Deallocate before resizing in this offline profile.");
                    Check(GetSize(vm.Size, vm.Location, vm.Zone).Temp == GetSize(p.Size, vm.Location, vm.Zone).Temp, "Cannot change temporary disk capability by resizing.");
                    CheckSize(vm, p.Size); vm.Size = p.Size; break;
                case (ManagedDisk d, "Caching"):
                    boundary?.RequireTrainingOperator();
                    var attachedVm = Find<VirtualMachine>(d.ParentId,d);
                    Check(d.Os == null && attachedVm.Power == Free && p.Cache is "None" or "Read-only" or "Read/write" &&
                        (p.Cache == "None" || d.GiB < 4096),"Use a deallocated VM with a data disk. Use None for 4096 GiB and larger.");
                    d.Cache = p.Cache;
                    Touch(attachedVm);
                    break;
                case (ManagedDisk d, "Expand"):
                    DiskLimits(p.GiB, d.Storage, d.Os != null);
                    Check(p.GiB > d.GiB, "New disk size must be larger.");
                    Check(d.ParentId == null || Find<VirtualMachine>(d.ParentId, d).Power == Free, "Deallocate the VM before expansion.");
                    Check(d.ParentId == null || d.GiB > 4095 || p.GiB <= 4095, "Detach the disk before expanding past 4095 GiB.");
                    Check(d.ParentId == null || d.Cache == "None" || p.GiB < 4096,"Disable host caching before reaching 4096 GiB.");
                    d.GiB = p.GiB; break;
                case (VirtualMachine vm, "AttachDisk"): DataDisk(vm, p); break;
                case (VirtualMachine vm, "DetachDisk"):
                    var disk = Find<ManagedDisk>(p.Target, vm);
                    Check(disk.ParentId == id && disk.Os == null, "Only attached data disks can be detached.");
                    disk.ParentId = null; disk.DeleteWithVm = false; disk.Lun = null; disk.Cache = "None"; Touch(disk); Log(disk, "Detach"); break;
                case (VirtualMachine vm, "AttachNic" or "DetachNic"):
                    Check(vm.Power == Free, "Stop and deallocate the VM before changing interfaces.");
                    var nic = Find<Nic>(p.Target, vm);
                    if (action == "AttachNic")
                    {
                        var primary = items.OfType<Nic>().Single(x => x.ParentId == id && x.Primary);
                        Check(nic.ParentId == null && Vnet(nic.SubnetId) == Vnet(primary.SubnetId), "Choose an unattached NIC in the same virtual network.");
                        if (nic.PublicId != null) { var zonal = Find<PublicIp>(nic.PublicId, nic); Check(zonal.Zone == 0 || zonal.Zone == vm.Zone, "Incompatible public IP zone."); }
                        nic.ParentId = id; CheckSize(vm, vm.Size);
                    }
                    else
                    {
                        Check(nic.ParentId == id && !nic.Primary, "Cannot detach the primary interface.");
                        nic.ParentId = null; nic.DeleteWithVm = false;
                    }
                    Touch(nic); Log(nic, action); break;
                case (Nic adapter, "Security"): NetworkSecurity(adapter, p.Nsg); break;
                case (Nic adapter, "Ip"):
                    Private(adapter, p); AssignIp(adapter, p.Public); break;
                case (PublicIp ip, "Associate"):
                    Check(!items.OfType<Nic>().Any(x => x.PublicId == ip.Id), "Disassociate the current interface first.");
                    var target = Find<Nic>(p.Target, ip);
                    Check(target.PublicId == null, "Interface already has a public address.");
                    AssignIp(target, ip.Id); Log(target, "Associate public IP"); break;
                case (PublicIp ip, "Disassociate"):
                    var attached = items.OfType<Nic>().SingleOrDefault(x => x.PublicId == ip.Id) ?? throw new NetworkError("No interface associated.");
                    AssignIp(attached, null); Log(attached, "Disassociate public IP"); break;
                default: throw new NetworkError("Operation unavailable for this resource or power state.");
            }
            Log(r, action, verb); await Commit();
        }
        catch (NetworkError e)
        {
            networks.Reset(); Log(r, e.Message, verb, true); await management.Save(); throw;
        }
    }
}
