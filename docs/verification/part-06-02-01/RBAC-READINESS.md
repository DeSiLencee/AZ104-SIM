# Directory contract for future callers

Use the existing scoped IMembershipResolver implemented by GroupService. Pass the subscription's tenant GUID and the directory object GUID. Never look up a principal by its name, UPN, nickname or ARM resource ID.

| Contract | Meaning |
|---|---|
| Resolve(tenantId, objectId) | PrincipalInfo with kind User, SecurityGroup or Microsoft365Group when identifiable. Active and Disabled are present. Deleted is soft-deleted. Missing covers unknown or purged. TenantMismatch means the requested tenant differs from the current training directory. Ambiguous means colliding keys across tables and is rejected. |
| PrincipalInfo.SupportedAssignmentTarget | Supported principal kind and lifecycle only. A disabled account remains a directory user and can retain assignments. This signal never establishes authentication or effective access. |
| SecurityGroupsFor(tenantId, objectId, transitive) | Set of direct or expanded security-group GUIDs for a supported user or security group. Unsupported, deleted, missing, ambiguous or wrong-tenant input throws DirectoryError. No implicit self or ownership membership. |
| GroupsForUser(objectId, transitive) | Existing directory-only view includes Microsoft 365 memberships. Scoped to the primary training directory. |
| GroupService.Read() | Fresh GroupDirectory view. Members, Parents and Owners distinguish direct links, derived dynamic members, nested paths and ownership. Inspect Dynamic and Paused for group mode. |

For active users require kind User and state Active. A foreign ID supplied with the current tenant is indistinguishable from Missing. This prevents foreign data disclosure. Refresh between units of work. The resolver reads small directories into memory and does not provide a consistent authorization transaction across concurrent requests. It issues no tokens, grants no access, and does not implement role definitions, assignments, scope inheritance or policy evaluation.

[Microsoft's Azure role assignment documentation](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-assignments) identifies users and security groups among principals. The local contract conservatively excludes non-security-enabled Microsoft 365 groups and unmodeled workload identities. [Transitive membership](https://learn.microsoft.com/en-us/graph/api/group-list-transitivemembers?view=graph-rest-1.0) describes directory traversal. Application support for nested membership varies. This phase makes no authorization decision.
