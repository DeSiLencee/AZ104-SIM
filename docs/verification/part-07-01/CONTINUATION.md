# R3.7.1-HF1 — Awaiting owner verification

Static review only. Owner baseline in each configuration was 309/311 passing.
Both repairs affect existing test fixtures. Production code and case count are unchanged.

- StorageNetworkClosureTests.cs — NIC allocation advances the VNet version.
  Use the persisted post-allocation version to exercise the external NIC dependency
  and verify the blocked deletion preserves VNet identity and version. Refresh
  the confirmation version after detach. Successful subnet cleanup retains both
  account IDs and settings, removes links and advances account versions.
- EnforcementTests.cs — Reader and Network Contributor on linkednet permit
  discovery in the shared layout's portal-catalog via PortalInventory.Networks().
  Check discovery before revoking both grants, then check full-response isolation
  and restore Network Contributor before subscription Reader and removal tests.
  No unauthorized disclosure identified. Owner Debug and Release runs pending.

# Part 7.1-R2 — Awaiting owner regression

Owner baseline before edits: Debug build passed (5 projects), Storage 13/13,
complete Debug 240/242 passed, 2 failed, 0 skipped.

- DirectoryTests.UpgradeFromComputeKeepsSubscriptionAndResourceHistory:
  current compute loader requested Settings on the Compute schema before
  initialization. StorageAccounts adds Settings. Seed the historical resource
  graph with compatible SQL, compare projected snapshots at Compute and Directory,
  then verify full entity loading after startup migration.
- PortalTests.CatalogHasUniqueIdsAndConsistentLinks: explicit availability
  expectation omitted storage-accounts despite supported service list route.
  Added that ID to the independent expectation.

Only test sources changed. No migration or learner database changes.
R2 execution deferred. Owner to rebuild Debug and run full Debug regression,
confirm both fixes and all 13 Storage cases. Browser comparison (screenshots/),
final data safety verification and Part 7.1 documentation remain pending.

## R2.1 — Focused Debug test passed

Owner R2 baseline 241/242. Directory fixture lacked an independent NSG.
Added previous-nsg via Networks.Create alongside previous-net. All assertions
and historical compute SQL preserved. UpgradeFromComputeKeepsSubscriptionAndResourceHistory
passed once (1 passed, 0 failed, 0 skipped). Owner Debug and Release regressions pending.

## R3 inventory
Owner R2.1 Debug and Release each built five projects and passed 242/242, zero skipped.
Static inventory complete. Correct blob event target and blade filtering, test role separation next.

R3 correction staged. Child event ID, account log inclusion, lifecycle assertion and six-role evaluator test added. Focused run next.

R3 run 1: dotnet test tests/AzureScope.Tests --no-restore --filter FullyQualifiedName~AzureScope.Tests.GroupTests.Storage
MSB1025 named pipe Bind permission denied (13), cancellation requested, no test summary or confirmed exit.
Resume on owner machine after process termination with -m:1 appended to avoid parallel MSBuild workers.
Stop after that focused attempt. Review matrices before further changes. No R4 yet.

## R3.1 policy checkpoint
Owner superseded the sandbox result with 14/14 focused Storage passes, exit 0, five projects, 2 seconds, no skips. Earlier full Debug and Release 242/242 each predate R3.
Four profiles and backward-compatible JSON fields added. Next wire wizard, configuration, summary and GroupTests. Owner runs all verification.

### R3.1 implementation and test checkpoint
StoragePolicy now supplies profiles to the wizard and blades. Persisted settings, review, Configuration, summaries and conditional controls updated. ComputeStore still uses the existing JSON conversion and version token. No migration or IAM edits. Preserve R3 blob child event and role test.
GroupTests additions: StoragePremiumProfiles, StorageNamespaceAndProtocolDependencies, StoragePreviousSettingsKeepExplicitSecurityChoices and StorageAdvancedReviewSaveAndStaleConfiguration. Static edits only. Owner verification pending for compilation, assertions, Razor binding, stale-save behavior and browser interaction. Run from the solution directory:

    dotnet test tests/AzureScope.Tests/AzureScope.Tests.csproj -c Debug --no-restore -m:1 --filter "FullyQualifiedName~AzureScope.Tests.GroupTests.Storage" --verbosity minimal

Next verify the owner result and review the R3.1 matrix addendum. No new full-suite count. Linked network validation belongs to R3.2, failover to 7.2, visual checks to R4. No browser work or test execution in R3.1.

