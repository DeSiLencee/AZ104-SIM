# Closure 1 Final A2

## Evidence boundary

Owner verified HF1 in `/Users/silence/AzureScope-FinalA-HF1-bRlsPn`. All five projects restored. Both builds had zero errors and warnings. Targeted 3/3, Storage 181/181, Upgrade 10/10, recovery 22/22, geographic 20/20, history and retention 10/10, full Debug and Release each 431/431. All commands exited zero with no skips. This includes the prior 28 Final A cases.

A2 received source inspection only. No restore, compiler, test runner, migration, learner data access, application or browser was used. Expected 446 per configuration and 196 Storage including 15 additions. Discovery and results are unverified. F1 safeguard recovery, F2 regional continuity and F3 retention remain partial. Neither Final A nor Closure 1 nor Part 7 is closed.

## Source and verification by requirement

The shared UI path below starts at Storage accounts → account → Redundancy → Geo-replication. Retention means Change feed retention (simulation). Copies use Recovery history → Review offline safeguards (simulator only). The HTTP writer resolves current permission, subscription and account version, checks the endpoint for copies and cleanup and checks session validity before commit. Simulator cleanup and offline recovery require Training Operator. Native management of Change Feed remains separate. Service tests use trusted writers. No historical grants, ACLs or Shared Key fallback are applied.

Each row gives the prior gap, source change and its persistence, transaction and access boundaries. Case labels refer to authored evidence below. Run the named command group and check the stated postcondition. Open items remain outside that evidence.

|ID and source status|Previous gap and current behavior|Persistence, transaction and authority|Owner verification and remaining gap|
|---|---|---|---|
|A2.1 partial|Counts could hide substitutions. StorageIntervals.RetentionIdentity and StorageContinuity.Evaluate bind ordered generation, entry, view, object, version, payload, protection, rule, attempt, replica, pin, recovery and candidate journal identities.|Recompute from SQLite in the retention writer before FeedRetention. Operator retention preview includes no client-authoritative counts.|Retention T1 must reject the changed ID at equal counts, bytes and journal boundary. Pending restore still matches generation and path. Equal-count rule, detached vault pin and restore swaps need isolated coverage.|
|A2.2 partial|Feed visibility could diverge from physical ownership. StorageObjects checks unresolved delivery and pending restore references during overwrite credit and collection alongside entries, feed, pins and secondary rows.|StoragePayloads belong to a generation. Detached content uses StorageVault and StorageVaultPins. Caller owns the writer. Cleanup uses FeedRetention and sync uses RegionalRefresh. Normal object authorization still applies.|Physical P and existing interval cases must show old bytes survive until secondary replacement, then only current bytes remain. Multi-owner release permutations and overlap with failed delivery need further checks.|
|A2.3 partial|An expired time policy could continue to block history. StorageIntervals uses current simulator time even when confirmation reuses the feed cutoff. Equality ends time protection. Legal holds and absent expiry evidence remain conservative.|StorageVersionProtection is read through its entry. Operator confirmation re-evaluates before cleanup. No policy or entry is automatically removed.|Retention T2 checks one tick before, at and after expiry, stale confirmation and hold. Separate release and concurrent recovery overlaps remain.|
|A2.4 partial|Historical failures could pin forever. UnresolvedDeliveries checks source generation through the rule, journal sequence, object, version, cursor and a matching completion at or after failure.|StorageAttempts retain failure and success under the rule linking both generations. Deliver saves and collects under the delivery writer. Operator retention reads the same predicate.|Retention T3 must preserve both attempts and clear the resolved blocker. There is no explicit predecessor on attempts. Equal timestamps cannot independently prove ordering. Test unrelated success, rule replacement and repeated failure before extending release.|
|A2.5 partial|SMB-only trees excluded HNS. StorageDelivery, StorageContinuity, StorageReconstruction and StorageSafeguards capture namespace mode and support eligible Standard GPv2 HNS unplanned promotion and case-sensitive copies. Real directory records, compatible parent and generation, names, conflicts, metadata, logical size and additional physical bytes are checked. Flat prefixes remain ineligible.|Image JSON, pins, entries and recovery events use existing promotion and DirectoryCopy boundaries. Operator review binds session, caller, operation and destination. No HNS planned promotion, NFS, SFTP or historical ACL reconstruction.|HNS H must preserve empty directories and A/a, reject stale conflicts and leave no partial writes after outer commit. Further HNS trials needed for incompatible targets, new generations, quota-independent capacity exhaustion and every late failure stage.|
|A2.6 partial|Malformed entry metadata could appear usable. ReadManifest checks metadata, keys, IDs, duplicate paths and parent records. Selected damaged descendants block a tree. Independently valid siblings may remain available.|Retained manifest and pins stay unchanged. Operator review reads the authenticated source and completed promotion. DirectoryCopy rechecks before writes.|Legacy L must exclude damaged content and preserve pins. Structural or typed JSON failures and unknown generations reject the image as a whole. More malformed combinations and historical upgrade evidence required.|
|A2.7 partial|Missing references and missing bytes were conflated. PinLengths uses left joins. ValidatePins and CheckedPayload distinguish missing reference, physical row, length and checksum failure.|Live and vault pins checked before operator copy and during authorized regional sync. RegionalRefresh protects checkpoint replacement. Test-only deferred FK damage is rolled back separately before commit.|Physical M and geographic G must retain prior state and pass foreign_key_check. Offline listing still groups some errors. Live-store corruption and failure after review require further cases.|
|A2.8 partial|Single-writer injections did not show committed drift. T1, H and P use independent contexts and committed ID replacement, destination conflict and primary overwrite plus synchronization.|Existing retention, DirectoryCopy and RegionalRefresh transactions under the same gates. Assertions reopen SQLite after the outer commit.|Competing writer group must reject stale input and P must retry from current replica state. These are serialized SQLite commits. In-flight contention and independent transition combinations remain unverified.|
|A2.9 partial|Invalid review lost edits. StoragePoliciesModel and _StoragePolicies restore destination, parent, leaf, name and quota only for the submitted image and entry, with validation feedback and no confirmation token.|Operator review reloads permitted choices in the writer. Corrections are request-local. An attributable rejection can append audit history without creating destination content. Retention has generated hidden inputs and confirmation only.|HTTP W must restore one row and allow fresh review. Invalid quota rendering, retry-specific values and confirmation errors need separate evidence.|
|A2.10 partial|Cross-account substitution and retention denial lacked HTTP evidence. StoragePoliciesModel checks current account ownership of target and image and rejects posted retry attribution. Delegated roles cannot use operator diagnostics or cleanup.|Antiforgery and session checks remain. Handler resolves permissions inside the writer. Retry predecessor comes from persisted same-source and caller history.|HTTP W and D must deny foreign resources and delegated cleanup without content disclosure or mutation. Operator scope tests exercise account isolation. A separately scoped identity with asymmetric rights and disablement or revocation between valid preview and retry remain to cover.|

