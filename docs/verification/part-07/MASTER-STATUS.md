# Part 7 — PARTIAL

Owner R3.8 logs confirm focused 14 and full Debug and Release 332 each. New work awaits execution. See MASTER-CONTINUATION.md and STORAGE-FEATURE-MATRIX.md. Part 8 requires owner acceptance.

## Redundancy lab — BROWSER EVIDENCE PENDING

Practice AZ-104 secondary read configuration in a disposable session with account creation and write permissions. Under Storage accounts → Create choose an enabled subscription, disposable group, unique name labgeo104, East US, Standard general-purpose v2 and GRS with read access off. Review + create, then Create. Open Storage accounts → labgeo104 → Redundancy. Enable secondary reads and save. Reopen and check RA-GRS and Activity log. Disable and verify GRS. LRS lacks a secondary region. Azure replicates asynchronously, this exercise changes metadata only. Delete only the disposable account. Reuse the existing part-07-01 Data Protection labs for retention settings.

## Package A+B source checkpoint

Persistent local Blob and classic File share workflows, inherited child IAM, version/snapshot recovery, manual lifecycle preview and initial replication are present in source. Full operational and visual acceptance is pending. Use PACKAGE-AB-IMPLEMENTATION.md for the workstream ledger and OWNER-VERIFICATION.md for the isolated validation procedure. Package C remains on hold.
