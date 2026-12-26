# R3 functional inventory
VERIFIED here means focused historical test evidence for the stated scope. All edits await compilation. Browser work reserved for R4.

|Section and requirement|Status|Evidence and outstanding work|
|---|---|---|
|6 Home, Azure services, All services, aliases, search|IMPLEMENTED BUT PARTIALLY VERIFIED|ServiceCatalog.cs available storage-accounts, storage/blob. Exercise each route.|
|6 Marketplace, Create a resource, group context, recents, favorites|EVIDENCE GAP|Trace entry points and restricted identities individually.|
|6 All resources, group lists, direct ID|IMPLEMENTED BUT PARTIALLY VERIFIED|PortalInventory.Compute, ComputeModel.OnGetAsync filter by visibility. Check counts before filtering, paging and export.|
|6 list search, filters, sort, pagination, columns, CSV|EVIDENCE GAP|ComputeViews defines columns. Test preferences, escaping and restricted rows.|
|6 persisted ARM identity and group|VERIFIED|StorageLifecycleAndInheritedManagementAccess, ComputeStore discriminator and Settings JSON|
|7 Basics, Advanced, Networking, Data protection, Security, Encryption, Tags, Review + create|IMPLEMENTED BUT PARTIALLY VERIFIED|CreateComputeModel.Steps and _CreateStorage. Recheck official order, subscription/group binding, inline creation and review round trip.|
|7 ASCII name boundaries, duplicate in sibling group|VERIFIED|StorageNamespaceRejectsInvalidNames, StorageCapabilityBoundaries, lifecycle|
|7 global uniqueness|IMPLEMENTED BUT PARTIALLY VERIFIED|ComputeService.Create generic unavailable error, ComputeStore filtered unique index. Race two connections and test separate subscriptions.|
|7 Standard StorageV2, Premium block/file, LRS/ZRS, standard GRS/GZRS with optional RA, Hot/Cool|IMPLEMENTED BUT PARTIALLY VERIFIED|StoragePolicy.Validate, storage.js, capability tests. Add Premium block and forged child cases.|
|7 regions, page blobs|SIMULATION LIMITATION|East US and West Europe profile only. Premium page blobs missing. Verify regional evidence before expansion.|
|8 secure transfer, TLS 1.2, anonymous, Shared Key, Entra preference, tier|IMPLEMENTED BUT PARTIALLY VERIFIED|StorageSettings, _StorageSecurity, StoragePolicy.Configure. FileStorage rejects anonymous and blob retention. Check defaults, forged POST and switching parents.|
|8 copy scope, HNS, SFTP, NFS, cross-tenant replication|MISSING|No corresponding persisted StorageSettings. Verify eligibility before implementing.|
|9 public enabled/disabled, Microsoft routing|SIMULATION LIMITATION|StoragePolicy only records configuration. No traffic evaluation.|
|9 selected networks, subnet joins, region/service checks, IP rules, linked authorization and deletion guard|MISSING|No Storage network references in settings. Validate without modifying topology when added.|
|9 blob retention|IMPLEMENTED BUT PARTIALLY VERIFIED|BlobDays 1–365 stored inline, blobServices/write planned separately. Child event corrected in R3. Verify separate child read scope.|
|9 container/share retention, versioning, change feed, restore prerequisites, immutability|MISSING|StorageSettings lacks child policies. Verify ownership, ranges and dependencies.|
|9 Microsoft keys, infrastructure encryption|IMPLEMENTED BUT PARTIALLY VERIFIED|StoragePolicy rejects other keys and infrastructure edits. Verify eligibility. CMK disabled, no vault.|
|10 overview, essentials, IDs, SKU, state, properties, networking, IAM, logs, tags, delete|IMPLEMENTED BUT PARTIALLY VERIFIED|ComputeModel, _Storage, _StorageSummary. Check endpoints, field accuracy and tag submission via blade.|
|10 configuration save/discard, stale versions, reload|IMPLEMENTED BUT PARTIALLY VERIFIED|ComputeService.Apply and lifecycle cover SharedKey reload and stale delete. Test stale save, failed save rollback, restart and review parity.|
|10 activity and deployments|DEFECTIVE|ComputeService.Log used parent for child write. Corrected target and ComputeModel filter pending execution. Verify actor and failure history.|
|11–12 permissions|IMPLEMENTED BUT PARTIALLY VERIFIED|See AUTHORIZATION-VERIFICATION.md|
|13 mixed inventory, stale deletion, failed history insert, migration|VERIFIED|StorageReadIsolationAndMixedGroupDeletion, StorageFailedCommitHasNoAccountOrDeployment, StorageUpgradePreservesLinkedResourcesAndDirectGrants. Historical results only.|
|13 direct grant cleanup, hidden dependencies, unrelated survivors|EVIDENCE GAP|Test delete with live assignment and sibling outside group, denied operations and fresh context.|
|7–9 failover, replication engine, firewall evaluation, private endpoints, recovery, lifecycle, data services|DEFERRED TO A LATER STORAGE PHASE|Configuration scope only. No operational Azure connections.|

