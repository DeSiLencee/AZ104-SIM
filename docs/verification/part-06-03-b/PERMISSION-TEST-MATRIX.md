# Permission matrix

[EvaluationTests.cs](../../../tests/AzureScope.Tests/EvaluationTests.cs) runs the assertions against the embedded catalog and disposable SQLite fixtures. The expected values below are the actual observed values in both configurations. The synthetic two-block fixture checks collection handling independently of the 14 single-block definitions.

| Case | Expected | Observed | Evidence |
|---|---|---|---|
| 01 | Read descendants, exclude writes and deletes | PASS · matched | ScopeAndPermissionMatrix |
| 02 | Resource writes and deletes granted, assignment writes and deletes excluded | PASS · matched | ScopeAndPermissionMatrix |
| 03 | Owner grants descendant management and assignment writes, no direct blob read | PASS · matched | ScopeAndPermissionMatrix + OperationFixturesPreservePlaneAndBlockBoundaries |
| 04 | Inherited Contributor still grants VM write | PASS · matched | ScopeAndPermissionMatrix |
| 05 | Direct Contributor adds VM write only, sibling VNet write remains unavailable | PASS · matched | ScopeAndPermissionMatrix |
| 06 | Production Contributor supplies no development read | PASS · matched | ScopeAndPermissionMatrix |
| 07 | VM deallocation granted, no NIC write, VNet read or parent group read | PASS · matched | ScopeAndPermissionMatrix |
| 08 | VNet write granted, VM read unavailable | PASS · matched | ScopeAndPermissionMatrix |
| 09 | User Access Administrator plus Reader grants assignment write and excludes VM write | PASS · matched | ScopeAndPermissionMatrix |
| 10 | Independent access administrator grant survives Contributor exclusion | PASS · matched | ScopeAndPermissionMatrix |
| 11 | Blob Data Reader reads blobs only in fixture | PASS · matched | OperationFixturesPreservePlaneAndBlockBoundaries |
| 12 | Blob Data Contributor reads, writes and deletes blobs without account write | PASS · matched | OperationFixturesPreservePlaneAndBlockBoundaries |
| 13 | Account Contributor does not grant blob read | PASS · matched | OperationFixturesPreservePlaneAndBlockBoundaries |
| 14 | Second group path survives first path removal | PASS · matched | TransitivePathsAndIndependentAssignments |
| 15 | Three security levels resolve one top assignment through a diamond | PASS · matched | TransitivePathsAndIndependentAssignments |
| 16 | Owner-only edge contributes no assignment | PASS · matched | TransitivePathsAndIndependentAssignments |
| 17 | Department change removes dynamic grant, rule edit, pause, resume and group lifecycle recalculate | PASS · matched | DynamicAndIdentityRecalculation |
| 18 | Disabled user keeps direct entitlement with Disabled state | PASS · matched | DynamicAndIdentityRecalculation |
| 19 | Deleted user remains unresolved and evaluation is invalid | PASS · matched | DynamicAndIdentityRecalculation |
| 20 | Restored original ID regains direct entitlement | PASS · matched | DynamicAndIdentityRecalculation |
| 21 | New ID using original name has no transferred entitlement | PASS · matched | DynamicAndIdentityRecalculation |
| 22 | Same names and prefix collisions remain separate | PASS · matched | ExactScopesAndRecreation |
| 23 | Secondary subscription isolated and foreign object rejected | PASS · matched | ExactScopesAndRecreation + BoundedDirectoryKeepsResultsStableAndRejectsForeignObjects |
| 24 | Unknown operation is indeterminate, wildcard input invalid | PASS · matched | ScopeAndPermissionMatrix |
| 25 | Second block can grant an action excluded within the first on both planes | PASS · matched | OperationFixturesPreservePlaneAndBlockBoundaries |
| 26 | Mixed local and inherited removal rejected atomically | PASS · matched | ScopeAndPermissionMatrix |
| 27 | Direct Reader remains after inherited Contributor removal | PASS · matched | TransitivePathsAndIndependentAssignments |
| 28 | Recreated target retains only ancestor Reader | PASS · matched | ExactScopesAndRecreation |
| 29 | Reopened context and restarted browser lose removed write and retain read | PASS · matched | TransitivePathsAndIndependentAssignments |
| 30 | Unsupported restriction is indeterminate even for Owner | PASS · matched | ScopeAndPermissionMatrix |
