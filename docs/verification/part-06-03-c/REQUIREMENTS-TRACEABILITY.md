# Part 6.3C traceability

| Sections | Implementation | Evidence |
|---|---|---|
| 1–5 | Existing .NET 10 solution, identity resolver, IAM shell and evaluation inspected | [Baseline](VERIFICATION.md), [references](REFERENCES.md) |
| 6–7 | Core CustomRole, migration 20261223000200_CustomRoles, AssignmentStore, RoleDefinition, IamService.Definitions | Matrix 01–09, 27, 40–45 |
| 8–11 | Shared/_Roles, _RolePane, _Iam and CustomRoles Razor page | Browser 14–21, 37–38, 64–68 |
| 12–17 | Permission and exclusion panes, ApplicationOperations, operations.json, verified-expressions.txt | Matrix 18–22, 47–48, [mapping](../../AZURE-RBAC-APPLICATION-OPERATION-MAP.md) |
| 18 | Choices, Visible, Available and CustomRole.Covers | Matrix 23–28 and browser 28–30, 53–56 |
| 19–22 | PortalRole, custom-roles.js, server parse and validation, transactional save | Matrix 09–17, browser 31–37, 64–66 |
| 23–27 | Versioned edit, dependencies, definition events, assignment creation and shared evaluator | Matrix 29–43, browser 39–52, 57–80 |
| 28–30 | Eight fixtures, automated assertions and browser controls | [48 cases](CUSTOM-ROLE-TEST-MATRIX.md), [80 steps](VERIFICATION.md) |
| 31–32 | PortalTests, bounded import, local browser guards and screenshot inspection | [Verification](VERIFICATION.md), [sheets](visual-review/) |
| 33–34 | [18 labs](../../labs/part-06-03-c-custom-roles.md), [custom roles](../../AZURE-CUSTOM-ROLES.md), [readiness](PART-06-04-READINESS.md) | [Limitations](REMAINING-LIMITATIONS.md) |
| 35–37 | Debug, Release, previous workflows and isolated SQLite checks | [Final report](VERIFICATION.md) |
