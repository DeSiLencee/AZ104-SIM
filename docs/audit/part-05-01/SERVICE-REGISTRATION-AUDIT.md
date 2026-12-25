# Service inventory
All rows clicked via All services. Expected and configured route is /services/{id} per Portal/ServiceCatalog.cs and Pages/Service.cshtml. Menu and Home are initial DOM links (Home shortcuts only), search is a full-name suggestion, market is a main link. 1 notice means expected unavailable service with no detail workflow. List presence alone carries no functional credit. Available service readiness and detail paths are in NAVIGATION-AUDIT. No duplicate IDs or available placeholder observed.

ID|Name|Catalog|Expected/configured|Actual|Menu|Home|Search|Market|HTTP|Notice|List
---|---|---|---|---|---|---|---|---|---|---|---
|all-resources|All resources|Available|/services/all-resources|/services/all-resources|true|false|true|false|200|0|1|
|resource-groups|Resource groups|Available|/services/resource-groups|/services/resource-groups|true|false|true|true|200|0|1|
|subscriptions|Subscriptions|Available|/services/subscriptions|/services/subscriptions|false|false|true|false|200|0|1|
|management-groups|Management groups|Planned|/services/management-groups|/services/management-groups|false|false|true|false|200|1|0|
|policy|Policy|Planned|/services/policy|/services/policy|false|false|true|false|200|1|0|
|cost-management|Cost Management + Billing|Unsupported|/services/cost-management|/services/cost-management|true|false|true|false|200|1|0|
|entra|Microsoft Entra ID|Planned|/services/entra|/services/entra|true|true|true|false|200|1|0|
|virtual-machines|Virtual machines|Available|/services/virtual-machines|/services/virtual-machines|true|true|true|true|200|0|1|
|scale-sets|Virtual machine scale sets|Planned|/services/scale-sets|/services/scale-sets|false|false|true|false|200|1|0|
|availability-sets|Availability sets|Available|/services/availability-sets|/services/availability-sets|false|false|true|true|200|0|1|
|disks|Disks|Available|/services/disks|/services/disks|false|false|true|true|200|0|1|
|images|Images|Planned|/services/images|/services/images|false|false|true|false|200|1|0|
|app-services|App Services|Planned|/services/app-services|/services/app-services|true|true|true|true|200|1|0|
|container-instances|Container instances|Planned|/services/container-instances|/services/container-instances|false|false|true|true|200|1|0|
|container-registries|Container registries|Planned|/services/container-registries|/services/container-registries|false|false|true|false|200|1|0|
|virtual-networks|Virtual networks|Available|/services/virtual-networks|/services/virtual-networks|true|true|true|true|200|0|1|
|network-security-groups|Network security groups|Available|/services/network-security-groups|/services/network-security-groups|false|false|true|true|200|0|1|
|network-interfaces|Network interfaces|Available|/services/network-interfaces|/services/network-interfaces|false|false|true|true|200|0|1|
|public-ip-addresses|Public IP addresses|Available|/services/public-ip-addresses|/services/public-ip-addresses|false|false|true|true|200|0|1|
|load-balancers|Load balancers|Planned|/services/load-balancers|/services/load-balancers|true|true|true|true|200|1|0|
|application-gateways|Application gateways|Planned|/services/application-gateways|/services/application-gateways|false|false|true|false|200|1|0|
|route-tables|Route tables|Planned|/services/route-tables|/services/route-tables|false|false|true|false|200|1|0|
|dns-zones|DNS zones|Planned|/services/dns-zones|/services/dns-zones|false|false|true|false|200|1|0|
|private-dns-zones|Private DNS zones|Planned|/services/private-dns-zones|/services/private-dns-zones|false|false|true|false|200|1|0|
|bastion|Bastion|Planned|/services/bastion|/services/bastion|false|false|true|false|200|1|0|
|virtual-network-gateways|Virtual network gateways|Planned|/services/virtual-network-gateways|/services/virtual-network-gateways|false|false|true|false|200|1|0|
|network-watcher|Network Watcher|Planned|/services/network-watcher|/services/network-watcher|false|false|true|false|200|1|0|
|private-endpoints|Private endpoints|Planned|/services/private-endpoints|/services/private-endpoints|false|false|true|false|200|1|0|
|storage-accounts|Storage accounts|Planned|/services/storage-accounts|/services/storage-accounts|true|false|true|true|200|1|0|
|monitor|Monitor|Planned|/services/monitor|/services/monitor|true|false|true|false|200|1|0|
|log-analytics|Log Analytics workspaces|Planned|/services/log-analytics|/services/log-analytics|false|false|true|false|200|1|0|
|recovery-vaults|Recovery Services vaults|Planned|/services/recovery-vaults|/services/recovery-vaults|false|false|true|false|200|1|0|
|backup-vaults|Backup vaults|Planned|/services/backup-vaults|/services/backup-vaults|false|false|true|false|200|1|0|
|quickstart|Quickstart Center|Unsupported|/services/quickstart|/services/quickstart|false|true|true|true|200|1|0|
|foundry|Foundry|Unsupported|/services/foundry|/services/foundry|false|true|true|false|200|1|0|
|kubernetes|Kubernetes services|Unsupported|/services/kubernetes|/services/kubernetes|false|true|true|true|200|1|0|
|defender|Microsoft Defender for Cloud|Unsupported|/services/defender|/services/defender|true|false|true|false|200|1|0|
|templates|Application Templates|Unsupported|/services/templates|/services/templates|true|false|true|false|200|1|0|
|functions|Function App|Unsupported|/services/functions|/services/functions|true|false|true|true|200|1|0|
|sql|Azure SQL Database|Unsupported|/services/sql|/services/sql|true|false|true|true|200|1|0|
|cosmos|Azure Cosmos DB|Unsupported|/services/cosmos|/services/cosmos|true|false|true|true|200|1|0|
|advisor|Advisor|Unsupported|/services/advisor|/services/advisor|true|false|true|false|200|1|0|
|help-support|Help + support|Unsupported|/services/help-support|/services/help-support|true|false|true|false|200|1|0|
