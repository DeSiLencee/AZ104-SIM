# Part 6.1.1 requirement traceability

Reviewed 2026-12-22. This supplements the [Part 6.1 baseline](VERIFICATION.md). Status applies to the local scope. COMPLETE means demonstrated in the specified evidence. PARTIAL means an identified subset is verified. UNVERIFIED identifies evidence gaps. DOCUMENTED SIMULATION LIMITATION identifies deliberate local behavior. DEFERRED identifies future scope. No known in-scope requirement was classified BROKEN or MISSING after correction.

## Evidence map

| Requirement | Status | Evidence |
|---|---|---|
| Existing host, separate portal family, navigation and local data | COMPLETE | Pages/Entra/_ViewStart and _EntraLayout select local Entra assets. Azure uses Shared/_Layout and only the small copy helper on its Entra overview. PortalTests and browser steps 1–6, 42–43. |
| Tenant association, counts and rename | COMPLETE | DirectoryStore.Initialize, DirectoryTests restart and upgrade cases, browser tenant rename and refresh. |
| Member creation, profile, manager, UPN, account lifecycle | COMPLETE | DirectoryService.Save and Apply, DirectoryTests, browser steps 7–24. |
| Guest invitation and external restrictions | COMPLETE | Guest identity, duplicate invitation, redemption and reset tests. Browser steps 25–27 and 40. |
| Search, combined filters, columns, sort, pagination, multi-select, CSV | COMPLETE | tests/browser/entra.mjs checks filtering, safe quoted formula-like department, persistence, two pages and selection. Paging fixtures use local test POSTs after step 43. |
| Delete, restore, purge, expiry and conflicting identifiers | COMPLETE | RestorationConflictsExpiryAndPurge and browser steps 28–35. |
| Directory events, property names, correlations, user discovery | COMPLETE | AuditContainsChangedNamesWithoutProfileValues, FailedAuditWriteRollsBackUserAndTenantVersion, Audit.cshtml and browser user-specific and global checks for all 13 requested actions. |
| Schema, upgrade, preservation and restart | COMPLETE | UpgradeFromComputeKeepsSubscriptionAndResourceHistory, DirectoryTests, mixed.mjs with run-regression.mjs restart and integrity assertions. |
| Negative validation and security boundaries | COMPLETE | DirectoryTests, PortalTests.DirectoryWritesRequireAntiforgeryAndFormsExcludeCredentials, BindingTests, eight browser workflows and NuGet output. |
| Azure regression, AS-01 and AS-02 | COMPLETE | Mixed live peerings and group deletion, independent group preservation, networking, compute, deployment and Activity log. Portal smoke, controls and service navigation cover Home, favorites, global search, sidebar and theme. BindingTests retains loopback rejection coverage. |
| Desktop rendering | COMPLETE | Browser viewport checks at 1366 × 768, 1920 × 1080 and 2560 × 1440. [Contact sheets](visual-review/) and comparison below. |
| Microsoft visual fidelity | PARTIAL | [References](REFERENCES.md) and comparison below. Exact native dialogs and some pane layouts remain UNVERIFIED. |
| Simulated behavior | DOCUMENTED SIMULATION LIMITATION | One fictional directory, no sign-in, email, credentials, real licenses, automatic purge or failure telemetry. [Guide and architecture](../../ENTRA.md). |
| Training | COMPLETE | [Ten labs](../../labs/part-06-01-entra-users.md) checked against implemented controls and workflow evidence. They are not ten independent automated runs. |
| Groups, licensing, directory roles, Azure IAM and policy enforcement | DEFERRED | No permissions inferred from the training actor. Future key, scoping and membership considerations in the guide. |
| Windows rendering and owner acceptance | UNVERIFIED | Local run on macOS. No owner approval inferred for this or earlier phases. |

## Database and validation

The unchanged **20261222000100_Directory** migration adds DirectoryTenants, DirectoryUsers and DirectoryEvents. It references Tenants. Initialization reads Subscriptions to reuse the primary tenant. The new **20261222000200_DirectoryAudit** adds only nullable ModifiedProperties to DirectoryEvents. Existing events need no backfill. Category, target type, fixed actor and successful result are derived. Names of changed fields are stored without their values. Application time uses UTC and the restore test advances only an injected clock.

