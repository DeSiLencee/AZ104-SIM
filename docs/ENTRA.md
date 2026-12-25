# Microsoft Entra training directory

Use only fictional training data. This unofficial simulator stores profile fields locally in SQLite. CSV files remain wherever the browser saves them. No real directory, provider, mailbox, subscription or sign-in is contacted.

## Practice workflow

1. From Azure Home open **Microsoft Entra ID**, or search for **Azure Active Directory**. The catalog, favorites and recent services point to the Azure overview at `/services/entra`. Choose **Open Microsoft Entra admin center**. Home and Entra ID → Overview use the dedicated local layout. Properties lets you rename the directory.
2. Open **Entra ID → Users → All users → New user → Create new user**. Enter a local name such as `alex`, choose the training suffix, derive or set the nickname, and enter a fictional display name. Choose account status and the training change-at-next-sign-in flag. The disabled automatic password control represents a workflow step. No password exists.
3. In **Properties**, enter first and last names, job information, a manager, contact information and settings as needed. Usage location is an optional two-letter region code, separate from the address. The list comes from .NET region data and can vary by platform. Assignments are unavailable. Review the summary and choose **Create**.
4. In the user Overview, use **Edit properties** to change the UPN. The object ID and existing manager references remain stable. Disable and re-enable the account. **Reset password** records a timestamp and requires a simulated change at next sign-in. Inspect Properties and Audit logs.
5. Choose **New user → Invite external user** and use `consultant@example.com`. The preview message stays within the local form. Review and invite, then inspect the pending guest. The simulator-only redemption action changes local state. No invitation is delivered. Guest password reset and changes to external identity are unavailable.
6. Combine search and filters. Click column names to sort. **Manage view** remembers visible columns. The header checkbox selects the current page of up to 20. Paging and sorting preserve selection. Filtering clears excluded selections. Refresh reloads persisted records. **Download users** exports all matching rows with the supported columns, including columns hidden from the view. CSV fields are quoted, quotes doubled and formula-like values prefixed with an apostrophe.
7. Select users and choose **Delete user**. Confirm the identities, then visit **Deleted users**. Restore with the previous enabled state and object ID, or permanently delete with confirmation. Manager links removed on deletion stay removed. Audit logs retain IDs and activity without profile snapshots.

## Model and limits

The fourth migration adds DirectoryTenants, DirectoryUsers and DirectoryEvents to the existing database. The tenant profile shares the existing tenant key referenced by subscriptions. The original seed name remains the provisioning key. The editable display name is separate. Creation time uses the existing primary subscription timestamp as a local approximation. The initial and primary domains both use azurescopelab.onmicrosoft.com. No domain ownership or entitlement is implied. The profile represents a fictional Free license and active tenant. Fresh directories contain no users.

Core defines the objects and store contract. Infrastructure maps profile fields as JSON and maintains relational keys for tenant, manager and user. Simulation validates commands with an injected clock. Razor Pages share the existing Web host, session-independent navigation and antiforgery protection. Directory IDs are distinct from ARM identifiers. Directory changes never create ARM resources, permissions, deployments or Activity Log entries.

Member UPNs use the tenant suffix and a 1–64 character ASCII prefix with letters, digits or `' . - _ ! # ^ ~`, no terminal period and a total limit of 113. Active UPN uniqueness is case insensitive, including disabled accounts. A partial unique index backs the service check. Name and profile lengths, printable text, simple email and nickname checks are a supported subset. Guest invitations support simple addresses and the documented example pattern `consultant_example.com#EXT#@azurescopelab.onmicrosoft.com`. Complex addresses, collision suffix generation, identity matching across providers and directory synchronization are outside this simulation.

The manager picker permits enabled local users. A disabled manager can remain linked. New disabled manager assignments, deleted users, self-links and cycles are rejected locally. These are simulation safeguards. A tenant version serializes writes across relationships and user versions reject stale forms. Each write saves associated successful directory events in one EF transaction. A conflicting selection fails as a unit. Audit records have UTC time, activity, tenant, target and correlation IDs. The UI supplies a fixed training actor and success label. There is no failure telemetry or sign-in history.

Restore eligibility ends at the deletion instant plus 30 days UTC. List rendering and restore commands evaluate the clock. Expired records require explicit permanent deletion. No scheduler runs. Permanent deletion removes the profile row without offering secure disk erasure or deleting existing exports. Reusing a deleted UPN blocks restoration while that name is active.

The list loads local rows into the browser for filtering and paging. It targets small practice directories. Bulk imports, assignments, role enforcement, domain registration, real credentials, token behavior and external delivery are unavailable. See [official references](verification/part-06-01/REFERENCES.md) and [verification](verification/part-06-01/VERIFICATION.md).

## Part 6.1.1 audit and identity boundaries

The [ten exercises](labs/part-06-01-entra-users.md) use the supported controls. See the [verification matrix](verification/part-06-01/REQUIREMENTS-TRACEABILITY.md).

Open Entra ID → Monitoring & health → Audit logs for tenant-wide events. In a user Overview, select Audit logs for the matching target ID. All activities returns to the tenant list. Category and target kind derive from the IDs. Status and actor describe the sole successful local administrator workflow. Modified properties lists field names only. It can be empty for a no-change save. Older entries show Not recorded. Event IDs and correlations survive purge. A manager change targets the report. No event captures the manager's name or address.

The tenant is the directory boundary. A user is a directory object identified by its stable GUID within that boundary. Future groups would be distinct objects with membership edges. Future directory roles would describe directory administration. A subscription references a tenant and anchors Azure resource scopes. A future Azure RBAC role definition would describe resource actions, and a role assignment would bind a principal ID to a role at a scope. Effective permission would require separate evaluation of applicable assignments and scope inheritance. The training actor confers no access. Directory administration never implies subscription ownership.

The current user key can be referenced by future memberships or assignments after UPN changes. There is no shared polymorphic principal table, membership graph, role store, scope evaluator or authenticated actor. Future work must decide how to enforce tenant-scoped foreign keys across object types, cleanup and restoration semantics, and concurrent membership edits. The manager foreign key enforces existence only. Tenant and cycle checks run in the service. The single primary tenant lookup, tenant-wide write version and full-list reads target small training directories.

## Part 6.2

[Entra group management](ENTRA-GROUPS.md) now implements group objects, membership, ownership and a directory-only resolver. The user Overview → Groups link opens membership discovery and assigned group management. The earlier architectural notes describe the pre-group baseline. No role evaluation or service provisioning is implied.