## R3.2 domain checkpoint
Owner R3.1 verified 21/21 Storage, 0 failed/skipped, five projects, exit 0, 2 seconds. Full Debug and Release 242 each predate R3.
StorageFirewall settings JSON, public access/default action separation and bounded IPv4 policy added. Next connect review and authorized write. Subnet lacks durable endpoint configuration. No migration introduced.

### R3.2 integration checkpoint
Create review now normalizes firewall inputs before stamping. Networking uses ResourceCommands, ComputeService version and subscription checks, management write history and a network-only field allowlist. Added the service endpoint join operation to the existing catalog for permission evaluation. The VNet workflow remains unavailable. Subnet and NetworkStore have no durable service endpoint list. Stop before an endpoint schema change. No topology mutations or invented joins.

### R3.2 test checkpoint
Authored GroupTests.StorageFirewallPublicRangesAndLimits, StorageFirewallRejectsUnsupportedInput, StorageFirewallHistoricalDefaultsAndInvalidModes, StorageNetworkingReviewTransitionsAndWriteHistory and StorageNetworkManagementAndServiceEndpointScopes. All R3.2 execution pending. Owner command from the solution root:

    dotnet test tests/AzureScope.Tests/AzureScope.Tests.csproj -c Debug --no-restore -m:1 --filter "FullyQualifiedName~AzureScope.Tests.GroupTests" --verbosity minimal

Use this broader group filter for IAM/network fixture coverage as well. For Storage alone use FullyQualifiedName~AzureScope.Tests.GroupTests.Storage. Confirm field binding across wizard steps, review-stamp change rejection, stale saves, caller and target history. Resume R3.2 with endpoint persistence design review before enabling any subnet actions. See functional and authorization addenda for outstanding cases.

## R3.2 owner regression and Section 0 correction

Owner GroupTests Debug run built all five projects. Exit 1, 92 passed, 1 failed, 0 skipped in 7 s. EvaluationTests.cs:109, OperationFixturesPreservePlaneAndBlockBoundaries expected 97 distinct operations and found 98.

Source diagnosis: the independent expectation omitted R3.2's Microsoft.Network/virtualNetworks/subnets/joinViaServiceEndpoint/action. The embedded AzureOperations JSON has 98 rows and 98 case-insensitive IDs. Excluding that one management operation leaves 97 (91 management and 6 data). Current management counts are Authorization 10, Compute 17, Insights 5, Network 29, RecoveryServices 6, Resources 16 and Storage 9. Data consists of Insights 1 and Storage 5. The 29 Network entries include the distinct generic subnets/join/action. The same endpoint join in verified-expressions.txt is validation metadata, not a second evaluator row.

Correction limited to tests/AzureScope.Tests/EvaluationTests.cs and this checkpoint. Expected 97 → 98, exact total and unique counts, Network management count and data count. StorageServiceEndpointJoinIsSubnetManagementOnly pins the canonical spelling, scope, plane, existing explicit Storage Account Contributor inclusion, sibling denials, block-local exclusion, independent regrant, data-only denial and validation-only joinLoadBalancer/action. R3.2 linked planner test continues to cover a concrete child. No changes to roles, evaluator, catalog, wildcard logic or production commands in this correction.

