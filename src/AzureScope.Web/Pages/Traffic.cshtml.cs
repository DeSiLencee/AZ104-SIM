using AzureScope.Infrastructure;
using AzureScope.Core.Compute;
using AzureScope.Simulation.Compute;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Networking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages;

public class TrafficModel(AzureScope.Web.Portal.PortalInventory inventory, AppDbContext db) : PageModel
{
    public List<NetworkResource> Networks { get; private set; } = [];
    [BindProperty] public Flow Packet { get; set; } = new(Guid.Empty, "", Guid.Empty, "", "TCP", 50000, 443);
    public Result? Evaluation { get; private set; }
    public Result? ResponseFlow { get; private set; }
    public string? Error { get; private set; }
    public List<ComputeResource> Items { get; private set; } = [];
    [BindProperty] public Guid? SourceNic { get; set; }
    [BindProperty] public Guid? DestinationNic { get; set; }
    private async Task<List<NetworkResource>> Load()
    {
        var all = await inventory.Networks();
        Networks = all.Where(n => n.IsVnet).ToList();
        Items = await inventory.Compute();
        if (!inventory.Operator)
        {
            var runtime = await inventory.RuntimeScopes();
            var vms = Items.OfType<VirtualMachine>().Where(v => runtime!.Contains(v.Id)).Select(v => v.Id).ToHashSet();
            Items.RemoveAll(r => r is VirtualMachine && !vms.Contains(r.Id) ||
                r is Nic nic && (!vms.Contains(nic.ParentId ?? Guid.Empty) || !Networks.Any(n => n.Subnets.Any(s => s.Id == nic.SubnetId))));
        }
        return all;
    }

    public async Task OnGetAsync()
    {
        await Load();
    }
    public async Task OnPostAsync(bool response)
    {
        var all = await Load();
        try
        {
            if (SourceNic != null || DestinationNic != null)
            {
                if (!ModelState.IsValid && ModelState.Any(x => x.Value?.Errors.Count > 0 && x.Key.EndsWith("Port"))) throw new NetworkError("Check port values.");
                Evaluation = VmTraffic.Evaluate(Items, all, SourceNic ?? Guid.Empty, DestinationNic ?? Guid.Empty, Packet.Protocol, Packet.SourcePort, Packet.DestinationPort);
            }
            else if (!ModelState.IsValid) throw new NetworkError("Select both subnets and enter valid IPv4 addresses and numeric ports.");
            else Evaluation = Policy.Evaluate(all, Packet);
            if (inventory.Operator && Evaluation.Layers != null)
            {
                var rows = await NetworkPracticeStore.Read(db);
                if (rows.Count > 0)
                {
                    var a = Items.OfType<Nic>().SingleOrDefault(n => n.Id == SourceNic);
                    var b = Items.OfType<Nic>().SingleOrDefault(n => n.Id == DestinationNic);
                    var request = a != null && b != null
                        ? new Flow(a.SubnetId,a.PrivateIp,b.SubnetId,b.PrivateIp,Packet.Protocol,Packet.SourcePort,Packet.DestinationPort)
                        : Packet;
                    foreach (var extra in rows.Where(x => x.Kind == "Rule"))
                    {
                        var rule = extra.Read<SecurityRule>();
                        if (extra.SourceGroup.HasValue) rule.Source = "asg:" + extra.SourceGroup;
                        if (extra.TargetGroup.HasValue) rule.Destination = "asg:" + extra.TargetGroup;
                        all.Single(n => n.Id == extra.PolicyId).Rules.Add(rule);
                    }
                    bool Member(string selector,bool from) => Items.OfType<Nic>().Any(n =>
                        n.SubnetId == (from ? request.SourceSubnet : request.DestinationSubnet) &&
                        n.PrivateIp == (from ? request.Source : request.Destination) &&
                        rows.Any(x => x.Kind == "Member" && x.Owner == Guid.Parse(selector[4..]) && x.Asset == n.Id));
                    Evaluation = Policy.Evaluate(all,request,sourceNic:a?.NsgId,destinationNic:b?.NsgId,member:Member);
                    EffectiveRoute Lookup(Guid subnet,string address)
                    {
                        var vnet = Networks.Single(v => v.Subnets.Any(s => s.Id == subnet));
                        var table = rows.SingleOrDefault(r => r.Kind=="Association" && r.SubnetId==subnet)?.Owner;
                        var routes = rows.Where(r => r.Kind=="Route" && r.Owner==table).Select(r => r.Read<EffectiveRoute>());
                        return NetworkExam.Select(NetworkExam.Routes(vnet,all,routes),address);
                    }
                    var next = Lookup(request.SourceSubnet,request.Destination);
                    var reverse = Lookup(request.DestinationSubnet,request.Source);
                    if (next.Hop is not ("Virtual network" or "VNet peering"))
                        Evaluation = new(next.Hop=="None" ? Outcome.Unreachable : Outcome.Indeterminate,"Check the source route · " + next);
                    else if (response && reverse.Hop is not ("Virtual network" or "VNet peering"))
                    {
                        Error = "Check the return route · " + reverse;
                        return;
                    }
                }
            }
            if (response)
            {
                if (Evaluation.Established is Flow established)
                    ResponseFlow = Policy.Evaluate(all, established.Reverse(), established);
                else Error = "The new flow was not established. No associated response exists.";
            }
        }
        catch (NetworkError e) { Error = e.Message; }
    }
}
