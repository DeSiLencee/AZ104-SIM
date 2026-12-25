# Part 6.4 preparation

The custom definition and decision contracts are ready for review. Enforcement remains incomplete by design. The [endpoint and dependency map](../../AZURE-RBAC-APPLICATION-OPERATION-MAP.md) identifies mapped reads, mutations, compound requests and gaps.

1. Keep the trusted local training operator distinct from any future selected actor. Protect a deliberate operator recovery path when learner assignments are absent or misconfigured. Never infer an administrator from an arbitrary directory user.
2. Resolve a future actor by tenant and Object ID, validate account eligibility separately, and use IamService.Check for current evidence. Use IamService.Evaluate for a single operation. Do not carry an Access snapshot across requests or identity changes.
3. Resolve ApplicationOperations.Primary for supported page and command pairs. For deployment, association, peering, assignment and definition mutations collect every linked scope and required operation. A primary operation alone is insufficient. Verify proposed target scopes, child resources and collection filtering before enforcement.
4. Treat null mapping, InvalidRequest, Indeterminate, unresolved identity or role, an unsupported restriction and any missing required grant as unsafe. Fail closed for a future enforced actor. Recheck versions and dependencies within a consistent mutation boundary. Protect list, search, activity, details, downloads and embedded records against read leakage.
5. Add explicit integration tests for direct requests, cross-scope edits, revocation between reads and writes, user switching, stale browser tabs, recovery and safe denial. Keep Entra administration distinct from Azure RBAC.

No identity switching or request authorization gate is installed in this release.
