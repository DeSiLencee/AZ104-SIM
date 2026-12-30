using AzureScope.Core.Compute;
using AzureScope.Core.Networking;
namespace AzureScope.Simulation.Compute;

public record Image(string Label, string Urn, string Os, int TrainingDiskGiB);
public record Size(string Name, int Cpu, int Memory, int Disks, int Nics, bool Temp = false, bool RequiresAcceleration = false);
public static class ComputeCatalog
{
    public const string Version = "2026.12";
    public static readonly Image[] Images = [
        new("Windows Server 2022 Datacenter: Azure Edition","MicrosoftWindowsServer:WindowsServer:2022-datacenter-azure-edition:latest","Windows",128),
        new("Windows Server 2025 Datacenter: Azure Edition","MicrosoftWindowsServer:WindowsServer:2025-datacenter-azure-edition:latest","Windows",128),
        new("Ubuntu Server 22.04 LTS","Canonical:0001-com-ubuntu-server-jammy:22_04-lts-gen2:latest","Linux",32),
        new("Ubuntu Server 24.04 LTS","Canonical:ubuntu-24_04-lts:server:latest","Linux",32),
        new("Debian 12","Debian:debian-12:12-gen2:latest","Linux",32)];
    public static readonly Size[] Sizes = [
        new("Standard_B2s_v2",2,8,4,2),
        new("Standard_D2s_v5",2,8,4,2,false,true),
        new("Standard_D8s_v5",8,32,16,4,false,true),
        new("Standard_E2s_v5",2,16,4,2,false,true),
        new("Standard_F2s_v2",2,4,4,2,true)];
    public static readonly string[] Storage = ["Standard HDD", "Standard SSD", "Premium SSD"];
    public static readonly string[] Regions = ["eastus", "westeurope", "westus2"];
    public static int Domains(string region) => region == "eastus" ? 3 : 2;
    public static int Zones(string region) => region is "eastus" or "westeurope" ? 3 : 0;
    public static Image GetImage(string urn) => Images.SingleOrDefault(i => i.Urn == urn) ?? throw new NetworkError("Choose a supported x64 Gen2 image.");
    public static Size GetSize(string name, string location, int zone)
    {
        var s = Sizes.SingleOrDefault(s => s.Name == name) ?? throw new NetworkError("Choose a supported VM size.");
        if (!Regions.Contains(location) || zone < 0 || zone > Zones(location) || (s.Temp && (zone != 0 || location != "eastus")))
            throw new NetworkError("Size unavailable in this offline placement profile.");
        return s;
    }
}
public static class Allocation
{
    public static string Private(Subnet s, IEnumerable<Nic> nics, string? requested)
    {
        var range = new Cidr(s.Prefix);
        var used = nics.Where(n => n.SubnetId == s.Id).Select(n => Cidr.Ip(n.PrivateIp)).Order();
        if (requested != null)
        {
            var ip = Cidr.Ip(requested);
            if (!range.Available(ip) || used.Contains(ip)) throw new NetworkError("Private address is reserved, already allocated or outside the subnet.");
            return requested;
        }
        uint next = range.First + 4;
        foreach (var ip in used)
        {
            if (ip > next) break;
            if (ip == next) next++;
        }
        if (!range.Available(next)) throw new NetworkError("No available IPv4 addresses in this subnet.");
        return Cidr.Format(next);
    }
    public static string Public(IEnumerable<PublicIp> existing)
    {
        var used = existing.Select(x => x.Address).ToHashSet();
        foreach (var prefix in new[] { "192.0.2.", "198.51.100.", "203.0.113." })
            for (int index = 1; index <= 254; index++)
                if (!used.Contains(prefix + index)) return prefix + index;
        throw new NetworkError("The simulator TEST-NET pool is exhausted.");
    }
}

// Only non-secret training metadata is accepted.
public enum ProtectionScope { Both, Blobs, Files }

public sealed class ComputeInput
{
    public HostingInput Hosting { get; set; } = new();
    public bool EncryptionAtHost { get; set; }
    public Guid? ReplacementDisk { get; set; }
    public Guid? PrimaryNic { get; set; }
    public Guid? SnapshotId { get; set; }
    public Guid? DestinationGroup { get; set; }
    public Guid? BalancerId { get; set; }
    public string Orchestration { get; set; } = "Flexible";
    public int Capacity { get; set; } = 2;
    public int Minimum { get; set; } = 1;
    public int DefaultCount { get; set; } = 2;
    public int Maximum { get; set; } = 5;
    public int Low { get; set; } = 25;
    public int High { get; set; } = 75;
    public int? CpuSample { get; set; }
    public bool Automatic { get; set; }
    public bool RetainDependencies { get; set; }
    public bool IncludeDependencies { get; set; }
    public ProtectionScope ProtectionScope { get; set; }
    public Dictionary<Guid, Guid> SubnetParents { get; set; } = [];
    public Dictionary<Guid, Guid> SubnetSubscriptions { get; set; } = [];
    public Dictionary<Guid, Guid> SubnetVersions { get; set; } = [];
    public List<Guid> AddSubnets { get; set; } = [];
    public List<Guid> RemoveSubnets { get; set; } = [];
    public StorageSettings Account { get; set; } = new();
    public Guid Subscription { get; set; }
    public Guid Group { get; set; }
    public string Name { get; set; } = "";
    public string Location { get; set; } = "eastus";
    public string Availability { get; set; } = "None";
    public int Zone { get; set; }
    public Guid? Set { get; set; }
    public string Image { get; set; } = ComputeCatalog.Images[0].Urn;
    public string Size { get; set; } = ComputeCatalog.Sizes[0].Name;
    public string Username { get; set; } = "laboperator";
    public string Authentication { get; set; } = "Password";
    public string Storage { get; set; } = "Standard SSD";
    public int GiB { get; set; } = 128;
    public bool DeleteOs { get; set; }
    public bool DeleteData { get; set; }
    public bool DeleteNic { get; set; }
    public string Data { get; set; } = "None";
    public string? DiskName { get; set; }
    public string DiskStorage { get; set; } = "Standard SSD";
    public int DiskGiB { get; set; } = 32;
    public int? Lun { get; set; }
    public string Cache { get; set; } = "None";
    public Guid? Target { get; set; }
    public bool CreateVnet { get; set; }
    public string? NetworkName { get; set; }
    public string? NetworkPrefix { get; set; } = "10.0.0.0/16";
    public string? SubnetName { get; set; } = "default";
    public string? SubnetPrefix { get; set; } = "10.0.0.0/24";
    public Guid? Subnet { get; set; }
    public bool Static { get; set; }
    public string? Address { get; set; }
    public Guid? Public { get; set; }
    public bool NewPublic { get; set; }
    public Guid? Nsg { get; set; }
    public string Security { get; set; } = "None";
    public int Port { get; set; }
    public bool Accelerated { get; set; } = true;
    public int Faults { get; set; } = 2;
    public int Updates { get; set; } = 5;
    public Guid Version { get; set; }
    public string? Confirm { get; set; }
    public List<AzureScope.Core.Management.TagInput> Tags { get; set; } = [];
}
