using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using System.Text.RegularExpressions;

namespace AzureScope.Core.Compute;

public abstract class ComputeResource
{
    // Preserve the original SQLite family constraint and its storage triggers.
    protected ComputeResource(string kind) => ResourceFamily = kind;
    public string ResourceFamily { get; private set; }
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid GroupId { get; set; }
    public ResourceGroup Group { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Location { get; set; } = "";
    public int Zone { get; set; }
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ViewedUtc { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public List<TagInput> Tags { get; set; } = [];
    // VM -> availability set, disk or NIC -> VM. Single ownership excludes shared disks.
    public Guid? ParentId { get; set; }
    public bool DeleteWithVm { get; set; }
    public abstract string Service { get; }
    public abstract string Type { get; }
    public abstract string Provider { get; }
    public string ArmId => $"{Group.ArmId}/providers/{Provider}/{Name}";
    public string Route => "/compute/" + Id;
    public string Symbol => "svc-" + Service;
    public static bool Supported(string id) => Hosting.IsService(id) || id is "storage-accounts" or "virtual-machines" or "disks" or "network-interfaces" or "public-ip-addresses" or "availability-sets" or "scale-sets" or "snapshots";
    public void ValidateName(bool windows = false)
    {
        if (this is StorageAccount) StorageAccount.ValidateAccountName(Name);
        else if (this is VirtualMachine)
        {
            if (Name.Length < 1 || Name.Length > (windows ? 15 : 64) || !Regex.IsMatch(Name, @"\A[A-Za-z0-9-]+\z") || Name.EndsWith('-') || windows && Name.All(char.IsDigit))
                throw new NetworkError("Use a VM name with letters, digits and internal hyphens. Windows supports up to 15 characters and requires a nonnumeric name. Linux supports up to 64.");
        }
        else if (this is ManagedDisk)
        {
            if (!Regex.IsMatch(Name, @"\A[A-Za-z0-9][A-Za-z0-9_-]{0,79}\z")) throw new NetworkError("Use 1–80 letters, digits, hyphens or underscores for the disk name. Start with a letter or digit.");
        }
        else NetworkResource.Validate(Name);
    }
}
public sealed class VirtualMachine : ComputeResource
{
    public VirtualMachine() : base("vm") { }
    public override string Service => "virtual-machines";
    public override string Type => "Virtual machine";
    public override string Provider => "Microsoft.Compute/virtualMachines";
    public string Image { get; set; } = "";
    public string Size { get; set; } = "";
    public string Username { get; set; } = "";
    public string Authentication { get; set; } = "";
    public bool EncryptionAtHost { get; set; }
    public string Power { get; set; } = "Running";
}
public sealed class ManagedDisk : ComputeResource
{
    public ManagedDisk() : base("disk") { }
    public override string Service => "disks";
    public override string Type => "Disk";
    public override string Provider => "Microsoft.Compute/disks";
    public int GiB { get; set; }
    public string Storage { get; set; } = "";
    public string? Os { get; set; }
    public int? Lun { get; set; }
    public string Cache { get; set; } = "None";
}
public sealed class Nic : ComputeResource
{
    public Nic() : base("nic") { }
    public override string Service => "network-interfaces";
    public override string Type => "Network interface";
    public override string Provider => "Microsoft.Network/networkInterfaces";
    public Guid SubnetId { get; set; }
    public Guid? NsgId { get; set; }
    public Guid? PublicId { get; set; }
    public string PrivateIp { get; set; } = "";
    public bool Static { get; set; }
    public bool Primary { get; set; }
    public bool Accelerated { get; set; }
}
public sealed class PublicIp : ComputeResource
{
    public PublicIp() : base("ip") { }
    public override string Service => "public-ip-addresses";
    public override string Type => "Public IP address";
    public override string Provider => "Microsoft.Network/publicIPAddresses";
    public string Address { get; set; } = "";
}
public sealed class AvailabilitySet : ComputeResource
{
    public AvailabilitySet() : base("set") { }
    public override string Service => "availability-sets";
    public override string Type => "Availability set";
    public override string Provider => "Microsoft.Compute/availabilitySets";
    public int FaultDomains { get; set; }
    public int UpdateDomains { get; set; }
}
public sealed class DiskSnapshot : ComputeResource
{
    public DiskSnapshot() : base("disk") { }
    public override string Service => "snapshots";
    public override string Type => "Snapshot";
    public override string Provider => "Microsoft.Compute/snapshots";
    public string SourceArmId { get; set; } = "";
    public int CapacityGiB { get; set; }
    public string? OperatingSystem { get; set; }
}

// The immutable model is used only for new instances. Instance state lives on the VM, disk and NIC.
public sealed record ScaleProfile(string Mode,string Image,string Size,string Storage,int OsGiB,bool Accelerated,
    int NextIndex,int Minimum,int Default,int Maximum,int Low,int High,bool Automatic,string LastEvaluation);

public sealed class VmScaleSet : ComputeResource
{
    public VmScaleSet() : base("set") { }
    public override string Service => "scale-sets";
    public override string Type => "Virtual machine scale set";
    public override string Provider => "Microsoft.Compute/virtualMachineScaleSets";
    public Guid ModelSubnetId { get; set; }
    public Guid? BalancerId { get; set; }
    public ScaleProfile Profile { get; set; } = null!;
}

public interface IComputeStore
{
    Task<bool> HasPublicRecords(Guid subscription, string domain, string target, string token);
    Task<Dictionary<Guid,string>> Balancers();
    Task<bool> MatchesBalancer(Guid id,Guid network);
    Task<bool> HasMoveDependencies(Guid[] assets,Guid[] networks,Guid[] subnets);
    Task<bool> HasPracticeLinks(Guid[] assets);
    Task<List<ComputeResource>> Load();
    void Add(ComputeResource resource);
    void Delete(ComputeResource resource);
    Task View(Guid id);
    void Deploy(ArmDeployment deployment);
}
