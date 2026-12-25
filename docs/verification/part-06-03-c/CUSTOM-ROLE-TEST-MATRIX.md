# Custom role matrix

The expected assertions below matched observed outcomes. Evidence names identify [domain tests](../../../tests/AzureScope.Tests/CustomRoleTests.cs), [browser checks](../../../tests/browser/custom.mjs) and earlier regression suites. Browser checks are automated separately from xUnit.

| Case | Expected behavior | Observed | Evidence |
|---|---|---|---|
| 01 | Create a custom role from scratch. | PASS | Chrome custom workflow |
| 02 | Create a custom role by cloning a built-in role. | PASS | CloneRoundTripAndImmutableIdentifiers |
| 03 | Clone an existing custom role. | PASS | CloneRoundTripAndImmutableIdentifiers |
| 04 | Verify independent source and clone identities. | PASS | CloneRoundTripAndImmutableIdentifiers |
| 05 | Verify built-in role immutability. | PASS | CloneRoundTripAndImmutableIdentifiers |
| 06 | Verify role name validation. | PASS | CloneRoundTripAndImmutableIdentifiers |
| 07 | Verify duplicate role name handling. | PASS | CloneRoundTripAndImmutableIdentifiers |
| 08 | Verify stable role definition GUID after editing. | PASS | CloneRoundTripAndImmutableIdentifiers |
| 09 | Verify multiple permission block preservation. | PASS | CustomManagementDataAndRuleFixtures and ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 10 | Verify graphical-to-JSON synchronization. | PASS | Chrome custom workflow |
| 11 | Verify JSON-to-graphical synchronization. | PASS | Chrome custom workflow |
| 12 | Verify valid JSON import. | PASS | Chrome custom workflow |
| 13 | Reject malformed JSON. | PASS | StrictPortalSchemaAndBoundedExpressions |
| 14 | Reject invalid JSON property types. | PASS | StrictPortalSchemaAndBoundedExpressions |
| 15 | Reject excessively large or deeply nested JSON. | PASS | StrictPortalSchemaAndBoundedExpressions |
| 16 | Reject modified immutable identifiers. | PASS | StrictPortalSchemaAndBoundedExpressions |
| 17 | Verify safe JSON export and import round-trip. | PASS | CloneRoundTripAndImmutableIdentifiers |
| 18 | Verify management permission additions. | PASS | CustomManagementDataAndRuleFixtures and ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 19 | Verify management permission exclusions. | PASS | CustomManagementDataAndRuleFixtures and ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 20 | Verify data permission additions and exclusions. | PASS | CustomManagementDataAndRuleFixtures and ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 21 | Verify wildcard preservation. | PASS | CustomManagementDataAndRuleFixtures and ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 22 | Verify unknown operation handling. | PASS | StrictPortalSchemaAndBoundedExpressions |
| 23 | Verify subscription assignable scope. | PASS | RoleMigrationPreservesPriorGrantsAndTenantBoundary |
| 24 | Verify resource group assignable scope. | PASS | ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 25 | Verify supported multiple assignable scopes. | PASS | ScopeValidationDeletionAndAtomicHistory |
| 26 | Reject assignments outside assignable scope. | PASS | ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 27 | Reject cross-tenant role relationships. | PASS | RoleMigrationPreservesPriorGrantsAndTenantBoundary |
| 28 | Reject malformed or colliding ARM scope identifiers. | PASS | ScopeValidationDeletionAndAtomicHistory |
| 29 | Verify direct custom role permission evaluation. | PASS | ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 30 | Verify inherited custom role permission evaluation. | PASS | ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 31 | Verify security group custom role assignments. | PASS | ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 32 | Verify nested group custom role assignments. | PASS | ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 33 | Verify dynamic group custom role assignments. | PASS | ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 34 | Verify built-in and custom permission aggregation. | PASS | ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 35 | Verify an independent grant overrides another role's exclusion. | PASS | ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 36 | Verify permission changes reflect existing assignments. | PASS | ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 37 | Verify active assignments prevent prohibited role deletion. | PASS | ScopedHelpdeskReevaluatesGroupAssignmentsAndProtectsDependencies |
| 38 | Verify valid deletion after assignment removal. | PASS | ScopeValidationDeletionAndAtomicHistory |
| 39 | Verify deletion dependencies involving unresolved principals. | PASS | ScopeValidationDeletionAndAtomicHistory |
| 40 | Verify stale editing session rejection. | PASS | CloneRoundTripAndImmutableIdentifiers |
| 41 | Verify transactional rollback. | PASS | ScopeValidationDeletionAndAtomicHistory |
| 42 | Verify restart persistence. | PASS | RoleMigrationPreservesPriorGrantsAndTenantBoundary |
| 43 | Verify Activity Log role definition operations. | PASS | ScopeValidationDeletionAndAtomicHistory |
| 44 | Verify existing built-in IAM workflows remain functional. | PASS | IAM 46 steps and RBAC 60 steps |
| 45 | Verify database upgrade and migration compatibility. | PASS | RoleMigrationPreservesPriorGrantsAndTenantBoundary |
| 46 | Verify unsupported custom role restrictions are never silently ignored. | PASS | StrictPortalSchemaAndBoundedExpressions |
| 47 | Verify application operation mapping for supported existing workflows. | PASS | ProviderOperationCoverage |
| 48 | Verify previously supported 43 provider operations remain available. | PASS | ProviderOperationCoverage |
