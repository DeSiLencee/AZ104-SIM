# Closure 1 Final A · owner handoff

## Current A2 handoff

Owner verified HF1 at 431/431 in Debug and Release. A2 is source-reviewed only, with 446 expected per configuration. The matrix below now references the A2 fixture keys. Earlier HF1 estimates and HNS exclusions describe pre-A2 source. See [A2 reconciliation and owner commands](CLOSURE-1-FINAL-A2.md).


**Partial · static inspection only.** Owner baseline 403/403 Debug and Release, Storage 153, upgrade 7, DR 33, zero warnings, errors or skips. Discovery estimate 431 each. No compilation, execution, migration, rendered inspection or owner acceptance of this delta. All work is local. Git reports untracked roots including source and tests. The inventory compares focused files with the owner's isolated baseline, including new files. Ignore the unrelated Razor backup.

## Implementation and persistence

- A1–A2 / F1 partial. StorageSafeguards resolves a same-account active collection by ID, service and protocol. New SMB shares use the existing 1–5120 GiB simulator validation. A default of one is editable. Live logical lengths count every path. Physical estimates count distinct payload IDs copied to another generation. Same-generation immutable references are checked before reuse. Vault bytes remain budgeted. StorageObjects uses the normal no-overwrite put path. Directory roots must be real live SMB entries. Flat prefixes remain strings. HNS directory support is missing because the existing policy and promotion profiles reject HNS. Extending it requires eligible image capture, hierarchy validation and promotion support.
- A3–A4 / F1 partial. StorageReconstruction authenticates the manifest, original account and view membership. StorageSafeguards checks completed promotion, pins, retained length and checksum. An intact payload can be copied independently while any required damaged descendant blocks the entire tree. Missing original digest remains an exclusion. Preserve all retained evidence. SourceGeneration and historical CopyTarget IDs describe generations without reviving grants. The portal binds actor, session generation, prior attempt and destination to review. The unique image/entry index protects committed success. Retry starts with another review of the same source. Early malformed, unauthorized or unattributable submissions have no durable attempt. Diagnostics may lack a resolved failed destination. The legacy internal single-copy overload still permits trusted calls without a token. Portal confirmation requires one.
- A5–A6 / F2 partial. StorageDelivery rejects detached, stale or pending tracked state and checks promotion, conversion, replica revision and missing intervals. StorageReconstruction merges owned dirty generations and validates authenticated images. Missing digest means the manifest lacks the original integrity fingerprint. A checkpoint preceding the new recording boundary cannot establish incremental continuity. Explicit rebuild captures today's primary and preserves loss history. Replica revision, cursor, sync time, pins and secondary rows share RegionalRefresh. The HTTP writer records failure after rollback and distinguishes rebuild. Object-delivery cursors are independent. Mixed tests compare serialized state, including tags, versions, snapshot paths, checksum map, pin IDs and stored bytes. Remaining evidence includes true competing writers and a separate missing physical row with valid prior pins.
- A7–A8 / F3 partial. StorageIntervals.Availability reads (after, through] with global sequence ordering and account-owned rows. Start is the sequence high-water mark at upgrade or account insertion. Boundary advances on account journal inserts. Revision counts dirty trigger attempts and generation ends within committed transactions, including repeated touches. It is no event count. Timestamps govern feed eligibility and 15-minute preview expiry. Sibling sequence holes imply no local events only inside recorded coverage. Retention, unexpected deletion and ended generations are persisted separately. Generation removal counts as unavailable history but regional reconciliation can drop the generation. Dependency counts overlap coverage states. Provenance assumes intact triggers. No wall-clock coverage or pre-upgrade continuity is inferred.
- StorageContinuity.Evaluate separates feed visibility, discardable history and distinct reclaimable payloads. Checkpoints, pending promotion or restore, delivery attempts, holds and protected versions constrain evidence. Current and historical entries, replica items and image pins constrain collection. Detached safeguard bytes remain in the vault. Pending promotion blocks execution. The writer recomputes candidates and dependencies and checks the preview hash, version, boundary and time. FeedRetention saves loss reasons before deletion and rolls back feed changes, payload cleanup and revision together. Outstanding work includes binding individual dependency identities when aggregate values are equal, explicit active versus expired protection and failed-attempt resolution, and verifying byte estimates for shared references across rules.
- A9 partial. Storage accounts → account → Redundancy → Review offline safeguards, Synchronize secondary, Rebuild or Change feed retention. Razor POST uses normal antiforgery, route account, enabled subscription, current session and permissions. Operator and endpoint checks protect recovery and journal diagnostics. Retention now also requires Operator for account-wide counts and expiry, with Blob service write and data reads. Sync requires account write. IAM remains current. Copy savepoints include target, payloads, entries and success audit. Failure rolls back and clears tracking before sanitized history is saved in the outer writer. Session recheck precedes commit. A failed outer commit loses that history. Invalid review now returns the blade with validation feedback. Per-row input preservation, complete exclusion detail and disabled-identity HTTP coverage remain open.

