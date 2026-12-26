# Static checkpoints

A — Partial. StoragePolicy.cs, ComputeService.cs and ResourceCommands.cs add SecondaryRead and the Redundancy write path. Existing account Settings JSON and Version suffice. Tests deferred to E. Next add account-owned collections with a composite parent key before exposing uploads.

B — Infrastructure/StorageContent.cs adds bounded binary ingestion only. No persistence or tests yet. Next map immutable SQLite BLOB rows with account ownership, aggregate quota and reference-safe deletion. No upload route until enforced.

C — Secondary read configuration only (A). No replica or recovery records, tests or schema additions. Next persist last sync and recovery history before modeling failover.
D — ResourceCommands.cs requires account write for the new branch. Existing firewall preserved. No new schema or tests. Next exercise denied writes and introduce object-scoped data checks before content access.
E — Compute.cshtml.cs and Shared/_Storage.cshtml expose Redundancy. StorageReplicationTests.cs adds SecondaryReadRoundTrip, LocalCopiesRejectSecondaryRead and BinaryUploadBoundary (five cases). No migration. Next verify Razor binding, persisted reload and denied POST in isolated fixtures, then implement B persistence.

W1 · Added StorageData.cs, StorageDataMapping and additive migration 20261227000100. Immutable bounded payloads share the database commit with collection-local references. Historical migration fixtures and writer checks follow in W8. Next connect collection and object operations.
W2 · StorageObjects and StorageNames implement private payload lookup, scoped listing queries, bounded writes, checked replacements and aggregate rollback within a writer transaction. W8 fixtures pending. Next wire file directories and share quotas to the same commands.
W3 · StorageObjects now checks immediate parent paths, case-normalized file identities, nonempty directory deletion, and live share consumption. SMB standard pay-as-you-go subset. Next bind HTTP access to current identity and canonical operations.
W4 · StorageAccess, StorageBrowser, identity filter, DI and account navigation now resolve account and collection, enforce separate management and data actions, require an existing session and recheck inside the writer transaction. Added three official roles. Direct child grants remain open. Next wire history, protected-save retry and recovery.
W5 · StorageBrowser now exposes scoped historical views, snapshot downloads, conflict-safe restoration and collection recovery. ComputeModel restores safe editable proposals only after a valid form and current resource version. No point-in-time reconstruction. Next implement lifecycle preview.
W6 · StoragePolicies and its Razor page implement current block blob prefix/age rules, manual preview, row-specific confirmed execution and online/archive restrictions. Historical rule targets and tag matching remain. W8 covers preview filtering. Next guard replication dependencies.
W7 · Source and destination policies, prerequisites, independent account authorization, destination write guard, dependency checks and relationship removal implemented. Secondary reads preserved. Delivery of changes, conversion and failover lack a replica journal. Next add isolated content, HTTP, migration and policy fixtures.
W8 · Added isolated SQLite and HTTP regression fixtures in StorageDataTests and EnforcementTests. Updated catalog/migration expectations. Static integration review connected service/collection IAM, shared blade navigation, premium share configuration, historical lifecycle targets, initial replication and the existing-database opt-in. See PACKAGE-AB-IMPLEMENTATION.md for cases and specific open objectives. Next run the owner-only focused suite, then close recovery/replication and visual gaps before Package C.
W8 review addendum · Previous-version legal holds and unlocked retention now use a restrictive FK. File share snapshots copy metadata in bounded batches. StorageSnapshotPromotionChecksCurrentRevisionAndSharesPayload, StorageHistoricalHoldAndRetentionPreventDeletion and StorageForeignPayloadCannotCrossCollectionBoundary cover additional W1/W5 boundaries. Static package delta is 28 cases. Next execute the isolated owner suite.

C1 — StorageHistory adds SQLite entry triggers, nullable historical payload references and rule cursors. No historical backfill. Owner execution pending.

C2 — StorageDelivery processes bounded, ordered rule batches in the policy writer transaction. Pending payload cleanup after rule removal and per-object status remain open.

C3 — Redundancy links to an independent local block blob checkpoint. Regional promotion and zone conversion remain open.

C4 — StorageRecovery and container browser add persisted single-name previews and replay. New protected containers only. Extend to atomic multi-range after adding historical baselines.

C5–C6 — Previous version retention lock and extension, lifecycle priority and pending tier exclusion added. Container inheritance and combined actions within a rule remain open.

C7–C8 — Shared subtree moves, persistent HNS paths and tag removal in StorageBrowser. SMB ACLs, NFS client, HNS ACLs and service-specific advanced features remain open.



