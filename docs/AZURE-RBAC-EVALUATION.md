# AzureScope role entitlement evaluation

**Current behavior in Part 6.4B.** Simulated users execute verified commands under scoped RBAC checks. Earlier phase descriptions below document the historical preview implementation. See [execution and consistency](AZURE-AUTHORIZATION-ENFORCEMENT.md), [discovery](AZURE-RESOURCE-VISIBILITY.md) and the [current operation inventory](verification/part-06-04-b/ENFORCEMENT-MATRIX.md).

This offline calculation answers which stored, unconditional assignments grant one supported operation to a selected directory object at one resource. It does not change the operator or gate resource commands. [Reference notes](verification/part-06-03-b/REFERENCES.md) and [test cases](verification/part-06-03-b/PERMISSION-TEST-MATRIX.md) describe the evidence.

## Resolution sequence

1. Call IamService.Hierarchy with the local target GUID. Scope reads the subscription, resource group or standalone network/compute resource. The result runs from target to root, with at most three entries. Every resource has its own owning group. ArmResourceId.Parse must agree with the trusted parent at every step. Ignore case when comparing complete ARM paths. Reject deleted targets, invalid parents, cycles and mismatched subscriptions or tenants. A NIC attached to a VM remains a sibling.
2. Discover reads exact direct rows once per scope. Origin retains the original row, source and evaluated target. Only a different scope ID marks inheritance. The role definition is resolved by GUID. No inherited copy is stored. Removal still validates versions and IDs against the direct set at the posted scope before writing anything.
3. Check resolves the selected principal using IMembershipResolver.Resolve. SecurityMembershipFor shares the same traversal as SecurityGroupsFor and returns a distinct group ID set with direct membership edges. GroupsForUser also includes Microsoft 365 groups and is inappropriate for expanding RBAC grants. The existing directory traversal excludes owners, deleted objects and inactive group links. It evaluates dynamic rules or uses paused snapshots restricted to current users. Edge pairs retain independent routes to one parent without repeating its assignment. The list of all memberships in diagnostics can include groups supplying no grant.
4. Check filters origins once by selected Object ID and eligible group IDs. The same assignment can be inherited and supplied by a group. A disabled account retains entitlement and a Disabled state. Deleted principals cannot be checked. Their source rows remain visible for cleanup. Reusing a name has no effect.
5. Call Access.Evaluate repeatedly on the same request result, or IamService.Evaluate for a single operation. No operation query goes to the database. Reopen Check access after changes. There is no background recalculation, persistent effective permission table or shared cache. Real Azure token and propagation delays may differ.

## Permission matching

The catalog accepts only verified operation IDs. Operation.AppliesTo compares provider and resource type or recognizes the role assignment extension at a supported scope. An unknown well-formed ID is Indeterminate, even for Owner. Never grant from an arbitrary wildcard submitted as an operation.

Permissions.Inspect accepts an array of Azure permission blocks and one typed Operation. For management, match Actions and subtract NotActions within each block. For data, use DataActions and NotDataActions. The anchored case-insensitive matcher treats only a star as a wildcard, permits it across slash segments and limits pattern and operation length to 512 characters. It uses no dynamic regular expressions. The modeled character set covers the local snapshot. Each Match records the block index, first positive match and first matching exclusion. A positive unexcluded match in any block of any applicable assignment suffices. No role ordering or most-specific precedence applies. Multiple-block behavior is tested with an isolated fixture. The current role snapshot uses one block per definition.

An exclusion never subtracts a different grant. For example Contributor excludes authorization writes, while User Access Administrator can independently grant them. The Owner management wildcard supplies no direct blob DataActions. Storage account key retrieval can have separate indirect implications outside this model. The [operation catalog](AZURE-RBAC-OPERATIONS.md) distinguishes metrics management reads and data writes. No data service or key retrieval is simulated.

## Integration contract

The entry points are in [Evaluation.cs](../src/AzureScope.Simulation/Iam/Evaluation.cs). Pass local GUIDs and a concrete operation to the injected service.

```csharp
var access = await iam.Check(resourceId, principalId);
var decision = access.Evaluate("Microsoft.Compute/virtualMachines/write");
```

Decision carries target and principal IDs, principal state, outcome, operation, evidence and a limitation. Each evidence entry contains the source row and scopes, principal relationship and pattern matches. Access.Edges holds the membership graph. Keep the Access instance within one read request. Concurrent edits may require a fresh evaluation. The reads are not a transactional enforcement boundary.

| Result | Interpretation |
|---|---|
| Granted | A supported positive grant survived its own exclusions. |
| Not granted | No supported grant supplies the operation in this local model. |
| Indeterminate | Unknown operation, unresolved role, or a caller signals an unsupported restriction. |
| Invalid request | Unavailable principal or resource, malformed input or incompatible target. |

No deny or condition store exists. The optional unsupportedRestriction flag must be supplied when an external dependency is known. Absent such input the engine evaluates only local role entitlement. Future enforcement must reject unresolved decisions and check actor, account, context and all required operations separately. See [extension points](verification/part-06-03-b/PART-06-03-C-READINESS.md).

## Custom definitions

IamService.Definitions joins immutable built-ins with current-tenant definitions from IAssignmentStore.Definitions. Origin.Role is populated at discovery by GUID only when the definition covers the original assignment scope. Missing or inapplicable definitions result in Indeterminate for an affected decision. New reads see changed permissions. Neither membership nor inherited assignment copies are persisted. The same Permissions.Inspect implementation evaluates both types. Multiple blocks are now also exercised through persisted custom JSON.

Role definition operations are evaluated at subscription context and tag operations at supported targets. A catalog entry for a nested operation does not establish a child IAM target. The [application map](AZURE-RBAC-APPLICATION-OPERATION-MAP.md) distinguishes whole workflows from atomic operations. An expression accepted for preservation outside the 90 operations still gives Indeterminate when requested directly. Unsupported restrictions remain explicit. See [custom role design](AZURE-CUSTOM-ROLES.md).

## Active identity in Part 6.4A

View my access reuses Check access with the current server-side directory Object ID. The centralized authorization preview analyzes typed resource requirements using the same evaluator and returns separate execution status. [Authorization architecture](AZURE-AUTHORIZATION-ARCHITECTURE.md) explains proposed scopes, dependency requirements and future-facing visibility evidence.
