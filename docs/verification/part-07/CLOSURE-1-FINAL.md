# Closure 1 final · continuation checkpoint

## Current A2 handoff

Owner verified HF1 at 431/431 in Debug and Release. A2 is source-reviewed only, with 446 expected per configuration. F1 adds HNS directory copies and malformed evidence checks. F2 adds missing-byte and checkpoint drift fixtures. F3 binds retention dependencies and evaluates expiry and delivery. All three remain partial. See [A2 reconciliation and owner commands](CLOSURE-1-FINAL-A2.md).


**PART 7 CLOSURE 1 FINAL PARTIAL — SPECIFIC REMAINING IMPLEMENTATION RECORDED**

The owner verified Closure 1.1 HF1 in an isolated copy. Restore and both five-project builds succeeded with zero warnings and errors. HF1 passed 2/2, Storage 150/150, upgrade 6/6, DR 30/30 and full Debug and Release each 400/400. Every exit code was zero and there were no skips. These results precede the changes below. Only source inspection was performed here. Three new facts give an estimated 403 cases per configuration. Discovery, compilation, SQL, rollback, persistence, HTTP and visual results await the owner.

## F1 · Partial

Redundancy → Review offline safeguards (simulator only) → Review directory → confirm directory copy. StoragePolicies.cshtml.cs resolves the current account and writer under the existing session, antiforgery, Training Operator, enabled subscription and endpoint checks. The account-scoped reader in StorageSafeguards.cs checks completed unplanned promotion attribution, digest, collection generation, live view, original reference ownership, size and SHA-256 via StorageReconstruction. Missing digest excludes a legacy image from both actions. Pre-StorageRecovery evidence lacks a trusted original digest and attributable event. Preserve it, its manifest and its pins. The UI reports exclusions independently so a damaged image need not hide healthy images.

A selected live SMB directory and its descendants including empty directories are copied under the original leaf in a user-named **new 1 GiB share in the same account**. This destination choice matches the existing isolated copy pattern. Files and directories receive fresh identities with current inherited access. Relative paths, metadata, content types and bytes are copied. No historical grants are replayed. Flat blob prefixes stay virtual. The current policy route requires flat standard GPv2. HNS directory support, selection of an existing share or arbitrary parent, and a configurable quota remain open.

Review binds caller, account/version, source generation and digest, operation, root and share name. The handler requires explicit confirmation and typed copy. The writer recomputes paths, conflicts, pending promotion, protection and capacity under the transaction. The preview shows file and directory counts and logical and additional payload bytes. StorageObjects includes vault bytes in capacity. Each new collection owns its own payloads. The source stays pinned. One payload at a time is revalidated and copied. The savepoint covers destination creation, entries, account revision and success evidence. Rejected or failed directory executions use a separate source field to leave the existing unique success slot available. The outer caller commits after a session recheck. Operator history records attempt ID, caller, timestamps, destination when resolved, status, previous failure and promotion correlation when available.

Remaining F1 work includes full single-payload failure and retry attribution, preflight rejection history, detailed protection and stale-form HTTP evidence, independent eligibility for every partially evidenced historical generation, and expanded evidence for quotas, scope substitution and restart. An unattributed legacy image stays offline. Verify behavior when two shares have the same name across generations. Test with an endpoint change, forged source, changed account revision and current session revocation between preview and execution.

## F2 · Partial

StorageDelivery.Sync checks the stored revision in addition to the tracked replica. A writer savepoint covers image replacement, candidate validation through ReadImage, dirty marker removal, checkpoint, secondary index and payload collection. Failure rolls back and clears tracking. Reload entities before retry. The caller still owns the outer commit. Redundancy → synchronization and explicit rebuild use the existing authorization checks. The regional writer uses existing pins. No new progress rows are shared with object replication.

Exercise the late index interruption case after committing the outer writer. Compare the prior image, last sync, cursor, revision, pins and secondary reference through a fresh context. Retry includes empty collection creation and mixed SMB and blob updates and compares manifests with a rebuild. Extend equivalence next to deletion and recreation under the same name, tags, properties, versions, snapshots, directory moves and deletes, concurrent mutation, stale tracked state, missing or corrupt payloads, earlier write interruptions and persisted failure diagnostics. Verify retry does not duplicate retained bytes. Preserve explicit missing-interval rebuild and the HF1 final-write test.

## Open implementation in order

