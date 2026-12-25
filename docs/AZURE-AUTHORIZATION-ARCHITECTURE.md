# AzureScope authorization foundation

**Current behavior in Part 6.4B.** Simulated users execute verified commands under scoped RBAC checks. Earlier phase descriptions below document the historical preview implementation. See [execution and consistency](AZURE-AUTHORIZATION-ENFORCEMENT.md), [discovery](AZURE-RESOURCE-VISIBILITY.md) and the [current operation inventory](verification/part-06-04-b/ENFORCEMENT-MATRIX.md).

[ICurrentIdentityContext](../src/AzureScope.Simulation/TrainingIdentity.cs) supplies the current session identity. ITrainingIdentityService revalidates the directory Object ID and eligibility. The Web layer owns ticket storage, antiforgery and recovery. The simulation layer owns entitlement and requirement evaluation. The two layers make different decisions.

| Contract | Input and result |
|---|---|
| IAuthorizationRequirementResolver | Typed OperationRequest and tenant. Resolves trustworthy existing and proposed targets, one or more groups of required operations, unresolved dependencies and invalid input. |
| IAuthorizationDecisionService | Current identity and typed request. Returns aggregate entitlement, independent execution status, the requirement plan and evidence for each evaluated alternative. |
| IResourceVisibilityPlanner | Batch evaluates exact resource reads with one tenant assignment query, one directory expansion and bounded inventory reads. Returns candidates and reasons for future response filtering. |
| IamService.Check and Access.Evaluate | Existing definition and membership evaluation. Both built-in and current custom role records contribute under the same rules. |

Every requirement group must have a granted alternative for a composite grant. Known required permissions without a grant return NotGranted. Unknown operations, unsupported restrictions and unresolved composite dependencies return Indeterminate unless a known required permission already fails. Malformed or invalid scoped requests return InvalidRequest. Alternatives remain structured. Current verified workflows use conjunctions. The planner avoids substituting named roles as bypass conditions. It does not mutate resources. Existing data rows and authorization checks should be read in a consistent mutation boundary before future enforcement.

A proposed target has no stored ID. Its operation is evaluated at its canonical resource path with a trusted group or child parent as its authorization anchor. Existing sibling assignments never enter the read for a proposed resource. There is no generic caller-supplied ARM path. Child operations in the planner use an explicit existing VNet or validated proposal. The planner checks used dependencies in their own scope, including separate peering directions and NSG joins. Network or compute relationships never become inheritance edges.

Training Operator is reported separately without manufacturing an Azure grant. Eligible preview identities can receive Granted, NotGranted, Indeterminate or InvalidRequest. Execution remains PreviewOnly. IdentityUnavailable distinguishes account and session issues from missing role permission. A valid session and a current antiforgery token are necessary for legacy mutations. Entra mutations require the operator regardless of Azure entitlements.

[Composite matrix](verification/part-06-04-a/COMPOSITE-AUTHORIZATION-MATRIX.md) records verified and unresolved branches. [Application inventory](AZURE-RBAC-APPLICATION-OPERATION-MAP.md) covers current Razor handlers and dependencies. [Part 6.4B readiness](verification/part-06-04-a/PART-06-04-B-READINESS.md) identifies filters, backend integration and error behavior still required.

## Part 6.4A.1

The centralized authorization decision runs in one SQLite read snapshot with no EF tracking. It reads identity, resource relationships, role dependencies, group memberships and role assignments from a consistent database view. A concurrent revocation is visible to a new preview. The in-flight snapshot remains preview evidence and must never be carried into a mutation. The caller must revalidate facts in a future mutation transaction. IAM and resource list pages continue their existing read visibility behavior.

The explicit ARM template analysis flag adds a group-level deployment write requirement and an unresolved manifest check. Existing Compute Create persists a local deployment history record. No template submission takes place. OS disks or rules created inline are classified separately from app-issued disk or child-rule writes. The [remediation matrix](verification/part-06-04-a-01/COMPOSITE-AUTHORIZATION-MATRIX.md) records which linked provider requirements need additional evidence.
