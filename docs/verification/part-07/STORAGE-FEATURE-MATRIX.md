# Storage feature matrix

## Current A2 handoff

Owner verified HF1 at 431/431 in Debug and Release. A2 is source-reviewed only, with 446 expected per configuration. Partial simulator support covers explicit HNS directories after eligible unplanned promotion, retained evidence checks and operator cleanup. No historical ACL reconstruction, flat prefix conversion or HNS planned promotion. See the individual limitations. See [A2 reconciliation and owner commands](CLOSURE-1-FINAL-A2.md).


See ../part-07-01 for existing functional, networking, authorization and protection matrices.

|Part|Status|Boundary and open work|
|---|---|---|
|7.1|PARTIAL|Existing creation and configuration preserved. Close outstanding matrix gaps and verify browser workflows.|
|7.2|PARTIAL|Same-zone-family geo and secondary read settings, two-ended replication policies and an explicit first-copy action. Continuous delivery, conversion and failover remain open.|
|7.3|OWNER EXECUTION PENDING|Container, flat block blob, binary transfer, metadata, copy, versions and snapshots. HNS data operations outside the profile.|
|7.4|PARTIAL|Explicit/inferred tiers, archive read denial, manual rehydration and prefix/age/tag lifecycle preview. Full policy expression support outstanding.|
|7.5|PARTIAL|Standard and premium classic share configuration, SMB-style local file operations, quotas and share snapshots. NFS configuration only.|
|7.6|MISSING|Key rotation, SAS issuance, restrictions and stored policies.|
|7.7|PARTIAL|Inherited service/collection IAM and per-request data authorization. Owner HTTP execution and SMB ACL support outstanding.|
|7.8|PARTIAL|Existing subnet rules and endpoints. Add request evaluation, private links and DNS.|
|7.9|PARTIAL|Expiry, recovery, versions and snapshots backed by stored content. Previous-version legal hold and unlocked retention supported locally. Full point-in-time replay and locked/default policies remain open.|
|7.10|PARTIAL|One lab added. Expand labs, transaction and migration tests and collect browser evidence.|

Redundancy navigation and workflow are **Partially verified** against [Microsoft Learn](https://learn.microsoft.com/en-us/azure/storage/common/redundancy-migration). Azure uses Data management → Redundancy. Local account navigation now groups Redundancy under Data management. Layout, hierarchy, spacing, typography, density, labels, icons and interactions are **Unverified**. No screenshot comparison available.

See PACKAGE-AB-IMPLEMENTATION.md for implementation evidence, uncovered cases and visual status. Existing Networking and Data Protection ledgers remain authoritative for their earlier objectives.

## Package A+B history continuation

PARTIALLY IMPLEMENTED. Earlier entries describe earlier source. See [Package A+B completion](PACKAGE-AB-COMPLETION.md) for current boundaries, references and owner evidence. Owner confirmed 365 previous Debug and Release cases. Migration, compilation, browser evaluation and all newer cases await execution.


## Closure 1 · replication and regional recovery

R1–R7 are partially implemented. See the scope, owner commands and remaining gaps in [Closure 1](CLOSURE-1-REPLICATION-DR.md). Source only. Owner execution pending.


## Closure 1.1 · recovery

Partial · regional images now restore deleted and displace later generations. Operator-only simulator copy, history, incremental metadata refresh and inherited Blob secondary browsing have source coverage. Remaining R1–R7 gaps and evidence are tracked in the recovery handoff. See [Closure 1.1 recovery](CLOSURE-1-1-RECOVERY.md).


## Closure 1 final · partial checkpoint

Owner-confirmed HF1 baseline 400/400 in both Debug and Release. The new SMB directory copy, legacy exclusions, regional savepoint and three tests await execution. F1 and F2 are partial. F3–F7 remain open. [Remaining work and exact owner commands](CLOSURE-1-FINAL.md).


## Closure 1 Final A · partial

Owner baseline 403/403 Debug and Release. Source-only delta, runtime and browser checks pending. F1 partial for SMB and payload destinations. F2 partial for regional checkpoints and explicit rebuild. F3 partial for interval evidence and cleanup. HNS recovery remains open. [Final A evidence and owner commands](CLOSURE-1-FINAL-A.md).