## Files

Under src, Core/StorageData.cs, Infrastructure/StorageSafeguards.cs, StorageObjects.cs, StorageReconstruction.cs, StorageDelivery.cs, StorageContinuity.cs, StorageIntervals.cs and Migrations/20270101000100_StorageIntervals.cs, Web/Program.cs, Web/Pages/StoragePolicies.cshtml.cs and Web/Pages/Shared/_StoragePolicies.cshtml. Project folders use the AzureScope. prefix. No EF snapshot in this migration chain. Existing event mapping picks up the nullable source generation. Recording and loss tables use raw SQL.

Under tests/AzureScope.Tests, ManagementTests.cs advances the ordered tail, StorageContinuityTests.cs supplies the retention fingerprint, StorageRecoveryTests.cs refreshes retry previews, EnforcementTests.cs extends the existing revocation case, and StorageRegionalTests.cs and StorageIntervalTests.cs are new.

## Static failure review

Directory theory uses temporary BEFORE INSERT aborts on StorageCollections, StorageEntries, StoragePayloads and StorageRecoveryEvents (only Result=Copied). The fifth stage sets the inserted tree root length to 8 GiB AFTER INSERT so a later child exceeds quota. A connection-local marker now proves trigger reach. Require Failed, outer commit, reopened empty destination, intact vault and history, valid FKs. StopPayload blocks success audit after payload write. StopExpiry aborts Feed update after candidate deletion. Regional manifest insertion abort expects DbUpdateException. Drift changes collection metadata after image insertion and expects revision rejection. Preserve the earlier late index and final location triggers. All outcomes require owner execution. EF translation of nested correlated dependency predicates, SQLite trigger ordering, EF savepoint behavior, Razor compilation and HTTP binding remain unverified.

## New case inventory

All methods use namespace AzureScope.Tests. R, G, I and H below refer to the ordered rows in their respective files.

|Key|Class and method|Cases|
|---|---|---:|
|R1|GroupTests.StorageRecoveryExistingDestinationBindsGenerationPathCapacityAndSession|1|
|R2|GroupTests.StorageRecoveryTreeFailureSurvivesOuterCommit|5|
|R3|GroupTests.StorageRecoveryPayloadCapacityFailureAndFreshRetry|1|
|R4|GroupTests.StorageUpgradeRecoveryAuthenticatedPreCopiesDirectory|1|
|R5|GroupTests.StorageUpgradeRecoveryLegacyPartialEvidencePermitsOnlyIntactPayload|1|
|G1|GroupTests.StorageRegionalMixedGenerationAndHistoryMatchesRebuild|2|
|G2|GroupTests.StorageRegionalInvalidEvidencePreservesPriorCheckpoint|6|
|G3|GroupTests.StorageRegionalManifestInterruptionOrGenerationDriftRollsBack|2|
|I1|GroupTests.StorageUpgradeIntervalStartPreservesUnknownHistory|1|
|I2|GroupTests.StorageIntervalRetentionMissingAndAdjacentBoundariesSurviveRestart|1|
|I3|GroupTests.StorageIntervalRetentionRechecksDependenciesAndRollsBackCleanup|1|
|I4|GroupTests.StorageIntervalPendingRecoveryPreservesEvidenceAndFeed|1|
|I5|GroupTests.StorageIntervalRuleCheckpointExcludesUndeliveredEvidence|1|
|I6|GroupTests.StorageIntervalSafeguardRetainsOfflineBytesThroughCleanupAndCopy|1|
|I7|GroupTests.StorageIntervalImmutableVersionRemainsPinnedAfterCleanup|1|
|I8|GroupTests.StorageIntervalNonemptySequenceRangeCanContainOnlySiblingEvents|1|
|H1|EnforcementTests.StorageRegionalHttpFailureHistoryAndExplicitRebuild|1|

