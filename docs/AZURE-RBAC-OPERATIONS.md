# Offline Azure operation catalog

Verified 2026-12-23. The [runtime data](../src/AzureScope.Simulation/Iam/operations.json) contains 94 operations from seven providers, with descriptions, exact IDs, target types, plane and Microsoft Learn source. Each linked category below identifies the source table. The provider is the first path segment and the operation category is the suffix after the target type. Management and data are classified by the source table's Action and DataAction sections. The same verb may exist on different planes.

Part 6.3C retains all 43 earlier entries and adds 47 operations across the same seven providers. The additional rows cover role definitions, permission and deny operation IDs, deployments, resource listings, tags, joins, network children, storage keys and blobs, monitoring and backup. Existing VM operations already covered power and resize. Resize uses VM write. No service implementation follows automatically from a catalog entry.

Role assignment and tag operations target the selected scope. Role definition checks use the subscription. Other operations require a matching resource type. Unavailable child, storage, vault and monitoring targets remain inspection and isolated fixture cases. Consult the [workflow map](AZURE-RBAC-APPLICATION-OPERATION-MAP.md) for unresolved dependencies.

A separate [validation-only index](../src/AzureScope.Simulation/Iam/verified-expressions.txt) preserves 2,402 additional official operation strings from the same provider tables. M means management and D means data. The index contributes no standalone decisions or picker entries. Imported expressions can also match original built-in permission strings. Invalid expressions or unverified names fail validation. A requested operation outside the runtime catalog remains indeterminate.

