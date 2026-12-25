using AzureScope.Core.Management;
using AzureScope.Web.Portal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages;

public sealed class SubscriptionsModel(AzureScope.Web.Portal.PortalInventory inventory, IManagementStore store) : PageModel
{
    public ResourceListView List { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        var subscriptions = await inventory.Subscriptions();
        List = new(["Subscription name", "Subscription ID", "Status"], ["Status"],
            subscriptions.Select(s => new ResourceRow(s.Name, [s.Name, s.Id.ToString(), s.State.ToString()],
                $"/subscriptions/{s.Id}")).ToArray(), "No subscriptions.");
    }

    public async Task<IActionResult> OnPostAddSecondaryAsync()
    {
        await store.EnsureTrainingSubscription(secondary: true);
        return RedirectToPage();
    }
}
