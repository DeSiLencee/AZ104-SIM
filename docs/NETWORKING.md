# Azure virtual networking in AzureScope

Use the Azure Portal shell under **Virtual networks** or **Network security groups**. The service lists support subscription scope, name search, resource group and location filters. Choose Create, select a subscription and existing group, and choose a region. Create new opens the existing resource group workflow. Return to the service after creating the group.

Virtual network creation follows Basics → Security → IP addresses → Tags → Review + create. Enter one or more comma-separated IPv4 CIDRs and at least one ordinary subnet. The initial 10.0.0.0/16 and default 10.0.0.0/24 are editable training suggestions. For an NSG, use Basics → Tags → Review + create. Review validates on the server. Create validates again and commits the resource, audit events and simulated deployment in one SQLite save.

## Domain and persistence

Core defines NetworkResource, AddressSpace, Subnet, SecurityRule, Peering, Cidr and INetworkStore. Infrastructure maps virtual networks and NSGs into Networks with an IsVnet discriminator. GroupId references the existing group, which supplies the subscription and group ARM path. The version GUID protects the aggregate during child edits. Name uniqueness uses group, type and ASCII case-insensitive name. Tags use a value-compared JSON collection. ViewedUtc records recent navigation. Browser favorites use stable resource GUIDs.

The additive 202612180001_Networking migration also creates NetworkSpaces, Subnets, SecurityRules and Peerings. Owner foreign keys cascade child deletion. Subnets.NsgId is a nullable many-to-one association with restricted deletion. RemoteId is a restricted reference. Child names are unique per owner. Rule priorities are unique per direction and NSG. One directional link per remote VNet is allowed. All child operations update parent versions. Under the group ARM ID the provider is Microsoft.Network and the resource segments are virtualNetworks and networkSecurityGroups. Child segments are subnets, virtualNetworkPeerings, securityRules and defaultSecurityRules.

Use Group → Deployments for creation history and Activity log for subsequent writes. Events use the target ARM ID and correlation ID. Direct edits do not create deployment records. Direct NSG deletion requires no associations. VNet deletion requires removing peering links and includes the listed network's subnets. Group deletion requires typing its name and confirming the displayed resource versions. Internal networking resources are deleted together. Cross-group peering links, outside subnets using an inside NSG, and unknown dependencies block the cascade.

## IPv4

The Cidr value type parses strict dotted decimal and computes network and final addresses with unsigned masks and 64-bit counts, including /0. Network inputs must be aligned. Ordinary training prefixes use /2 through /29. Azure reserves the first four and last addresses in each supported subnet. For 10.0.1.0/24, .0 through .3 and .255 are unavailable, leaving 251. Intersections with multicast 224/4, loopback 127/8, link-local 169.254/16, 255.255.255.255 and 168.63.129.16 are rejected. Each subnet belongs to one parent prefix. Ranges within a VNet cannot overlap. Independent VNets may overlap.

## Policy and connectivity

From Settings → Subnets attach a regional NSG in the same subscription. Use NSG → Subnets to associate or dissociate. Use subnet editing to replace the association. A single NSG can protect multiple subnets.

| Direction | Priority | Default | Source | Destination | Action |
|---|---:|---|---|---|---|
| Inbound | 65000 | AllowVnetInBound | VirtualNetwork | VirtualNetwork | Allow |
| Inbound | 65001 | AllowAzureLoadBalancerInBound | AzureLoadBalancer | Any | Allow |
| Inbound | 65500 | DenyAllInBound | Any | Any | Deny |
| Outbound | 65000 | AllowVnetOutBound | VirtualNetwork | VirtualNetwork | Allow |
| Outbound | 65001 | AllowInternetOutBound | Any | Internet | Allow |
| Outbound | 65500 | DenyAllOutBound | Any | Any | Deny |

All six defaults use any protocol and wildcard ports. The simulator retains the training brief's capitalization. Names are compared case-insensitively. Default rules are immutable. Custom rules use priorities 100–4096. Match direction, protocol, both addresses and both ports in ascending priority order. The first match decides. Unknown membership before a decisive match yields Indeterminate.

Settings → Peerings → Add creates two directional links. Initiated is transient within this operation. Both become Connected atomically. Deleting one leaves its partner Disconnected. Remove the remaining link before recreating the pair. Same-region and global pairs are supported within one subscription. Both links must grant access for the modeled bidirectional exchange. There is no transitive route. Remove both links before editing a peered address space because synchronization is outside scope.

Open **AzureScope simulator · Evaluate traffic** from a networking service or overview. Choose two hypothetical endpoints and a protocol. The evaluator validates subnet membership and reservations, checks the direct topology, and reports source outbound and destination inbound decisions independently. Both must allow a new flow. Evaluate connection and response uses the exact reversed tuple of the immediately allowed flow. An independent reverse connection starts fresh. An Allow result describes modeled policy permission only.

[Limitations](NETWORKING-SIMULATION-LIMITATIONS.md) · [Seven exercises](labs/part-04-networking.md) · [Reference index](verification/part-04/REFERENCE-SOURCES.md)

## Part 5

NIC reservations reduce subnet availability. Attached NICs block subnet and VNet deletion. NSG Network interfaces shows persisted associations. VM traffic evaluates source NIC, source subnet, destination subnet and destination NIC in order. See [compute](COMPUTE.md).

Part 5.2 stages internal peering and subnet deletions before deleting their network or NSG principals. A group with both ends of a peering can be deleted without first removing the links. Explicitly resolve external peering dependencies before deleting a group. This conservative simulator boundary protects other groups.
