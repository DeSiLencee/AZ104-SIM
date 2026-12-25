# Azure Access control (IAM)

**Current behavior in Part 6.4B.** Simulated users execute verified commands under scoped RBAC checks. Earlier phase descriptions below document the historical preview implementation. See [execution and consistency](AZURE-AUTHORIZATION-ENFORCEMENT.md), [discovery](AZURE-RESOURCE-VISIBILITY.md) and the [current operation inventory](verification/part-06-04-b/ENFORCEMENT-MATRIX.md).

AzureScope is an unofficial, local training simulator. Open [Home](http://localhost:5100/) and search for the subscription, group or resource. Choose **Access control (IAM)** below Activity log. Role assignments shows this resource and its ancestors. Filter Scope to This resource or Inherited. Only rows at the current scope can be selected. Follow an inherited scope link to remove the assignment there. Roles opens the [offline catalog](AZURE-RBAC-ROLE-CATALOG.md). The Entra Admin Center manages identities and memberships separately.

## Routes and scope

Append these paths to http://localhost:5100. Replace id with the existing local object GUID. The evidence database has its own IDs.

| Target | Local path |
|---|---|
| Subscription | `/subscriptions/{id}?section=iam` |
| Resource group | `/resource-groups/{id}?section=iam` |
| Virtual network or network security group | `/network/{id}?tab=Access%20control%20%28IAM%29` |
| VM, disk, NIC, public IP address or availability set | `/compute/{id}?tab=Access%20control%20%28IAM%29` |
| Add role assignment | `/iam/{id}` |
| Activity log | `/activity-log` |

Append `&view=check`, `&view=roles` or `&view=assignments` to an IAM blade. AssignmentScope resolves the subscription, optional resource group and resource through their existing stores. Its canonical scope starts with `/subscriptions/{subscriptionId}`, optionally continues with `/resourceGroups/{name}`, then for a resource includes `/providers/{namespace}/{type}/{name}`. The server compares the whole ARM path ignoring case and queries by tenant, subscription and exact target ID. Name prefixes never establish ancestry. Management groups and embedded children such as subnets are outside this model.

## Check access

Select Check access → Check access. Search a local user or eligible security group by display name, UPN or Object ID. Select a result to open Current role assignments. The Scope and Group assignment columns explain different aspects of the same record. Choose a role for permissions or follow the scope link to the original IAM list. Expand AzureScope training only for supported operation decisions and membership evidence. The training operator has no directory identity, so View my access is unavailable.

See [entitlement semantics](AZURE-RBAC-EVALUATION.md), [provider operations](AZURE-RBAC-OPERATIONS.md), [15 exercises](labs/part-06-03-b-rbac-inheritance.md) and [verification](verification/part-06-03-b/VERIFICATION.md).

## Working with direct assignments

Choose **Add → Add role assignment**. Search Job function roles or Privileged administrator roles. Select one role, choose Next, then Select members. Search by name, UPN or ID, select one or more entries and Save. Add an optional description of up to 512 characters locally. Review the subscription, resource, scope, role, members and warnings before the final Review + assign. Owner, User Access Administrator and Role Based Access Control Administrator require an explicit unrestricted choice. The two blob data roles show the optional Conditions step with editing disabled. Only active, permanent, unconditional records are accepted. Contributor has no delegation step.

Use the list filters and column headings to find rows. Download role assignments exports the filtered rows to CSV with leading formula characters escaped. Open a resolved principal in Entra or inspect the role. Select individual rows, choose Remove and confirm. Refresh to recover after stale selection. Exact principal, role and scope duplicates are rejected. Different roles or different scopes remain independent.

## Persistence and lifecycle

Migration `20261223000100_RoleAssignments` adds one SQLite table after DirectoryGroups. Each GUID identifies a resource at `{scope}/providers/Microsoft.Authorization/roleAssignments/{guid}`. Role definitions use subscription-qualified IDs. A unique tenant/scope/role/principal key, target foreign keys, directory revision check on creation and assignment version checks on removal protect writes. The local batch commits all records and events together. The [Azure create API](https://learn.microsoft.com/en-us/rest/api/authorization/role-assignments/create?view=rest-authorization-2022-04-01) describes one assignment per request. Partial outcomes across separate Azure requests are possible. A portal-wide atomic guarantee was unverified.

IMembershipResolver.Resolve checks each object in the scope tenant. Members, guest users, assigned security groups and dynamic user security groups are eligible. Disabled users can hold records. Sign-in and authorization are separate. Owners and nested members receive no direct records. Microsoft 365 groups, service principals and managed identities are unavailable here.

Renames and UPN changes resolve through the original Object ID. Deleted objects show Identity not found, consistent with the [assignment lifecycle](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-assignments#principal). Restoration of the same local object resolves the row again. Purging leaves a removable orphan. Reusing the name cannot transfer it. Supported group restoration follows the existing local directory rules. Physical target deletion cascades through target foreign keys in the same transaction. A recreated resource starts clean. This immediate cleanup is a simulator decision. Existing resource deletion guards still apply.

Successful explicit changes write Microsoft.Authorization/roleAssignments/write or Microsoft.Authorization/roleAssignments/delete with scope, assignment ID, principal and definition IDs, UTC time, result, simulated caller and shared batch correlation ID. Descriptions stay out of events. Rejected changes and implicit target cleanup do not emit explicit success events. Directory audits remain separate.

See [practical labs](labs/part-06-03-a-azure-iam.md), [verification](verification/part-06-03-a/VERIFICATION.md) and [limitations](verification/part-06-03-a/REMAINING-LIMITATIONS.md).

## Custom roles

Subscription or resource group → Access control (IAM) → Add → Add custom role opens the local editor at `/custom-roles/{scopeId}`. Roles → ··· provides Clone, and Edit or Delete for custom definitions. The role list includes definitions hosted by the selected subscription. Assignment choices require a matching assignable scope. [Custom role guide](AZURE-CUSTOM-ROLES.md) covers the portal JSON format, limits and deletion rules. [Application operation map](AZURE-RBAC-APPLICATION-OPERATION-MAP.md) records the remaining enforcement work.
