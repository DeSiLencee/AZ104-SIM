using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using static AzureScope.Simulation.Compute.ComputeCatalog;

namespace AzureScope.Simulation.Compute;

public sealed partial class ComputeService
{
    // Restricted training allowlist. Azure eligibility also depends on feature registration and region.
    public static bool HostEligible(string size) => size is "Standard_D2s_v5" or "Standard_D8s_v5" or "Standard_E2s_v5";

    static void HostSupport(string size,bool enabled) =>
        Check(!enabled || HostEligible(size),"Select a supported Dsv5 or Esv5 lab size for encryption at host.");

    DiskSnapshot Capture(ResourceGroup group,ComputeInput p)
    {
        var snapshot = new DiskSnapshot { Location = p.Location, Group = group };
        var source = Find<ManagedDisk>(p.Target,snapshot);
        Check(p.Zone == 0,"Use a regional snapshot.");
        if (source.ParentId != null)
            Check(Find<VirtualMachine>(source.ParentId,source).Power == Free,"Deallocate first for this offline snapshot exercise.");
        snapshot.SourceArmId = source.ArmId;
        snapshot.CapacityGiB = source.GiB;
        snapshot.OperatingSystem = source.Os;
        Add(snapshot,group,p.Name,p.Location,0);
        return snapshot;
    }

    ManagedDisk Restore(ResourceGroup group,ComputeInput p)
    {
        var disk = new ManagedDisk { Location = p.Location, Group = group, Storage = p.Storage };
        var copy = Find<DiskSnapshot>(p.SnapshotId,disk);
        disk.GiB = copy.CapacityGiB;
        disk.Os = copy.OperatingSystem;
        DiskLimits(disk.GiB,disk.Storage,disk.Os != null);
        Add(disk,group,p.Name,p.Location,p.Zone);
        return disk;
    }

    void SwapOs(VirtualMachine vm,ComputeInput p)
    {
        Check(vm.Power == Free,"Deallocate the VM before this recovery exercise.");
        var current = items.OfType<ManagedDisk>().SingleOrDefault(d => d.ParentId == vm.Id && d.Os != null)
            ?? throw new NetworkError("The current OS disk is missing.");
        var next = Find<ManagedDisk>(p.ReplacementDisk,vm);
        Check(next.ParentId == null && next.Zone == vm.Zone && next.Os == current.Os && next.GiB == current.GiB,
            "Use an unattached OS disk with matching OS family, zone and size.");
        next.ParentId = vm.Id;
        next.DeleteWithVm = p.DeleteOs;
        next.Cache = current.Cache;
        current.ParentId = null;
        current.DeleteWithVm = false;
        current.Cache = "None";
        Touch(current);
        Touch(next);
        Log(current,"Retain previous OS disk");
        Log(next,"Swap OS disk on " + vm.Name);
    }

    async Task<VmScaleSet> CreateScaleSet(ResourceGroup group,ComputeInput p)
    {
        Check(!p.EncryptionAtHost && !p.Static,"Use dynamic addressing and the model's default managed disk encryption.");
        Check(p.PrimaryNic == null && !p.CreateVnet && !p.NewPublic && p.Public == null && p.Nsg == null && p.Set == null &&
            p.Data == "None" && p.Security == "None","Use an existing subnet and the supported scale set network profile.");
        Check(p.Orchestration is "Flexible" or "Uniform","Choose an orchestration mode.");
        Check(!string.IsNullOrWhiteSpace(p.Name) && p.Name.Length is >= 1 and <= 9 && p.Name.All(char.IsAsciiLetterOrDigit),
            "Use a short alphanumeric scale set prefix (up to nine characters) for generated computer names.");
        var image = GetImage(p.Image);
        DiskLimits(p.GiB,p.Storage,true);
        Check(p.GiB >= image.TrainingDiskGiB,"Increase the OS disk to the image minimum.");
        var chosenSize = GetSize(p.Size,p.Location,p.Zone);
        Check(!chosenSize.RequiresAcceleration || p.Accelerated,"This size requires accelerated networking.");
        Check(!Hosted.Any(h => h.HostingSubnet.HasValue && h.HostingSubnet == p.Subnet), "Select a subnet outside the delegated hosting network.");
        var network = Vnet(p.Subnet);
        Check(!network.Subnets.Any(s => s.Id == p.Subnet && s.Name is "AzureBastionSubnet" or "GatewaySubnet" or "AzureFirewallSubnet"),
            "Select a workload subnet.");
        var set = new VmScaleSet {
            ModelSubnetId = p.Subnet!.Value,
            Profile = new(p.Orchestration,p.Image,p.Size,p.Storage,p.GiB,p.Accelerated,
                0,1,2,5,25,75,false,"No metric evaluated.")
        };
        Add(set,group,p.Name,p.Location,p.Zone);
        CheckNetwork(set,network);
        if (p.Automatic) ConfigureRules(set,p);
        await LinkPool(set,p.BalancerId);
        Check(!p.Automatic || p.Capacity >= p.Minimum && p.Capacity <= p.Maximum,
            "Choose an initial capacity within the autoscale limits.");
        await SetCapacity(set,p.Capacity);
        return set;
    }

