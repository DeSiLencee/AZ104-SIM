using AzureScope.Core.Compute;
using AzureScope.Simulation.Management;
using AzureScope.Simulation.Compute;

namespace AzureScope.Web.Portal;

public static class ComputeViews
{
    public static ResourceListView List(List<ComputeResource> items, SubscriptionFilter filter, string id, IReadOnlySet<Guid>? runtime = null)
    {
        bool all = id == "all-resources";
        string[] extra = id switch
        {
            "storage-accounts" => ["Performance", "Replication", "Account kind", "Access tier", "Tags"],
            "virtual-machines" => ["Status", "Operating system", "Size"],
            "disks" => ["Size (GiB)", "Storage type", "OS type", "Disk state", "Owner", "Zone"],
            "network-interfaces" => ["Private IP address", "Virtual machine"],
            "public-ip-addresses" => ["IP address (simulated)", "SKU", "Associated to"],
            "availability-sets" => ["Fault domains", "Update domains", "Virtual machines"],
            _ => []
        };
        var rows = items.Where(x => (all || x.Service == id) && (filter.Selected.Count == 0 || filter.Selected.Contains(x.Group.SubscriptionId))).Select(r =>
        {
            var parent = items.FirstOrDefault(x => x.Id == r.ParentId)?.Name ?? "—";
            string[] fields = r switch
            {
                StorageAccount a => [a.Settings.Performance, a.Settings.Sku.Split('_')[1], a.Settings.Kind,
                    a.Settings.Tier ?? "—", string.Join(", ", a.Tags.Select(t => t.Name + "=" + t.Value))],
                VirtualMachine v => [runtime == null || runtime.Contains(v.Id) ? v.Power : "Unavailable", ComputeCatalog.GetImage(v.Image).Os, v.Size],
                ManagedDisk d => [d.GiB.ToString(), d.Storage, d.Os ?? "—", d.ParentId == null ? "Unattached" : "Attached", parent, d.Zone == 0 ? "—" : d.Zone.ToString()],
                Nic n => [n.PrivateIp, parent],
                PublicIp ip => [ip.Address, "Standard", items.OfType<Nic>().FirstOrDefault(n => n.PublicId == ip.Id)?.Name ?? "—"],
                AvailabilitySet s => [s.FaultDomains.ToString(), s.UpdateDomains.ToString(), items.Count(x => x.ParentId == s.Id).ToString()],
                _ => []
            };
            var subscription = filter.Subscriptions.SingleOrDefault(x => x.Id == r.Group.SubscriptionId)?.Name ?? r.Group.SubscriptionId.ToString();
            var region = RegionCatalog.Display(r.Location);
            return new ResourceRow(r.Id.ToString(), all ? [r.Name, r.Type, r.Group.Name, region, subscription] : [r.Name, r.Group.Name, region, subscription, .. fields],
                r.Route, r.ArmId + " " + string.Join(" ", r.Tags.Select(t => t.Name + "=" + t.Value)), r.Symbol);
        }).ToList();
        return new(["Name", "Resource group", "Location", "Subscription", .. extra],
            id == "virtual-machines" ? ["Resource group", "Location", "Status", "Operating system"] : ["Resource group", "Location"], rows,
            "No resources to display.", "/compute/create/" + id, Scope: filter);
    }
}