## Forty objectives

Each row specifies the source path and owner assertion. Run the indicated case using the groups below. A dash means no additional source gap identified for that particular assertion. UI rows also require the deferred blade checks. D denotes StorageRecoveryDirectoryReviewRollbackRetryAndRestart, L denotes StorageUpgradeRecoveryLegacySafeguardRetainsPinsButCannotSupplyTrustedPaths, W denotes StorageRecoveryRegionalLateFailurePreservesCheckpointAcrossWriterCommit, and A denotes StorageRecoveryHttpRevokesDisplacedScopeAndRejectsForgedCopies.

|ID|Production behavior to check|Evidence|Remaining gap|
|---|---|---|---|
|01|ValidateOptions accepts changed new quota|R1|—|
|02|ResolveDestination rejects full live share|R3|—|
|03|Existing share ID and parent receive renamed subtree|R1|—|
|04|Account, protocol and service filter reject incompatible targets|R1,A2 H|HNS profile and parent checks added. Incompatible destination trials remain.|
|05|PlanTree preserves SMB and explicit HNS nested paths|D,A2 H|Explicit HNS directories supported in source. Verify case-sensitive copies.|
|06|Directory entries survive without children|D,A2 H|Verify HNS empty child.|
|07|PutContent preserves multiple files and metadata|D,R1|Verify every file metadata field after restart|
|08|Destination conflict prevents overwrite|R1,A2 H|Verify committed HNS destination conflict.|
|09|Session and review fingerprint reject stale confirmation|R1,A|—|
|10|Generation lookup rejects same-name recreation|R1|HTTP replacement race|
|11|DirectoryCopy rolls back prior writes across commit|R2,D,A2 H|HNS rollback stages added. Remaining injection points in A2.5.|
|12|Authenticated pre-Copies source and intact sibling remain usable|R4,R5,A2 L|Malformed metadata, path and generation covered in source. Structural damage remains image-wide.|
|13|Missing digest stays excluded and pinned|L|—|
|14|Failure and retry history survives reopen|D,R3|Earlier unattributable rejection coverage|
|15|Retry recomputes plan and binds predecessor|D,R3|Replay after multiple failures via HTTP|
|16|Delta and rebuild manifests and pins agree|G1|—|
|17|Dirty creation captures empty collection|W|—|
|18|Recreated name uses replacement ID|G1|Populated replacement under concurrent deletion|
|19|SMB tree move, overwrite and delete mix with Blob changes|G1|—|
|20|Version, retained deletion and both snapshot kinds|G1|Exhaustive snapshot property permutations|
|21|Stored replica revision invalidates stale input|G2|—|
|22|ValidatePins rejects missing reference|G2,A2 M,G|Missing vault row fixtures added. Live row fault remains.|
|23|CheckedPayload rejects altered bytes|G2|—|
|24|RegionalRefresh rolls back late secondary index writes|W,G3|—|
|25|Fresh writer resumes prior checkpoint|W,A2 P|Verify committed primary replacement and fresh retry.|
|26|Reopened replica and HTTP diagnostics persist|G2,H1|Owner process restart|
|27|Availability reports recorded and mixed windows|I2|No trustworthy pre-upgrade ranges|
|28|Committed boundary proves quiet sibling-only range|I8|—|
|29|Upgrade marks unknown prior history|I1|—|
|30|Retention records exact removed sequence|I2|—|
|31|Missing trigger captures unexplained deletion|I2|—|
|32|HistoricalDependencies counts protected evidence|I3–I7,A2 T2,T3|Check expiry overlaps and ambiguous delivery order.|
|33|Review rejects changed hold or pending operation|I3,I4,A2 T1|Equal-count snapshot substitution added. Rule and restore swaps remain.|
|34|CollectUnreferenced respects retained evidence and pins|I4–I7,A2 P,T3|Verify last-reference release and unresolved failures together.|
|35|Cleanup provenance persists after rollback or restart|I2,I3|—|
|36|Operator gate blocks direct copies|A,A2 D,W|Disablement after authorized copy review remains.|
|37|Scoped lookup rejects substituted destination|R1,A,A2 W|Valid foreign resources under operator. Asymmetric scope case remains.|
|38|Revocation and session changes block reuse|A|Independent destination revocation|
|39|Operator-only interval and safeguard details|A,A2 D|Delegated retention denial added. Verify disabled retry separately.|
|40|Migration preserves prior evidence and pins|I1,R4,R5,L|Owner upgrade and integrity checks|

