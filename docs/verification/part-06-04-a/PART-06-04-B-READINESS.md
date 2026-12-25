# Part 6.4B readiness

The active identity, permission evidence and preview mutation boundary are ready for owner review. The [entry-point inventory](../../AZURE-RBAC-APPLICATION-OPERATION-MAP.md) lists current reads, unsafe handlers, backend services and bypass-resistant checks. The [composite matrix](COMPOSITE-AUTHORIZATION-MATRIX.md) records which operations can advance and which dependencies still need verification.

1. Preserve the explicit local operator recovery endpoint with current-generation antiforgery. Keep separate Azure resource and Entra directory policies.
2. Apply server-side checks to atomic compute and network mutations using the exact trusted target and current directory identity. Keep the blanket preview gate for every branch without a verified mapping. Return an ordinary validation error for a malformed target and a permission error for a known missing requirement. Surface unresolved mappings separately. Treat unknown or indeterminate outcomes as unsafe.
3. Filter inventory and all related read outputs. Use the batch visibility planner for row-level resource reads. Resolve collection authorization and details independently. Include embedded search JSON, Recent, Favorites, dropdowns, exports, deployment history, Activity Log and previews. Validate all direct URLs and never rely on filtered links as authority.
4. Enforce linked changes only after verifying requirements per branch and taking a consistent mutation snapshot. Recheck tenant, resource version, provider operations, role and membership revisions. VM deployment and cascade deletion remain incomplete in the matrix. Custom role edits must protect original and proposed scopes and their dependencies.
5. Keep Entra writes operator-only until a real local directory-role evaluator is available. Add regression tests for stale forms, revocation across requests, multi-tab switch during submissions, unsupported dependencies and operator recovery.

The operation-specific gate and read filters are pending. Successful preview decisions cannot be used as authorization credentials.
