# Part 5 reference register · 2026-12-18

Public Microsoft sources retrieved during development. No tenant access. The AZ-104 guide and repository provide training context.

- [virtual-machines](https://learn.microsoft.com/en-us/azure/virtual-machines/)
- [quick-create-portal](https://learn.microsoft.com/en-us/azure/virtual-machines/windows/quick-create-portal)
- [quick-create-portal](https://learn.microsoft.com/en-us/azure/virtual-machines/linux/quick-create-portal)
- [overview](https://learn.microsoft.com/en-us/azure/virtual-machines/sizes/overview)
- [states-billing](https://learn.microsoft.com/en-us/azure/virtual-machines/states-billing)
- [resize-vm](https://learn.microsoft.com/en-us/azure/virtual-machines/resize-vm)
- [managed-disks-overview](https://learn.microsoft.com/en-us/azure/virtual-machines/managed-disks-overview)
- [disks-types](https://learn.microsoft.com/en-us/azure/virtual-machines/disks-types)
- [attach-managed-disk-portal](https://learn.microsoft.com/en-us/azure/virtual-machines/windows/attach-managed-disk-portal)
- [expand-os-disk](https://learn.microsoft.com/en-us/azure/virtual-machines/windows/expand-os-disk)
- [availability-set-overview](https://learn.microsoft.com/en-us/azure/virtual-machines/availability-set-overview)
- [availability](https://learn.microsoft.com/en-us/azure/virtual-machines/availability)
- [virtual-network-network-interface](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-network-network-interface)
- [public-ip-addresses](https://learn.microsoft.com/en-us/azure/virtual-network/ip-services/public-ip-addresses)
- [private-ip-addresses](https://learn.microsoft.com/en-us/azure/virtual-network/ip-services/private-ip-addresses)
- [network-security-group-how-it-works](https://learn.microsoft.com/en-us/azure/virtual-network/network-security-group-how-it-works)
- [diagnose-network-traffic-filter-problem](https://learn.microsoft.com/en-us/azure/virtual-network/diagnose-network-traffic-filter-problem)
- [az-104](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/az-104)
- [AZ-104-MicrosoftAzureAdministrator](https://github.com/MicrosoftLearning/AZ-104-MicrosoftAzureAdministrator)
- [dsv5-series](https://learn.microsoft.com/en-us/azure/virtual-machines/sizes/general-purpose/dsv5-series)
- [esv5-series](https://learn.microsoft.com/en-us/azure/virtual-machines/sizes/memory-optimized/esv5-series)
- [bsv2-series](https://learn.microsoft.com/en-us/azure/virtual-machines/sizes/general-purpose/bsv2-series)
- [fsv2-series](https://learn.microsoft.com/en-us/azure/virtual-machines/sizes/compute-optimized/fsv2-series)
- [create-public-ip-portal](https://learn.microsoft.com/en-us/azure/virtual-network/ip-services/create-public-ip-portal)
- [manage-network-security-group](https://learn.microsoft.com/en-us/azure/virtual-network/manage-network-security-group)
- [virtual-network-network-interface-vm](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-network-network-interface-vm)
- [delete](https://learn.microsoft.com/en-us/azure/virtual-machines/delete)
- [resource-name-rules](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/resource-name-rules)
- [tutorial-availability-sets](https://learn.microsoft.com/en-us/azure/virtual-machines/windows/tutorial-availability-sets)
- [Marketplace identifiers](https://learn.microsoft.com/en-us/azure/virtual-machines/windows/cli-ps-findimage)
- [Linux identifiers](https://learn.microsoft.com/en-us/azure/virtual-machines/linux/cli-ps-findimage)
- [Debian support matrix](https://learn.microsoft.com/en-us/azure/update-manager/support-matrix-updates)
- [Ubuntu 24.04 reference](https://learn.microsoft.com/en-us/azure/batch/batch-spot-vms)
- [Azure edition SKUs](https://learn.microsoft.com/en-us/azure/azure-local/manage/virtual-machine-image-azure-marketplace)

## Observed portal layout

- Virtual machines → Create → Basics. Linux project details 794×187, Windows instance details 1167×551, licensing 787×268. Subscription, group, name, region, availability, security type, image, architecture and size precede administrator and inbound configuration. Disks 945×300 and 913×121 show OS type, deletion, encryption, data disk LUN, type, caching and deletion. Networking 406×73 shows combined NIC and IP deletion.
- VM Overview → Stop 1162×312 shows confirmation. Networking → Attach network interface 1111×422 shows existing NIC selection. Disks 1006×511 and Size + performance 1192×641 show menu, Essentials and size selection. Check region, placement, limits, disk type, VM power and attached dependencies.
- Network interfaces → Overview 1200×811, IP configurations 1200×646, Network security group 1200×689 and Effective security rules 1200×713. Configuration table, single NSG selector and grouped inbound/outbound rules. Verify subnet membership, unique private IPs, running endpoint and compatible references.
- Public IP addresses → Create 662×1225. Select group, region, name, IPv4, Standard, zone configuration and static assignment. Availability set creation details and other missing visuals rely on public instructions and shared shell patterns.
