namespace AzureScope.Web.Portal;

public enum Availability { Available, Planned, Unsupported }

public sealed record PortalService(string Id, string Name, string Category, string Icon,
    string Description, IReadOnlyList<string> Aliases, bool IsAz104Relevant, Availability Status, string Documentation)
{
    public string Symbol => $"svc-{Id}";
    public string Route => $"/services/{Id}";
}

public static class ServiceCatalog
{
    public static IReadOnlyList<PortalService> All { get; } = Array.AsReadOnly(new PortalService[]
    {
        Entry("all-resources", "All resources", "General", "grid", "azure-portal/manage-filter-resource-views", "resources", Availability.Available),
        Entry("resource-groups", "Resource groups", "General", "grid", "azure-resource-manager/management/manage-resource-groups-portal", "rg", Availability.Available),
        Entry("subscriptions", "Subscriptions", "General", "grid", "azure/cloud-adoption-framework/ready/azure-best-practices/organize-subscriptions", "subscription", Availability.Available),
        Entry("management-groups", "Management groups", "General", "grid", "governance/management-groups/overview", "mg;management group", Availability.Available),
        Entry("policy", "Policy", "General", "grid", "governance/policy/overview", "azure policy;tags;locks", Availability.Available),
        Entry("cost-management", "Cost Management + Billing", "General", "grid", "cost-management-billing/cost-management-billing-overview", "billing;cost;budgets;cost analysis", Availability.Available),
        Entry("entra", "Microsoft Entra ID", "Identity", "identity", "entra/fundamentals/whatis", "entra;aad;azure ad;azure active directory;entra admin center", Availability.Available),
        Entry("virtual-machines", "Virtual machines", "Compute", "compute", "virtual-machines/overview", "vm;vms", Availability.Available),
        Entry("scale-sets", "Virtual machine scale sets", "Compute", "compute", "virtual-machine-scale-sets/overview", "vmss", Availability.Available),
        Entry("availability-sets", "Availability sets", "Compute", "compute", "virtual-machines/availability-set-overview", "availability", Availability.Available),
        Entry("disks", "Disks", "Compute", "storage", "virtual-machines/managed-disks-overview", "managed disk", Availability.Available),
        Entry("snapshots", "Snapshots", "Compute", "storage", "virtual-machines/snapshot-copy-managed-disk", "disk snapshot", Availability.Available),
        Entry("images", "Images", "Compute", "compute", "virtual-machines/capture-image-resource", "vm image"),
        Entry("app-service-plans", "App Service plans", "Compute", "compute", "app-service/overview-hosting-plans", "hosting", Availability.Available),
        Entry("container-apps", "Container Apps", "Containers", "compute", "container-apps/overview", "aca", Availability.Available),
        Entry("app-services", "App Services", "Compute", "compute", "app-service/overview", "web app", Availability.Available),
        Entry("container-instances", "Container instances", "Containers", "compute", "container-instances/container-instances-overview", "aci", Availability.Available),
        Entry("container-registries", "Container registries", "Containers", "compute", "container-registry/container-registry-intro", "acr", Availability.Available),
        Entry("virtual-networks", "Virtual networks", "Networking", "network", "virtual-network/virtual-networks-overview", "vnet", Availability.Available),
        Entry("network-security-groups", "Network security groups", "Networking", "network", "virtual-network/network-security-groups-overview", "nsg", Availability.Available),
        Entry("network-interfaces", "Network interfaces", "Networking", "network", "virtual-network/virtual-network-network-interface", "nic", Availability.Available),
        Entry("public-ip-addresses", "Public IP addresses", "Networking", "network", "virtual-network/ip-services/public-ip-addresses", "pip", Availability.Available),
        Entry("load-balancers", "Load balancers", "Networking", "network", "load-balancer/load-balancer-overview", "lb"),
        Entry("application-gateways", "Application gateways", "Networking", "network", "application-gateway/overview", "app gw"),
        Entry("route-tables", "Route tables", "Networking", "network", "virtual-network/virtual-networks-udr-overview", "udr"),
        Entry("dns-zones", "DNS zones", "Networking", "network", "dns/dns-overview", "dns"),
        Entry("private-dns-zones", "Private DNS zones", "Networking", "network", "dns/private-dns-overview", "private dns"),
        Entry("bastion", "Bastion", "Networking", "network", "bastion/bastion-overview", "azure bastion"),
        Entry("virtual-network-gateways", "Virtual network gateways", "Networking", "network", "vpn-gateway/vpn-gateway-about-vpngateways", "vpn"),
        Entry("network-watcher", "Network Watcher", "Networking", "network", "network-watcher/network-watcher-overview", "watcher"),
        Entry("private-endpoints", "Private endpoints", "Networking", "network", "private-link/private-endpoint-overview", "private link"),
        Entry("storage-accounts", "Storage accounts", "Storage", "storage", "storage/common/storage-account-overview", "storage;blob", Availability.Available),
        Entry("monitor", "Monitor", "Management + governance", "monitor", "azure-monitor/fundamentals/overview", "azure monitor"),
        Entry("log-analytics", "Log Analytics workspaces", "Management + governance", "monitor", "azure-monitor/logs/log-analytics-workspace-overview", "logs"),
        Entry("recovery-vaults", "Recovery Services vaults", "Management + governance", "storage", "backup/backup-azure-recovery-services-vault-overview", "recovery;backup"),
        Entry("backup-vaults", "Backup vaults", "Management + governance", "storage", "backup/backup-vault-overview", "backup"),
        Entry("quickstart", "Quickstart Center", "General", "plus", "azure-portal/azure-portal-quickstart-center", "start", Availability.Unsupported),
        Entry("foundry", "Foundry", "AI", "compute", "ai-foundry/what-is-foundry", "ai;foundry", Availability.Unsupported),
        Entry("kubernetes", "Kubernetes services", "Containers", "network", "aks/what-is-aks", "aks;k8s", Availability.Unsupported),
        Entry("defender", "Microsoft Defender for Cloud", "Security", "shield", "defender-for-cloud/defender-for-cloud-introduction", "defender;security", Availability.Unsupported),
        Entry("templates", "Application Templates", "General", "grid", "azure-resource-manager/templates/overview", "templates", Availability.Unsupported),
        Entry("functions", "Function App", "Compute", "compute", "azure-functions/functions-overview", "functions", Availability.Unsupported),
        Entry("sql", "Azure SQL Database", "Databases", "storage", "azure-sql/database/sql-database-paas-overview", "sql", Availability.Unsupported),
        Entry("cosmos", "Azure Cosmos DB", "Databases", "storage", "cosmos-db/introduction", "cosmos", Availability.Unsupported),
        Entry("advisor", "Advisor", "Management + governance", "monitor", "advisor/advisor-overview", "recommendations", Availability.Available),
        Entry("help-support", "Help + support", "General", "help", "azure-portal/supportability/how-to-create-azure-support-request", "support", Availability.Unsupported),
    });

    public static IReadOnlyList<string> HomeServices { get; } =
        ["virtual-machines", "storage-accounts", "virtual-networks", "resource-groups", "entra", "monitor"];

    public static IReadOnlyList<string> TrainingFavorites { get; } =
        ["templates", "all-resources", "resource-groups", "app-services", "functions", "sql", "cosmos",
         "virtual-machines", "load-balancers", "storage-accounts", "virtual-networks", "entra", "monitor",
         "advisor", "defender", "cost-management", "help-support"];

    public static PortalService? Find(string id) => All.FirstOrDefault(service => service.Id == id);

    private static PortalService Entry(string id, string name, string category, string icon,
        string docs, string aliases, Availability status = Availability.Planned)
    {
        var path = docs.StartsWith("entra/") ? docs :
            docs.StartsWith("azure/cloud-adoption-framework/") ? "cloud-adoption-framework/ready/azure-best-practices/organize-subscriptions" : $"azure/{docs}";
        return new(id, name, category, icon, $"Browse the {name} training destination.",
            Array.AsReadOnly(aliases.Split(';')), status != Availability.Unsupported, status,
            $"https://learn.microsoft.com/en-us/{path}");
    }
}
