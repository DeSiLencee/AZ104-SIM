# R3.8 Data protection

Static review only. The owner reported R3.7.2-HF1 results of 13 focused and 318 each in Debug and Release with zero failures or skips. No new execution evidence.

P denotes PARTIAL, I denotes IMPLEMENTED — EXECUTION PENDING, B denotes BROWSER EVIDENCE PENDING and L denotes DOCUMENTED SIMULATION LIMITATION. S is Simulation/StoragePolicy, W is CreateCompute and _CreateStorage, M is Compute and _Protection, R is ResourceCommands and Iam/Authorization, C is ComputeService and Infrastructure/ComputeStore. Test names refer to DataProtectionTests unless prefixed by Storage. Evidence describes the local scope.

|ID|Requirement|Status|Evidence|Source and test|Gap|
|---|---|---|---|---|---|
|D01|Standard general-purpose v2|I|Blob and File|S, ServiceEligibility|Protocol and region permutations incomplete|
|D02|Premium block blob storage|I|Blob only|S, ServiceEligibility|Protocol and region permutations incomplete|
|D03|Premium file share storage|I|File only|S, ServiceEligibility|Protocol and region permutations incomplete|
|D04|Premium page blob storage|I|Neither child in lab|S, ServiceEligibility|Protocol and region permutations incomplete|
|D05|Hierarchical namespace compatibility|I|Soft delete without tracking|S, ServiceEligibility|Protocol and region permutations incomplete|
|D06|SFTP compatibility|P|HNS required|S, ServiceEligibility|Protocol and region permutations incomplete|
|D07|Blob NFS compatibility|P|HNS and LRS/ZRS|S, ServiceEligibility|Protocol and region permutations incomplete|
|D08|Redundancy compatibility|P|Existing profile allowlists|S, ServiceEligibility|Protocol and region permutations incomplete|
|D09|Blob soft delete|I|1–365 days|S, ServiceEligibility|Configuration only|
|D10|Container soft delete|I|1–365 days|S, ServiceEligibility|Configuration only|
|D11|File share soft delete|I|1–365 days|S, ServiceEligibility|Configuration only|
|D12|Blob versioning|I|Flat blob profiles|S, ServiceEligibility|Configuration only|
|D13|Change feed|I|Off or on|S, ServiceEligibility|Configuration only|
|D14|Change feed retention|P|Blank or 1–146000|S, ServiceEligibility|Finite feed maximum needs confirmation|
|D15|Point-in-time restore|I|Standard flat GPv2|S, RestoreTransition|No restore operation|
|D16|PITR retention dependencies|I|Strictly below blob days|S, RestoreTransition|No restore operation|
|D17|Version-level immutability|P|Permanent creation flag with versioning, excludes PITR|S, PermanentSupportSurvivesFileEdits|Migration and policy conflicts unverified|
|D18|Creation defaults|P|GET seeds three seven-day values|W/M, —|Portal defaults and HTTP flow pending|
|D19|Existing account defaults|I|GET copies saved settings|W/M, HistoricalSettingsPreserveAbsentRetention|Portal defaults and HTTP flow pending|
|D20|Feature dependencies|I|Disable restore before prerequisites|S, RestoreTransition|No automatic prerequisites|
|D21|Wizard navigation|P|Profile projection into wizard|W/M and _StorageSummary, —|Rendered transitions pending. Save errors reload persisted values|
|D22|Review summary|P|Capability filtered values|W/M and _StorageSummary, —|Rendered transitions pending. Save errors reload persisted values|
|D23|Existing management blade|P|Read-only child controls|W/M and _StorageSummary, —|Rendered transitions pending. Save errors reload persisted values|
|D24|Save and Discard|P|Reload after errors and Discard|W/M and _StorageSummary, —|Rendered transitions pending. Save errors reload persisted values|
|D25|Historical JSON compatibility|P|Missing fields remain absent|C, HistoricalSettingsPreserveAbsentRetention|No schema change. Fresh context tests use newly created rows|
|D26|Persistence reload|P|EF JSON conversion|C, DataProtectionIsolatedSave|No schema change. Fresh context tests use newly created rows|
|D27|Blob child authorization|P|Blob service read/write|M/R, DataProtectionIsolatedSave checks merge only|HTTP grant withdrawal and forgery suite incomplete|
|D28|File child authorization|P|File service read/write|M/R, DataProtectionIsolatedSave checks merge only|HTTP grant withdrawal and forgery suite incomplete|
|D29|Mixed child authorization|P|Merge before change checks|M/R, DataProtectionIsolatedSave checks merge only|HTTP grant withdrawal and forgery suite incomplete|
|D30|Revocation and identity changes|P|Protected form and fresh checks|M/R, DataProtectionIsolatedSave checks merge only|HTTP grant withdrawal and forgery suite incomplete|
|D31|Forged form rejection|P|Reject duplicate and unsupported fields|M/R, DataProtectionIsolatedSave checks merge only|HTTP grant withdrawal and forgery suite incomplete|
|D32|Concurrency|P|Version comparison|C, StorageProtectionPersistsBothChildrenAndRejectsStaleSave|Race and deployment child correlation pending. See DataProtectionRejectsMixedInvalidSave for invalid mixed writes|
|D33|Atomicity|P|Single commit for mixed changes|C, StorageProtectionPersistsBothChildrenAndRejectsStaleSave|Race and deployment child correlation pending. See DataProtectionRejectsMixedInvalidSave for invalid mixed writes|
|D34|Activity Log attribution|P|Child write verbs|C, StorageProtectionPersistsBothChildrenAndRejectsStaleSave|Race and deployment child correlation pending. See DataProtectionRejectsMixedInvalidSave for invalid mixed writes|
|D35|Deployment correlation|P|Creation logs and deployment|C, StorageProtectionPersistsBothChildrenAndRejectsStaleSave|Race and deployment child correlation pending. See DataProtectionRejectsMixedInvalidSave for invalid mixed writes|
|D36|Existing resource preservation|P|Copy only protection fields|C, StorageProtectionPersistsBothChildrenAndRejectsStaleSave|Race and deployment child correlation pending. See DataProtectionRejectsMixedInvalidSave for invalid mixed writes|
|D37|Negative validation|I|Reject invalid transitions|S, RestoreTransition|Integrated negative HTTP cases pending|
|D38|Regression coverage|P|14 new cases|S, RestoreTransition|Integrated negative HTTP cases pending|
|D39|Browser evidence|B|Owner only|M/W, —|No local browser run|
|D40|Simulation limitation disclosure|L|Configuration only|_Protection and labs, —|No data plane|

