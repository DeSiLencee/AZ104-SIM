# Resource-management foundation

Part 3 persists a fictional tenant, its training subscriptions and subscription-owned resource groups. Microsoft Entra tenants are not resource-group resources. A resource group's location is the location of its metadata; future contained resources will not inherit it as a deployment constraint.

- Core contains typed identity, hierarchy, tag, management event, recent and deployment records and the management store contract.
- Simulation validates and orchestrates group writes, empty-group deletion and event recording.
- Infrastructure applies the additive `202612170001_ResourceManagement` SQLite migration and seeds a tenant and primary subscription idempotently. Existing tables are untouched. The migration intentionally refuses a destructive downgrade.
- Web binds only form-specific data and uses Razor Pages antiforgery checks on POST. List and detail routes remain local.

The schema has foreign keys for tenant/subscription/group ownership and dependent records. A unique (subscription ID, invariant uppercase name) index enforces case-insensitive group uniqueness without SQLite NOCASE. Group edits and deletion use an optimistic GUID concurrency token. Successful domain changes and their activity records commit together. Historical activity has no cascading foreign key to deleted groups.

**Future typed resources:** Add their typed entities and migrations rather than putting arbitrary JSON into a generic resource table. In Part 4, a virtual network should retain its own region, provider/type and ARM identity; create its restrictive group dependency in the same transaction as the VNet, then register a typed list/search projection. Resource groups and subscriptions are not regular rows in the current All resources view. Deleting a group with a dependency is deliberately blocked; a future cascade needs its own dependency checks, ordering and confirmation.

Template deployments have storage types for scope, state, timestamp, operations, correlation and errors. There is no template runner. Direct management requests do not generate deployment rows.
