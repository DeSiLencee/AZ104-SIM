# Identity verification matrix

The case descriptions specify expected behavior. Observations below combine xUnit and browser automation. See [IdentitySessionTests](../../../tests/AzureScope.Tests/IdentitySessionTests.cs), [AuthorizationPreviewTests](../../../tests/AzureScope.Tests/AuthorizationPreviewTests.cs), [existing RBAC matrix](../part-06-03-b/PERMISSION-TEST-MATRIX.md) and the [browser run](VERIFICATION.md).

| Case | Expected | Observed | Evidence |
|---|---|---|---|
| 01 | Training Operator initialization. | PASS | IdentitySessionTests and browser 44–46, 65, 73, 79, 81–84 |
| 02 | Eligible member selection. | PASS | IdentityEligibilityAndLifecycleFollowObjectId |
| 03 | Eligible guest selection where supported. | PASS | IdentityEligibilityAndLifecycleFollowObjectId |
| 04 | Disabled user rejection. | PASS | IdentityEligibilityAndLifecycleFollowObjectId |
| 05 | Soft-deleted user rejection. | PASS | IdentityEligibilityAndLifecycleFollowObjectId |
| 06 | Permanently deleted user rejection. | PASS | IdentityEligibilityAndLifecycleFollowObjectId |
| 07 | Missing principal rejection. | PASS | IdentityEligibilityAndLifecycleFollowObjectId |
| 08 | Foreign-tenant principal rejection. | PASS | IdentityEligibilityAndLifecycleFollowObjectId |
| 09 | Security group selection rejection. | PASS | IdentityEligibilityAndLifecycleFollowObjectId |
| 10 | Active identity persistence during navigation. | PASS | Chrome identity workflow and isolated host checks |
| 11 | Browser refresh identity preservation. | PASS | Chrome identity workflow and isolated host checks |
| 12 | Independent session isolation. | PASS | Chrome identity workflow and isolated host checks |
| 13 | Same-session tab consistency. | PASS | Chrome identity workflow and isolated host checks |
| 14 | Explicit Training Operator recovery. | PASS | IdentitySessionTests and browser 44–46, 65, 73, 79, 81–84 |
| 15 | Recovery after account disable. | PASS | Chrome identity workflow and isolated host checks |
| 16 | Recovery after identity deletion. | PASS | Chrome identity workflow and isolated host checks |
| 17 | Recovery after session invalidation. | PASS | IdentitySessionTests and browser 44–46, 65, 73, 79, 81–84 |
| 18 | No silent operator escalation. | PASS | IdentitySessionTests and browser 44–46, 65, 73, 79, 81–84 |
| 19 | Antiforgery protection on switching. | PASS | IdentitySessionTests and browser 44–46, 65, 73, 79, 81–84 |
| 20 | Antiforgery protection on recovery. | PASS | IdentitySessionTests and browser 44–46, 65, 73, 79, 81–84 |
| 21 | Modified identity selection rejection. | PASS | IdentitySessionTests and browser 44–46, 65, 73, 79, 81–84 |
| 22 | Stale form submission after switching. | PASS | IdentitySessionTests and browser 44–46, 65, 73, 79, 81–84 |
| 23 | Stable identity after UPN modification. | PASS | IdentityEligibilityAndLifecycleFollowObjectId |
| 24 | Display name refresh. | PASS | IdentityEligibilityAndLifecycleFollowObjectId |
| 25 | Recreated identity isolation. | PASS | IdentityEligibilityAndLifecycleFollowObjectId |
| 26 | Functional View my access. | PASS | Chrome identity workflow and isolated host checks |
| 27 | Direct role discovery. | PASS | Existing IAM and RBAC matrices, ScopedHelpdesk, Chrome My access |
| 28 | Inherited role discovery. | PASS | Existing IAM and RBAC matrices, ScopedHelpdesk, Chrome My access |
| 29 | Nested group access. | PASS | Existing IAM and RBAC matrices, ScopedHelpdesk, Chrome My access |
| 30 | Dynamic membership recalculation. | PASS | Existing IAM and RBAC matrices, ScopedHelpdesk, Chrome My access |
| 31 | Custom role entitlement calculation. | PASS | Existing IAM and RBAC matrices, ScopedHelpdesk, Chrome My access |
| 32 | Role modification reflected during active sessions. | PASS | Chrome identity workflow and isolated host checks |
| 33 | Assignment removal reflected during active sessions. | PASS | Chrome identity workflow and isolated host checks |
| 34 | Disabled identity authorization handling. | PASS | AuthorizationPreviewTests and composite matrix |
| 35 | Unknown operation safe handling. | PASS | AuthorizationPreviewTests and composite matrix |
| 36 | Indeterminate authorization safe handling. | PASS | AuthorizationPreviewTests and composite matrix |
| 37 | Invalid scope rejection. | PASS | AuthorizationPreviewTests and composite matrix |
| 38 | Cross-tenant scope isolation. | PASS | AuthorizationPreviewTests and composite matrix |
| 39 | Proposed resource creation authorization. | PASS | AuthorizationPreviewTests and composite matrix |
| 40 | Existing sibling permission isolation. | PASS | AuthorizationPreviewTests and composite matrix |
| 41 | Composite operation with all requirements granted. | PASS | AuthorizationPreviewTests and composite matrix |
| 42 | Composite operation with one missing permission. | PASS | AuthorizationPreviewTests and composite matrix |
| 43 | Composite operation with an unsupported dependency. | PASS | AuthorizationPreviewTests and composite matrix |
| 44 | Existing VM and NIC scope separation. | PASS | AuthorizationPreviewTests and composite matrix |
| 45 | Network dependency authorization. | PASS | AuthorizationPreviewTests and composite matrix |
| 46 | Custom role assignable scope validation. | PASS | AuthorizationPreviewTests and composite matrix |
| 47 | Group ownership does not grant Azure access. | PASS | Existing IAM and RBAC matrices, ScopedHelpdesk, Chrome My access |
| 48 | Azure Owner does not grant directory administration. | PASS | Portal preview filter and blocked directory POST |
| 49 | Preview-mode resource mutation rejection. | PASS | IdentitySessionTests and browser 44–46, 65, 73, 79, 81–84 |
| 50 | Preview-mode directory mutation rejection. | PASS | IdentitySessionTests and browser 44–46, 65, 73, 79, 81–84 |
| 51 | Existing Training Operator workflows remain functional. | PASS | Baseline regressions, SQLite, prior catalog comparison and upgrade checks |
| 52 | Existing fourteen built-in roles remain immutable. | PASS | Baseline regressions, SQLite, prior catalog comparison and upgrade checks |
| 53 | Previous ninety evaluable operations remain available. | PASS | Baseline regressions, SQLite, prior catalog comparison and upgrade checks |
| 54 | Permission validation index remains separate. | PASS | Baseline regressions, SQLite, prior catalog comparison and upgrade checks |
| 55 | Database and transaction integrity. | PASS | Baseline regressions, SQLite, prior catalog comparison and upgrade checks |
| 56 | Application restart and safe recovery behavior. | PASS | Chrome identity workflow and isolated host checks |
| 57 | No unexpected external identity requests. | PASS | Chrome identity workflow and isolated host checks |
| 58 | Existing AS-01 and AS-02 protections remain intact. | PASS | Baseline regressions, SQLite, prior catalog comparison and upgrade checks |
