using AzureScope.Core.Management;
using AzureScope.Simulation.Management;
using AzureScope.Web.Portal;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages;

public sealed class ResourceGroupsListModel(AzureScope.Web.Portal.PortalInventory inventory) : PageModel
{
    public ResourceListView List { get; private set; } = null!;
    public SubscriptionFilter Filter { get; private set; } = null!;

    public async Task OnGetAsync(Guid[] subscription, bool context)
    {
        Filter = await SubscriptionFilter.Load(inventory, Request, Response, subscription, context);
        var groups = await inventory.Groups(Filter.Selected);
        var names = Filter.Subscriptions.ToDictionary(s => s.Id, s => s.Name);
        List = new(["Name", "Subscription", "Location"], ["Location"],
            groups.Select(g => new ResourceRow(g.Name, [g.Name, names.GetValueOrDefault(g.SubscriptionId) ?? g.SubscriptionId.ToString(), RegionCatalog.Display(g.Location)],
                $"/resource-groups/{g.Id}", string.Join(" ", g.Tags.Select(t => $"{t.Name}={t.Value}")))).ToArray(),
            "No resource groups to display.", "/resource-groups/create" +
            (Filter.Selected.Count == 1 ? $"?subscription={Filter.Selected[0]}" : ""));
    }
}
