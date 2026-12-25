using AzureScope.Core.Compute;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Networking;
namespace AzureScope.Simulation.Compute;

public static class VmTraffic
{
    public static Result Evaluate(List<ComputeResource> assets, List<NetworkResource> networks, Guid source, Guid destination, string protocol, int from, int to)
    {
        Nic Resolve(Guid id) => assets.OfType<Nic>().SingleOrDefault(n => n.Id == id && n.ParentId != null) ?? throw new NetworkError("Choose attached source and destination interfaces.");
        bool Running(Nic n) => assets.OfType<VirtualMachine>().Any(v => v.Id == n.ParentId && v.Power == "Running");
        var a = Resolve(source);
        var b = Resolve(destination);
        if (!Running(a) || !Running(b)) return new(Outcome.Unreachable, "Endpoint unavailable. Both VMs must be running.");
        var packet = new Flow(a.SubnetId, a.PrivateIp, b.SubnetId, b.PrivateIp, protocol, from, to);
        return Policy.Evaluate(networks, packet, sourceNic: a.NsgId, destinationNic: b.NsgId);
    }
}
