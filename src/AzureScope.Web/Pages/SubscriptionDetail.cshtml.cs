using AzureScope.Core.Management;
using AzureScope.Web.Portal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages;

public sealed class SubscriptionDetailModel(AzureScope.Web.Portal.PortalInventory inventory, IManagementStore store) : PageModel
{
    public Subscription Subscription { get; private set; } = null!;
    public ResourceBladeView Blade { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync([FromRoute] Guid id, string? section)
    {
        if (!await inventory.Read(id)) return NotFound();
        var subscription = await store.Subscription(id);
        if (subscription is null) return NotFound();
        Subscription = subscription;
        var current = section is "iam" or "tags" or "policies" ? section : "overview";
        var root = $"/subscriptions/{id}";
        Blade = new(subscription.Name, "Subscription",
            [new("General", [new("Overview", root, current == "overview"),
                new("Activity log", $"/activity-log?subscription={id}"),
                new("Access control (IAM)", root + "?section=iam", current == "iam"),
                new("Tags", root + "?section=tags", current == "tags"),
                new("Resource groups", $"/services/resource-groups?subscription={id}"),
                new("Resources", $"/services/all-resources?subscription={id}"),
                new("Policies", root + "?section=policies", current == "policies")])],
            [], current == "overview" ? "Essentials" : "Not available",
            current == "overview" ? "" : "This subscription feature is not implemented in the simulator.",
            ContentPartial: current == "overview" ? "_SubscriptionOverview" : null);
        return Page();
    }
}