## Files and fixtures

Production changes under `src/AzureScope.Infrastructure` are StorageIntervals.cs, StorageContinuity.cs, StorageObjects.cs, StorageDelivery.cs, StorageReconstruction.cs and StorageSafeguards.cs. Under `src/AzureScope.Web/Pages` they are StoragePolicies.cshtml.cs, Shared/_StoragePolicies.cshtml and Shared/_Storage.cshtml.

Under `tests/AzureScope.Tests`, StorageA2Tests.cs adds GroupTests cases T1 through P. EnforcementTests.cs adds D and extends W in place.

|Key|Method|Added cases|
|---|---|---:|
|T1|StorageA2RetentionCompetingWriterReplacesSnapshotWithIdenticalBytes|1|
|T2|StorageA2RetentionExpirationKeepsHeldVersion|1|
|T3|StorageA2RetentionDeliveryRequiresExactSuccessfulRevision|1|
|H|StorageA2HnsCompetingWriterAndAtomicTree|5|
|M|StorageA2LegacyMissingPhysicalPayloadRejectsRecovery|1|
|L|StorageA2LegacyMalformedEvidenceKeepsOriginalPins|3|
|G|StorageA2RegionalMissingPhysicalBytesPreservesCheckpoint|1|
|P|StorageA2RegionalCompetingWriterTransfersPayloadReferenceBeforeRetry|1|
|D|StorageA2HttpRetentionDeniesDelegatedAndDisabledWriter|1|
|W|StorageRecoveryHttpRevokesDisplacedScopeAndRejectsForgedCopies|0|

Static review traced tracked account checks, scoped lookups, transaction ownership, savepoint catch paths, trigger predicates, SQL parameter binding, FK mappings, Razor inputs and handler gates. T1 updates only the entry ID because changing Version also journals a change. H uses a temporary table for trigger input. HF1 fixtures remain in place. No schema changes. Latest migration remains 20270101000100_StorageIntervals with its original recording boundary and opt-in. Older manifests without Hierarchical default to false. EF translation, trigger execution, analyzer output, HTTP status assertions and browser behavior are unverified.

## Owner commands

Run in order from a fresh isolated source root. Focused groups overlap.

```sh
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore -m:1
# Targeted A2 including the expanded existing case
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~StorageA2|FullyQualifiedName~StorageRecoveryHttpRevokesDisplacedScopeAndRejectsForgedCopies'
# Storage
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~Storage'
# Storage Upgrade
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~StorageUpgrade'
# Retention
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~StorageA2Retention|FullyQualifiedName~StorageInterval'
# Physical payload lifetime
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~StorageA2Regional|FullyQualifiedName~StorageA2LegacyMissingPhysical|FullyQualifiedName~StorageInterval|FullyQualifiedName~StorageRecoveryPayloadCapacity'
# HNS
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~StorageA2Hns'
# Legacy
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~StorageA2Legacy|FullyQualifiedName~StorageUpgradeRecovery'
# Geographic synchronization
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~StorageRegional|FullyQualifiedName~StorageA2Regional|FullyQualifiedName~StorageRecoveryRegional'
# Competing writers
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~StorageA2&FullyQualifiedName~CompetingWriter'
# HTTP authorization
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~StorageA2Http|FullyQualifiedName~StorageRecoveryHttp|FullyQualifiedName~StorageRegionalHttp'
dotnet test AzureScope.sln -c Debug --no-build
dotnet build AzureScope.sln -c Release --no-restore -m:1
dotnet test AzureScope.sln -c Release --no-build
```

## Continuation

Start with A2.1–4 residual identity, release and resolution cases above, then A2.5–8 corruption and concurrent recovery, then A2.9–10 form and authorization gaps. Keep later packages out of scope. At the end of Part 7, verify normal Redundancy navigation, HNS review and retry after a conflict, isolated invalid quota correction, missing evidence feedback, retention preview expiry, delegated denial and session change in both themes with keyboard navigation. Visual status is **Unverified**.
