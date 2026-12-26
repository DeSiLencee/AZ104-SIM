# Persistence

ReadAccess already exists in account JSON. No schema upgrade required for these edits. The bounded reader returns bytes in memory. No durable content or download route exists.

After approval use a consistent offline backup of a closed database in a disposable checkout only. Check foreign keys and integrity before and after startup. Compare account IDs, settings, subnet associations, grants and activity. On failure stop the disposable instance and recreate the test copy from backup. Keep the original untouched.

## Package A+B history continuation

PARTIALLY IMPLEMENTED. Earlier entries describe earlier source. See [Package A+B completion](PACKAGE-AB-COMPLETION.md) for current boundaries, references and owner evidence. The only new migration is 20261228000100_StorageHistory, following 20261227000100_StorageData. New tables, indexes, journal and policy triggers, nullable restore and hold state, root squash defaults, lifecycle time basis, policy checkpoint, revision and lock columns are additive. Existing NFS shares receive NoRootSquash. Existing rules start at cursor zero and see post-upgrade events only. Content predating upgrade has no event history. Prior containers have no PITR start.

Owner procedure only. Use a new empty environment or a consistent, closed, disposable database copy with matching sidecars isolated from active learner content. Verify the path before startup. Existing databases must stop on pending history migration until Storage:AllowExistingUpgrade is explicitly enabled in that isolated environment. Record the old revision and schema version. Compare IDs, account JSON, role scopes, object bytes, share snapshots, versions, protection, index tags, pending rules, foreign keys and integrity before/after. Reopen twice and repeat authorization checks. Disable opt-in after validating. Preserve the original backup for recovery. A rollback of the schema removes the new protection state and history. Restore the validated backup to recover that state. Never rehearse a downgrade on a learner database. Only the fixture targets the earlier schema.


## Closure 1 · replication and regional recovery

R1–R7 are partially implemented. See the scope, owner commands and remaining gaps in [Closure 1](CLOSURE-1-REPLICATION-DR.md). Source only. Owner execution pending.

20261229000100_StorageContinuity follows StorageHistory. On a closed, disposable backup, first verify that startup refuses the existing file. Only after validating the backup, enable Storage:AllowExistingUpgrade=true for that isolated copy. Verify payload, journal, rule cursor, versions, FK integrity and role assignments. Initialize a full checkpoint. Recover by restoring the entire pre-upgrade backup with its matching application version. Downgrade loses continuity records and recovery references.


## Closure 1.1 · recovery

20261230000100_StorageRecovery follows StorageContinuity. The startup gate still requires Storage:AllowExistingUpgrade=true on an owner-approved disposable copy. No existing checkpoint receives a synthetic digest or successful synchronization. Cancel old pending requests, retain the original backup and rebuild from current primary before unplanned promotion. Legacy safeguards stay pinned without operator copy eligibility. The new schema adds review and digest fields, offline payloads and references, regional dirty markers, loss boundaries, audit events and delete guards. Downgrade rejects nonempty detached payload storage. Use a complete matching closed backup for rollback. On disposable fixtures verify pins, scopes, journal sequences, image text, FK integrity, replay prevention and payload totals including offline bytes before and after restart. See [Closure 1.1 recovery](CLOSURE-1-1-RECOVERY.md).
