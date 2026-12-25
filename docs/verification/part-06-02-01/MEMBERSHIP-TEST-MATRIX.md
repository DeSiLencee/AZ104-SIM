# Membership test matrix

All cases below passed. Test sources are GroupTests.cs, MembershipIntegrityTests.cs and tests/browser/groups.mjs. The latter extends the existing workflow inside the mixed topology.

| Scenario | Assertions and evidence |
|---|---|
| A chain | AssignedOwnersNestingAndCycleChecks checks a user in A → B → C. DiamondSurvivesRemovalAndIntermediateDeletionWithoutDuplicates also checks direct and expanded parents of A. |
| B parallel paths | Diamond test removes the direct path while the indirect path survives. Browser adds Alex directly and via SG-IT-Admins, verifies one occurrence and tests both removal directions. |
| C direct cycle | Diamond test rejects A containing B when B contains A. Browser checks the cycle message. |
| D indirect cycle | A containing C is rejected even with a retained deleted intermediate edge. |
| E dynamic child | DynamicChildTracksLifecycleAndPausedSnapshotAcrossRestart checks department, enabled status, deletion, restoration, purge and paused reopening. Browser checks the parent's All members as Linda changes departments. |
| F unlink | Diamond test removes A from B and checks membership in an unrelated group. Browser removes the direct user edge and rechecks the remaining route. |
| G intermediate deletion | Diamond test hides B, restores the path and checks cascade after permanent purge. Browser restores a nested security group without losing a parallel direct user path. |
| Compatibility | Assigned security parents accept assigned or dynamic security children. GroupValidationTypesAndStableRename and PrincipalClassificationIsIndependentOfMembershipAndOwnership reject every Microsoft 365 nesting direction. DynamicProfilesPauseResumeAndUserLifecycle rejects manual changes. |
| Identity | Guest membership, disabled users, user and group rename, independent ownership, deleted roots, foreign root, mismatch, eligibility and missing IDs are covered by GroupTests and principal classification. |
| Conversion | ConversionReplacesManualMembersAndFreezesResult runs on both types. Unconfirmed and invalid changes fail. Object IDs, owners and resulting members survive reopening. ConversionRollbackPreservesOwnerNestedLinkAndRuleState injects a SQLite failure. |
| Parser | RuleMappingsListsAndComplexity plus RulePrecedenceTypesAndBounds and dynamic lifecycle tests cover all six representative expressions, all 17 fields, comparison operators, negation, Boolean and null types, malformed lists, unknown fields and length, depth and token limits. |
| Recovery | RetentionConflictAndPurge checks day 29, day 30, nickname collisions, purge and retained events. |
| Azure preservation | The existing restart callback verifies compute dependencies, addressing and peerings. The extended browser run reopens the original VNet and VM after conversion. |
