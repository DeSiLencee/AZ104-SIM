# Networking scope and limitations

AzureScope is a local, unofficial AZ-104 simulator. Network evaluation is arithmetic and policy matching. No packets, Azure calls, external service-tag feeds, authentication or real deployments occur.

- Only ordinary IPv4 networks are supported. The /2–/29 subnet range is also the simulator's creation range for parent prefixes. Special-purpose service subnets, delegation, private endpoint policies, service endpoints and IPv6 are outside scope. Available IP counts precede any device allocation.
- Security rules accept one IPv4 address or aligned CIDR, Any, or one supported service tag per side. Each port expression is one port, one inclusive range or *. Multiple augmented entries and ASGs are excluded. ICMP, ESP and AH rules require wildcard ports. The traffic form offers TCP, UDP and ICMP. Application state and protocol handshakes are outside scope.
- VirtualNetwork represents the local network and eligible direct peers for the selected endpoints. Gateway, route-table, platform and on-premises prefixes are omitted. AzureLoadBalancer probes originate outside this endpoint model. Ordinary subnet endpoints never represent a load balancer probe. Internet excludes private and shared address space in the model. Other addresses have unknown Internet membership. AllowInternetOutBound grants no public connectivity.
- The response action models a single exchange with a reversed tuple and no independent reverse ACL check. There is no persistent flow table, timeout, rule-change tracking or packet capture. When topology fails the engine reports Unreachable before evaluating security. Both policy decisions are shown for teaching even when the outbound decision would stop traffic.
- Peering is full-address-space, same-subscription only. Cross-subscription authorization, Entra and RBAC are absent. Forwarded-traffic flags are persisted but cannot create transit. No appliance, route server, remote gateway, gateway transit, sync or subnet peering. Initiated is internal to pair creation. The model conservatively requires mutual access and explicit link cleanup.
- There are no VMs, NICs, disks, public IP resources, NAT gateways, user-defined routes, Bastion, Firewall, VPN, ExpressRoute, load balancers, DNS, application gateways or private endpoints. The evaluation page is separate from Network Watcher.
- Local creation history records successful wizard commits. Review failures are validation feedback and create no deployment. Child edits and failed management validations use local administrative events. Storage failures roll back the entire save. Group deletion uses one atomic transaction with stricter dependency guards than the asynchronous Azure deletion process.
- Resource lists show modeled top-level resources. Activity log filtering uses the existing recent-event window. External documentation links require explicit navigation. All operating assets are local.

## Part 5

The Part 4 exclusions above describe the original release. Part 5 adds logical VMs, NICs, disks, availability sets and TEST-NET public IP resources. See the [updated scope](COMPUTE-SIMULATION-LIMITATIONS.md).
