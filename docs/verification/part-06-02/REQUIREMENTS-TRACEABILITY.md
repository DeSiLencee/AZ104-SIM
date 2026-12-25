# Part 6.2 traceability

The [verification report](VERIFICATION.md) records the browser steps and environment. Paths below are relative to the solution. COMPLETE applies only to the supported local behavior.

| Sections | Status | Implementation and evidence |
|---|---|---|
| 1–3 baseline and references | COMPLETE | Previous 158 tests and eight workflows retained. [Official documentation and screenshot sources](REFERENCES.md). |
| 4 navigation | COMPLETE | Pages/Entra/_EntraLayout, Users/Detail, Index and Groups. Header search switches scope on group pages. Browser 1–2, 30, 35–36. |
| 5 persistence | COMPLETE | Core/Groups.cs, Infrastructure/GroupStore.cs, 20261222000300_DirectoryGroups. GroupTests covers prior directory upgrade, rollback and cross-tenant rejection. DirectoryTests continues to upgrade existing compute and network data. |
| 6 combinations | COMPLETE | GroupService.Create, GroupValidationTypesAndStableRename, DynamicProfilesPauseResumeAndUserLifecycle and browser 6, 10, 14–17. Four supported combinations. |
| 7 list | COMPLETE | Groups/_List, shared entra.js sorting, filtering, column preferences, paging and escaped CSV. Browser search, selection and deletion. Existing Entra regression covers the shared paging and CSV escaping. |
| 8–9 create and properties | COMPLETE | Groups/Index and _Picker, GroupService.Create and Change. Unique alias, duplicate display names, grouped initial writes, rename and revision tests. |
| 9 conversion | DEFERRED | No conversion or change-membership-type event. A conversion would need a verified policy for replacing existing relationships. |
| 10–12 members, owners, nesting | COMPLETE | _Links, _Parents, GroupDirectory, IMembershipResolver. Browser 7–15, 27, 30 and 34. AssignedOwnersNestingAndCycleChecks covers add, remove, explicit ownership and indirect cycles. |
| 13–15 rules | COMPLETE | MembershipRule, _Rule, groups.js. [Exact grammar](../../ENTRA-GROUPS.md). RulePrecedenceTypesAndBounds, paused snapshots, synchronous reevaluation and browser 16–29. |
| 16 user integration | COMPLETE | Stable GUID edges, disabled account behavior, soft-delete visibility, restore and cascading purge. Browser 25–30 and existing user workflow. |
| 17 group lifecycle | COMPLETE | GroupService.Lifecycle. Browser 31–34 restores both types. RetentionConflictAndPurge checks conflict, deadline, purge and rejected restore. |
| 18 events | COMPLETE | GroupService.Audit and DirectoryEvent.IsGroup. Group-specific Audit logs, correlation and category assertions. No unsupported operation emits an event. |
| 19–21 engineering and regression | COMPLETE | GroupTests, PortalTests, BindingTests, tests/browser/groups.mjs and run-regression.mjs. [Run evidence](results.txt). |
| 22 visual fidelity | PARTIAL | [Rendered screens](screenshots/). Official examples vary by portal version. Owner approval outstanding. |
| 23–24 practice and documentation | COMPLETE | [Ten labs](../../labs/part-06-02-entra-groups.md), [guide](../../ENTRA-GROUPS.md), verification and reference notes. |
| 25–26 boundaries | DOCUMENTED SIMULATION LIMITATION | Local-only, no directory roles, RBAC enforcement, application provisioning, device directory, MFA or external identity provider. |