Focused role and child sources in companion report. Current wizard, capability, network and protection reference comparisons remain open.

## R3.1 capability addendum
The rows below supersede corresponding capability gaps above. Owner confirmed R3 14/14 Storage cases before these changes. Every new row is IMPLEMENTED BUT PARTIALLY VERIFIED through static inspection only. Browser evidence is pending. The existing account JSON column carries the new settings.

Profile | ARM kind and performance | Offline redundancy | Services and advanced settings
---|---|---|---
General-purpose v2 | StorageV2 Standard | LRS, ZRS, GRS, RA-GRS, GZRS, RA-GZRS | Blob, File, Queue, Table. Hot default, Cool or Cold. HNS optional.
Block blobs | BlockBlobStorage Premium | LRS, ZRS | Block and append blobs. HNS optional. No configurable default tier.
File shares | FileStorage Premium | LRS, ZRS | Azure Files. No Blob NFS, HNS or default blob tier.
Page blobs | StorageV2 Premium | LRS | Page blobs only. No HNS or adjustable blob tier.

StoragePolicy.Profiles and Resolve use performance plus kind. Preference supplies guidance only. Sku in StorageSettings adds RA only for secondary reads on geographic SKUs. East US and West Europe remain curated offline choices. Use the creation table for Premium page LRS despite the wider overview ZRS footnote. No live regional entitlement, legacy creation, conversion or failover. Page blob anonymous, retention and copy configuration excluded from this lab. Archive is outside account defaults.

Area | Implementation and evidence | Limits and next verification
---|---|---
Basics and Advanced | _CreateStorage, storage.js consume policy metadata. StoragePolicy.Validate rejects stale SKU, read access, tier, protocol, copy and replication combinations. StoragePremiumProfiles and StorageNamespaceAndProtocolDependencies. | Check browser transitions, disabled controls, actual tab order and security defaults against current portal. Cold from tier documentation. Screenshot tab reference alone does not verify individual controls.
HNS | Creation only in this lab, no downgrade. Blob NFS v3 requires HNS at creation with LRS/ZRS. SFTP requires HNS and can change later. | Existing HNS upgrade requires separate workflow. No endpoints, SFTP identities or mounts. Secure REST defaults on and does not protect NFS traffic. Selected networks/private connectivity still required for operational access, R3.2. No Files NFS.
Security | _StorageSecurity retains secure REST on, minimum TLS 1.2 only, anonymous off, key access on, Entra preference off. Copy scope All represents unset, AAD same tenant, PrivateLink same VNet. | Offline anonymous default retained given conflicting portal guidance. These settings grant no container access, RBAC, keys or private links. Copy scope preview recorded only.
Replication | CrossTenant defaults false per newer-account guidance. Lab offers opt-in only on flat GPv2 or block blobs. | HNS excludes object replication. This is a lab eligibility restriction on the preference. Existing cross-tenant policies would need removal before disabling in Azure. No policy inventory, versioning, change feed or transfers. Recheck dependencies if policies are added.
Configuration | StoragePolicy.Configure allowlists SFTP, copy scope and cross-tenant preference alongside existing edits. HNS, NFS, profile, replication SKU, encryption and retention protected. _StorageSummary shared by review and account blade. | Account write, version checks, review stamp and blob service write path retained. New settings make no service calls. Recheck antiforgery, real POST, restart and failure history on owner environment.
Compatibility | StoragePreviousSettingsKeepExplicitSecurityChoices and StorageAdvancedReviewSaveAndStaleConfiguration exercise missing JSON fields, review, fresh SQLite context, stale save and forged changes. | Missing flags default false and copy scope unrestricted. Historical replication policy state cannot be inferred. No migration. Execution pending.