| Group | Previous gap and next production work | Access, persistence, portal and required evidence |
| --- | --- | --- |
| F3 | StorageContinuity.Evaluate and StorageHistoryLoss only establish partial loss boundaries. Add positive recording evidence, empty ranges, pre-recording and cleanup provenance. | Regional retention preview. Revalidate interval, time, holds, protection, pending work, rule checkpoints and attempts, images and vault pins under the writer. Test stale previews, overlapping counts, FK integrity and bytes with data permissions. |
| F4 | StoragePolicies.Connect and StorageDelivery.Deliver need documented historical current/previous deletion ordering, baseline identity and persistent attempt/retry linkage. | Recheck Microsoft object replication guidance first. Exercise Object replication with both scopes, policy removal, conflicts, between-run deletion, missing versions and independent cursors across restart. |
| F5 | StorageContinuity.Failover and StorageDelivery.Sync still need the two-pair profile and staged return matrix. | Redundancy. Check current primary, pending operations, conversion family, archive, protocol, read access and failover authority. Verify both modes, reinitialization, resync, stale and duplicate completion, history and retained unsynchronized data. |
| F6 | StorageAccess, StorageBrowser and StoragePolicies need the full current-identity HTTP matrix. | Extend EnforcementTests for role planes, sibling and displaced generations, direct and inherited revocation, nested and dynamic groups, disabled identities, session changes, antiforgery, forged forms, secondary links and endpoint denial. Check ordinary Azure Files secondary restrictions separately. |
| F7 | Regression, upgrade and final acceptance are open. | Use fresh contexts and disposable upgrade copies. Inspect every new screen in both themes with keyboard navigation at the end of Part 7. Record actual discovery counts and errors. |

## Source and verification

Changed production areas are StorageData.cs, StorageSafeguards.cs, StorageObjects.cs, StorageDelivery.cs, StoragePolicies.cshtml.cs, Shared/_StoragePolicies.cshtml, Program.cs and Migrations/20261231000100_StorageCopies.cs. ManagementTests advances the ordered migration tail. StorageRecoveryTests adds the following disposable cases.

- StorageRecoveryRegionalLateFailurePreservesCheckpointAcrossWriterCommit
- StorageRecoveryDirectoryReviewRollbackRetryAndRestart
- StorageUpgradeRecoveryLegacySafeguardRetainsPinsButCannotSupplyTrustedPaths

The additive migration follows StorageRecovery. Optional source, destination, path and retry values preserve existing rows. Account ownership and historical identifiers follow StorageRecoveryEvents. A downgrade with attributed copies is guarded. Preserve the closed backup. Use the existing Storage:AllowExistingUpgrade gate only on a disposable owner-approved database copy.

Run from an isolated source copy with no learner data.

```sh
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore -m:1
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --filter 'FullyQualifiedName~StorageRecoveryRegionalLateFailurePreservesCheckpointAcrossWriterCommit|FullyQualifiedName~StorageRecoveryDirectoryReviewRollbackRetryAndRestart|FullyQualifiedName~StorageUpgradeRecoveryLegacySafeguardRetainsPinsButCannotSupplyTrustedPaths'
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --filter 'FullyQualifiedName~StorageRecovery|FullyQualifiedName~StorageUpgradeRecovery'
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --filter 'FullyQualifiedName~StorageContinuity|FullyQualifiedName~StorageSecondary|FullyQualifiedName~StorageRecovery'
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --filter 'FullyQualifiedName~StorageUpgrade'
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --filter 'FullyQualifiedName~Storage'
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --verbosity minimal
dotnet build AzureScope.sln -c Release --no-restore -m:1
dotnet test AzureScope.sln -c Release --no-restore -m:1 --verbosity minimal
```

**Unverified** · At end of Part 7 inspect Redundancy history and safeguard review in both themes, focus order, confirmation and discard, validation, stale requests, restart, endpoint denial and all remaining secondary and replication paths. No visual acceptance is claimed. The directory controls are simulator-specific. Reuse the [official references in the preceding recovery report](CLOSURE-1-1-RECOVERY.md#microsoft-behavior-references). No new Azure behavior was established in this checkpoint.


## Closure 1 Final A · partial

Owner baseline 403/403 Debug and Release. Source-only delta, runtime and browser checks pending. Resume at the outstanding Final A dependency, recovery and HTTP evidence rows before Final B. [Final A evidence and owner commands](CLOSURE-1-FINAL-A.md).
