# Readiness for Part 6.3B

Ready for owner review of the direct-assignment foundation. No later phase has been implemented.

A future reader can walk AssignmentScope from resource to group to subscription using target IDs. Query each exact scope through IAssignmentStore.Direct and preserve origin and assignment ID. Keep inherited rows read-only at descendants. Resolve the original user with IMembershipResolver.Resolve and use SecurityGroupsFor and GroupsForUser according to their tenant and transitive semantics. Deduplicate multiple membership paths and exclude ownership-only edges. Keep unresolved records visible for cleanup.

Before enforcing actions, define tests for same-name recreation, cross-tenant boundaries, disabled accounts, paused dynamic evaluation, overlapping grants, wildcard exclusions and separate management and data operations. Never infer sign-in from a stored role. Keep any future authorization decision separate from portal visibility. Conditional assignments, deny assignments and unsupported targets require explicit coverage before claiming effective access.
