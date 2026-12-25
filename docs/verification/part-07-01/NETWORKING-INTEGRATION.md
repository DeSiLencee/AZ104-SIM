# Part 7.1 R3.7 Storage networking

Static checkpoint. Owner execution pending. Azure Portal path follows Storage accounts → Create → Networking → Review + create, or Storage accounts → account → Networking. Edit endpoints under Virtual networks → VNet → Subnets → subnet → Service endpoints. Save None before selecting the other service. Browser, screenshots, layout, hierarchy, spacing, typography, density, icons, labels and interactions are **Unverified**. Functional workflow is **Partially verified** from documentation and source only.

## Platform evidence

- [Storage firewall](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security) documents 400 virtual network rules separately from 400 IP rules, cross-subscription and cross-tenant support, endpoint exclusivity and paired-region disaster recovery. The simulator requires enabled subscriptions in one directory. No traffic, failover or secondary endpoint is evaluated.
- [Virtual network rules](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security-virtual-networks) describes subnet deletion cleanup. GUID links cascade locally. Endpoint removal alone retains the configured rule. Account deletion cascades only account links. Local version invalidation is an EF safeguard.
- [Service endpoints](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-network-service-endpoints-overview) and [region list](https://learn.microsoft.com/en-us/azure/reliability/regions-list) inform the regional and Global choices. StoragePolicy admits East US and West Europe. RegionCatalog includes North Europe but omits West US. No profile expansion. Compatibility describes configuration eligibility only.
- [Storage built-in roles](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/storage) documents Microsoft.Network/virtualNetworks/subnets/joinViaServiceEndpoint/action. [Network operations](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking) also lists joinViaServiceEndpoint/action. Preserve the existing management catalog. Portal discovery uses VNet and subnet read, association adds the child join, endpoint edit uses child write. Account read opens the blade and account write saves its ACL. Removal uses account authorization and membership, without a linked endpoint edit. Registration prerequisites for this precise cross-subscription workflow remain unresolved.

## Locations and coverage

Policy = StorageNetworkPolicy. Rules = ComputeService.UpdateRules and StorageNetworkPolicy.Save. Subnet = Core/Network.cs. Editor = Networks and _NetworkEditor. Commands = ResourceCommands. Picker = _StorageNetwork and storage-network.js. Blade = ComputeModel and _Storage. Review = CreateComputeModel and _CreateStorage. Store = ComputeStore. Context = AppDbContext async save and Store. Tests = StorageTests and EnforcementTests.

Eligibility = StorageEndpointEligibilityUsesCuratedRegions. SharedPair = StorageSharedPairCleanupPreservesOtherRulesAndBothAccounts. Reload = StorageEndpointAndRulesSurviveReloadUntilSubnetDeletion. Across = StorageRuleAcrossSubscriptionsRequiresCurrentNetworkVersion. Grant = StorageNetworkingRequiresLinkedGrantAtPostAndRejectsReplay. Catalog = EvaluationTests endpoint operation cases. Firewall = existing Storage firewall and networking history tests. References identify related coverage, including indirect tests. Every new assertion awaits execution.

R3.7 historical counts were E 10, I 13, P 16, M 1. R3.7.1 counts are E 10, I 17, P 12, M 1. L and B are zero. E means existing and preserved, I means implemented with execution pending, P means partial and M means missing.

|ID|Requirement|Status|Location|Coverage|Limit or next action|
|---|---|---|---|---|---|
|N01|Regional endpoint|IMPLEMENTED — EXECUTION PENDING|Policy|Eligibility|Same-region curated accounts|
|N02|Global endpoint|IMPLEMENTED — EXECUTION PENDING|Policy|Eligibility|No data-plane simulation|
|N03|Regional pair|IMPLEMENTED — EXECUTION PENDING|Policy|SharedPair|West Europe account and North Europe VNet only|
|N04|Endpoint exclusion|EXISTING AND PRESERVED|Subnet|Reload|One service per subnet|
|N05|Enable endpoint|EXISTING AND PRESERVED|Editor|Reload|Check standalone portal save|
|N06|Remove endpoint|EXISTING AND PRESERVED|Editor|Reload|Check confirmation and discard|
|N07|Replace endpoint|IMPLEMENTED — EXECUTION PENDING|Editor|Reload|Remove and save before adding|
|N08|Preserve subnet|IMPLEMENTED — EXECUTION PENDING|Editor|Topology|Execute with NIC, NSG, peer, sibling and stale version|
|N09|Select subnet|IMPLEMENTED — EXECUTION PENDING|Picker|Grant|Check wizard binding|
|N10|Select VNet|IMPLEMENTED — EXECUTION PENDING|Picker|Grant|Check filtering in browser|
|N11|Cross subscription|EXISTING AND PRESERVED|Rules|Across|Run cross-subscription POST|
|N12|Directory and state|IMPLEMENTED — EXECUTION PENDING|Rules|Across|Add disabled and foreign-directory fixtures|
|N13|Registration|MISSING|Subscription|ARM references below|Resolve cross-provider state before enforcing registration|
|N14|VNet discovery|PARTIAL|Inventory|HTTP|Exercise disabled and group-inherited discovery|
|N15|Subnet discovery|PARTIAL|Inventory|HTTP|Assignment model only supports parent-derived entitlements|
|N16|Linked grant|PARTIAL|Commands|HTTP|Exercise join-only and endpoint-write denial|
|N17|Endpoint write|EXISTING AND PRESERVED|Commands|Catalog|Exercise join without subnet write|
|N18|Revocation|PARTIAL|Commands|HTTP|Add nested membership and custom-role withdrawal at final create|
|N19|Forged links|PARTIAL|Commands|HTTP|Add second real subscription and creation POST tampering|
|N20|Stable identity|EXISTING AND PRESERVED|Rules|Reload|GUID composite key|
|N21|Duplicate prevention|IMPLEMENTED — EXECUTION PENDING|Rules|Across|Run duplicate rollback|
|N22|Multiple rules|IMPLEMENTED — EXECUTION PENDING|Rules|SharedPair|Check 400 boundary|
|N23|Independent removal|IMPLEMENTED — EXECUTION PENDING|Blade|Across|Exercise protected removal in HTTP|
|N24|Retain rules after endpoint removal|EXISTING AND PRESERVED|Editor|Reload|No connectivity evaluation|
|N25|Subnet deletion|IMPLEMENTED — EXECUTION PENDING|Context|SharedPair|Check fresh version and surviving rules|
|N26|VNet deletion|IMPLEMENTED — EXECUTION PENDING|Context, Networks|Cleanup|Run VNet deletion and unloaded cascade|
|N27|Account deletion|IMPLEMENTED — EXECUTION PENDING|ComputeStore|Cleanup|Run multi-link account group deletion and check endpoint retention|
|N28|Mixed group deletion|PARTIAL|Networks.DeleteGroup|Cleanup|Check direct assignments, unrelated resources and FK integrity explicitly|
|N29|Recreation|IMPLEMENTED — EXECUTION PENDING|Store|Cleanup|Execute name reuse and fresh link checks|
|N30|Restricted links|PARTIAL|ComputeModel|HTTP|Check expiry, other account and changed visibility|
|N31|IP firewall|EXISTING AND PRESERVED|Rules|SharedPair|Check mode round trips|
|N32|Exceptions and routing|EXISTING AND PRESERVED|Rules|Firewall|Check historical preservation|
|N33|Access transitions|PARTIAL|StorageNetworkPolicy|Modes|Exercise browser discard and wizard correction|
|N34|Account version|IMPLEMENTED — EXECUTION PENDING|Context|Grant|Exercise cascade stale POST|
|N35|VNet version|EXISTING AND PRESERVED|Rules|Across|Exercise endpoint change after review|
|N36|Transaction|PARTIAL|Context|Cleanup, Race, Topology|Run competing contexts and extend to overlapping endpoint and link writes|
|N37|Review|PARTIAL|CreateComputeModel|Topology, HTTP|Exercise create-review switch, recovery and revocation in wizard|
|N38|Activity attribution|PARTIAL|ResourceCommands|HTTP, Modes, Topology, Race|Check denial, deployment correlations and no-op caller over HTTP|
|N39|Reload|IMPLEMENTED — EXECUTION PENDING|Context|Reload|Run independent context checks|
|N40|Regression coverage|PARTIAL|Tests|All cases below|Execute both configurations and close remaining evidence gaps|

## R3.7.1 targeted closure

The owner reported 303 passed, zero failures and zero skips for each R3.7 solution configuration. Debug took 12 seconds and Release took 13 seconds. Both exited 0 and built five projects. StorageTests line 642 produced xUnit2031 in each run. The predicate overload now preserves the unique child assertion. All R3.7.1 cases await owner execution. The four status changes above concern authored implementation and regression cases. No R3.7.1 runtime or visual result is available.

|Alias|Test in StorageNetworkClosureTests.cs unless indicated|Evidence sought|
|---|---|---|
|Cleanup|StoragePrincipalCleanup|Two accounts and two rules each. Actual VNet and resource group deletes, independent NIC dependency, conflicting parent cleanup, duplicate composite key, unloaded FK cascade, stale form and same-name replacements.|
|Topology|EndpointEditingPreservesAllocatedTopology|Subnet edits, allocations, sibling and peer retention, rejected replacement, stale selection and endpoint removal after review.|
|Race|CompetingFirewallUpdatesCommitOneVersionAndOneAuditWrite|Separate SQLite contexts preloading the same token, synchronized release, bounded wait and independent winner reload. Scheduling and actual lock contention await execution.|
|Modes|HiddenFirewallChangesFailWithoutRemovingRetainedRules|Selected, all, disabled and selected again, preserved link and firewall, hidden edits, no-op and local audit rows.|
|HTTP|EnforcementTests.StorageNetworkingRequiresLinkedGrantAtPostAndRejectsReplay|Valid form verification tokens with live command checks. Account and linked denials, tampered scope/version, replay, restricted projection, session transfer, second identity, revoked account grant and protected removal.|

Cleanup is a local relationship policy. Deleting a network can rotate a surviving account version in the same async save. A database cascade produces no synthetic account write event. Endpoint edits have a subnet target. Saving a Storage rule uses the account target. Audit assertions distinguish direct service fixture defaults from preview identity attribution. Creation and endpoint operations do not model traffic.

The picker posts the selected child with its parent ID, subscription ID and VNet version. The command resolves real ownership from the store. Same-directory enabled subscriptions remain eligible. The picker requires subscription discovery. Existing inaccessible links have no removal control. Refresh and use an identity with discovery and account write to manage an individual link. No aggregate removal is available.

### N13 provider evidence

[ARM registration](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/resource-providers-and-types) describes subscription registration, automatic registration on some workflows, regional readiness and provider /register/action permission. The [provider map](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/azure-services-resource-providers) associates Microsoft.Storage with the account and Microsoft.Network with the VNet in their hosting subscriptions. [Service endpoints](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-network-service-endpoints-overview) support separate subscriptions. [Storage network rules](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security-virtual-networks) use the subnet identity. These sources do not establish a symmetric registration requirement or a precise extra registration on the opposite subscription for this service endpoint workflow.

No subscription provider inventory or regional registration state exists locally. Account creation, endpoint edits and firewall links simulate their existing checks without registering providers. A separate subscription capability milestone needs operation-specific evidence for registration on each side, persisted state, compatibility for earlier labs, verified registration permissions and execution-time checks. No registration result is simulated.

### Evidence still required

The original R3.7 table and references provide historical context. Outstanding cases include independent sibling assignments, hidden subscription variants, custom roles and nested groups, disabled identities after review, expiration, token substitution between accounts, linked create authorization through the wizard, deletion of reviewed subnets before commit, simultaneous link changes, group role cleanup and complete event and deployment correlation. Discovery uses an exact child path with inherited assignments. The local scope store lacks separate subnet assignment roots. Database uniqueness and sequential snapshots do not establish overlapping execution. HTTP markup, Razor binding, JavaScript transitions, Discard, rendered typography, density, spacing, labels and interactions remain **Unverified**. No schema or migration change.


## R3.7.2 — Partial

OWNER-EXECUTED BASELINE VERIFIED for R3.7.1-HF1. Focused Debug 6/6, full Debug 311/311 and full Release 311/311. All five projects compiled, zero failed or skipped, no warnings detected. R3.7.2 execution pending.

Classification unchanged across N01–N40. 10 preserved, 17 implemented, 12 partial and 1 missing. N13 registration remains missing and N15 independent child scope remains partial. Both are architectural gaps.

|Requirement (all PARTIAL)|New evidence awaiting execution|Outstanding|
|---|---|---|
|N14|Second session restricted response|Group discovery and withdrawal, disabled and mixed selector inventory|
|N16|Reader plus Storage Account Contributor on VNet, unchanged endpoint|Custom and inherited grants, unrelated scope, endpoint write denial|
|N18|Direct group-scope role withdrawal|Nested membership, role edits, disabled caller, linked and subscription changes after review|
|N19|Same-directory secondary subscription at compute boundary|Real paired HTTP substitutions and creation tampering|
|N28|SQLite foreign_key_check after cleanup|Direct assignment lifecycle and unrelated mixed resources|
|N30|Loss of both parent and inherited read after token issuance|Other account, recreated link, expiry and count inference|
|N33|Invalid review, Networking step, corrected submission|Discard and rendered client behavior in R4|
|N36|Independent committed deletion, replacement and disablement before association|Overlapping topology writers and rollback|
|N37|Switch away and back before Create|Submit while switched and recover through fresh review|
|N38|Create caller, target and correlation, rejected association success count|Deployment correlation, endpoint and failure attribution|
|N40|Static review only|Owner execution, warnings and remaining cases|
