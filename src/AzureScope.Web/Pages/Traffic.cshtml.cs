using AzureScope.Core.Compute;
using AzureScope.Simulation.Compute;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Networking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages;

public class TrafficModel(AzureScope.Web.Portal.PortalInventory inventory) : PageModel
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
