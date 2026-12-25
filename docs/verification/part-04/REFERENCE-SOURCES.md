# Part 4 evidence · 2026-12-18

Public Microsoft references retrieved for Azure Portal configuration and behavior. No authenticated session. The AZ-104 objectives and labs informed the practice tasks.

- [virtual-networks-overview](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-networks-overview)
- [manage-virtual-network](https://learn.microsoft.com/en-us/azure/virtual-network/manage-virtual-network)
- [virtual-network-manage-subnet](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-network-manage-subnet)
- [network-security-groups-overview](https://learn.microsoft.com/en-us/azure/virtual-network/network-security-groups-overview)
- [manage-network-security-group](https://learn.microsoft.com/en-us/azure/virtual-network/manage-network-security-group)
- [virtual-network-peering-overview](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-network-peering-overview)
- [virtual-network-manage-peering](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-network-manage-peering)
- [virtual-networks-faq](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-networks-faq)
- [service-tags-overview](https://learn.microsoft.com/en-us/azure/virtual-network/service-tags-overview)
- [network-security-group-how-it-works](https://learn.microsoft.com/en-us/azure/virtual-network/network-security-group-how-it-works)
- [quick-create-portal](https://learn.microsoft.com/en-us/azure/virtual-network/quick-create-portal)
- [tutorial-connect-virtual-networks-portal](https://learn.microsoft.com/en-us/azure/virtual-network/tutorial-connect-virtual-networks-portal)
- [tutorial-filter-network-traffic](https://learn.microsoft.com/en-us/azure/virtual-network/tutorial-filter-network-traffic)
- [az-104](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/az-104)
- [AZ-104-MicrosoftAzureAdministrator](https://github.com/MicrosoftLearning/AZ-104-MicrosoftAzureAdministrator)
- [resource-name-rules](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/resource-name-rules)

Inspected Learn images locally. NSG list 1200×377 shows commands above filters. Rules 1200×435 show priority first. Add rule 1200×1181 and Associate subnet 1200×684 show right-side editors. VNet overview 594×812 includes Essentials. Peerings list 2456×1334, Add peering 1350×2364, change settings 1468×1692 and confirmation 2460×1434 show remote first, local second, per-link access and forwarded traffic, separate deletion.

Portal paths and configuration order
- Virtual networks → Create → Basics (subscription, group, name, region), Security, IP addresses (IPv4 prefixes then subnets), Tags, Review + create. Check scoped names, containment and overlap. Settings → Subnets → Subnet for ordinary purpose, name, range, security. Settings → Peerings → Add for distinct nonoverlapping networks.
- Network security groups → Create → Basics (subscription, group, name, region), Tags, Review + create. Settings → Inbound or Outbound security rules → Add. Source, source ports, destination, service, destination ports, protocol, action, priority, name, description. Validate priority 100–4096 per direction and name per group. Subnets → Associate → virtual network then subnet within subscription and location.

Additional lifecycle references reviewed on the same date include [resource group deletion](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/delete-resource-group) and [peering troubleshooting](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-network-troubleshoot-peering-issues).
