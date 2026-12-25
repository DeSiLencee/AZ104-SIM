using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Networking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using AzureScope.Web.Identity;

namespace AzureScope.Web.Pages;

public class CreateNetworkModel(AzureScope.Web.Portal.PortalInventory inventory, ResourceCommands commands) : PageModel
{
    [BindProperty] public Guid SubscriptionId { get; set; }
    [BindProperty] public Guid GroupId { get; set; }
    [BindProperty] public string? Name { get; set; }
    [BindProperty] public string? Location { get; set; }
    [BindProperty] public string? Spaces { get; set; }
    [BindProperty] public List<NewSubnet> Ranges { get; set; } = [];
    [BindProperty] public List<TagField> Tags { get; set; } = [];
    public bool Vnet { get; private set; }
    public string? Error { get; private set; }
    public List<string> Steps => Vnet ? ["Basics", "Security", "IP addresses", "Tags", "Review + create"] : ["Basics", "Tags", "Review + create"];
    public string Step { get; private set; } = "Basics";
    public IReadOnlyList<Subscription> Subs { get; private set; } = [];
    public IReadOnlyList<ResourceGroup> Groups { get; private set; } = [];
    async Task Load(string kind)
    {
        Vnet = kind == "vnet";
        Subs = await inventory.PlacementSubscriptions();
        Groups = await inventory.Groups();
        ViewData["Title"] = Vnet ? "Create virtual network" : "Create network security group";
        ViewData["ParentLabel"] = Vnet ? "Virtual networks" : "Network security groups";
        ViewData["ParentRoute"] = Vnet ? "/services/virtual-networks" : "/services/network-security-groups";
    }
    public async Task<IActionResult> OnGetAsync(string kind)
    {
        if (kind is not ("vnet" or "nsg")) return NotFound();
        await Load(kind);
        SubscriptionId = Subs.FirstOrDefault()?.Id ?? Guid.Empty;
        if (Vnet) { Spaces = "10.0.0.0/16"; Ranges.Add(new("default", "10.0.0.0/24")); }
        Tags.Add(new());
        return Page();
    }
    public async Task<IActionResult> OnPostAsync(string kind, string action, int? remove, int? drop)
    {
        if (kind is not ("vnet" or "nsg")) return NotFound();
        await Load(kind);
        if (remove is int t && t >= 0 && t < Tags.Count) { Tags.RemoveAt(t); action = "Tags"; }
        if (drop is int i && i >= 0 && i < Ranges.Count) { Ranges.RemoveAt(i); action = "IP addresses"; }
        if (action == "Add tag") { if (Tags.Count < 50) Tags.Add(new()); action = "Tags"; }
        if (action == "Subnet") { Ranges.Add(new("", "")); action = "IP addresses"; }
        Step = Steps.Contains(action) ? action : "Review + create";
        if (Step != "Review + create") return Page();
        try
        {
            var result = await commands.CreateNetwork(new(Vnet, SubscriptionId, GroupId, Name ?? "", Location ?? "", Spaces ?? "", Ranges, TagField.Read(Tags).ToList()), action != "Create");
            if (action == "Create")
            {
                TempData["PortalNotification"] = $"Deployment succeeded. {result.Name} created.";
                return LocalRedirect(result.Route);
            }
        }
        catch (NetworkError e) { Error = e.Message; }
        return Page();
    }
}
