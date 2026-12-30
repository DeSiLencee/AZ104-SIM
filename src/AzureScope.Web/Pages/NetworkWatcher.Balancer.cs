using AzureScope.Core.Compute;
using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Networking;

namespace AzureScope.Web.Pages;

public sealed partial class NetworkWatcherModel
{
    public record Front(string Ip,int FrontPort,int BackendPort,int ProbePort,string Persistence);
    public IEnumerable<PracticeRow> Frontends => Rows.Where(r => r.Kind is "PublicFront" or "InternalFront");

    // Project model membership without duplicating backend rows or reserving a second IP.
    public IEnumerable<PracticeRow> PoolMembers(Guid id)
    {
        var explicitMembers = Children(id).Where(m => m.Kind == "Backend").ToList();
        foreach (var member in explicitMembers) yield return member;
        var sets = Assets.OfType<VmScaleSet>().Where(s => s.BalancerId == id).Select(s => s.Id).ToHashSet();
        if (sets.Count == 0) yield break;
        var instances = Assets.OfType<VirtualMachine>().Where(v => sets.Contains(v.ParentId ?? Guid.Empty))
            .Select(v => v.Id).ToHashSet();
        foreach (var member in Interfaces.Where(n => n.Primary && instances.Contains(n.ParentId ?? Guid.Empty) &&
            !explicitMembers.Any(e => e.Asset == n.Id)))
            yield return new PracticeRow { Kind = "Backend", Asset = member.Id, Owner = id, Name = "Healthy/" + member.Id, Settings = "0" };
    }

    private void CheckPool(PracticeRow front,Nic? client,int port)
    {
        var config = front.Read<Front>();
        var external = client == null;
        Output.Add($"{front.Kind} · {config.Ip}:{port} · probe TCP {config.ProbePort}");
        if (external && front.Kind == "InternalFront")
            throw new NetworkError("Unreachable · private frontend requires internal access.");
        if (port is < 1 or > 65535) throw new NetworkError("Invalid destination port.");
        if (client != null)
        {
            if (Parent(client.SubnetId).Id != front.NetworkId || !Running(client))
                throw new NetworkError("Select a running VM in the frontend network.");
            var route = NetworkExam.Select(Effective(client.SubnetId),config.Ip);
            Output.Add("Frontend route · " + route.Hop);
            if (route.Hop != (front.Kind == "InternalFront" ? "Virtual network" : "Internet"))
            {
                Output.Add("Unreachable or unsupported frontend route.");
                return;
            }
            var outbound = new Flow(client.SubnetId,client.PrivateIp,front.SubnetId ?? Guid.Empty,config.Ip,"TCP",50000,port);
            if (!Inspect(outbound,client.NsgId,"Outbound",!external && front.Kind == "InternalFront") ||
                !Inspect(outbound,Segment(client).NsgId,"Outbound",front.Kind == "InternalFront","Subnet")) return;
        }
        var eligible = new List<Nic>();
        foreach (var member in PoolMembers(front.Id))
        {
            var nic = Interface(member.Asset);
            Output.Add("Backend · " + nic.Name);
            if (!Running(nic)) { Output.Add("VM stopped or detached."); continue; }
            if (port != config.FrontPort && member.Settings == port.ToString())
            {
                Output.Add("Inbound NAT · direct mapping, independent of probe.");
                CheckInbound(nic,client?.PrivateIp ?? "198.51.100.4",22,!external);
                return;
            }
            if (port != config.FrontPort) continue;
            if (member.Name.StartsWith("Unhealthy/")) { Output.Add("Simulated application unhealthy."); continue; }
            if (!CheckInbound(nic,"168.63.129.16",config.ProbePort,false))
            {
                Output.Add("Health probe blocked.");
                continue;
            }
            Output.Add("Health probe passed · TCP " + config.ProbePort);
            eligible.Add(nic);
        }
        if (port != config.FrontPort) { Output.Add("No matching inbound NAT rule."); return; }
        if (eligible.Count == 0) { Output.Add("No eligible healthy backend."); return; }
        var source = client?.PrivateIp ?? "198.51.100.4";
        var key = config.Persistence == "None" ? $"{source}:50000/{config.Ip}:{port}/TCP" : source + "/" + config.Ip;
        var hash = key.Aggregate(0u,(current,c) => unchecked(current * 31 + c));
        var selected = eligible.OrderBy(n => n.Id).ElementAt((int)(hash % (uint)eligible.Count));
        Output.Add("Simulated flow hash · " + selected.Name);
        CheckInbound(selected,source,config.BackendPort,!external);
    }

    private bool Running(Nic nic) => Assets.OfType<VirtualMachine>().Any(v => v.Id == nic.ParentId && v.Power == "Running");
    private Subnet Segment(Nic nic) => Subnets.Single(s => s.Id == nic.SubnetId);

    private bool CheckInbound(Nic nic,string source,int port,bool connected)
    {
        var packet = new Flow(Guid.Empty,source,nic.SubnetId,nic.PrivateIp,"TCP",50000,port);
        var allowed = Inspect(packet,Segment(nic).NsgId,"Inbound",connected,"Subnet") &&
            Inspect(packet,nic.NsgId,"Inbound",connected);
        Output.Add($"{source} → {nic.PrivateIp}:{port} · {(allowed ? "Allowed" : "Denied")} by network policy");
        return allowed;
    }
}