The upgrade test starts at **20261218000200_Compute** and creates both subscriptions, a resource group, a VNet and subnet, an NSG, VM, managed disk, NIC and public IP. It compares subscription and group identifiers, group ARM ID, network and compute IDs and ARM paths, and existing management event IDs after migration and a user write. Other tests reopen the database, reject another tenant's target and manager, reject invalid or missing names, malformed profiles and wrong suffixes, and enforce active tenant-scoped SQLite NOCASE uniqueness for the supported ASCII names. Overlapping contexts exercise stale edits and competing inserts. A forced SQLite audit insert failure verifies rollback of the user, event and tenant revision. No previously released migration was edited.

A user version and tenant revision guard writes. Tenant, manager and event foreign keys protect existing parents. Manager cycles and cross-tenant relationships are rejected by the service. The event target is deliberately independent of the user row to retain history after purge. Guest addresses are immutable. Conflicting, expired, purged and missing targets fail without successful events. The model and rendering checks cover credential exclusion. No runtime network client, authentication or authorization behavior was introduced.

## Browser evidence

The existing Entra module runs inside the mixed topology before cleanup, in its own browser context. The restart callback checks VM state, attached storage, addressing, subnets and peering state. The browser returns to Azure before the existing group deletion workflow continues. See [recorded results and fictional IDs](results-06-01-01.txt). All 43 steps passed. There were no failed, unsupported or unverified steps in this sequence.

| Steps | Observed result |
|---|---|
| 1–6 | Home → Microsoft Entra ID → Open Microsoft Entra admin center → Overview. Tenant ID read from Copy metadata. Opened All users. |
| 7–11 | Created Alex Morgan with IT, System Administrator and United States through Basics, Properties, Assignments and Review + create. |
| 12–18 | Opened Alex from the list, read Object ID, changed title to Cloud Administrator, changed department to a formula-like CSV test string and UPN prefix to renamed. ID unchanged. |
| 19–24 | Created Blair Taylor with Alex as manager. Followed the manager link. Disabled Alex, filtered Disabled, enabled Alex and checked reset time. |
| 25–27 | Invited consultant@example.com, checked Guest and Pending acceptance, blocked guest reset, simulated acceptance. Blair manages this guest. |
| 28–32 | Deleted Alex and a temporary member together, verified Alex absent, restored both from Deleted users and matched Alex's ID. |
| 33–36 | Deleted Temporary Example again and permanently removed that object. Deleted users empty. Verified user-specific target isolation and tenant-wide audit actions. |
| 37–41 | Restarted the isolated host. Verified tenant GUID, restored Alex GUID, enabled status, edited title and the guest's persisted link to Blair's original ID. Deletion had cleared Blair's link to Alex as designed. |
| 42–43 | Returned through Azure portal, searched for vnet-audit-prod and win51221 and opened Essentials and Running state. |

## Visual review

- [Navigation](visual-review/01-navigation.jpg) and [profile](visual-review/03-profile.jpg) are Partially verified. The updated Entra ID menu takes precedence over the older Identity image. Header, search, secondary rail, table, tabs and commands follow the published hierarchy. Shortcuts, typography fallback, custom icons, profile summary and supported columns differ. No fabricated charts or live metrics.
- [Wizards](visual-review/02-wizards.jpg) have the Basics label sequence and tab order Verified against official reference. Member labels sit beside controls and guest labels above them. The account and nickname defaults, optional location, change flag and unavailable assignments reflect the local scope. Exact secondary field spacing and property picker interactions are Partially verified.
- [Lifecycle](visual-review/04-lifecycle.jpg) is Partially verified. The published audit view shows Directory, Service, Category and Activity. Local filters use standard selects, times are UTC and the supported table scrolls horizontally. Exact native restore, deletion and reset dialog styling remains Unverified. Training redemption is local only.
- [Desktop comparison](visual-review/05-desktop.jpg) shows Users, Properties and Audit at both larger resolutions. The first four sheets reuse existing 1366 captures where unchanged, so sample names differ. The full-page width check excludes scrollable tables. No exact equivalence or approval is claimed.
