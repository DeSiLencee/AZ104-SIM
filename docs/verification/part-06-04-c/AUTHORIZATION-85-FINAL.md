# Authorization acceptance

[Original matrix](../part-06-04-b-02/AUTHORIZATION-85-UPDATED.md). B numbers denote current enforcement.mjs records. Test names are current xUnit evidence. Historical keys refer to B.2 and its targeted report. Counts include retained support within the original fixture.

VERIFIED 26 → 41, PARTIALLY VERIFIED 34 → 26, UNVERIFIED 25 → 18. All other classifications zero.

ID|Requirement|Baseline|Final|Evidence or remaining gap
---|---|---|---|---
01|Training Operator retains existing functionality.|VERIFIED|VERIFIED|B.2 Historical 9 / —. Retained within baseline fixture
02|Reader can enter an eligible simulated session.|VERIFIED|VERIFIED|B.2 Historical 18 / —. Retained within baseline fixture
03|Disabled user cannot execute resource operations.|PARTIALLY VERIFIED|VERIFIED|InvalidatedNetworkAdministratorCannotSubmitOutstandingCreate false, disabled before submit. No NSG and B101–104 recovery
04|Deleted user cannot execute resource operations.|UNVERIFIED|VERIFIED|InvalidatedNetworkAdministratorCannotSubmitOutstandingCreate true, soft deletion invalidates token and no NSG is saved
05|Session expiry never elevates privileges.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|SessionExpirationTests covers clock limits. Expiry browser evidence historical only
06|Stale forms are rejected after switching.|VERIFIED|VERIFIED|B.2 Historical 108 / Session PASS. Retained within baseline fixture
07|Independent browser sessions remain isolated.|VERIFIED|VERIFIED|B.2 Historical 57–62 / Session PASS. Retained within baseline fixture
08|Same-session tab switching invalidates outdated mutation forms.|PARTIALLY VERIFIED|VERIFIED|B106–109 second tab selected Reader, first tab showed Reader and rejected old token with 400
09|Explicit recovery remains available.|VERIFIED|VERIFIED|B.2 Historical 15 / Session PASS. Retained within baseline fixture
10|Renamed identities preserve Object IDs and attribution.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
11|Subscription Reader discovers authorized resources.|VERIFIED|VERIFIED|B.2 Historical 18 / Inventory PASS. Retained within baseline fixture
12|Resource group Reader cannot discover unrelated resources.|VERIFIED|VERIFIED|B.2 — / Inventory PASS. Retained within baseline fixture
13|Resource-level Reader accesses the assigned resource.|VERIFIED|VERIFIED|B.2 Historical 33 / Inventory PASS. Retained within baseline fixture
14|Resource-level Reader cannot access unauthorized siblings.|VERIFIED|VERIFIED|B.2 Historical 35 / Inventory PASS. Retained within baseline fixture
15|No-access identity receives an appropriate empty state.|VERIFIED|VERIFIED|B.2 Historical 11 / Inventory PASS. Retained within baseline fixture
16|Search excludes unauthorized resources.|VERIFIED|VERIFIED|B.2 Historical 37 / —. Retained within baseline fixture
17|Recent resources exclude unauthorized resources.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 — / —. Check full scope beyond cited assertion
18|CSV exports exclude unauthorized resource information.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B28 authorized and foreign names in downloaded IAM CSV. Other fields, IDs and directory exports open
19|Pagination counts exclude hidden resources.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|OnlyReadableNetworksReachTheSecondInventoryPage. Mixed 26 of 52 rows in order. UI page turn open
20|Direct URLs cannot disclose unauthorized resource content.|VERIFIED|VERIFIED|B.2 Historical 14 / Inventory PASS. Retained within baseline fixture
21|Related resources respect independent authorization.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 Historical VM / VM PASS. Hidden network and disk under VM read grant. Other links open
22|Resource selectors filter unauthorized candidates.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
23|Activity Log visibility respects authorization.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B29 and B68 verify visible events. Need hidden event controls across scopes
24|Deployment history respects authorization.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 Historical 38 / —. Check full scope beyond cited assertion
25|Identity switching prevents stale cached resource exposure.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
26|Helpdesk user reads an authorized VM.|PARTIALLY VERIFIED|VERIFIED|B43–46 authorized inventory and IAM read, B47 VM power state
27|Helpdesk user starts an authorized VM.|PARTIALLY VERIFIED|VERIFIED|B47–48 Start and Running, B67 repeat after restoration
28|Helpdesk user restarts an authorized VM.|VERIFIED|VERIFIED|B.2 Historical 50 / —. Retained within baseline fixture
29|Helpdesk user cannot delete a VM.|PARTIALLY VERIFIED|VERIFIED|B53–54 direct Delete 403 AuthorizationFailed
30|Helpdesk user cannot resize without required permissions.|PARTIALLY VERIFIED|VERIFIED|B51–52 direct Resize 403 AuthorizationFailed
31|Helpdesk user cannot deallocate without permission.|PARTIALLY VERIFIED|VERIFIED|B55–56 direct Stop 403 AuthorizationFailed
32|Updated custom role grants deallocation.|VERIFIED|VERIFIED|B.2 Historical 62 / —. Retained within baseline fixture
33|Removed custom permission becomes ineffective.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
34|Reader cannot start a VM.|VERIFIED|VERIFIED|B.2 Historical VM / VM PASS. Retained within baseline fixture
35|Contributor performs verified authorized VM operations.|VERIFIED|VERIFIED|B.2 Historical 74 / —. Retained within baseline fixture
36|Unauthorized lifecycle requests preserve power state.|VERIFIED|VERIFIED|B.2 Historical 23 / VM PASS. Retained within baseline fixture
37|Resource group scope isolation prevents cross-group execution.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 Historical 75–76 / Write PASS. Network creation allowed locally and denied in foreign subscription. Same-subscription group pivot and other writes open
38|Proposed VM scope cannot be forged.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
39|Linked permission failure preserves resources.|VERIFIED|VERIFIED|B.2 Historical Peer / —. Retained within baseline fixture
40|Unsupported VM branches remain safely restricted.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 Historical VM / VM PASS. Explicit simulator response for delete and separate authorization denial. Other branches open
41|Network Contributor manages supported network resources.|PARTIALLY VERIFIED|VERIFIED|B80–83 create NSG, edit and reload rule, B86 associate subnet
42|Network Contributor cannot perform unrelated compute writes.|UNVERIFIED|VERIFIED|B84–85 VM Restart 403 AuthorizationFailed
43|Reader cannot modify security rules.|VERIFIED|VERIFIED|B.2 — / Rule PASS. Retained within baseline fixture
44|Rule-specific permission does not grant complete NSG deletion.|VERIFIED|VERIFIED|B.2 — / Rule PASS. Retained within baseline fixture
45|VNet modification requires applicable authorization.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
46|Subnet authorization uses the correct target.|UNVERIFIED|UNVERIFIED|B.2 — / Rule PASS. Denied rule write, child-only allow, parent denial and unrelated subnet unchanged
47|Unauthorized peering cannot partially create relationships.|VERIFIED|VERIFIED|B.2 Historical 87 / Peer PASS. Retained within baseline fixture
48|Peering does not transfer management authorization.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
49|Linked NSG association checks are enforced.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
50|Unauthorized IP configuration preserves allocation state.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
51|Reader cannot create role assignments.|VERIFIED|VERIFIED|B.2 Historical 27 / —. Retained within baseline fixture
52|Contributor cannot create assignments without additional grants.|UNVERIFIED|PARTIALLY VERIFIED|B77–78 Contributor at development denied at restricted group. Same-scope assignment test still required
53|Authorized administrator creates an eligible assignment.|UNVERIFIED|VERIFIED|B89–91 administrator added Reader and independent subject opened group
54|Unauthorized users cannot assign themselves Owner.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B26–27 and B77–78 reject incomplete Owner payload. Complete self target open
55|Assignment removal requires permission.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
56|Inherited assignments cannot be removed at descendant scopes.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
57|Custom role scope restrictions remain enforced.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 — / Role PASS. Scope expansion blocked as simulation limitation. RBAC-only comparison open
58|Built-in role immutability remains intact.|UNVERIFIED|PARTIALLY VERIFIED|B100 delete control absent. Direct edit and delete open
59|Unauthorized custom role modification is rejected.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
60|Unauthorized custom role scope expansion is rejected.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 — / Role PASS. Scope expansion blocked as simulation limitation. RBAC-only comparison open
61|Permissions refresh after assignment creation.|UNVERIFIED|VERIFIED|B11 empty, B90–91 new Reader opens restricted scope
62|Permissions refresh after assignment removal.|UNVERIFIED|VERIFIED|B92–93 same subject loses group GET immediately after removal
63|Nested group removal revokes derived access.|PARTIALLY VERIFIED|VERIFIED|B63–67 separate operator removes nested member, VM hidden and Start denied, rejoin restores Start
64|Dynamic group changes affect execution.|VERIFIED|VERIFIED|B.2 — / Group PASS. Retained within baseline fixture
65|Recreated identity does not inherit previous privileges.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
66|Azure Owner cannot automatically create Entra users.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Operator-only delete and membership checks passed. Direct user creation test outstanding
67|Azure Owner cannot automatically modify group membership.|PARTIALLY VERIFIED|VERIFIED|AzureRolesCannotDeleteDirectoryUsers subscription Owner membership POST 403 before target validation. HTTP gate only
68|Azure Contributor cannot automatically reset directory credentials.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 — / Directory PASS. Delete request rejected for Reader, Contributor and Owner. Specific creation, membership, credential and audit paths open
69|Group ownership does not implicitly grant Azure permission.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
70|Directory audit information is protected.|UNVERIFIED|UNVERIFIED|B.2 — / Directory PASS. Delete request rejected for Reader, Contributor and Owner. Specific creation, membership, credential and audit paths open
71|Not granted does not execute mutations.|VERIFIED|VERIFIED|B.2 Historical 22 / VM PASS. Retained within baseline fixture
72|Indeterminate does not execute mutations.|VERIFIED|VERIFIED|B.2 Historical Missing / Missing PASS. Retained within baseline fixture
73|Invalid request does not execute mutations.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 — / VM PASS. Stale version rejected. Other malformed inputs open
74|Unsupported provider operations fail safely.|UNVERIFIED|UNVERIFIED|A missing identifier is covered by 75. Unsupported provider with a syntactically valid identifier still open
75|Missing authorization mappings fail safely.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|MissingCommandMappingCannotProduceAnAtomicGrant rejects null mapping in resolver. Unknown HTTP handler separately blocked. No omitted real command injection
76|Modified resource identifiers cannot redirect authorized operations.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 — / Write PASS. Network creation allowed locally and denied in foreign subscription. Same-subscription group pivot and other writes open
77|Modified linked resource identifiers cannot bypass checks.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 Historical Peer / Peer PASS. Linked denial tested. Swap after review outstanding
78|Concurrent permission revocation is handled consistently.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Network review then committed revocation and B63–67. No controlled overlapping writers
79|Authorization failure leaves no partial resources.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 Historical Peer / Peer PASS. Denied linked write leaves no peering and preserves both versions
80|Authorization failure does not create false successful deployments.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 Historical VM / Write PASS. Denied network creation leaves deployment count unchanged
81|Successful actions have correct caller attribution.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|B.2 Historical 68 / VM PASS. Successful start identifies user. Check more services
82|Failed authorization is distinct from ordinary validation.|UNVERIFIED|UNVERIFIED|B.2 — / —. Locate independent assertion or test directly
83|Failed authorization is distinct from simulator limitations.|VERIFIED|VERIFIED|B.2 Historical VM / VM PASS. Retained within baseline fixture
84|No unexpected runtime network requests occur.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Primary browser page origin guard passed. Whole process and secondary requests open
85|Existing AS-01 and AS-02 protections remain intact.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Current mixed deletion, dependency rollback and binding tests passed. Historical mixed browser cleanup not replayed
