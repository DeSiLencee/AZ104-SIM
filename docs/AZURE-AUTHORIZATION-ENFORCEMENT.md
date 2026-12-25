# Azure RBAC execution in AzureScope

Select an eligible local Entra account through the AzureScope account menu. Its stable Object ID, tenant, assignments, active group membership and custom role definitions determine the supported operations. Training Operator is the independent setup and recovery mode.

## Request and transaction boundaries

1. IdentitySessionMiddleware resolves the ticket on the server, serializes same-session requests and sets no-store on portal responses. The generation-bound antiforgery token covers POST requests. Account disable, deletion, expiry or a missing session triggers recovery.
2. PortalAuthorizationFilter admits classified read surfaces and named write handlers. The identity picker and explicit recovery have their own validation. Directory administration requires Training Operator.
3. ResourceCommands binds each existing simulator command to its operation plan. Existing and linked IDs are resolved in the database. Proposed resources use the applicable parent and provider type. No form field chooses an identity or a provider permission.
4. For simulated-user execution, a SQLite write transaction begins before resolution. The EF tracker is cleared. The authorization decision service rereads eligibility, tenant, membership, assignments, definitions and relationships on that connection. The SQLite writer reservation serializes changes from other profiles. Session currency is checked before execution and immediately before commit. The request never retries with old evidence.
5. Each required group needs a grant. An unknown or incomplete plan cannot execute. Only the command admitted in this boundary opens the request-scoped resource service guard. ResourceGroups, Networks, ComputeService and IAM methods enforce the guard. Entra mutations require the operator separately. The underlying stores remain trusted persistence components. Standalone programmatic fixtures run outside HTTP.
6. The existing resource services validate versions, confirmations, unique constraints, target compatibility and dependencies. The existing SaveChanges calls and nested IAM writes participate in the outer transaction. Successful commands commit their changes and events together. A preview/review call discards staged changes. A stale resource version requires a fresh form.

The operator uses the normal resource services, validation and antiforgery under its own session. No role ID supplies an operator bypass. Directory administration and local subscription setup remain operator-only. The 6.4A diagnostic decision remains an explanation. Only the execution path can authorize a write.

## Failure and audit behavior

A verified missing primary permission returns HTTP 403 with AuthorizationFailed. Missing independently evaluated linked permissions can return LinkedAuthorizationFailed. The compact failure page includes the action where available, a correlation ID and local recovery links. It omits linked asset names. Invalid target relationships return an invalid-request response. Inaccessible resource blades return 404. Unknown mappings and unresolved branches show an English simulator limitation. Existing resource validation remains in the originating blade. Form-generation rejection returns HTTP 400. A validation or concurrency conflict uses the existing resource service’s error path.

Pre-execution RBAC failures add a failed administrative event with the denied operation, scope, caller and correlation ID. That transaction contains no resource mutation. Successful management events include the simulated display name and stable Object ID in the existing Caller field. Operator commands record Training Operator. Existing historical rows retain their original attribution. A blocked GET, a disabled control and a simulation limitation do not imply a cloud Activity Log entry. Directory audit remains separate.

## Normal portal paths

- Home → All resources → resource → Overview, Tags, Activity log or Access control (IAM).
- Virtual machines → VM → Start, Restart, Stop, guest shutdown, Size or Delete.
- Network security groups → group → Inbound security rules or Subnets.
- Virtual networks → network → Address space, Subnets or Peerings.
- Resource groups → group → Delete resource group. Confirmation covers all children with one fixed-length revision marker for simulated identities.
- Resource → Access control (IAM) → Add → Add role assignment. Remove direct assignments in Role assignments. Use Check access → View my access for the active account.
- Resource group or subscription → Access control (IAM) → Roles or Add custom role.
- Account → Switch simulated identity or Return to Training Operator.

[Enforcement matrix](verification/part-06-04-b/ENFORCEMENT-MATRIX.md) · [Resource visibility](AZURE-RESOURCE-VISIBILITY.md) · [Practical exercises](labs/part-06-04-b-authorization-enforcement.md)