C3 follow-up — LRS to ZRS and GRS to GZRS use a durable pending conversion and explicit completion. East US and West Europe are the only primary locations in StoragePolicy. Add supported secondary region identities and placement validation before promoting an account.

C10 — StorageHistoryTests adds migration, journal, replay, conversion, holds, lifecycle, directory and checkpoint fixtures. EnforcementTests adds account sync and CSRF checks. All unexecuted. See PACKAGE-AB-COMPLETION.md.

## Package A+B history continuation

PARTIALLY IMPLEMENTED. Earlier entries describe earlier source. See [Package A+B completion](PACKAGE-AB-COMPLETION.md) for current boundaries, references and owner evidence. C1–C10 advance the connected local profile. Current checkpoint uses opaque policy revision GUIDs in forms and an internal sequence. C3 conversion and RA reads, C5 container hold and C7 NFS root squash are now wired. Owner build and upgrade evidence is the first next step, followed by paired-region and versioned recovery support. Preserve the existing package boundary.

Closure 1 · R1 · Feed membership and explicit evaluation added. Internal journal retained. Static only.

Closure 1 · R2 · Reversible Storage pairs added for existing primary catalog. Networking catalog untouched.

Closure 1 · R3 · Added manifest mapping, payload pins and pending operation schema. Legacy checkpoints need explicit sync.

Closure 1 · R4 · Two-phase regional promotion and cold safeguards authored. Collection topology drift blocks unplanned replay.

Closure 1 · R5 · Added reverse zone targets, post-failover conversion check and Redundancy forms. Regional SKU restrictions still require owner review.

Closure 1 · R6 · Retained version seeding with optional modified-time boundary and secondary manifest browser added. Failure evidence next.

Closure 1 · R6 · Added delivery savepoint and durable retry diagnostics. Object IDs scoped by visible rule pairs.

Closure 1 · R7 · Scoped failover action and provider processing integrated. Reader denial, stale sync and source-path data authorization remain covered in HTTP fixtures.

Closure 1 · R7 · Upgrade guard now covers the continuity migration. Added stale failover HTTP rejection and planned completion assertions.

Closure 1 · R7 · Added disposable StorageHistory upgrade, unplanned restart, retention, reverse conversion and regional tests. No commands executed for verification.

Closure 1 · R4–R7 static pass · Added post-confirmation write rejection for unplanned promotion, pin deletion guard and local pending count. Runtime and visuals deferred.

Closure 1 · R7 · Static IAM catalog count adjusted, upgrade path and confirmation fields reconciled. See closure matrix for verification gaps.

Closure 1 · R7 · Failback regression now re-enables RA-GRS, proves old checkpoint rejection and returns to the original region after explicit synchronization.


## Closure 1 · replication and regional recovery

R1–R7 are partially implemented. See the scope, owner commands and remaining gaps in [Closure 1](CLOSURE-1-REPLICATION-DR.md). Source only. Owner execution pending.

Next · Implement collection topology recovery without transferring permissions. Maintain the current preflight rejection until restart, isolation, deletion and mixed-service regression coverage exists.

HF1 · Corrected both invalid StorageView.Expires references in replication seeding and secondary browsing. StorageEntry.Expires governs content eligibility. Schema unchanged. Owner compilation and tests pending.


## Closure 1.1 · recovery

HF1 owner baseline 390/390 Debug and Release. Mixed generation promotion, vault and per-entry operator copy now have source and fixtures. Next verify migration and rollback first, then close interval provenance, rule retry evidence, role matrix and region combinations. No runtime evidence yet. See [Closure 1.1 recovery](CLOSURE-1-1-RECOVERY.md).

## Part 7 Closure 1.1 HF1 · owner execution pending

Owner on a clean isolated Closure 1.1 copy: restore succeeded, Debug compiled all five projects with 0 errors and two xUnit2031 warnings. Storage had 148 passed, 2 failed, 0 skipped (150 total), exit 1. Upgrade, recovery, full Debug and Release did not run. Last verified baseline remains 390/390 Debug and Release. Expected suite size 400, pending discovery.

HF1 scopes the shared HTTP fixture’s StorageReplica by account ID and uses a real displaced entry for the unauthorized copy. Both filtered assertions use the Assert.Single predicate overload. The rollback fixture passed an account from an earlier context, bypassing the EF location update. Completion now rejects detached accounts. The fixture separately checks empty-generation drift and detached input, then loads the account in the writer and asserts SQLite trigger 1811 on the final location update. It commits the outer transaction and verifies the pending request, evidence, IAM, original region, content and byte accounting in a fresh context. No schema change. Static review only. Owner to run the two focused tests first, then the storage, upgrade, recovery and full Debug/Release suites in isolation.
