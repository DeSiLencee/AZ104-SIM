using AzureScope.Core.Management;
using AzureScope.Simulation.Management;
using AzureScope.Web.Portal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using AzureScope.Web.Identity;

namespace AzureScope.Web.Pages;

public sealed class GroupDetailModel(AzureScope.Web.Portal.PortalInventory inventory, IManagementStore store, ResourceCommands commands, AzureScope.Simulation.Identity.ICurrentIdentityContext identity) : PageModel
{
    public ResourceGroup Group { get; private set; } = null!;
    public Subscription Subscription { get; private set; } = null!;
    public ResourceBladeView Blade { get; private set; } = null!;
    [BindProperty] public List<TagField> Tags { get; set; } = [];
    [BindProperty] public Guid Version { get; set; }
    public string? ContentsMarker { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync([FromRoute] Guid id, string? section)
    {
        if (!await Load(id, section)) return NotFound();
        if (identity.Current.Mode == AzureScope.Simulation.Identity.IdentityMode.TrainingOperator) await store.RecordView(id);
        return Page();
    }

    public async Task<IActionResult> OnPostTagsAsync([FromRoute] Guid id, string? action, int? remove)
    {
        if (!await Load(id, "tags", initialize: false)) return NotFound();
        if (remove is int index && index >= 0 && index < Tags.Count) Tags.RemoveAt(index);
        else if (action == "Add tag" && Tags.Count < 50) Tags.Add(new());
        else if (action == "Apply")
        {
            if (!ModelState.IsValid) { Error = "Correct the submitted fields."; return Page(); }
            var result = await commands.GroupTags(id, Version, TagField.Read(Tags));
            if (result.Success)
            {
                TempData["PortalNotification"] = $"Tags updated for {Group.Name}.";
                return RedirectToPage(new { id, section = "tags" });
            }
            Error = result.Error;
        }
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync([FromRoute] Guid id, string? confirmation, Guid[] versions, string? marker)
    {
        if (!await Load(id, "delete", initialize: false)) return NotFound();
        if (!ModelState.IsValid) { Error = "Invalid deletion request."; return Page(); }
        var result = await commands.DeleteGroup(id, Version, confirmation, versions, marker);
        TempData["PortalNotification"] = result.Success ?
            $"Resource group {Group.Name} deleted." : $"Resource group deletion failed: {result.Error}";
        if (result.Success) return RedirectToPage("/ResourceGroupsList");
        Error = result.Error;
        return Page();
    }

    private async Task<bool> Load(Guid id, string? section, bool initialize = true)
    {
        if (!await inventory.Read(id)) return false;
        var group = await store.Group(id);
        if (group is null) return false;
        Group = group;
        if (section == "delete" && !inventory.Operator && await inventory.Can(id, ResourceGroups.DeleteOperation))
            ContentsMarker = await commands.DeletionMarker(id, group.Version);
        Subscription = (await store.Subscription(group.SubscriptionId))!;
        if (initialize)
        {
            Version = group.Version;
            Tags = group.Tags.OrderBy(t => t.Name).Select(t => new TagField { Name = t.Name, Value = t.Value }).ToList();
        }

        var root = $"/resource-groups/{id}";
        var current = section switch
        {
            "tags" or "properties" or "deployments" or "delete" or "iam" or "locks" or "policies" or "visualizer" => section,
            _ => "overview"
        };
        BladeLink Link(string label, string key) =>
            new(label, key == "overview" ? root : root + "?section=" + key, current == key);
        var (title, partial, detail) = current switch
        {
            "overview" => ("Essentials", "_GroupOverview", ""),
            "properties" => ("Properties", "_GroupProperties", ""),
            "tags" => ("Tags", "_EditTags", ""),
            "deployments" => ("Deployments", "_Deployments", ""),
            "delete" => ("Delete resource group", "_DeleteGroup", ""),
            _ => ("Not available", null, "This feature is not implemented in the simulator.")
        };
        Blade = new(group.Name, "Resource group",
            [new("General", [Link("Overview", "overview"),
                new("Activity log", $"/activity-log?subscription={group.SubscriptionId}&group={Uri.EscapeDataString(group.Name)}"),
                Link("Access control (IAM)", "iam"), Link("Tags", "tags"), Link("Resource visualizer", "visualizer")]),
             new("Settings", [Link("Deployments", "deployments"), Link("Policies", "policies"),
                Link("Properties", "properties"), Link("Locks", "locks")])],
            [Link("Delete resource group", "delete"), new("Refresh", current == "overview" ? root : root + "?section=" + current)],
            title, detail, ContentPartial: partial);
        return true;
    }
}
