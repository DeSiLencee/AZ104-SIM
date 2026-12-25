# Microsoft reference review · 2026-12-23

- [Tenant uniqueness, limits, stable ID, single wildcard and removal dependencies](https://learn.microsoft.com/en-us/azure/role-based-access-control/custom-roles)
- [Five stages, three baselines, properties envelope and menu placement](https://learn.microsoft.com/en-us/azure/role-based-access-control/custom-roles-portal)
- [Independent management and data permissions](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-definitions)
- [Source definitions for cloning](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles)
- [General permissions link returned 404. Specific sources follow](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions)
- [Scope hierarchy and descendants](https://learn.microsoft.com/en-us/azure/role-based-access-control/scope-overview)
- [Assignment selection and review](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-assignments-portal)
- [Additive role grants and transitive groups](https://learn.microsoft.com/en-us/azure/role-based-access-control/overview)
- [Control plane and data plane boundaries](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/control-plane-and-data-plane)
- [AZ-104 objectives](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/az-104)
- [Microsoft training context](https://github.com/MicrosoftLearning/AZ-104-MicrosoftAzureAdministrator)
- [Verified operations · compute](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/compute)
- [Verified operations · management-and-governance](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/management-and-governance)
- [Verified operations · monitor](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/monitor)
- [Verified operations · networking](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking)
- [Verified operations · storage](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage)

## Visual evidence

- [sub-access-control.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/shared/sub-access-control.png)
- [clone-menu.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/clone-menu.png)
- [add-custom-role-menu.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/add-custom-role-menu.png)
- [basics-values.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/basics-values.png)
- [permissions.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/permissions.png)
- [add-permissions-provider.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/shared/add-permissions-provider.png)
- [add-permissions-list.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/shared/add-permissions-list.png)
- [permissions-list-add.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/permissions-list-add.png)
- [exclude-permissions-select.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/exclude-permissions-select.png)
- [exclude-permissions-list-add.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/exclude-permissions-list-add.png)
- [assignable-scopes.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/assignable-scopes.png)
- [add-assignable-scopes.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/add-assignable-scopes.png)
- [json.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/json.png)
- [review-create.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/review-create.png)
- [custom-role-success.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/custom-role-success.png)
- [review-create-error.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/review-create-error.png)
- [custom-role-list.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/custom-role-list.png)
- [edit-menu.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/custom-roles-portal/edit-menu.png)
- [custom-roles-delete-menu.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/shared/custom-roles-delete-menu.png)

The Basics reference crop is approximately 1.21 times as wide as tall. Labels occupy the left quarter and baseline options sit in one row. Permissions and JSON use a working area of roughly three quarters of the content width beside a definition/help column. Provider search precedes operation selection. The scope picker places selected scopes on the left and search results on the right. The review reference orders Basics, Permissions and Assignable scopes above the final command. The Roles reference uses a trailing menu with Delete, Edit and Clone. Local screenshots and differences are in [verification](VERIFICATION.md).

The generic permissions URL was unavailable. No private portal access was required. The local scope reduction guard, conservative expression subset, hosting subscription visibility and validation bounds are simulator decisions. The documentation did not establish every scope-reduction edge case or every dependency of a multi-resource deployment.

