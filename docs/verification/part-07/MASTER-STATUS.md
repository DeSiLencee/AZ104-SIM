# Part 7 — PARTIAL

## Current A2 handoff

Owner verified HF1 at 431/431 in Debug and Release. A2 is source-reviewed only, with 446 expected per configuration. Final A, Closure 1 and Part 7 remain open. F1, F2 and F3 are partial. Browser acceptance remains deferred. See [A2 reconciliation and owner commands](CLOSURE-1-FINAL-A2.md).


Owner R3.8 logs confirm focused 14 and full Debug and Release 332 each. New work awaits execution. See MASTER-CONTINUATION.md and STORAGE-FEATURE-MATRIX.md. Part 8 requires owner acceptance.

## Redundancy lab — BROWSER EVIDENCE PENDING

Practice AZ-104 secondary read configuration in a disposable session with account creation and write permissions. Under Storage accounts → Create choose an enabled subscription, disposable group, unique name labgeo104, East US, Standard general-purpose v2 and GRS with read access off. Review + create, then Create. Open Storage accounts → labgeo104 → Redundancy. Enable secondary reads and save. Reopen and check RA-GRS and Activity log. Disable and verify GRS. LRS lacks a secondary region. Azure replicates asynchronously, this exercise changes metadata only. Delete only the disposable account. Reuse the existing part-07-01 Data Protection labs for retention settings.

## Package A+B source checkpoint

Persistent local Blob and classic File share workflows, inherited child IAM, version/snapshot recovery, manual lifecycle preview and initial replication are present in source. Full operational and visual acceptance is pending. Use PACKAGE-AB-IMPLEMENTATION.md for the workstream ledger and OWNER-VERIFICATION.md for the isolated validation procedure. Package C remains on hold.

## Package A+B history continuation

PARTIALLY IMPLEMENTED. Earlier entries describe earlier source. See [Package A+B completion](PACKAGE-AB-COMPLETION.md) for current boundaries, references and owner evidence. Owner confirmed 365 previous Debug and Release cases. Migration, compilation, browser evaluation and all newer cases await execution.


## Closure 1 · replication and regional recovery

R1–R7 are partially implemented. See the scope, owner commands and remaining gaps in [Closure 1](CLOSURE-1-REPLICATION-DR.md). Source only. Owner execution pending.


## Closure 1.1 · recovery

**Partially verified** · HF1 baseline 390/390 Debug and Release. Recovery implementation and ten new cases are awaiting owner execution. DR1–DR7 and Part 7 remain open. See [Closure 1.1 recovery](CLOSURE-1-1-RECOVERY.md).


## Closure 1 final · partial checkpoint

Owner-confirmed HF1 baseline 400/400 in both Debug and Release. The new SMB directory copy, legacy exclusions, regional savepoint and three tests await execution. F1 and F2 are partial. F3–F7 remain open. [Remaining work and exact owner commands](CLOSURE-1-FINAL.md).


## Closure 1 Final A · partial

Owner baseline 403/403 Debug and Release. Source-only delta, runtime and browser checks pending. Resume at the outstanding Final A dependency, recovery and HTTP evidence rows before Final B. [Final A evidence and owner commands](CLOSURE-1-FINAL-A.md).
