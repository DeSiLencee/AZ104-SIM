using AzureScope.Core.Networking;
using System.Globalization;

namespace AzureScope.Simulation.Networking;

public record Flow(Guid SourceSubnet, string Source, Guid DestinationSubnet, string Destination, string Protocol, int SourcePort, int DestinationPort)
{
    public Flow Reverse() => new(DestinationSubnet, Destination, SourceSubnet, Source, Protocol, DestinationPort, SourcePort);
}
public enum Outcome { Allowed, Denied, Unreachable, Indeterminate }
public record Decision(Outcome Result, string Direction, string? Nsg, string? Rule, int? Priority, string Explanation);
public record Result(Outcome Outcome, string Topology, Decision? Outbound = null, Decision? Inbound = null, Flow? Established = null, Decision[]? Layers = null);

public static class Policy
{
    public static IEnumerable<SecurityRule> Defaults()
    {
        SecurityRule Rule(string name, int priority, string direction, string src, string dst) => new()
        {
            Name = name,
            Priority = priority,
            Direction = direction,
            Source = src,
            Destination = dst,
            Default = true,
            Action = priority == 65500 ? "Deny" : "Allow"
        };
        yield return Rule("AllowVnetInBound", 65000, "Inbound", "VirtualNetwork", "VirtualNetwork");
        yield return Rule("AllowAzureLoadBalancerInBound", 65001, "Inbound", "AzureLoadBalancer", "Any");
        yield return Rule("DenyAllInBound", 65500, "Inbound", "Any", "Any");
        yield return Rule("AllowVnetOutBound", 65000, "Outbound", "VirtualNetwork", "VirtualNetwork");
        yield return Rule("AllowInternetOutBound", 65001, "Outbound", "Any", "Internet");
        yield return Rule("DenyAllOutBound", 65500, "Outbound", "Any", "Any");
    }
    static (int Low, int High) Ports(string? value)
    {
        if (value == "*") return (0, 65535);
        var parts = (value ?? "").Split('-');
        if (parts.Length > 2 || !ushort.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var a)
            || !ushort.TryParse(parts[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var b) || a > b)
            throw new NetworkError("Enter * or a single port or range from 0 to 65535.");
        return (a, b);
    }
    public static void Validate(SecurityRule rule)
    {
        NetworkResource.Validate(rule.Name);
        if (rule.Default || rule.Direction is not ("Inbound" or "Outbound") || rule.Action is not ("Allow" or "Deny")
           || rule.Protocol is not ("TCP" or "UDP" or "ICMP" or "Any" or "ESP" or "AH") || rule.Description?.Length > 140)
            throw new NetworkError("Check direction, action, protocol and description (140 characters maximum).");
        if (rule.Priority is < 100 or > 4096) throw new NetworkError("Priority must be between 100 and 4096.");
        Ports(rule.SourcePorts); Ports(rule.DestinationPorts);
        if (rule.Protocol is "ICMP" or "ESP" or "AH" && (rule.SourcePorts != "*" || rule.DestinationPorts != "*"))
            throw new NetworkError("Use wildcard ports for portless protocols.");
        foreach (var value in new[] { rule.Source, rule.Destination })
        {
            if (value is "Any" or "VirtualNetwork" or "Internet" or "AzureLoadBalancer") continue;
            if (value?.Contains('/') == true)
            {
                if (new Cidr(value).ToString() != value) throw new NetworkError("Use an aligned IPv4 CIDR.");
            }
            else Cidr.Ip(value);
        }
    }
    static bool Port(string expression, int port, bool portless)
    {
        if (portless) return expression == "*";
        var (a, b) = Ports(expression);
        return a <= port && port <= b;
    }
    // Called only after topology proves both endpoints belong to local or directly connected prefixes.
    static bool? Address(string expression, uint ip)
    {
        switch (expression)
        {
            case "Any": case "VirtualNetwork": return true;
            case "AzureLoadBalancer": return ip == Cidr.Ip("168.63.129.16");
            case "Internet":
                foreach (var range in new[] { "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "100.64.0.0/10" })
                    if (new Cidr(range).Contains(new(Cidr.Format(ip) + "/32"))) return false;
                return null;
            default:
                if (!char.IsAsciiDigit(expression.FirstOrDefault())) return null;
                return expression.Contains('/') ? new Cidr(expression).Contains(new(Cidr.Format(ip) + "/32")) : Cidr.Ip(expression) == ip;
        }
    }
    public static Result Evaluate(IReadOnlyList<NetworkResource> all, Flow flow, Flow? established = null, Guid? sourceNic = null, Guid? destinationNic = null, Func<string,bool,bool>? member = null)
    {
        (NetworkResource, Subnet) Endpoint(Guid id, string ip)
        {
            var v = all.SingleOrDefault(n => n.Subnets.Any(s => s.Id == id)) ?? throw new NetworkError("Select a subnet.");
            var subnet = v.Subnets.Single(s => s.Id == id);
            if (!new Cidr(subnet.Prefix).Available(Cidr.Ip(ip))) throw new NetworkError("Address outside subnet or reserved by Azure.");
            return (v, subnet);
        }
        var (src, a) = Endpoint(flow.SourceSubnet, flow.Source);
        var (dst, b) = Endpoint(flow.DestinationSubnet, flow.Destination);
        bool portless = flow.Protocol is "ICMP" or "ESP" or "AH";
        if (!portless && (flow.Protocol is not ("TCP" or "UDP") || flow.SourcePort is < 0 or > 65535 || flow.DestinationPort is < 0 or > 65535))
            return new(Outcome.Indeterminate, "Unsupported protocol or port.");
        bool Connected(NetworkResource x, NetworkResource y) => x.Links.Any(l => l.RemoteId == y.Id && l.State == "Connected" && l.Access);
        if (src != dst && !(Connected(src, dst) && Connected(dst, src))) return new(Outcome.Unreachable, "No direct peering with mutual access. Peering is non-transitive.");
        string topology = src != dst ? "Direct peering" : a == b ? "Same subnet" : "Same virtual network";
        if (established != null)
            return established.Reverse() == flow ? new(Outcome.Allowed, topology + " · Response to established flow. Reverse NSG rules are not required.")
                : new(Outcome.Indeterminate, "No matching established flow.");
        Decision Check(Guid? id,string direction) => Inspect(all,flow,id,direction,member);
        var layers = new[] { Check(sourceNic, "Outbound"), Check(a.NsgId, "Outbound"), Check(b.NsgId, "Inbound"), Check(destinationNic, "Inbound") };
        static Decision Combine(Decision first, Decision second) => first.Result != Outcome.Allowed || second.Nsg == null ? first : second;
        var outbound = Combine(layers[0], layers[1]);
        var inbound = Combine(layers[2], layers[3]);
        var outcome = outbound.Result == Outcome.Allowed ? inbound.Result : outbound.Result;
        return new(outcome, topology, outbound, inbound, outcome == Outcome.Allowed ? flow : null, layers);
    }
    public static Decision Inspect(IReadOnlyList<NetworkResource> all,Flow flow,Guid? nsgId,string direction,
        Func<string,bool,bool>? member = null,bool connected = true)
    
        {
            bool portless = flow.Protocol is "ICMP" or "ESP" or "AH";
            if (!portless && (flow.Protocol is not ("TCP" or "UDP") || flow.SourcePort is < 0 or > 65535 || flow.DestinationPort is < 0 or > 65535))
                throw new NetworkError("Check the protocol and ports.");
            if (nsgId == null) return new(Outcome.Allowed, direction, null, null, null, "No NSG at this layer.");
            var nsg = all.SingleOrDefault(x => x.Id == nsgId && !x.IsVnet);
            bool? Matches(string selector,uint ip)
            {
                if (selector == "VirtualNetwork") return connected;
                if (selector == "Internet" && !connected) return true;
                return Address(selector,ip);
            }
            if (nsg != null)
                foreach (var r in nsg.Rules.Where(x => x.Direction == direction).OrderBy(x => x.Priority))
                {
                    if (r.Protocol != "Any" && r.Protocol != flow.Protocol || !Port(r.SourcePorts, flow.SourcePort, portless)
                        || !Port(r.DestinationPorts, flow.DestinationPort, portless)) continue;
                    bool? from = r.Source.StartsWith("asg:") ? member?.Invoke(r.Source,true) : Matches(r.Source, Cidr.Ip(flow.Source));
                    bool? to = r.Destination.StartsWith("asg:") ? member?.Invoke(r.Destination,false) : Matches(r.Destination, Cidr.Ip(flow.Destination));
                    if (from == false || to == false) continue;
                    if (from == null || to == null) return new(Outcome.Indeterminate, direction, nsg.Name, r.Name, r.Priority, "Service tag membership is unknown.");
                    return new(r.Action == "Allow" ? Outcome.Allowed : Outcome.Denied, direction, nsg.Name, r.Name, r.Priority, "First matching rule.");
                }
            return new(Outcome.Indeterminate, direction, nsg?.Name, null, null, "Missing policy or no matching rule.");
        }
}
