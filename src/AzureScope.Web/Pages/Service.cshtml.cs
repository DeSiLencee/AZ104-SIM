using AzureScope.Web.Portal;
using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages;

public sealed class ServiceModel(AzureScope.Web.Portal.PortalInventory inventory) : PageModel
{
    public PortalService Service { get; private set; } = null!;
    public ResourceListView ResourceList { get; private set; } = new(
        ["Name", "Type", "Resource group", "Location", "Subscription"],
        ["Type", "Resource group", "Location"], [], "No resources to display.");
    public SubscriptionFilter? Filter { get; private set; }

    public async Task<IActionResult> OnGetAsync(string id, Guid[] subscription, bool context)
    {
        var service = ServiceCatalog.Find(id);
        if (service is null)
            return NotFound();
        if (inventory.Operator && id is ("policy" or "management-groups" or "cost-management" or "advisor"))
            return Redirect("/Governance?section=" + (id switch
            {
                "policy" => "Policy",
                "management-groups" => "Management%20groups",
                "advisor" => "Advisor",
                _ => "Cost%20analysis"
            }));
        if (inventory.Operator && id is ("network-watcher" or "route-tables" or "bastion"))
            return Redirect(id switch
            {
                "bastion" => "/network-watcher#host",
                "route-tables" => "/network-watcher#routes",
                _ => "/network-watcher"
            });
        if (inventory.Operator && id is ("load-balancers" or "dns-zones" or "private-dns-zones" or "private-endpoints"))
            return Redirect("/network-watcher#" + id);
        Service = service;
        if (ComputeResource.Supported(id) || id is "all-resources" or "virtual-networks" or "network-security-groups")
        {
            Filter = await SubscriptionFilter.Load(inventory, Request, Response, subscription, context);
            if (ComputeResource.Supported(id))
            {
                ResourceList = ComputeViews.List(await inventory.Compute(), Filter, id, await inventory.RuntimeScopes());
                return Page();
            }
            var all = id == "all-resources";
            var vnet = id == "virtual-networks";
            var rows = (await inventory.Networks()).Where(n => (all || n.IsVnet == vnet) &&
                (Filter.Selected.Count == 0 || Filter.Selected.Contains(n.Group.SubscriptionId))).Select(n =>
            {
                var sub = Filter.Subscriptions.SingleOrDefault(s => s.Id == n.Group.SubscriptionId)?.Name ?? n.Group.SubscriptionId.ToString();
                var region = AzureScope.Simulation.Management.RegionCatalog.Display(n.Location);
                return new ResourceRow(n.Id.ToString(), all ? [n.Name, n.Type, n.Group.Name, region, sub] :
                    [n.Name, n.Group.Name, region, sub], n.Route, n.ArmId + " " + string.Join(" ", n.Tags.Select(t => t.Name + "=" + t.Value)), n.IsVnet ? "svc-virtual-networks" : "svc-network-security-groups");
            }).ToArray();
            ResourceList = all ? ResourceList with { Rows = rows.Concat(ComputeViews.List(await inventory.Compute(), Filter, id, await inventory.RuntimeScopes()).Rows).ToArray(), CreateRoute = "/create" } :
                new(["Name", "Resource group", "Location", "Subscription"], ["Resource group", "Location"], rows,
                    $"No {Service.Name.ToLowerInvariant()} to display.", vnet ? "/network/create/vnet" : "/network/create/nsg");
        }
        return Page();
    }
}
