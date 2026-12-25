# Reference review · 2026-12-23

Microsoft Learn and MicrosoftLearning materials reviewed for this phase. See the [role-by-role source index](../../AZURE-RBAC-ROLE-CATALOG.md).

- [Azure resource roles and principals](https://learn.microsoft.com/en-us/azure/role-based-access-control/overview)
- [Role, Members, conditional steps and review](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-assignments-portal)
- [Direct and inherited scope distinctions, list filters](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-assignments-list-portal)
- [Selected assignment removal](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-assignments-remove)
- [Permission blocks and exclusions](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-definitions)
- [Role identifiers and categories](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles)
- [Subscription, group and resource hierarchy](https://learn.microsoft.com/en-us/azure/role-based-access-control/scope-overview)
- [Stable principal IDs and unresolved identities](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-assignments)
- [Conditional access to storage data and delegation restrictions](https://learn.microsoft.com/en-us/azure/role-based-access-control/conditions-overview)
- [Role details and definition JSON](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-definitions-list)
- [AZ-104 identity and governance objectives](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/az-104)
- [Practical lab context](https://github.com/MicrosoftLearning/AZ-104-MicrosoftAzureAdministrator)

[Single-assignment creation](https://learn.microsoft.com/en-us/rest/api/authorization/role-assignments/create?view=rest-authorization-2022-04-01) establishes assignment resource ID structure. See [local lifecycle decisions](../../AZURE-IAM.md).

## Portal screenshots

- [rg-access-control.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/shared/rg-access-control.png)
- [add-role-assignment-menu.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/shared/add-role-assignment-menu.png)
- [roles.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/shared/roles.png)
- [select-role-permissions.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/role-assignments-portal/select-role-permissions.png)
- [members.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/shared/members.png)
- [select-members.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/shared/select-members.png)
- [condition.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/shared/condition.png)
- [review-assign.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/role-assignments-portal/review-assign.png)
- [rg-role-assignments.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/role-assignments-portal/rg-role-assignments.png)
- [sub-access-control-role-assignments-owners.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/role-assignments-list-portal/sub-access-control-role-assignments-owners.png)
- [roles-list.png](https://learn.microsoft.com/en-us/azure/role-based-access-control/media/shared/roles-list.png)

The resource-group reference places IAM between Activity log and Tags. The blade rail occupies about one quarter of the cropped view. Commands precede Check access, Role assignments, Roles and Deny assignments. The subscription example groups rows by role. The local table is flat and scoped to direct records. The member reference is a tall panel with search above results, selected members below and Save then Discard at the bottom. Local widths are 450 px for selection and 760 px for role details, capped at 95vw. The local shell retains its own global rail. The step sequence and fields are described in [Azure IAM](../../AZURE-IAM.md).
