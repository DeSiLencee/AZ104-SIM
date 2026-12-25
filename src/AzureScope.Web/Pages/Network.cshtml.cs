using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Networking;
using AzureScope.Web.Portal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using AzureScope.Web.Identity;

namespace AzureScope.Web.Pages;

public class NetworkModel(AzureScope.Web.Portal.PortalInventory inventory, AzureScope.Simulation.Identity.ICurrentIdentityContext identity, INetworkStore store, ResourceCommands commands) : PageModel
{
    public List<NetworkResource> All { get; private set; } = [];
    public NetworkResource Item { get; private set; } = null!;
    public ResourceBladeView Blade { get; private set; } = null!;
    public string Subscription { get; private set; } = "";
    public string Section { get; private set; } = "";
    public string? Editor { get; private set; }
    public string? Error { get; private set; }
    public List<ManagementEvent> Events { get; private set; } = [];
    [BindProperty] public Change Input { get; set; } = new();
    [BindProperty] public List<TagField> Tags { get; set; } = [];
    public string TabUrl(string tab, string? editor = null, Guid? child = null) => Item.Route + "?tab=" + Uri.EscapeDataString(tab) +
        (editor == null ? "" : "&editor=" + editor) + (child == null ? "" : "&child=" + child);
    public async Task<IActionResult> OnGetAsync([FromRoute] Guid id, string tab = "Overview", string? editor = null, Guid? child = null)
    {
        All = await inventory.Networks();
        var n = All.SingleOrDefault(x => x.Id == id);
        if (n == null) return NotFound();
        Item = n;
        Subscription = await inventory.SubscriptionLabel(n.Group.SubscriptionId);
        Editor = editor is "Subnet" or "Associate" or "Dissociate" or "Rule" or "Peer" or
            "Delete" or "DeleteSubnet" or "DeletePeer" or "DeleteRule" ? editor : null;
        string[] settings = n.IsVnet ? ["Address space", "Subnets", "Peerings", "Properties"] :
            ["Inbound security rules", "Outbound security rules", "Network interfaces", "Subnets", "Properties"];
        string[] general = ["Overview", "Activity log", "Access control (IAM)", "Tags"];
        Section = settings.Concat(general).Contains(tab) ? tab : "Overview";
        BladeLink Link(string title) => new(title, TabUrl(title), Section == title);
        Blade = new(n.Name + " | " + Section, n.Type, [new("General", general.Select(Link).ToList()), new("Settings", settings.Select(Link).ToList())],
            [new("Refresh", TabUrl(Section)), new("Delete", TabUrl(Section, "Delete"))], Section == "Overview" ? "Essentials" : Section, "", ContentPartial: "_Network");
        ViewData["Title"] = n.Name;
        ViewData["ParentLabel"] = n.IsVnet ? "Virtual networks" : "Network security groups";
        ViewData["ParentRoute"] = n.IsVnet ? "/services/virtual-networks" : "/services/network-security-groups";
        ViewData["BladeContent"] = this;
        if (Section == "Activity log") Events = (await inventory.Events(n.Group.SubscriptionId, n.Group.Name, null, null, null))
            .Where(e => e.ResourceId == n.ArmId || e.ResourceId.StartsWith(n.ArmId + "/", StringComparison.OrdinalIgnoreCase)).ToList();
        if (Request.Method == "GET")
        {
            if (identity.Current.Mode == AzureScope.Simulation.Identity.IdentityMode.TrainingOperator) await store.View(id);
            Tags = n.Tags.Select(t => new TagField { Name = t.Name, Value = t.Value }).ToList();
            if (Tags.Count == 0) Tags.Add(new());
            Input = new() { Version = n.Version, Child = child, Access = true, RemoteAccess = true, Prefix = string.Join(", ", n.Spaces.Select(s => s.Prefix)) };
            if (editor == "Subnet")
            {
                var s = n.Subnets.SingleOrDefault(x => x.Id == child);
                Input.Name = s?.Name; Input.Prefix = s?.Prefix; Input.Target = s?.NsgId;
            }
            if (editor == "Rule") Input.Rule = n.Rules.SingleOrDefault(x => x.Id == child && !x.Default) ?? new() { Direction = Section.StartsWith("Outbound") ? "Outbound" : "Inbound" };
            if (editor == "Peer" && n.Links.SingleOrDefault(x => x.Id == child) is Peering l)
            {
                Input.Name = l.Name; Input.Target = l.RemoteId; Input.Access = l.Access; Input.Forward = l.Forward;
            }
        }
        return Page();
    }
    public async Task<IActionResult> OnPostAsync([FromRoute] Guid id, string tab, string? editor, string? action, int? remove)
    {
        if (remove is int i || action == "Add tag")
        {
            if (remove is int index && index >= 0 && index < Tags.Count) Tags.RemoveAt(index);
            if (action == "Add tag" && Tags.Count < 50) Tags.Add(new());
            return await OnGetAsync(id, "Tags");
        }
        try
        {
            if (ModelState.Any(e => e.Value?.Errors.Count > 0 && e.Key is "Input.Version" or "Input.Child" or "Input.Target" or "Input.Rule.Priority"))
                throw new NetworkError("Check the selected resource and numeric fields.");
            Input.Tags = TagField.Read(Tags).ToList();
            var operation = action ?? "";
            if (operation == "Rule")
            {
                var r = Input.Rule;
                string Address(string side, string value) => Request.Form[side].ToString() switch
                {
                    "Any" => "Any",
                    "Service Tag" => Request.Form[side + "Tag"].ToString(),
                    "IP Addresses" => value,
                    _ => throw new NetworkError("Choose a source and destination.")
                };
                r.Source = Address("Source", r.Source); r.Destination = Address("Destination", r.Destination);
            }
            var parent = (await inventory.Networks()).SingleOrDefault(n => n.Id == id);
            await commands.ChangeNetwork(id, operation, Input);
            TempData["PortalNotification"] = parent == null ? "Operation succeeded." : $"{parent.Name} · {operation} succeeded.";
            if (parent == null) return LocalRedirect("/services/all-resources");
            if (operation == "Delete") return LocalRedirect(parent.IsVnet ? "/services/virtual-networks" : "/services/network-security-groups");
            return RedirectToPage("/Network", new { id, tab });
        }
        catch (NetworkError e)
        {
            Error = e.Message; store.Reset();
            return await OnGetAsync(id, tab, editor, Input.Child);
        }
    }
}
