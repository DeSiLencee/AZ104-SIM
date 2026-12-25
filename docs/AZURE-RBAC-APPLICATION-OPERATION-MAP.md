# Application operation map for Part 6.4

**Current behavior in Part 6.4B.** Simulated users execute verified commands under scoped RBAC checks. Earlier phase descriptions below document the historical preview implementation. See [execution and consistency](AZURE-AUTHORIZATION-ENFORCEMENT.md), [discovery](AZURE-RESOURCE-VISIBILITY.md) and the [current operation inventory](verification/part-06-04-b/ENFORCEMENT-MATRIX.md).

Reviewed 2026-12-23 against the [provider tables and operation IDs](AZURE-RBAC-OPERATIONS.md), [VM permissions](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/compute) and [custom role lifecycle](https://learn.microsoft.com/en-us/azure/role-based-access-control/custom-roles). [ApplicationOperations.Primary](../src/AzureScope.Simulation/Iam/ApplicationOperations.cs) returns the primary operation for mapped page and command pairs. A null result means unmapped. There is no enforcement.

**Fully mapped** means a single identified operation at a known target for this atomic request. **Partially mapped** means related calls, a new or child target, or dependencies still need handling. The table abbreviates Microsoft.Resources as R, Microsoft.Compute as C, Microsoft.Network as N and Microsoft.Authorization as A. Substitute the namespace before the first slash. Braces indicate alternatives. Treat each linked scope independently.

| Page and request | Operation and target | Coverage |
|---|---|---|
| Subscriptions, SubscriptionDetail GET | R/subscriptions/read on each visible subscription | Partially mapped for list visibility |
| ResourceGroupsList GET | R/subscriptions/resourceGroups/read at selected subscription for collection, filter rows at their own scopes | Partially mapped |
| GroupDetail GET | R/subscriptions/resourceGroups/read at group | Fully mapped |
| CreateGroup POST | R/subscriptions/resourceGroups/write at proposed group under subscription | Partially mapped |
| GroupDetail Delete | R/subscriptions/resourceGroups/delete on group. Preserve dependency checks. Local explicit child mutations need separate analysis | Partially mapped |
| Service and all resources GET | R/subscriptions/resources/read or R/subscriptions/resourcegroups/resources/read plus individual resource reads | Partially mapped |
| GroupDetail, Compute and Network Tags | R/tags/write or delete on target extension. Full resource updates can require resource write | Requires additional authoritative verification |
| CreateCompute virtual-machines | C/virtualMachines/write at proposed VM, N/networkInterfaces/join/action at each existing NIC. Inspect disk creation, availability set, public IP, security group and subnet dependencies separately | Partially mapped |
| Compute View VM | C/virtualMachines/read at VM. Related objects require their own reads | Fully mapped for VM alone |
| Compute Start and Restart | C/virtualMachines/start/action or C/virtualMachines/restart/action at VM | Fully mapped |
| Compute Stop and Shutdown | Stop deallocates via C/virtualMachines/deallocate/action. Shutdown maps to C/virtualMachines/powerOff/action at VM | Fully mapped |
| Compute Resize | C/virtualMachines/write at VM. Local precondition requires prior deallocation | Fully mapped for resize |
| Compute Delete VM | C/virtualMachines/delete at VM. Check deletes separately for each selected dependency | Partially mapped |
| Compute AttachDisk and DetachDisk | C/virtualMachines/write at VM. Resolve C/disks/read at disk and C/disks/write when creating. Existing disk attachment dependencies require further verification | Partially mapped |
| CreateCompute disks, Compute Expand and Delete | C/disks/{read,write,delete} at managed disk. For expansion inspect attachment and VM state | Partially mapped |
| CreateCompute availability-sets and Compute | C/availabilitySets/{read,write,delete} at availability set | Partially mapped |
| Compute AttachNic and DetachNic | C/virtualMachines/write at VM and N/networkInterfaces/join/action at NIC for attach | Partially mapped |
| CreateCompute network-interfaces and Compute Ip or Security | N/networkInterfaces/{read,write,delete} at NIC. N/virtualNetworks/subnets/join/action on selected subnet, N/networkSecurityGroups/join/action on NSG, N/publicIPAddresses/join/action on public IP when linked | Partially mapped |
| CreateCompute public-ip-addresses and Compute Associate or Disassociate | N/publicIPAddresses/{read,write,delete} at public IP. Association changes N/networkInterfaces/write on NIC and may require public IP join | Partially mapped |
| CreateNetwork virtual-networks and Network Spaces | N/virtualNetworks/{read,write,delete} on VNet. Inspect inline subnets independently | Partially mapped |
| Network Subnet and DeleteSubnet | N/virtualNetworks/subnets/{read,write,delete} on child subnet | Partially mapped |
| CreateNetwork network-security-groups and Network | N/networkSecurityGroups/{read,write,delete} at NSG | Partially mapped |
| Network Rule and DeleteRule | N/networkSecurityGroups/securityRules/{read,write,delete} at rule. Portal reads the parent NSG, replacing the full parent would require parent write | Partially mapped |
| Network Associate or Dissociate | N/virtualNetworks/subnets/write at linked subnet. N/networkSecurityGroups/join/action at selected NSG for association | Partially mapped |
| Network Peer and DeletePeer | N/virtualNetworks/virtualNetworkPeerings/{read,write,delete} per directional child. N/virtualNetworks/peer/action at remote VNet for creation. Check both directions for paired operations | Partially mapped |
| Iam lists and Check access | A/roleAssignments/read at relevant scopes and A/roleDefinitions/read for definitions. Separate directory visibility is unresolved | Partially mapped |
| Iam assign and remove | A/roleAssignments/write or delete at original assignment scope | Fully mapped for unconditional single mutation |
| CustomRoles save | A/roleDefinitions/write at applicable assignable scopes for creation or update. Inspect old and proposed scopes and hosting subscription | Partially mapped |
| CustomRoles delete | A/roleDefinitions/delete at applicable scopes. Require no surviving references | Partially mapped |
| Deployment history and ActivityLog GET | R/deployments/read and R/deployments/operations/read at deployment. Activity log authorization and remote telemetry need separate verification | Requires additional authoritative verification |
| Azure data services, deny, PIM, management groups | No supported application endpoints | Unsupported |
| Local JSON parse, preview, diagnostic display, simulated connectivity tests, theme, reset and local recovery controls | No fabricated cloud operation. Protect access to underlying records separately | Simulator-only operation |

## Future authorization boundary

Resolve IDs from trusted models. Validate the target and each related scope before mutation. Collect all required checks for the exact branch of the workflow. Recheck concurrent changes and reject incomplete mappings, unavailable identities, unsupported restrictions, Invalid request, Not granted or Indeterminate decisions. A single positive decision never certifies a composite request. Read filtering must also cover search, recent resources, activity history, details, downloads and embedded data. Protect simulated Entra administration independently. Keep an explicit trusted local operator recovery route independent of learner role assignments to prevent lockout. No user selection, enforcement or recovery bypass was added.

## Part 6.4A entry points

All current Razor Pages unsafe handlers are covered by the preview mutation filter. TrainingIdentity POST is the deliberate local recovery and selection exception and uses current-generation antiforgery. ApplicationOperations.Primary still gives only the primary operation. RequirementResolver adds scope-specific plans for A–J. An absent provider operation or missing dependency cannot be treated as a grant in future enforcement.

| Surface | Current entry points | Future proof required |
|---|---|---|
| Subscriptions, RG and tags | /services/subscriptions POST AddSecondary, /services/resource-groups GET, /resource-groups/create POST, /resource-groups/{id} GET and POST Tags/Delete | Filter subscription and group reads separately. AddSecondary is local provisioning. For tags use the actual target. Group delete permission covers the Azure resource-group delete. Preserve local dependency integrity without projecting fictitious child ACL checks. |
| VM, disk, availability set and NIC | /services/{id} GET, /compute/{id} GET/POST, /compute/create/{kind} GET/POST | Read each row and any related IDs. Map device and image selection, resize, power, attach and delete to the corresponding scopes. Platform-created disks and nested deployment requirements remain open. |
| VNet, subnet, NSG, peering, public IP | /network/{id} GET/POST, /network/create/{kind} GET/POST, /compute/{id} POST Security/Ip/Associate/Disassociate | Child and linked scope checks. Separate peer checks for each direction. Public IP/NIC changes need both sides when applicable. |
| IAM | Resource blade GET with view=roles, assignments, or check, /iam/{id} GET/POST | Assignment reads, definition reads and relevant target/principal checks. Other principal visibility needs its own future policy. |
| Custom roles | /custom-roles/{id}/{role?} GET, POST save, validate, parse, delete | Apply role definition write/delete at assignable scopes, including relevant old scopes on edit. Preserve stale version and unresolved principal protections. Parse and validation are local operations currently blocked by the preview filter. |
| Entra | /entra GET and POST, users and groups list/details, create/edit/invite POST, lifecycle and membership POST, audit GET | Separate Entra-role engine and scope policy. Azure grants never stand in for directory administration. |
| Global search and resource previews | Portal layout JSON, Home, /dashboard, /services/all-resources, search results and existing blade links | Apply batched resource reads before embedding names, IDs or selectors. Parent list rights and direct descendant read rights differ. |
| Recent and favorite resources | Resource blade GET recent writes, browser preferences for favorites, Home list and recent tiles | Recent writes are operator-only. Filter stored IDs when reconstructing each list. Do not use a bookmark as proof of authorization. |
| Exports and summaries | IAM CSV and JSON, Entra list CSV, role JSON downloads, resource Overview and deployment history | Filter actual underlying rows and columns before rendering or exporting. Separate management, directory and operation logs. |
| Activity Log | /activity-log GET, resource activity views | Microsoft.Insights/eventtypes/values/Read cataloged at subscription, plus scope-aware result filtering and further audit visibility research. |
| Local tools | /training-identity, /authorization-preview/{id}, Check access diagnostics, traffic simulation, local preference and selection helpers | Keep training recovery explicitly available. Evaluate visibility before showing diagnostic evidence under enforcement. Read-only traffic evaluation currently uses a blocked POST. |

Backend call sites include ResourceGroups, ManagementStore, Networks, ComputeService, IamService, AssignmentStore, DirectoryService and GroupService. Route filters are the preview boundary. Direct service calls in tests or internal code are trusted simulator calls. The next phase needs a centralized operation-specific gate before invoking those services from application handlers.

## Part 6.4A.1 route review

Reviewed Program routing and the Razor Page handlers. No additional mutable GET beyond the already guarded recent-view bookkeeping was found. No independent AJAX mutation API or alternate import endpoint was found. JSON editor fetch and normal forms use the same CustomRoles POST. Identity selection and recovery have their own validated POST. All other unsafe Razor handlers require Training Operator and current-generation antiforgery.

| Coverage | Actual entries |
|---|---|
| Training Operator only and preview-mode protected | AddSecondary, group create/tags/delete, Compute Create/Apply, Network Create/Apply, Iam assign/remove, CustomRoles parse/validate/save/delete, Entra tenant properties, user create/edit/invite/batch lifecycle, group create/edit/batch lifecycle/membership/rule changes. |
| Identity management infrastructure | TrainingIdentity GET picker and POST selection and recovery. Session-scoped identity changes require current-generation antiforgery. |
| Read visibility enforcement pending | ActivityLog, subscription/group/compute/network and deployment reads, all services and search data, picker selections, related links, exports, IAM role and activity/assignment reads, archive and audit views. |
| Operation-specific enforcement pending | All existing resource and directory mutations. Explicit ARM template submission and existing-NIC VM creation are unsupported application branches. |
| Simulator-only functionality | Traffic evaluation POST, template history representation, graphical/JSON parsing, membership rule validation, local preferences, account recovery, and preview diagnostics. The read-only traffic and validation POSTs still use the preview boundary. |

The 94-operation catalog is unchanged. The current planner distinguishes linked identities and exact resource scopes, including proposed resources. Provider-managed VM creation, disk attachment and delete options still have incomplete execution evidence.