## Owner verification

Start in the solution root. The copy includes untracked source. Review the file selection before use and keep all learner content outside it. The filters below use method substrings. Expected discovery is 28 targeted, 181 Storage, 10 upgrade, 22 recovery including recovery upgrades and the HTTP case, 11 regional, 8 intervals, 6 interval cleanup and dependency cases, 431 full per configuration. Verify actual discovery and retain exit codes, warnings and skipped counts.

```sh
set -e
review=$(mktemp -d /private/tmp/AzureScope-FinalA.XXXXXX)
rsync -a --exclude='bin/' --exclude='obj/' --exclude='App_Data/' --exclude='*.bak' --include='*/' --include='*.cs' --include='*.csproj' --include='*.cshtml' --include='*.props' --include='*.targets' --include='*.css' --include='*.js' --include='*.svg' --include='*.json' --include='*.sln' --exclude='*' AzureScope.sln src tests "$review/"
cd "$review"
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore -m:1
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~StorageRecoveryExistingDestinationBindsGenerationPathCapacityAndSession|FullyQualifiedName~StorageRecoveryTreeFailureSurvivesOuterCommit|FullyQualifiedName~StorageRecoveryPayloadCapacityFailureAndFreshRetry|FullyQualifiedName~StorageUpgradeRecoveryAuthenticatedPreCopiesDirectory|FullyQualifiedName~StorageUpgradeRecoveryLegacyPartialEvidencePermitsOnlyIntactPayload|FullyQualifiedName~StorageRegionalMixedGenerationAndHistoryMatchesRebuild|FullyQualifiedName~StorageRegionalInvalidEvidencePreservesPriorCheckpoint|FullyQualifiedName~StorageRegionalManifestInterruptionOrGenerationDriftRollsBack|FullyQualifiedName~StorageUpgradeIntervalStartPreservesUnknownHistory|FullyQualifiedName~StorageIntervalRetentionMissingAndAdjacentBoundariesSurviveRestart|FullyQualifiedName~StorageIntervalRetentionRechecksDependenciesAndRollsBackCleanup|FullyQualifiedName~StorageIntervalPendingRecoveryPreservesEvidenceAndFeed|FullyQualifiedName~StorageIntervalRuleCheckpointExcludesUndeliveredEvidence|FullyQualifiedName~StorageIntervalSafeguardRetainsOfflineBytesThroughCleanupAndCopy|FullyQualifiedName~StorageIntervalImmutableVersionRemainsPinnedAfterCleanup|FullyQualifiedName~StorageIntervalNonemptySequenceRangeCanContainOnlySiblingEvents|FullyQualifiedName~StorageRegionalHttpFailureHistoryAndExplicitRebuild'
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~Storage'
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~StorageUpgrade'
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~StorageRecovery|FullyQualifiedName~StorageUpgradeRecovery'
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~StorageRegional'
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~StorageInterval|FullyQualifiedName~StorageUpgradeInterval'
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~StorageIntervalRetention|FullyQualifiedName~StorageIntervalPending|FullyQualifiedName~StorageIntervalRule|FullyQualifiedName~StorageIntervalSafeguard|FullyQualifiedName~StorageIntervalImmutable'
dotnet test AzureScope.sln -c Debug --no-build -m:1
dotnet build AzureScope.sln -c Release --no-restore -m:1
dotnet test AzureScope.sln -c Release --no-build -m:1
```