    async Task LinkPool(VmScaleSet set,Guid? id)
    {
        if (id.HasValue)
            Check(await store.MatchesBalancer(id.Value,Vnet(set.ModelSubnetId).Id),
                "Select a load balancer in the scale set virtual network.");
        set.BalancerId = id;
    }

    static void ConfigureRules(VmScaleSet set,ComputeInput p)
    {
        Check(p.Minimum >= 1 && p.Minimum <= p.DefaultCount && p.DefaultCount <= p.Maximum && p.Maximum <= 10,
            "Use 1 ≤ minimum ≤ default ≤ maximum ≤ 10 for this lab.");
        Check(p.Low >= 0 && p.Low < p.High && p.High <= 100,"Enter increasing CPU thresholds between 0 and 100.");
        set.Profile = set.Profile with { Minimum = p.Minimum, Default = p.DefaultCount, Maximum = p.Maximum,
            Low = p.Low, High = p.High, Automatic = p.Automatic, LastEvaluation = "Settings saved. Evaluate explicitly." };
    }

    IEnumerable<VirtualMachine> Instances(VmScaleSet set) => items.OfType<VirtualMachine>().Where(vm => vm.ParentId == set.Id);

    async Task Scale(VmScaleSet set,string action,ComputeInput p)
    {
        if (action == "Pool") { await LinkPool(set,p.BalancerId); return; }
        int before = Instances(set).Count();
        if (action == "Rules")
        {
            ConfigureRules(set,p);
            if (p.Automatic) await SetCapacity(set,Math.Clamp(before,p.Minimum,p.Maximum));
            return;
        }
        var profile = set.Profile;
        if (action == "Scale")
        {
            Check(!profile.Automatic,"Choose manual scaling before changing capacity.");
            await SetCapacity(set,p.Capacity);
            set.Profile = set.Profile with { LastEvaluation = $"Manual capacity {before} → {p.Capacity}." };
            return;
        }
        Check(profile.Automatic && p.CpuSample is null or >= 0 and <= 100,"Enable custom autoscale and use a CPU sample from 0 to 100.");
        var delta = p.CpuSample > profile.High ? 1 : p.CpuSample < profile.Low ? -1 : 0;
        // The default is a fallback for unavailable data, never a reason to scale in.
        var desired = p.CpuSample == null ? Math.Max(before,profile.Default) : before + delta;
        var count = Math.Clamp(desired,profile.Minimum,profile.Maximum);
        var reason = p.CpuSample == null ? "Metric unavailable · default fallback" :
            $"Simulated average CPU {p.CpuSample}% · " + (delta > 0 ? "above threshold" : delta < 0 ? "below threshold" : "inside thresholds");
        await SetCapacity(set,count);
        set.Profile = set.Profile with { LastEvaluation = $"{reason} · {before} → {count}" +
            (desired != count ? " · capacity limit reached" : "") };
    }