### Microsoft evidence
- [Portal and SKU table](https://learn.microsoft.com/en-us/azure/storage/common/storage-account-create), [account types](https://learn.microsoft.com/en-us/azure/storage/common/storage-account-overview), [ARM settings](https://learn.microsoft.com/en-us/azure/templates/microsoft.storage/storageaccounts).
- [Blob feature matrix](https://learn.microsoft.com/en-us/azure/storage/blobs/storage-feature-support-in-storage-accounts), [account tiers](https://learn.microsoft.com/en-us/azure/storage/blobs/access-tiers-overview), [HNS](https://learn.microsoft.com/en-us/azure/storage/blobs/data-lake-storage-namespace).
- [SFTP](https://learn.microsoft.com/en-us/azure/storage/blobs/secure-file-transfer-protocol-support), [Blob NFS creation](https://learn.microsoft.com/en-us/azure/storage/blobs/network-file-system-protocol-support-how-to), [NFS limitations](https://learn.microsoft.com/en-us/azure/storage/blobs/network-file-system-protocol-known-issues). LRS/ZRS follows the creation walkthrough and support matrix. Other geo scenarios are outside the curated profile.
- [Copy scope](https://learn.microsoft.com/en-us/azure/storage/common/security-restrict-copy-operations), [replication compatibility](https://learn.microsoft.com/en-us/azure/storage/blobs/object-replication-overview), [new-account default and policy dependencies](https://learn.microsoft.com/en-us/azure/storage/blobs/object-replication-prevent-cross-tenant-policies), [secure transfer](https://learn.microsoft.com/azure/storage/common/storage-require-secure-transfer).

## R3.2 networking addendum

Owner R3.1 baseline 21/21 focused, exit 0 in 2 s. R3.2 static source inspection only. Compilation, tests and rendered forms pending. This addendum supersedes the mode/IP gaps in row 9.

Public network access | Offline publicNetworkAccess | networkAcls.defaultAction | Stored allow rules
---|---|---|---
All networks | Enabled | Allow | Retained, no public IP filtering
Selected networks | Enabled | Deny | Explicit IP allow list, which can be empty
Disabled | Disabled | Deny on save | Retained. PublicNetworkAccess takes precedence. Prior exceptions can still apply in Azure.

StorageSettings.PublicAccess remains separate from Firewall.DefaultAction. Historical JSON without Firewall preserves the existing public flag, defaults ACL to Allow with empty rules and no explicit exceptions or publication flags. This is a compatibility choice. ARM templates can leave Allow with Disabled. The simulator follows the portal Deny convention for explicit disabled submissions. No traffic or private connectivity inferred.

Requirement | Status and source | Boundary / verification still needed
---|---|---
Wizard and management | IMPLEMENTED BUT PARTIALLY VERIFIED. _StorageNetwork shared by _CreateStorage and _Storage. Basics profile controls routing. Normalization precedes review stamp. _StorageSummary includes rule details, exceptions and publication preferences. Networking Save and GET Discard. | Portal guide uses Networking → Manage and separate View for rules. Offline blade combines fields inline. Check Razor prefixes, conditional visibility, retain/delete lines, antiforgery, review changes, Discard, no-op and stale saves. Browser comparison pending.
IP rules | IMPLEMENTED BUT PARTIALLY VERIFIED. StorageNetworkPolicy.NormalizeRules validates up to 400 distinct public IPv4 address or range entries, individual IP for /31 and /32. Allows nonidentical overlapping rules. Canonical LF, ordinal order, surrounding whitespace trimmed, blank lines ignored. | Offline validation requires decimal dotted quads and aligned CIDRs, excludes special-use blocks and ranges intersecting them including private, loopback, link-local, documentation, multicast and reserved space. 12,000 characters maximum. No IPv6, external discovery, route lookup or client-IP button. Same-region Azure traffic needs separate handling.
Bypass and routing | IMPLEMENTED BUT PARTIALLY VERIFIED. Trusted service list, logging, metrics flags independent. Microsoft default, Internet and two publication preferences for Standard as a curated subset. | Microsoft cautions against Internet routing for Azure Files. Queue and Table routing excluded. No endpoint generation or exception-based data grants. No claim of live SKU availability.
Subnet discovery, joins and endpoint state | MISSING. Subnet has prefix and NSG, NetworkStore maps relational children. No service endpoint list in the persisted subnet shape. | Stop before schema changes. Next review durable independent endpoint storage and legacy empty defaults with owner. Preserve all unrelated endpoints, prefix, NSG, NICs and concurrency. Then add authorized VNet and child selectors, explicit endpoint updates and separate rule changes. No auto-enable.
Regional and linked rules | EVIDENCE GAP for executable workflow. Azure permits other groups, subscriptions and tenants. Microsoft.Storage is regional, Microsoft.Storage.Global cross-region, one type per subnet. | Confirm paired-region DR, existing subnet without endpoint, explicit provider exception and endpoint removal behavior before implementation. Keep Blob NFS connectivity pending. No simulated successful access.
Deletion | MISSING for linked rules. Azure removes the rule on subnet deletion. Same-name recreation requires explicit authorization. | Use stable identities and server-resolved ARM IDs. Cover subnet, VNet and mixed group cleanup transactionally, preserve independent accounts and endpoints on account deletion. Current firewall has no linked IDs. Existing deletion behavior unchanged.
Private endpoints, instance rules and traffic | SIMULATION LIMITATION. No managed identity grants, actual exceptions, private DNS, live connectivity or packet evaluation. | Retain future roadmap items. Existing R3.1 security preferences do not grant network or data access.
Authored checks | UNVERIFIED. StorageFirewallPublicRangesAndLimits, StorageFirewallRejectsUnsupportedInput, StorageFirewallHistoricalDefaultsAndInvalidModes, StorageNetworkingReviewTransitionsAndWriteHistory and StorageNetworkManagementAndServiceEndpointScopes. | Owner to execute. Pending portal command denials, concurrent contexts, forced networking write failure, linked dependencies and endpoint cases.

Microsoft sources for decisions

- [Create account](https://learn.microsoft.com/en-us/azure/storage/common/storage-account-create), [default public access](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security-set-default-access), [IP rule editing](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security-ip-address-range), [network security and limits](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security), [limitations and exception precedence](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security-limitations).
- [Exceptions](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security-manage-exceptions), [routing](https://learn.microsoft.com/en-us/azure/storage/common/network-routing-preference), [route-specific configuration](https://learn.microsoft.com/en-us/azure/storage/common/configure-network-routing-preference), [account schema](https://learn.microsoft.com/en-us/azure/templates/microsoft.storage/storageaccounts).
- [Subnet schema](https://learn.microsoft.com/en-us/azure/templates/microsoft.network/virtualnetworks/subnets), [service endpoints](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-network-service-endpoints-overview), [VNet rules and deletion](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security-virtual-networks), [AZ-104 lab 07](https://microsoftlearning.github.io/AZ-104-MicrosoftAzureAdministrator/Instructions/Labs/LAB_07-Manage_Azure_Storage.html).

## Integrated Storage · static assessment

Updated rows supersede earlier availability statements only for the behavior listed. All portal interactions and rendered comparisons remain **Unverified**. Labels, order and hierarchy are **Partially verified** from Microsoft Learn text. Menu alignment, dimensions, spacing, density, icons and typography need redacted owner references and local captures. No similarity score.

| Configuration | Standard GPv2 | Premium block | Premium files | Premium page |
|---|---|---|---|---|
| Blob and container soft delete | 1–365 each | 1–365 each | unavailable | unavailable |
| File share soft delete | 1–365 | unavailable | 1–365 | unavailable |
| Blob versioning and change feed | flat | flat | unavailable | unavailable |
| Point-in-time restore | flat, 1–360 days | unavailable | unavailable | unavailable |
| Version-level immutability support | flat at creation | flat at creation | unavailable | unavailable |

Blank retention disables that option. Existing wizard blob selection retains its seven-day suggestion. Other new settings start unset. Historical settings use the previous JSON projection plus nullable or false additions. The simulated restore window must be shorter than blob retention and requires versioning and change feed. Change feed is enabled or disabled only. The retention cap, NFS and SFTP combinations, automated prerequisite selection, defaults and irreversible support interactions still require screen-specific verification. No retention execution, version production, restore jobs, legal holds or policy locking.

Networking uses an optional Storage service endpoint per subnet. Global and regional cannot coexist. Remove and save before switching. Rules are allow entries resolved by subnet identity. Endpoint state, public access and firewall scope affect applicability. No traffic is sent. The selector lists permitted existing VNets and subnets with text filtering. Selected subnet names in review, dependent subscription selectors, endpoint enablement from Storage, subnet rename/recreation and deletion UI, automatic cleanup auditing, scope transitions and permission-only views need acceptance work. Stored links are retained when the public firewall changes. Advanced IPv4, routing, exceptions and publication controls reuse R3.2.

Microsoft sources consulted include [network rules](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security-virtual-networks), [network security](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security), [service endpoints](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-network-service-endpoints-overview), [account creation](https://learn.microsoft.com/en-us/azure/storage/common/storage-account-create), [profile support](https://learn.microsoft.com/en-us/azure/storage/blobs/storage-feature-support-in-storage-accounts), [container retention](https://learn.microsoft.com/en-us/azure/storage/blobs/soft-delete-container-overview), [file retention](https://learn.microsoft.com/en-us/azure/storage/files/storage-files-enable-soft-delete), [restore](https://learn.microsoft.com/en-us/azure/storage/blobs/point-in-time-restore-overview) and [version-level immutability](https://learn.microsoft.com/en-us/azure/storage/blobs/immutable-version-level-worm-policies). The support matrix above describes local policy. Recheck the study guide and lab alignment before acceptance.


## R3.6 partial checkpoint — execution pending

| Area | Engineering state | Evidence |
| --- | --- | --- |
| Change feed | Enabled with blank retention means indefinite. Finite retention is 1–146000 days. Disabled with a submitted period is invalid. Earlier JSON without the nullable property retains the existing enabled flag. | Partially verified. Policy boundary cases and reload assertions authored. [Blob service properties](https://learn.microsoft.com/en-us/rest/api/storagerp/blob-services/get-service-properties) |
| Network rules | Existing VNet selector filters by visible subscription and text. A selected parent retains its submitted version. Save checks enabled linked subscription and matching directory. | Partially verified. New cross-subscription persistence and stale selection case. [Storage network security](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security) |
| Protection | Unsubmitted sibling service settings are merged from stored configuration. Existing child event selection uses effective differences. | Partially verified. Merge and persistence assertions authored. |

The simulator still requires Global outside the same region, including paired regions. Endpoints require prior subnet configuration. Cross-tenant links, resource instance identities, private connectivity and data-plane execution remain outside this implementation. No migration was added. Historical JSON reload with the new property, paired-region mapping, profile-specific defaults, simultaneous writers and failure rollback require further evidence. Navigation, layout, hierarchy, labels, typography, spacing, density, icons, workflow and interactions are Unverified for these edits. No new screen reference comparison or local rendering was performed.


## R3.7 Storage networking

Storage Networking is **Partially verified** at source level. The ledger supersedes previous same-region and missing network rule notes. Endpoint changes use the existing subnet editor. Firewall associations use a separate account save. Visual acceptance and execution remain outstanding. See [networking ledger](NETWORKING-INTEGRATION.md).

## R3.7.1 targeted continuation

The owner reported 303 passing in each R3.7 configuration. R3.7.1 adds deletion and recreation, competing firewall writers, retained rules and allocated endpoint topology fixtures. Unreadable links stay configured. Hidden ACL mutations are rejected. Razor rendering, command results and SQLite rollback await execution. No provider state is modeled. See the [networking ledger](NETWORKING-INTEGRATION.md).


## R3.7.2 — Partial

OWNER-EXECUTED BASELINE VERIFIED for R3.7.1-HF1. Focused Debug 6/6, full Debug 311/311 and full Release 311/311. All five projects compiled, zero failed or skipped, no warnings detected. R3.7.2 execution pending.

CrossSubscriptionLinkRechecksPersistedTopology exercises the compute service with a real secondary fixture subscription. Changes commit before submission. These are sequential checks. StoragePrincipalCleanup adds a final SQLite FK check. StorageReviewRequiresCurrentGrantAndSession covers server correction and return to Networking. Discard and client interactions await R4.

## R3.8 — Partial

Creation defaults, capability filtering, independent service editing and protected Save are pending execution. JSON schema unchanged. Browser acceptance outstanding. [Evidence and gaps](DATA-PROTECTION-MATRIX.md)


Storage continuation · [Part 7 A+B](../part-07/PACKAGE-AB-COMPLETION.md) adds scoped single-blob replay, journal-backed object replication, directory operations and retention locks. PARTIALLY IMPLEMENTED, owner execution pending. Historical status rows above predate this work.
