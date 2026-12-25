using AzureScope.Core.Management;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AzureScope.Core.Networking;

public sealed class NetworkError(string message) : Exception(message);

public readonly record struct Cidr
{
    public uint First { get; }
    public int Prefix { get; }
    public ulong Count => 1UL << (32 - Prefix);
    public uint Last => (uint)(First + Count - 1);
    public ulong Usable => Count > 5 ? Count - 5 : 0;
    public bool Available(uint ip) => ip >= First && ip - First >= 4 && ip < Last;
    public bool Contains(Cidr other) => First <= other.First && other.Last <= Last;
    public bool Overlaps(Cidr other) => First <= other.Last && other.First <= Last;
    public static string Format(uint ip) => $"{ip >> 24}.{ip >> 16 & 255}.{ip >> 8 & 255}.{ip & 255}";
    public override string ToString() => $"{Format(First)}/{Prefix}";
    public static uint Ip(string? value)
    {
        var parts = (value ?? "").Split('.');
        if (parts.Length != 4) throw new NetworkError("Enter an IPv4 address.");
        uint result = 0;
        foreach (var s in parts)
        {
            if (!byte.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var part) || s != part.ToString())
                throw new NetworkError("Invalid IPv4 octet.");
            result = result << 8 | part;
        }
        return result;
    }
    public Cidr(string? value)
    {
        var parts = (value ?? "").Split('/');
        if (parts.Length != 2 || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var n)
           || n > 32 || n.ToString() != parts[1]) throw new NetworkError("Enter an IPv4 CIDR prefix.");
        Prefix = n;
        First = Ip(parts[0]) & (n == 0 ? 0 : uint.MaxValue << (32 - n));
    }
    public static Cidr Network(string? value)
    {
        var range = new Cidr(value);
        if (range.ToString() != value || range.Prefix is < 2 or > 29)
            throw new NetworkError($"Use an aligned IPv4 network (/2 through /29). Network base: {Format(range.First)}.");
        foreach (var blocked in new[] { "224.0.0.0/4", "255.255.255.255/32", "127.0.0.0/8", "169.254.0.0/16", "168.63.129.16/32" })
            if (range.Overlaps(new(blocked))) throw new NetworkError($"Range overlaps reserved prefix {blocked}.");
        return range;
    }
}

public sealed class NetworkResource
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid GroupId { get; init; }
    public ResourceGroup Group { get; set; } = null!;
    public bool IsVnet { get; init; }
    public string Name { get; init; } = "";
    public string Location { get; init; } = "";
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ViewedUtc { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public List<TagInput> Tags { get; set; } = [];
    public List<AddressSpace> Spaces { get; } = [];
    public List<Subnet> Subnets { get; } = [];
    public List<SecurityRule> Rules { get; } = [];
    public List<Peering> Links { get; } = [];
    public string Type => IsVnet ? "Virtual network" : "Network security group";
    public string Provider => IsVnet ? "virtualNetworks" : "networkSecurityGroups";
    public string ArmId => $"{Group.ArmId}/providers/Microsoft.Network/{Provider}/{Name}";
    public string Route => $"/network/{Id}";
    public static string Validate(string? name, bool vnet = false)
    {
        if (name == null || name.Length < (vnet ? 2 : 1) || name.Length > (vnet ? 64 : 80) ||
           !Regex.IsMatch(name, @"\A[a-zA-Z0-9](?:[a-zA-Z0-9_.-]*[a-zA-Z0-9_])?\z"))
            throw new NetworkError($"Use {(vnet ? "2–64" : "1–80")} letters, digits, underscores, periods or hyphens. Start with an alphanumeric and end with an alphanumeric or underscore.");
        return name;
    }
}
public sealed class AddressSpace
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ParentId { get; init; }
    public string Prefix { get; init; } = "";
}
public abstract class NetworkChild
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ParentId { get; set; }
    public string Name { get; set; } = "";
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
    public string Segment => this switch { Subnet => "subnets", Peering => "virtualNetworkPeerings", SecurityRule { Default: true } => "defaultSecurityRules", _ => "securityRules" };
    public string ArmId(NetworkResource parent) => $"{parent.ArmId}/{Segment}/{Name}";
}
public sealed class Subnet : NetworkChild
{
    public string? StorageEndpoint { get; set; }

    public void SetStorageEndpoint(string? service)
    {
        if (service is not (null or "Microsoft.Storage" or "Microsoft.Storage.Global"))
            throw new NetworkError("Choose one supported Storage service endpoint.");
        if (StorageEndpoint != null && service != null && StorageEndpoint != service)
            throw new NetworkError("Remove the existing Storage endpoint and save before adding another.");
        StorageEndpoint = service;
    }
    public string Prefix { get; set; } = "";
    public Guid? NsgId { get; set; }
}
public sealed class Peering : NetworkChild
{
    public Guid RemoteId { get; set; }
    public string State { get; set; } = "Initiated";
    public bool Access { get; set; } = true;
    public bool Forward { get; set; }
}
public sealed class SecurityRule : NetworkChild
{
    public bool Default { get; set; }
    public string Direction { get; set; } = "Inbound";
    public int Priority { get; set; } = 100;
    public string Source { get; set; } = "Any";
    public string Destination { get; set; } = "Any";
    public string SourcePorts { get; set; } = "*";
    public string DestinationPorts { get; set; } = "*";
    public string Protocol { get; set; } = "Any";
    public string Action { get; set; } = "Allow";
    public string? Description { get; set; }
}
public interface INetworkStore
{
    Task<List<NetworkResource>> Load();
    void Add(NetworkResource resource);
    void RemoveGroupChildren(IReadOnlyList<NetworkResource> networks);
    void Remove(NetworkResource resource);
    void Deploy(NetworkResource resource, Guid correlation);
    Task<List<ArmDeployment>> History(string scope);
    Task View(Guid id);
    Task<bool> HasOtherDependencies(Guid group);
    void Reset();
}