## Deferred acceptance and next boundary

Unverified. At end of Part 7 follow normal navigation in both themes. Check focus, labels, validation and input preservation, quota, directory conflicts, copy confirmation and retry after restart, expired sessions, denied diagnostics, rebuild after gaps, retention exclusions and stable history. Compare hierarchy, density, spacing, typography and icons with existing references. These operations are simulator-only.

Continue Final A with the open rows above. Address dependency identity and payload lifetime first, then recovery evidence and route coverage. HNS needs a recovery-capable profile before directory capture can be exercised. Keep Final B and F4 onward closed to implementation.


## Final A HF1 · targeted fixture repair

Owner copy AzureScope-FinalA-Test-cCHsfW restored and built all five projects in Debug with zero errors or warnings. Storage stopped the script with exit 1, 179 passed, 2 failed, 0 skipped of 181. Upgrade, later focused sets, full Debug and both Release steps were unreached. Last verified full baseline remains 403 per configuration. HF1 keeps 28 added cases, estimated 431 total. Static inspection only for HF1.

- StorageRegionalTests.cs · StorageRegionalManifestInterruptionOrGenerationDriftRollsBack(true). Raw SQL interpreted the opening brace followed by the quoted change key as an invalid composite-format index before SQLite received the trigger. Bind the JSON into a temporary single-row table via ExecuteSqlInterpolatedAsync. The AFTER INSERT trigger reads it for NEW.AccountId and a connection-local observer reads the persisted value before RegionalRefresh rolls back. Require the primary-change rejection. Keep the false interruption branch, outer commit and reopened generation, metadata, manifest, replica time, cursor, revision, usage and pin checks.
- StorageIntervalTests.cs · StorageIntervalSafeguardRetainsOfflineBytesThroughCleanupAndCopy. The original Assert.True(preview.Offline > 0) failed before cleanup. PromoteImage masks writes above the replica cursor as non-feed Properties. Offline counts eligible feed rows sharing safeguard pins. The displaced second byte has a pin but no eligible feed row. The fixture now independently verifies the displaced revision, pin, authenticated manifest and SHA-256, positive cleanup eligibility, zero reclaimable bytes, retained journal interval, fresh session-bound review and real same-generation recovery. Reopen after writer commit to verify bytes, logical usage, two physical bytes, retained safeguard, promotion correlation, successful copy and foreign keys. This service fixture operates below HTTP authorization.
- Both changes are fixture-only. No production, permission, savepoint, migration or upgrade opt-in changes. StorageIntervals remains 20270101000100. Final A remains partial. Carry forward the dependency identity and lifetime, recovery evidence, HNS and HTTP gaps documented in the [Final A matrix](CLOSURE-1-FINAL-A.md#forty-objectives). Final A2 and Final B have not started.

Owner only, from a fresh isolated, restored source copy. Expect three targeted cases. Stop on first failure.

```sh
set -e
dotnet build AzureScope.sln -c Debug --no-restore -m:1
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~StorageRegionalManifestInterruptionOrGenerationDriftRollsBack|FullyQualifiedName~StorageIntervalSafeguardRetainsOfflineBytesThroughCleanupAndCopy'
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~Storage'
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~StorageUpgrade'
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~StorageRecovery|FullyQualifiedName~StorageUpgradeRecovery'
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~StorageRegional|FullyQualifiedName~StorageContinuity|FullyQualifiedName~StorageRecoveryRegional'
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName~StorageInterval|FullyQualifiedName~StorageUpgradeInterval|FullyQualifiedName~StorageContinuityFeedPreviewProtectsCheckpoint'
dotnet test AzureScope.sln -c Debug --no-build -m:1
dotnet build AzureScope.sln -c Release --no-restore -m:1
dotnet test AzureScope.sln -c Release --no-build -m:1
```
