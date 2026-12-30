using AzureScope.Core.Networking;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace AzureScope.Simulation.Networking;

public record ZoneRecord(string Type,string Value,int Ttl);

public static class ZoneRecords
{
    public static string Domain(string value)
    {
        var name = value.Trim().TrimEnd('.').ToLowerInvariant();
        if (name.Length is < 1 or > 253 || name.Split('.').Any(label =>
            !Regex.IsMatch(label, "^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$")))
            throw new NetworkError("Enter a DNS name with valid labels.");
        return name;
    }

    public static ZoneRecord Validate(string label,string type,string value,int ttl,IEnumerable<string> existing)
    {
        if (ttl < 0 || existing.Contains(type) || type == "CNAME" && (label == "@" || existing.Any()) ||
            existing.Contains("CNAME"))
            throw new NetworkError("Check TTL, duplicate sets and CNAME exclusivity. The apex cannot be an alias.");
        value = value.Trim();
        switch (type)
        {
            case "A": Cidr.Ip(value); break;
            case "AAAA" when IPAddress.TryParse(value,out var ip) && ip.AddressFamily == AddressFamily.InterNetworkV6 && !value.Contains('%'):
                break;
            case "CNAME": value = Domain(value); break;
            case "TXT" when value.Length is > 0 and <= 255: break;
            case "MX":
                var parts = value.Split(' ');
                if (parts.Length != 2 || !ushort.TryParse(parts[0],out _))
                    throw new NetworkError("Use preference and mail server, for example 10 mail.example.org.");
                value = parts[0] + " " + Domain(parts[1]);
                break;
            default: throw new NetworkError("Check the record type and value.");
        }
        return new(type,value,ttl);
    }

    public static string StorageHost(string account,string service) =>
        service is "blob" or "file" ? $"{account}.{service}.core.windows.net" :
            throw new NetworkError("Select Blob or File.");
}
