# Part 6.3B requirements and evidence

| Sections | Implementation | Evidence |
|---|---|---|
| 1–5 | Existing IAM, GroupService and Azure resource shell retained | [Sources](REFERENCES.md), [baseline and visual findings](VERIFICATION.md) |
| 6–8 | Hierarchy, Discover and Origin in Simulation/Iam/Evaluation.cs | Matrix 01–08, 22–23, 28 |
| 9 | Shared/_Iam.cshtml and iam.js scope, group, selection and CSV logic | Browser 27–33 and extended mixed POST and paging checks |
| 10–11 | IMembershipResolver, GroupService.SecurityMembershipFor, Access.Edges | Matrix 14–21, browser 7–15 and 35–49 |
| 12–16 | Permissions, Operation, Access.Evaluate and Decision | [Operations](../../AZURE-RBAC-OPERATIONS.md), matrix 01–13, 24–25, 30 |
| 17–19 | Shared/_CheckAccess.cshtml and right panes, disabled View my access, optional disclosure | Browser 34–44, [review sheets](visual-review/) |
| 20–21 | Fresh per-request evaluation and explicit unsupported outcomes | Matrix 17–21, 27–30, [boundaries](REMAINING-LIMITATIONS.md) |
| 22 | EvaluationTests.cs and existing IAM tests | [All 30 cases](PERMISSION-TEST-MATRIX.md) |
| 23–26 | tests/browser/rbac.mjs and run-regression.mjs, isolated directory and SQLite cases | [All 60 steps and regression evidence](VERIFICATION.md), [screenshots](screenshots/) |
| 27 | Fifteen exercises | [Labs](../../labs/part-06-03-b-rbac-inheritance.md) |
| 28–30 | Integration contracts and final verification | [Evaluation](../../AZURE-RBAC-EVALUATION.md), [readiness](PART-06-03-C-READINESS.md) |