## Scope and evidence

The wizard alone proposes seven days for supported soft deletes. Tracking, restore and immutability start off. Omitted JSON properties keep their CLR defaults. A blank soft delete window disables that service. Enabled change feed with blank retention is indefinite. The simulator retains existing limits pending independent confirmation of finite feed limits and PITR interaction. No assumption of automatic retention extension. Version-level support requires versioning and cannot be changed on the blade. Container migration, time policies, locks, legal holds and recovery jobs are outside this model.

[Feature support](https://learn.microsoft.com/en-us/azure/storage/blobs/storage-feature-support-in-storage-accounts), [PITR](https://learn.microsoft.com/en-us/azure/storage/blobs/point-in-time-restore-overview), [version policies](https://learn.microsoft.com/en-us/azure/storage/blobs/immutable-policy-configure-version-scope), [Azure Files](https://learn.microsoft.com/en-us/azure/storage/files/storage-files-enable-soft-delete), [Storage operations](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) and [Blob soft delete](https://learn.microsoft.com/en-us/azure/storage/blobs/soft-delete-blob-enable) informed this pass. The linked portal image could not be visually inspected. Navigation and labels are Partially verified. Layout, density, spacing, icons, typography and rendered interactions are Unverified. The wizard uses explicit retention fields and manual prerequisite selection. Exact profile parity including Premium page blobs remains unverified.

Existing settings use the same JSON column and account version. No schema changes. Historical malformed settings may block edits. The management token binds identity generation, user, account and version. Read and write are management operations on blobServices/default and fileServices/default. The server merges unsubmitted services from storage. Creation and edits reuse existing logging. Independent child deployment targets and failure correlation require evidence.

## Owner commands

Expected 14 focused and 332 total in each configuration if all cases discover.

```sh
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --verbosity minimal --filter "FullyQualifiedName~DataProtection"
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --verbosity minimal
dotnet test AzureScope.sln -c Release --no-restore -m:1 --verbosity minimal
```


Storage continuation · [Part 7 A+B](../part-07/PACKAGE-AB-COMPLETION.md) adds scoped single-blob replay, journal-backed object replication, directory operations and retention locks. PARTIALLY IMPLEMENTED, owner execution pending. Historical status rows above predate this work.
