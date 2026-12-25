# Azure built-in roles

Snapshot verified on 2026-12-23. The 14 entries below link to the Microsoft Learn definitions. The [embedded snapshot](../src/AzureScope.Simulation/Iam/roles.json) retains descriptions, GUIDs, type, assignable scopes and each permission block. No network access occurs at startup. Review new definitions against the linked category pages before updating the snapshot, catalog version and tests.

Actions and NotActions describe management operations. DataActions and NotDataActions apply to data operations. Wildcards retain their original meaning. Exclusions subtract permissions within a role and do not create a deny assignment. This curated subset supports inspection only.

| Role and official source | Definition GUID | Category |
|---|---|---|
| [Owner](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/privileged#owner) | `8e3af657-a8ff-443c-a75c-2fe8c4bcb635` | Privileged |
| [Contributor](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/privileged#contributor) | `b24988ac-6180-42a0-ab88-20f7382dd24c` | Privileged |
| [Reader](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/general#reader) | `acdd72a7-3385-48ef-bd42-f606fba81ae7` | General |
| [User Access Administrator](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/privileged#user-access-administrator) | `18d7d88d-d35e-4fb5-a5c3-7773c20a72d9` | Privileged |
| [Role Based Access Control Administrator](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/privileged#role-based-access-control-administrator) | `f58310d9-a9f6-439a-9e8d-f62e7b41a168` | Privileged |
| [Virtual Machine Contributor](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/compute#virtual-machine-contributor) | `9980e02c-c2be-4d73-94e8-173b1dc7cf3c` | Compute |
| [Network Contributor](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/networking#network-contributor) | `4d97b98b-1d4f-4787-a291-c67834d212e7` | Networking |
| [Storage Account Contributor](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/storage#storage-account-contributor) | `17d1049b-9a84-46fb-8f53-869881c3d3ab` | Storage |
| [Storage Blob Data Contributor](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/storage#storage-blob-data-contributor) | `ba92f5b4-2d11-453d-a403-e96b0029c9fe` | Storage |
| [Storage Blob Data Reader](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/storage#storage-blob-data-reader) | `2a2b9908-6ea1-4ae2-8e65-a410df84e7d1` | Storage |
| [Monitoring Contributor](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/monitor#monitoring-contributor) | `749f88d5-cbae-40b8-bcfc-e573ddc772fa` | Monitor |
| [Monitoring Reader](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/monitor#monitoring-reader) | `43d0d8ad-25c7-4714-9337-8ba259a9fe05` | Monitor |
| [Backup Contributor](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/storage#backup-contributor) | `5e467623-bb1f-42f4-a55d-6e525e11384b` | Storage |
| [Backup Reader](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/storage#backup-reader) | `a795c7a0-d4a2-40c1-ae25-d81f01202912` | Storage |
