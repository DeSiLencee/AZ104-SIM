# Part 6.4A traceability

| Sections | Implementation | Evidence |
|---|---|---|
| 1–6 | Existing IAM and portal shell, official reference review, prior evaluator reused | [References](REFERENCES.md), [verification](VERIFICATION.md) |
| 7–14 | TrainingIdentityService, IdentitySessionMiddleware, IdentityGeneration, account surfaces and local recovery | [Identity tests](IDENTITY-TEST-MATRIX.md) |
| 15–16 | Shared/_CheckAccess, current server identity, diagnostics and AuthorizationPreview | Browser View my access steps and screenshots |
| 17–24 | AuthorizationDecisionService, RequirementResolver, ResourceVisibilityPlanner and provider catalog | [Composite matrix](COMPOSITE-AUTHORIZATION-MATRIX.md), [operation map](../../AZURE-RBAC-APPLICATION-OPERATION-MAP.md) |
| 25–27 | Global preview filter, directory separation, lifecycle revalidation and local log metadata | Authenticated form-generation and blocked-request tests, no external authentication |
| 28–32 | Disposable xUnit, Chrome and SQLite verification | [Identity matrix](IDENTITY-TEST-MATRIX.md), [90 browser steps](VERIFICATION.md), [visual review](visual-review/) |
| 33–36 | [Labs](../../labs/part-06-04-a-identity-and-authorization.md), [readiness](PART-06-04-B-READINESS.md) | [Architecture](../../AZURE-AUTHORIZATION-ARCHITECTURE.md), [limitations](REMAINING-LIMITATIONS.md) |
