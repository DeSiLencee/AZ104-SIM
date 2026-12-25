using System.Net;
using System.Net.Sockets;
using AzureScope.Core.Compute;
using AzureScope.Core.Networking;

namespace AzureScope.Simulation.Compute;

public static class StorageNetworkPolicy
{
    public static bool Compatible(string account, string network, string? endpoint) =>
        account is ("eastus" or "westeurope") &&
        AzureScope.Simulation.Management.RegionCatalog.All.Any(region => region.Id == network) &&
        (endpoint == "Microsoft.Storage.Global" ||
         endpoint == "Microsoft.Storage" && (account == network ||
             (account, network) is ("westeurope", "northeurope") or ("eastus", "westus")));

    public static string EndpointStatus(string account, string network, string? endpoint)
    {
        if (Compatible(account, network, endpoint))
            return account != network && endpoint == "Microsoft.Storage" ? "Compatible via paired region" : "Compatible";
        if (account is not ("eastus" or "westeurope") ||
            !AzureScope.Simulation.Management.RegionCatalog.All.Any(region => region.Id == network))
            return "Region unavailable in this lab";
        return endpoint switch
        {
            "Microsoft.Storage" => "Requires Microsoft.Storage.Global",
            null => "Configure a Storage endpoint under Virtual network → Subnets",
            _ => "Unsupported endpoint"
        };
    }

    public const int MaxRules = 400;
    public const int MaxCharacters = 12000;

    // Conservative offline exclusions for special-use networks. Check the entire range.
    static readonly IPNetwork[] Reserved =
    [
        IPNetwork.Parse("0.0.0.0/8"), IPNetwork.Parse("10.0.0.0/8"), IPNetwork.Parse("100.64.0.0/10"),
        IPNetwork.Parse("127.0.0.0/8"), IPNetwork.Parse("169.254.0.0/16"), IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.0.0.0/24"), IPNetwork.Parse("192.0.2.0/24"), IPNetwork.Parse("192.88.99.0/24"),
        IPNetwork.Parse("192.168.0.0/16"), IPNetwork.Parse("198.18.0.0/15"), IPNetwork.Parse("198.51.100.0/24"),
        IPNetwork.Parse("203.0.113.0/24"), IPNetwork.Parse("224.0.0.0/4"), IPNetwork.Parse("240.0.0.0/4")
    ];

    static string Rule(string value)
    {
        var slash = value.IndexOf('/');
        var address = slash < 0 ? value : value[..slash];
        if (!IPAddress.TryParse(address, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork ||
            ip.ToString() != address)
            throw new NetworkError("Use a dotted-decimal public IPv4 address or IPv4 CIDR range per line.");

        var range = new IPNetwork(ip, 32);
        if (slash >= 0)
        {
            if (!IPNetwork.TryParse(value, out range) || range.PrefixLength is < 1 or > 30 ||
                range.ToString() != value)
                throw new NetworkError("Enter an aligned IPv4 network prefix. Use individual addresses for /31 and /32.");
        }
        if (Reserved.Any(block => block.Contains(ip) || range.Contains(block.BaseAddress)))
            throw new NetworkError("Use public IPv4 addresses outside private and special-use ranges.");
        return value;
    }

    public static string? NormalizeRules(string? input)
    {
        if (input == null) return null;
        if (input.Length > MaxCharacters) throw new NetworkError("The IP rule list is too long.");
        var rules = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in input.Split('\n', MaxRules + 2))
        {
            var value = line.Trim();
            if (value.Length == 0) continue;
            if (rules.Count == MaxRules || value.Contains('\n'))
                throw new NetworkError("A storage account supports up to 400 IP rules.");
            if (!rules.Add(Rule(value))) throw new NetworkError("Remove the duplicate IP address or range.");
        }
        return rules.Count == 0 ? null : string.Join("\n", rules.Order(StringComparer.Ordinal));
    }

    public static StorageFirewall Normalize(StorageSettings settings)
    {
        var acl = settings.Firewall;
        if (acl == null || settings.PublicAccess is not ("Enabled" or "Disabled") ||
            acl.DefaultAction is not ("Allow" or "Deny"))
            throw new NetworkError("Choose public network access and a valid firewall scope.");
        if (settings.Routing is not ("Microsoft" or "Internet"))
            throw new NetworkError("Select Microsoft network routing or Internet routing.");
        if (settings.Performance != "Standard" &&
            (settings.Routing != "Microsoft" || acl.PublishInternet || acl.PublishMicrosoft))
            throw new NetworkError("This offline catalog offers routing options for standard accounts only.");
        return acl with
        {
            DefaultAction = settings.PublicAccess == "Disabled" ? "Deny" : acl.DefaultAction,
            IpRules = NormalizeRules(acl.IpRules)
        };
    }

    public static void Save(StorageAccount account, StorageSettings submitted, bool rulesChanged = false)
    {
        var current = account.Settings;
        var next = current with
        {
            PublicAccess = submitted.PublicAccess,
            Routing = submitted.Routing,
            Firewall = submitted.Firewall
        };
        next.Firewall = Normalize(next);
        if ((next.PublicAccess == "Disabled" || next.Firewall.DefaultAction == "Allow") &&
            next.Firewall != (current.Firewall with
            {
                DefaultAction = next.Firewall.DefaultAction,
                PublishMicrosoft = next.Firewall.PublishMicrosoft,
                PublishInternet = next.Firewall.PublishInternet
            }))
            throw new NetworkError("Select specific networks before editing IP rules or exceptions.");
        if (!rulesChanged && current == next) throw new NetworkError("No networking changes to save.");
        account.Settings = next;
    }
}