| Operation | Plane | Target type | Source and category |
|---|---|---|---|
| `Microsoft.Authorization/roleAssignments/read` | Management | Microsoft.Authorization/roleAssignments | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Authorization/roleAssignments/write` | Management | Microsoft.Authorization/roleAssignments | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Authorization/roleAssignments/delete` | Management | Microsoft.Authorization/roleAssignments | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.RecoveryServices/Vaults/write` | Management | Microsoft.RecoveryServices/Vaults | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.RecoveryServices/Vaults/read` | Management | Microsoft.RecoveryServices/Vaults | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.RecoveryServices/Vaults/delete` | Management | Microsoft.RecoveryServices/Vaults | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/subscriptions/read` | Management | Microsoft.Resources/subscriptions | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/subscriptions/resourceGroups/read` | Management | Microsoft.Resources/subscriptions/resourceGroups | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/subscriptions/resourceGroups/write` | Management | Microsoft.Resources/subscriptions/resourceGroups | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/subscriptions/resourceGroups/delete` | Management | Microsoft.Resources/subscriptions/resourceGroups | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Compute/availabilitySets/read` | Management | Microsoft.Compute/availabilitySets | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/availabilitySets/write` | Management | Microsoft.Compute/availabilitySets | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/availabilitySets/delete` | Management | Microsoft.Compute/availabilitySets | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/disks/read` | Management | Microsoft.Compute/disks | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/disks/write` | Management | Microsoft.Compute/disks | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/disks/delete` | Management | Microsoft.Compute/disks | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/virtualMachines/read` | Management | Microsoft.Compute/virtualMachines | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/virtualMachines/write` | Management | Microsoft.Compute/virtualMachines | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/virtualMachines/delete` | Management | Microsoft.Compute/virtualMachines | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/virtualMachines/start/action` | Management | Microsoft.Compute/virtualMachines | [start/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/virtualMachines/powerOff/action` | Management | Microsoft.Compute/virtualMachines | [powerOff/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/virtualMachines/restart/action` | Management | Microsoft.Compute/virtualMachines | [restart/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/virtualMachines/deallocate/action` | Management | Microsoft.Compute/virtualMachines | [deallocate/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Network/networkInterfaces/read` | Management | Microsoft.Network/networkInterfaces | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/networkInterfaces/write` | Management | Microsoft.Network/networkInterfaces | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/networkInterfaces/delete` | Management | Microsoft.Network/networkInterfaces | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/networkSecurityGroups/read` | Management | Microsoft.Network/networkSecurityGroups | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/networkSecurityGroups/write` | Management | Microsoft.Network/networkSecurityGroups | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/networkSecurityGroups/delete` | Management | Microsoft.Network/networkSecurityGroups | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/publicIPAddresses/read` | Management | Microsoft.Network/publicIPAddresses | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/publicIPAddresses/write` | Management | Microsoft.Network/publicIPAddresses | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/publicIPAddresses/delete` | Management | Microsoft.Network/publicIPAddresses | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/read` | Management | Microsoft.Network/virtualNetworks | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/write` | Management | Microsoft.Network/virtualNetworks | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/delete` | Management | Microsoft.Network/virtualNetworks | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Storage/storageAccounts/delete` | Management | Microsoft.Storage/storageAccounts | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Storage/storageAccounts/read` | Management | Microsoft.Storage/storageAccounts | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Storage/storageAccounts/write` | Management | Microsoft.Storage/storageAccounts | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Storage/storageAccounts/blobServices/containers/blobs/read` | Data | Microsoft.Storage/storageAccounts/blobServices/containers/blobs | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Storage/storageAccounts/blobServices/containers/blobs/write` | Data | Microsoft.Storage/storageAccounts/blobServices/containers/blobs | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Storage/storageAccounts/blobServices/containers/blobs/delete` | Data | Microsoft.Storage/storageAccounts/blobServices/containers/blobs | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Insights/Metrics/Read` | Management | Microsoft.Insights/Metrics | [Read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/monitor) |
| `Microsoft.Insights/Metrics/Write` | Data | Microsoft.Insights/Metrics | [Write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/monitor) |
| `Microsoft.Authorization/denyAssignments/read` | Management | Microsoft.Authorization/denyAssignments | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Authorization/denyAssignments/write` | Management | Microsoft.Authorization/denyAssignments | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Authorization/denyAssignments/delete` | Management | Microsoft.Authorization/denyAssignments | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Authorization/permissions/read` | Management | Microsoft.Authorization/permissions | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Authorization/roleDefinitions/read` | Management | Microsoft.Authorization/roleDefinitions | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Authorization/roleDefinitions/write` | Management | Microsoft.Authorization/roleDefinitions | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Authorization/roleDefinitions/delete` | Management | Microsoft.Authorization/roleDefinitions | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.RecoveryServices/Vaults/backupFabrics/protectionContainers/protectedItems/delete` | Management | Microsoft.RecoveryServices/Vaults/backupFabrics/protectionContainers/protectedItems | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.RecoveryServices/Vaults/backupFabrics/protectionContainers/protectedItems/read` | Management | Microsoft.RecoveryServices/Vaults/backupFabrics/protectionContainers/protectedItems | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.RecoveryServices/Vaults/backupFabrics/protectionContainers/protectedItems/write` | Management | Microsoft.RecoveryServices/Vaults/backupFabrics/protectionContainers/protectedItems | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/deployments/read` | Management | Microsoft.Resources/deployments | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/deployments/write` | Management | Microsoft.Resources/deployments | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/deployments/delete` | Management | Microsoft.Resources/deployments | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/deployments/cancel/action` | Management | Microsoft.Resources/deployments | [cancel/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/deployments/validate/action` | Management | Microsoft.Resources/deployments | [validate/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/deployments/whatIf/action` | Management | Microsoft.Resources/deployments | [whatIf/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/deployments/operations/read` | Management | Microsoft.Resources/deployments/operations | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/subscriptions/resourcegroups/resources/read` | Management | Microsoft.Resources/subscriptions/resourcegroups/resources | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/subscriptions/resources/read` | Management | Microsoft.Resources/subscriptions/resources | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/tags/read` | Management | Microsoft.Resources/tags | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/tags/write` | Management | Microsoft.Resources/tags | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Resources/tags/delete` | Management | Microsoft.Resources/tags | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance) |
| `Microsoft.Network/networkInterfaces/join/action` | Management | Microsoft.Network/networkInterfaces | [join/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/networkSecurityGroups/join/action` | Management | Microsoft.Network/networkSecurityGroups | [join/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/networkSecurityGroups/securityRules/read` | Management | Microsoft.Network/networkSecurityGroups/securityRules | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/networkSecurityGroups/securityRules/write` | Management | Microsoft.Network/networkSecurityGroups/securityRules | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/networkSecurityGroups/securityRules/delete` | Management | Microsoft.Network/networkSecurityGroups/securityRules | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/publicIPAddresses/join/action` | Management | Microsoft.Network/publicIPAddresses | [join/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/peer/action` | Management | Microsoft.Network/virtualNetworks | [peer/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/join/action` | Management | Microsoft.Network/virtualNetworks | [join/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/subnets/read` | Management | Microsoft.Network/virtualNetworks/subnets | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/subnets/write` | Management | Microsoft.Network/virtualNetworks/subnets | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/subnets/delete` | Management | Microsoft.Network/virtualNetworks/subnets | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/subnets/join/action` | Management | Microsoft.Network/virtualNetworks/subnets | [join/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/virtualNetworkPeerings/read` | Management | Microsoft.Network/virtualNetworks/virtualNetworkPeerings | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/virtualNetworkPeerings/write` | Management | Microsoft.Network/virtualNetworks/virtualNetworkPeerings | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Network/virtualNetworks/virtualNetworkPeerings/delete` | Management | Microsoft.Network/virtualNetworks/virtualNetworkPeerings | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) |
| `Microsoft.Storage/storageAccounts/listkeys/action` | Management | Microsoft.Storage/storageAccounts | [listkeys/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Storage/storageAccounts/regeneratekey/action` | Management | Microsoft.Storage/storageAccounts | [regeneratekey/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Storage/storageAccounts/blobServices/containers/write` | Management | Microsoft.Storage/storageAccounts/blobServices/containers | [write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Storage/storageAccounts/blobServices/containers/delete` | Management | Microsoft.Storage/storageAccounts/blobServices/containers | [delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Storage/storageAccounts/blobServices/containers/read` | Management | Microsoft.Storage/storageAccounts/blobServices/containers | [read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Storage/storageAccounts/blobServices/containers/blobs/add/action` | Data | Microsoft.Storage/storageAccounts/blobServices/containers/blobs | [add/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Storage/storageAccounts/blobServices/containers/blobs/move/action` | Data | Microsoft.Storage/storageAccounts/blobServices/containers/blobs | [move/action](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) |
| `Microsoft.Insights/DiagnosticSettings/Write` | Management | Microsoft.Insights/DiagnosticSettings | [Write](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/monitor) |
| `Microsoft.Insights/DiagnosticSettings/Delete` | Management | Microsoft.Insights/DiagnosticSettings | [Delete](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/monitor) |
| `Microsoft.Insights/DiagnosticSettings/Read` | Management | Microsoft.Insights/DiagnosticSettings | [Read](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/monitor) |

## Part 6.4A additions

Four verified read operations extend the 90-entry baseline. The permission validation index still contains 2,402 documented strings and is not an operation catalog. Availability-set size lookup needs a dedicated scoped caller. Activity Log and compute location reads use subscription context where modeled.

| Operation | Plane | Target type | Source |
|---|---|---|---|
| `Microsoft.Compute/availabilitySets/vmSizes/read` | Management | Microsoft.Compute/availabilitySets/vmSizes | [Microsoft Learn](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/locations/vmSizes/read` | Management | Microsoft.Compute/locations/vmSizes | [Microsoft Learn](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Compute/locations/usages/read` | Management | Microsoft.Compute/locations/usages | [Microsoft Learn](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute) |
| `Microsoft.Insights/eventtypes/values/Read` | Management | Microsoft.Insights/eventtypes/values | [Microsoft Learn](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/monitor) |

## Part 6.4B runtime operations

The catalog now contains 96 distinct evaluable operations, up from 94. VM instance-view read controls local power status on VM blades and lists. The effective-NSG action controls the corresponding NIC diagnostics. Both use management-plane grants. The separate validation index contains 2,402 strings.

- `Microsoft.Compute/virtualMachines/instanceView/read` at the VM. [Compute operations](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute)
- `Microsoft.Network/networkInterfaces/effectiveNetworkSecurityGroups/action` at the NIC. [Network interface permissions](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-network-network-interface)
