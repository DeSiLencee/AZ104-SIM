# Owner verification

## Current A2 handoff

Owner verified HF1 at 431/431 in Debug and Release. A2 is source-reviewed only, with 446 expected per configuration. Use the linked Owner commands in order for all 15 steps. The targeted filter includes one expanded HF1 case. Defer browser scenarios to the end of Part 7. See [A2 reconciliation and owner commands](CLOSURE-1-FINAL-A2.md).


From the solution root in an isolated checkout with dependencies restored, run each separately.

```sh
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --filter 'FullyQualifiedName~Storage'
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --filter 'FullyQualifiedName~StorageUpgrade'
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --filter 'FullyQualifiedName~StorageRolePlanesAtAccountAndDescendants'
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --verbosity minimal
dotnet test AzureScope.sln -c Release --no-restore -m:1 --verbosity minimal
```

From the original root create an isolated source copy for browser verification.

```sh
trial=$(mktemp -d)
cp -R AzureScope.sln src "$trial/"
cd "$trial"
pwd
dotnet run --project src/AzureScope.Web --no-launch-profile --urls http://localhost:5184
```

Verify pwd is the temporary directory before startup. Open http://localhost:5184 and follow MASTER-STATUS.md. Check Reader denial, stale save in two tabs, reload and event scope. Capture redacted screenshots. Stop with Ctrl-C.

Only after backup and separate approval, from a fresh temporary source copy before startup, with an isolated closed backup path in STORAGE_BACKUP, run individually.

```sh
mkdir data
cp -n "${STORAGE_BACKUP:?}" data/azurescope.db
sqlite3 -readonly data/azurescope.db 'PRAGMA integrity_check; PRAGMA foreign_key_check;'
dotnet run --project src/AzureScope.Web --no-launch-profile -- --urls http://localhost:5184 --Storage:AllowExistingUpgrade=true
sqlite3 -readonly data/azurescope.db 'PRAGMA integrity_check; PRAGMA foreign_key_check;'
```

Stop before the final check. Require ok and zero foreign key violations. See MIGRATION-AND-RECOVERY.md.

## Package A+B isolated acceptance

Use the focused Storage, StorageUpgrade, full Debug and full Release commands at the top of this file. The HTTP fixtures use a temporary solution-independent content root. StorageDataTests uses a separate temporary SQLite database per case. Run focused tests first and retain the first compiler, Razor or runtime error with its test name.

For an isolated upgrade rehearsal, follow the closed-backup procedure above. On the **temporary copy only**, use the startup command below. An existing database with the pending StorageData migration now requires the explicit startup configuration setting. The empty-database scenario requires no setting.

```sh
dotnet run --project src/AzureScope.Web --no-launch-profile -- --urls http://localhost:5184 --Storage:AllowExistingUpgrade=true
```

Use a disposable Standard GPv2 account with a flat namespace, public access Enabled and default firewall Allow. Use synthetic local files from a temporary directory.

1. From Storage accounts open the account, then Data management → Data protection. Enable blob versioning and choose a soft-delete period. Submit an invalid retention period, verify the proposed editable fields, correct the value and save.
2. Open Data storage → Containers. Create a private container and a sibling. Upload a binary file, reload, download it and compare bytes. Replace with a different file using the confirmation control. Open Versions and snapshots and download the prior bytes.
3. Switch to a simulated identity with Reader on the group. Verify download denial. In the container IAM workflow assign Storage Blob Data Reader to that identity using Training Operator. Verify read succeeds there and is denied in the sibling. Withdraw the assignment and retry the original download URL.
4. Open Classic file shares. Create a 1 GiB Standard SMB share, add a directory and upload a synthetic file. Take a snapshot, change the live file, browse the same directory in the snapshot and verify original bytes. The quota fixture exercises a full 1 GiB logical share with 8 MiB of physical input. A manual lab can use the Copy file action to add distinct logical names backed by the same bytes.
5. Open Lifecycle management. Make a current block blob rule using a container/path prefix. Preview at a future training day and apply to one eligible object. Verify the sibling path and historical content. For Archive, use LRS or GRS. Request an online tier and use the explicit local completion control before downloading.
6. Create a separate disposable destination account/container with versioning. Enable source change feed. Under Object replication create a rule, upload a new matching source blob, and run the initial-copy action. Check the destination using its own permissions. Exercise policy removal before disabling prerequisites.
7. Restart only the temporary application and verify contents, assignments, versions, snapshots, policies, activity attribution and isolation. Capture the normal entry path and denial states in both themes. Compare against the screenshots listed in PACKAGE-AB-IMPLEMENTATION.md. Record observed results and remaining visual differences before owner acceptance.

Keep Package C and Part 8 pending until the owner reviews execution evidence and the remaining Package A+B limitations.

## Package A+B history continuation

PARTIALLY IMPLEMENTED. Earlier entries describe earlier source. See [Package A+B completion](PACKAGE-AB-COMPLETION.md) for current boundaries, references and owner evidence. Run the focused commands there including StorageHistory and the HTTP workflow, then full Debug and Release. Use scenarios A–H after the owner deferral ends.


## Closure 1 · replication and regional recovery

R1–R7 are partially implemented. See the scope, owner commands and remaining gaps in [Closure 1](CLOSURE-1-REPLICATION-DR.md). Source only. Owner execution pending.


## Closure 1.1 · recovery

HF1 passed 390/390 in Debug and Release. Use the linked recovery and upgrade filters, then both complete configurations. Browser scenarios stay deferred until the end of Part 7. See [Closure 1.1 recovery](CLOSURE-1-1-RECOVERY.md).


## Closure 1 final · partial checkpoint

Owner-confirmed HF1 baseline 400/400 in both Debug and Release. The new SMB directory copy, legacy exclusions, regional savepoint and three tests await execution. F1 and F2 are partial. F3–F7 remain open. [Remaining work and exact owner commands](CLOSURE-1-FINAL.md).


## Closure 1 Final A · partial

Owner baseline 403/403 Debug and Release. Source-only delta, runtime and browser checks pending. Use the linked isolated-copy commands and filters for the 28 authored cases and full suites. The 431 count is an estimate. [Final A evidence and owner commands](CLOSURE-1-FINAL-A.md).