[Microsoft.Network provider operations](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) and [Storage Account Contributor](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/storage#storage-account-contributor) confirm the subnet management action. The grant requires a covering assignment and does not authorize an endpoint update or blob access. No known ambiguity for this identifier. Historical comparison is limited to the recorded R3.2 change and current source without an independent archived 97-ID snapshot. Keep validation-only entries separate and update exact counts, scope, plane and exclusion fixtures with each future catalog change.

Owner rerun pending. No compilation or test execution in this correction. The supplied attachment ends after Section 0. Resume at Section 1 on receipt of the remaining milestone instructions.

## Integrated Storage checkpoint · partial · 2026-12-25

This supersedes earlier statements about unavailable subnet persistence and creation-only blob retention. All entries below are static inspection or authored code. No build, execution, database update, UI capture or visual acceptance.

### A · Partially verified
Virtual networks → Subnets → edit existing subnet → Service endpoints. Explicit confirmation and existing VNet version. Storage accounts → Create → Networking or account → Networking → selected networks → Add existing virtual network. Rules use stable keys and retain existing firewall preferences. Removing the endpoint leaves the link configured with a missing prerequisite. Deleting either principal cascades only its links. Verify direct and mixed group deletion, recreation and account refresh in separate contexts. Missing paired-region and cross-subscription selection, registration checks, standalone endpoint operation, accessible orphan removal, exact per-child visibility and provider cleanup events. Same-subscription and same-region regional endpoint restrictions are simulator limits. No network traffic evaluation.

### B · Partially verified
Create → Data protection and Storage account → Data management → Data protection. See functional matrix. New nullable retention fields and false flags in the existing Settings JSON preserve historical opt-ins. No object operations. Verify wizard navigation, hidden controls, default values, review, Save and Discard with each profile. Outstanding finite change feed retention, service-specific defaults, prerequisite automation, immutable migration and policy conflicts. Portal screenshot and local browser comparison remain Unverified.

### C · Partially verified
See AUTHORIZATION-VERIFICATION.md. Reuse existing preview identity transaction and training mode. Still test grant changes after review, scope-specific child reads, account discovery and Activity Log isolation.

### D · Unverified
Hand-authored 20261226000100_StorageNetworks follows 20261225000100_StorageAccounts. Nullable endpoint on Subnets and empty StorageSubnetRules with composite key and reverse index. Existing account rows retain JSON. No learner migration applied. Down removes the new configuration. Verify on disposable databases only. Version checks cover account changes and submitted VNet versions on link addition. Database cascades do not independently advance an account version. Verify EF derived navigation loading and foreign key cascades, SQLite contention and operator races. No claim of atomicity beyond the existing save/command boundaries.

### E · Tests authored, unexecuted
StorageRetentionBoundaries, StorageRestoreRequiresAllPrerequisitesOnEveryUpdate, StorageEndpointAndRulesSurviveReloadUntilSubnetDeletion, StorageProtectionPersistsBothChildrenAndRejectsStaleSave. Extended proposed service scope coverage, catalog counts and migration ordering. Existing upgrade test now exercises the immediately prior schema. Restore separate pre-Storage upgrade coverage alongside the previous boundary, add a populated legacy settings fixture, independent fresh migration checks, revoked grants, full lifecycle, forged forms, stale subnet versions and mixed deletion regressions. Fresh contexts are reload checks only.

Changed file inventory relative to src/AzureScope.*

- Core/Network.cs, Storage.cs
- Infrastructure/ComputeStore.cs, Migrations/20261226000100_StorageNetworks.cs
- Simulation/ComputeCatalog.cs, ComputeService.cs, Networks.cs, StoragePolicy.cs, StorageNetworkPolicy.cs, Iam/Authorization.cs, Iam/operations.json
- Web/Identity/ResourceCommands.cs, Pages/{ActivityLog,Compute,CreateCompute}.cshtml.cs, Pages/Shared/_{CreateStorage,Network,NetworkEditor,Protection,Storage,StorageNetwork,StorageSummary}.cshtml, wwwroot/js/{storage,storage-network}.js
- tests/AzureScope.Tests/{StorageTests,EvaluationTests,ManagementTests}.cs and the three Part 7.1 checkpoint documents.

Owner verification from repository root with isolated test databases

```sh
dotnet test tests/AzureScope.Tests/AzureScope.Tests.csproj -c Debug --no-restore -m:1 --filter "FullyQualifiedName~Storage|FullyQualifiedName~OperationFixturesPreservePlaneAndBlockBoundaries" --verbosity minimal
dotnet test tests/AzureScope.Tests/AzureScope.Tests.csproj -c Release --no-restore -m:1 --filter "FullyQualifiedName~Storage|FullyQualifiedName~OperationFixturesPreservePlaneAndBlockBoundaries" --verbosity minimal
dotnet test AzureScope.sln -c Debug --no-restore -m:1 --verbosity minimal
dotnet test AzureScope.sln -c Release --no-restore -m:1 --verbosity minimal
```

Resume at linked selection and lifecycle tests, then protection capability gaps and authorization isolation. No owner design decision currently blocks work.

### Integrated Storage Razor correction and historical schema regression

Owner confirmed Razor compilation resolved across all five projects. Debug 286/288 (12 s) and Release 286/288 (11 s), each with two failures, zero skipped and exit 1. Both fix2 logs independently identify the missing Subnets.StorageEndpoint during Networks.Create in each fixture, before the upgrade. Directory's historical NetworkStore.Load would also select that column. No production migration defect was demonstrated.

- ComputeTests retains ResourceManagement + Networking, explicitly advances to Compute, then runs current startup. DirectoryTests retains Compute → Directory → current, including the linked compute projection before Settings exists, with explicit network projections before StorageNetworks.
- HistoricalSchemaFixtures uses parameterized Networking-era inserts with events and deployments. Existing assertions retained. Historical migration tests must prepare and read data with schema-compatible columns and use current entity persistence only after its required migration boundary.
- StorageTests pins CustomRoles before StorageAccounts for the linked VM and direct grant regression. Separate StorageAccounts → StorageNetworks startup coverage checks populated account JSON, firewall IP and routing, ownership, unrelated network and subnet identity, null endpoint, empty rules and foreign keys. Disposable SQLite databases only.
- Test and checkpoint edits only. Owner Razor edits preserved. Focused and full Debug and Release verification pending. Resume the existing integrated Storage checkpoint after verification.


## R3.6 partial checkpoint — execution pending

Owner-confirmed historical baseline after fixture corrections was 289 passed, zero failed and zero skipped in each of Debug and Release. All five projects compiled. R3.6 edits have only received bounded static review. Owner execution pending.

New work covers cross-subscription rule selection in one simulated directory, retaining reviewed VNet versions, child-specific protection editing and finite change feed retention. Existing endpoint persistence, linked permission checks, firewall normalization, optimistic versions, child event routing and historical fixtures remain the starting point.

Continue R3.6 before R4. Prioritize linked authorization and stale review regression through normal entry points, concurrent network and account writes, rollback and failure attribution. Then check inventory isolation, deletion lifecycle, capability defaults and form transitions. Browser and visual acceptance remain pending.


## R3.7 Storage networking

Owner baseline R3.6 Debug and Release 293 passed in each configuration. R3.7 static only. No execution, schema or fixture changes.

1. Authorization checkpoint. Review includes caller identity. Protected removal uses account, version and acting identity. Resume with child visibility and token replay.
2. Endpoint checkpoint. Compatibility uses curated regions and explicit pairs. Verify the paired configuration and service replacement in the owner environment.
3. Lifecycle checkpoint. Async tracked subnet deletion rotates surviving linked account versions. Check SQLite races and mixed deletion rollback.
4. Review checkpoint. Inspect live region labels, linked review, inaccessible rules and stale submissions after owner validation.
5. Coverage checkpoint. Start with the ledger tests, then both solution configurations. Resolve N13 and the partial rows before closure. See [networking ledger](NETWORKING-INTEGRATION.md).

## R3.7.1 targeted continuation

Owner R3.7 results were 303 passed, 0 failed, 0 skipped in each configuration. R3.7.1 static checkpoint only. Run the solution in Debug and Release and record analyzer output and the new HTTP and isolated SQLite results. Registration and the partial rows remain open. Browser acceptance stays with the owner. See the [networking ledger](NETWORKING-INTEGRATION.md).


## R3.7.2 — Partial

OWNER-EXECUTED BASELINE VERIFIED for R3.7.1-HF1. Focused Debug 6/6, full Debug 311/311 and full Release 311/311. All five projects compiled, zero failed or skipped, no warnings detected. R3.7.2 execution pending.

Run the focused Storage and CrossSubscriptionLink tests, then full Debug and Release. R3.7.2 is partial. See NETWORKING-INTEGRATION.md for open evidence. R3.8 has not started.

## R3.7.2-HF1 — Awaiting owner verification

Owner R3.7.2 focused Debug baseline was 9/13 passing, four failures, zero skipped, exit 1. Full runs deferred. Static repairs only, 318 cases expected.

- StorageNetworkClosureTests.cs — valid keeps the persisted eastus regional endpoint. Only replaced removes it, reloads and saves Global via separate Subnet commands. The original version must fail with the stale VNet message.
- EnforcementTests.cs — correct104 reached creation. Load Group for the computed ArmId and correlate the successful write with its deployment target. alternate104 inherited subscription Reader. Verify the authorized control, withdraw that grant and verify full-response isolation before continuing the original session's revocation and replay checks.

Run the same focused 13 in Debug before full Debug and Release. No production changes.

## R3.8 — Partial

Run the focused and full commands in the matrix. Networking remains open for N13 provider registration, R3.9 N14/N15/N16/N18/N19/N28/N30/N36/N37, R4 N33, R3.10 N38 and R5 N40. Reuse the session binding and child logging evidence when evaluating later work. [Evidence and gaps](DATA-PROTECTION-MATRIX.md)