    async Task Move(VirtualMachine vm,ComputeInput input)
    {
        var destination = await management.Group(input.DestinationGroup ?? Guid.Empty)
            ?? throw new NetworkError("Select a destination resource group.");
        var source = await management.Subscription(vm.Group.SubscriptionId);
        var next = await management.Subscription(destination.SubscriptionId);
        Check(destination.Id != vm.GroupId && source != null && next?.State == SubscriptionState.Enabled &&
            next.TenantId == source.TenantId,"Choose another group in an enabled subscription in the same directory.");
        Check(vm.ParentId == null && vm.Power == Free,"Use a deallocated standalone VM for this exercise.");
        var cross = destination.SubscriptionId != vm.Group.SubscriptionId;
        var assets = items.Where(x => x.ParentId == vm.Id).Append(vm).ToList();
        var adapters = assets.OfType<Nic>().ToList();
        var networksToMove = new List<NetworkResource>();
        if (cross)
        {
            Check(adapters.All(n => n.PublicId == null),"Disassociate Standard public IPs before a subscription move.");
            foreach (var nic in adapters)
            {
                var network = Vnet(nic.SubnetId);
                if (!networksToMove.Contains(network)) networksToMove.Add(network);
            }
            Check(networksToMove.All(v => v.Links.Count == 0 && v.Subnets.All(s => s.StorageEndpoint == null)),
                "Remove peering and service endpoints before this subscription move.");
            var subnets = networksToMove.SelectMany(n => n.Subnets).ToArray();
            var subnetIds = subnets.Select(x => x.Id).ToHashSet();
            Check(!items.OfType<Nic>().Any(n => subnetIds.Contains(n.SubnetId) && !assets.Contains(n)) &&
                !items.OfType<VmScaleSet>().Any(set => subnetIds.Contains(set.ModelSubnetId)),
                "The virtual network is shared. Use a dedicated network for this exercise.");
            var security = adapters.Select(n => n.NsgId).Concat(subnets.Select(x => x.NsgId)).OfType<Guid>().ToHashSet();
            Check(!items.OfType<Nic>().Any(n => !assets.Contains(n) && security.Contains(n.NsgId ?? Guid.Empty)) &&
                !topology.SelectMany(v => v.Subnets).Any(s => !subnetIds.Contains(s.Id) && security.Contains(s.NsgId ?? Guid.Empty)),
                "Detach shared security groups before moving.");
            networksToMove.AddRange(topology.Where(n => security.Contains(n.Id)));
            Check(assets.All(x => x.GroupId == vm.GroupId) && networksToMove.All(n => n.GroupId == vm.GroupId),
                "Consolidate the VM, disks, interfaces, virtual network and NSGs in the source group first.");
        }
        else
        {
            assets.AddRange(items.OfType<PublicIp>().Where(ip => adapters.Any(n => n.PublicId == ip.Id)));
            assets.RemoveAll(a => a.GroupId != vm.GroupId);
        }
        Check(input.IncludeDependencies && input.Confirm == vm.Name,
            "Review all dependencies, include required resources and confirm the VM name.");
        Check(!assets.Any(a => items.Any(x => x.GroupId == destination.Id && x.ResourceFamily == a.ResourceFamily &&
            x.Name.Equals(a.Name,StringComparison.OrdinalIgnoreCase))) &&
            !networksToMove.Any(n => topology.Any(x => x.GroupId == destination.Id && x.IsVnet == n.IsVnet &&
                x.Name.Equals(n.Name,StringComparison.OrdinalIgnoreCase))),"Resolve resource name conflicts at the destination.");
        Check(!await store.HasMoveDependencies(assets.Select(x => x.Id).ToArray(),
            networksToMove.Select(n => n.Id).ToArray(),networksToMove.SelectMany(n => n.Subnets).Select(s => s.Id).ToArray()),
            "Resolve direct role assignments, Storage subnet rules and Network Watcher dependencies before moving.");
        foreach (var asset in assets)
        {
            var oldId = asset.ArmId;
            asset.Group = destination;
            asset.GroupId = destination.Id;
            Touch(asset);
            Log(asset,"Moved from " + oldId);
        }
        foreach (var network in networksToMove)
        {
            network.Group = destination;
            network.GroupId = destination.Id;
            network.Version = Guid.NewGuid();
        }
    }

    async Task SetCapacity(VmScaleSet set,int desired)
    {
        var profile = set.Profile;
        Check(desired is >= 0 and <= 10 && (!profile.Automatic || desired == 0 ||
            desired >= profile.Minimum && desired <= profile.Maximum),"Check capacity against the lab maximum (10) and scaling limits.");
        CheckNetwork(set,Vnet(set.ModelSubnetId));
        var current = Instances(set).OrderByDescending(vm => vm.Name,StringComparer.Ordinal).ToList();
        var remove = current.Take(Math.Max(0,current.Count - desired)).ToList();
        if (remove.Count > 0)
        {
            var ids = remove.Select(vm => vm.Id).ToHashSet();
            var owned = items.Where(x => ids.Contains(x.ParentId ?? Guid.Empty)).ToList();
            Check(owned.All(x => x.DeleteWithVm && x is (ManagedDisk or Nic)) &&
                !owned.OfType<Nic>().Any(n => n.PublicId != null),"Resolve changes to model-owned disks and interfaces before scaling in.");
            Check(!await store.HasPracticeLinks(owned.Select(x => x.Id).Concat(ids).ToArray()),
                "Remove external pool, group or monitoring dependencies before scaling in.");
            foreach (var vm in remove)
            {
                Delete(vm,new() { Confirm = vm.Name });
                Log(vm,"Scale in","delete");
            }
        }
        var index = profile.NextIndex;
        for (int i = current.Count; i < desired; i++)
        {
            var name = $"{set.Name}-{index++:D4}";
            Check(name.Length <= 15,"The generated instance name exceeds the model limit. Recreate using a shorter prefix.");
            var image = GetImage(profile.Image);
            var vm = new VirtualMachine { ParentId = set.Id, Image = profile.Image, Size = profile.Size,
                Authentication = image.Os == "Linux" ? "SSH public key" : "Password", Username = "laboperator" };
            Add(vm,set.Group,name,set.Location,set.Zone);
            Add(new ManagedDisk { ParentId = vm.Id, Os = image.Os, Storage = profile.Storage,
                GiB = profile.OsGiB, Cache = "Read/write", DeleteWithVm = true },set.Group,name+"-OS",set.Location,set.Zone);
            NewNic(set.Group,name+"-nic",new ComputeInput { Location = set.Location, Subnet = set.ModelSubnetId,
                Accelerated = profile.Accelerated, DeleteNic = true, Security = "None" },vm);
            CheckSize(vm,vm.Size);
        }
        set.Profile = profile with { NextIndex = index };
    }
}
