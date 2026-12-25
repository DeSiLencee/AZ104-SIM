# Part 6.3A requirements and evidence

Paths are relative to the repository root. [Verification](VERIFICATION.md) records all 46 actions and visual findings.

| Sections | Implementation or decision | Evidence |
|---|---|---|
| 1–4 | Existing .NET 10 shell, local identities, Azure management plane and reference review | [References](REFERENCES.md), [comparison](VERIFICATION.md) |
| 5–6 | SubscriptionDetail, GroupDetail, Network and Compute use Shared/_ResourceBlade and _Iam | Steps 19, 25, 29, 31, 33 |
| 7–8 | Simulation/Iam/Catalog.cs and roles.json, Shared/_Roles and _RolePane | [Catalog](../../AZURE-RBAC-ROLE-CATALOG.md), IamTests, steps 20–22 |
| 9–10 | Core/Management/Iam.cs, Infrastructure/AssignmentStore.cs and RoleAssignments migration | IamTests scope, version and migration cases |
| 11 | IamService.Candidates and IMembershipResolver.Resolve | IamTests and steps 3–12, 40–45 |
| 12–15 | Pages/Iam.cshtml and server handlers, wwwroot/js/iam.js | Steps 23–37, transaction and duplicate tests |
| 16–17 | Shared/_Iam.cshtml, local filtering, CSV, versioned removal | Steps 24–39. CSV, pagination and multi-remove lack separate browser assertions. |
| 18 | Identity resolution and target foreign keys | IamTests lifecycle and recreation cases, steps 40–45 |
| 19 | IamService.Commit and ActivityLog operation filters | Step 42, event counts, trigger rollback |
| 20–21 | Existing loopback rules, antiforgery, tenant checks, local snapshot | PortalTests, IamTests, browser request guards and dependency scan |
| 22–23 | tests/browser/iam.mjs and run-regression.mjs | [Screenshots](screenshots/), [review sheets](visual-review/) |
| 24 | Twelve practical exercises | [Labs](../../labs/part-06-03-a-azure-iam.md) |
| 25–27 | Builds, tests, isolated host and report | [IAM](../../AZURE-IAM.md), [limitations](REMAINING-LIMITATIONS.md), [readiness](PART-06-03-B-READINESS.md) |
