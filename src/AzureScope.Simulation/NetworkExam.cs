using AzureScope.Core.Networking;

namespace AzureScope.Simulation.Networking;

public record EffectiveRoute(string Source,string Prefix,string Hop,string? Address=null,string? Name=null);

public static class NetworkExam
{
    public static EffectiveRoute User(string name,string prefix,string hop,string? address)
    {
        NetworkResource.Validate(name);
        if (new Cidr(prefix).ToString()!=prefix) throw new NetworkError("Enter an aligned IPv4 prefix.");
        if (hop == "Virtual appliance")
        {
            var ip = Cidr.Ip(address);
            if (ip == 0 || ip >= 0xe0000000 || ip >> 24 == 127) throw new NetworkError("Enter a unicast appliance IP.");
        }
        else if (hop is not ("None" or "Internet" or "Virtual network" or "Virtual network gateway") || address != null)
            throw new NetworkError("Only a virtual appliance takes a next-hop address.");
        return new("User",prefix,hop,address,name);
    }

    public static IEnumerable<NetworkResource> Peers(NetworkResource vnet,IEnumerable<NetworkResource> all) =>
        all.Where(n => n.IsVnet && vnet.Links.Any(l => l.RemoteId == n.Id && l.State == "Connected" && l.Access)
            && n.Links.Any(l => l.RemoteId == vnet.Id && l.State == "Connected" && l.Access));

    public static IEnumerable<EffectiveRoute> Routes(NetworkResource vnet,IEnumerable<NetworkResource> all,
        IEnumerable<EffectiveRoute> custom)
    {
        foreach (var route in custom) yield return route;
        foreach (var space in vnet.Spaces) yield return new("Default",space.Prefix,"Virtual network");
        foreach (var peer in Peers(vnet,all))
            foreach (var space in peer.Spaces) yield return new("Default",space.Prefix,"VNet peering",null,peer.Name);
        foreach (var prefix in new[]{"10.0.0.0/8","172.16.0.0/12","192.168.0.0/16","100.64.0.0/10"})
            yield return new("Default",prefix,"None");
        yield return new("Default","0.0.0.0/0","Internet");
    }

    public static EffectiveRoute Select(IEnumerable<EffectiveRoute> routes,string ip)
    {
        var host = new Cidr(Cidr.Format(Cidr.Ip(ip)) + "/32");
        return routes.Where(r => new Cidr(r.Prefix).Contains(host))
            .OrderByDescending(r => new Cidr(r.Prefix).Prefix).ThenByDescending(r => r.Source == "User")
            .FirstOrDefault() ?? throw new NetworkError("No matching route.");
    }

    public static EffectiveRoute PrivateRoute(IEnumerable<EffectiveRoute> routes,string address,NetworkResource target,bool enabled)
    {
        var host = new Cidr(address + "/32");
        var space = target.Spaces.Single(s => new Cidr(s.Prefix).Contains(host));
        var endpoint = new EffectiveRoute("Default",host.ToString(),"InterfaceEndpoint");
        if (!enabled) return endpoint;
        var minimum = new Cidr(space.Prefix).Prefix;
        // Endpoint /32 wins over broad forced tunneling. Only qualifying user routes can supersede it.
        var overrides = routes.Where(r => r.Source == "User" && new Cidr(r.Prefix).Prefix >= minimum);
        return Select(overrides.Append(new EffectiveRoute("Default","0.0.0.0/0","InterfaceEndpoint")),address)
            is { Source: "User" } selected ? selected : endpoint;
    }

    public static void Bastion(string sku,Subnet subnet,bool publicIp)
    {
        if (sku is not ("Basic" or "Standard" or "Premium") || !publicIp ||
            subnet.Name != "AzureBastionSubnet" || new Cidr(subnet.Prefix).ToString() != subnet.Prefix || new Cidr(subnet.Prefix).Prefix > 26)
            throw new NetworkError("For this dedicated public deployment choose Basic, Standard or Premium, AzureBastionSubnet /26 or larger and a Standard static public IP.");
    }
}
