# AUTHORIZATION-85

Supplied brief numbering. Reconstructed correspondence. Numeric references point to tests/browser/enforcement.mjs record IDs in gateflow PASS. They are candidate anchors only for partial rows. VM, Peer, Missing, Review and Group point to EnforcementTests.cs methods beginning VmResource, LinkedPeering, MissingRole, NetworkCreation and DynamicGroup respectively (gatebuild). Expiry uses lastexpiry. See TARGETED-TEST-RESULTS for provenance. Implementation areas follow the brief sections in Web/Identity (IdentitySession, ResourceCommands), Simulation/Iam (ReadVisibility) and service handlers. A dash indicates no independently established match.

{'VERIFIED': 19, 'PARTIALLY VERIFIED': 30, 'UNVERIFIED': 36}. All other classifications zero.

ID|Requirement|Evidence|Status|Gap and action
---|---|---|---|---
01|Training Operator retains existing functionality.|9|VERIFIED|Covered within fixture
02|Reader can enter an eligible simulated session.|18|VERIFIED|Covered within fixture
03|Disabled user cannot execute resource operations.|102|PARTIALLY VERIFIED|Check full scope beyond cited assertion
04|Deleted user cannot execute resource operations.|—|UNVERIFIED|Locate independent assertion or test directly
05|Session expiry never elevates privileges.|expiry|PARTIALLY VERIFIED|Check full scope beyond cited assertion
06|Stale forms are rejected after switching.|108|VERIFIED|Covered within fixture
07|Independent browser sessions remain isolated.|57–62|VERIFIED|Covered within fixture
08|Same-session tab switching invalidates outdated mutation forms.|108|PARTIALLY VERIFIED|Check full scope beyond cited assertion
09|Explicit recovery remains available.|15|VERIFIED|Covered within fixture
10|Renamed identities preserve Object IDs and attribution.|—|UNVERIFIED|Locate independent assertion or test directly
11|Subscription Reader discovers authorized resources.|18|PARTIALLY VERIFIED|Check full scope beyond cited assertion
12|Resource group Reader cannot discover unrelated resources.|—|UNVERIFIED|Locate independent assertion or test directly
13|Resource-level Reader accesses the assigned resource.|33|VERIFIED|Covered within fixture
14|Resource-level Reader cannot access unauthorized siblings.|35|VERIFIED|Covered within fixture
15|No-access identity receives an appropriate empty state.|11|VERIFIED|Covered within fixture
16|Search excludes unauthorized resources.|37|VERIFIED|Covered within fixture
17|Recent resources exclude unauthorized resources.|—|PARTIALLY VERIFIED|Check full scope beyond cited assertion
18|CSV exports exclude unauthorized resource information.|28|PARTIALLY VERIFIED|Check full scope beyond cited assertion
19|Pagination counts exclude hidden resources.|38|PARTIALLY VERIFIED|Check full scope beyond cited assertion
20|Direct URLs cannot disclose unauthorized resource content.|14|VERIFIED|Covered within fixture
21|Related resources respect independent authorization.|VM|PARTIALLY VERIFIED|Check full scope beyond cited assertion
22|Resource selectors filter unauthorized candidates.|—|UNVERIFIED|Locate independent assertion or test directly
23|Activity Log visibility respects authorization.|29|PARTIALLY VERIFIED|Check full scope beyond cited assertion
24|Deployment history respects authorization.|38|PARTIALLY VERIFIED|Check full scope beyond cited assertion
25|Identity switching prevents stale cached resource exposure.|—|UNVERIFIED|Locate independent assertion or test directly
26|Helpdesk user reads an authorized VM.|47|PARTIALLY VERIFIED|Check full scope beyond cited assertion
27|Helpdesk user starts an authorized VM.|47|PARTIALLY VERIFIED|Check full scope beyond cited assertion
28|Helpdesk user restarts an authorized VM.|50|VERIFIED|Covered within fixture
29|Helpdesk user cannot delete a VM.|54|PARTIALLY VERIFIED|Check full scope beyond cited assertion
30|Helpdesk user cannot resize without required permissions.|52|PARTIALLY VERIFIED|Check full scope beyond cited assertion
31|Helpdesk user cannot deallocate without permission.|56|PARTIALLY VERIFIED|Check full scope beyond cited assertion
32|Updated custom role grants deallocation.|62|VERIFIED|Covered within fixture
33|Removed custom permission becomes ineffective.|—|UNVERIFIED|Locate independent assertion or test directly
34|Reader cannot start a VM.|VM|VERIFIED|Covered within fixture
35|Contributor performs verified authorized VM operations.|74|VERIFIED|Covered within fixture
36|Unauthorized lifecycle requests preserve power state.|23|PARTIALLY VERIFIED|Check full scope beyond cited assertion
37|Resource group scope isolation prevents cross-group execution.|75–76|PARTIALLY VERIFIED|Check full scope beyond cited assertion
38|Proposed VM scope cannot be forged.|—|UNVERIFIED|Locate independent assertion or test directly
39|Linked permission failure preserves resources.|Peer|VERIFIED|Covered within fixture
40|Unsupported VM branches remain safely restricted.|VM|PARTIALLY VERIFIED|Check full scope beyond cited assertion
41|Network Contributor manages supported network resources.|—|UNVERIFIED|Locate independent assertion or test directly
42|Network Contributor cannot perform unrelated compute writes.|—|UNVERIFIED|Locate independent assertion or test directly
43|Reader cannot modify security rules.|—|UNVERIFIED|Locate independent assertion or test directly
44|Rule-specific permission does not grant complete NSG deletion.|—|UNVERIFIED|Locate independent assertion or test directly
45|VNet modification requires applicable authorization.|—|UNVERIFIED|Locate independent assertion or test directly
46|Subnet authorization uses the correct target.|—|UNVERIFIED|Locate independent assertion or test directly
47|Unauthorized peering cannot partially create relationships.|87|VERIFIED|Covered within fixture
48|Peering does not transfer management authorization.|—|UNVERIFIED|Locate independent assertion or test directly
49|Linked NSG association checks are enforced.|—|UNVERIFIED|Locate independent assertion or test directly
50|Unauthorized IP configuration preserves allocation state.|—|UNVERIFIED|Locate independent assertion or test directly
51|Reader cannot create role assignments.|27|VERIFIED|Covered within fixture
52|Contributor cannot create assignments without additional grants.|—|UNVERIFIED|Locate independent assertion or test directly
53|Authorized administrator creates an eligible assignment.|—|UNVERIFIED|Locate independent assertion or test directly
54|Unauthorized users cannot assign themselves Owner.|27|PARTIALLY VERIFIED|Check full scope beyond cited assertion
55|Assignment removal requires permission.|—|UNVERIFIED|Locate independent assertion or test directly
56|Inherited assignments cannot be removed at descendant scopes.|—|UNVERIFIED|Locate independent assertion or test directly
57|Custom role scope restrictions remain enforced.|—|UNVERIFIED|Locate independent assertion or test directly
58|Built-in role immutability remains intact.|—|UNVERIFIED|Locate independent assertion or test directly
59|Unauthorized custom role modification is rejected.|—|UNVERIFIED|Locate independent assertion or test directly
60|Unauthorized custom role scope expansion is rejected.|—|UNVERIFIED|Locate independent assertion or test directly
61|Permissions refresh after assignment creation.|—|UNVERIFIED|Locate independent assertion or test directly
62|Permissions refresh after assignment removal.|—|UNVERIFIED|Locate independent assertion or test directly
63|Nested group removal revokes derived access.|64|PARTIALLY VERIFIED|Check full scope beyond cited assertion
64|Dynamic group changes affect execution.|—|UNVERIFIED|Locate independent assertion or test directly
65|Recreated identity does not inherit previous privileges.|—|UNVERIFIED|Locate independent assertion or test directly
66|Azure Owner cannot automatically create Entra users.|99|PARTIALLY VERIFIED|Check full scope beyond cited assertion
67|Azure Owner cannot automatically modify group membership.|—|UNVERIFIED|Locate independent assertion or test directly
68|Azure Contributor cannot automatically reset directory credentials.|—|UNVERIFIED|Locate independent assertion or test directly
69|Group ownership does not implicitly grant Azure permission.|—|UNVERIFIED|Locate independent assertion or test directly
70|Directory audit information is protected.|—|UNVERIFIED|Locate independent assertion or test directly
71|Not granted does not execute mutations.|22|VERIFIED|Covered within fixture
72|Indeterminate does not execute mutations.|Missing|VERIFIED|Covered within fixture
73|Invalid request does not execute mutations.|—|UNVERIFIED|Locate independent assertion or test directly
74|Unsupported provider operations fail safely.|—|UNVERIFIED|Locate independent assertion or test directly
75|Missing authorization mappings fail safely.|VM|PARTIALLY VERIFIED|Check full scope beyond cited assertion
76|Modified resource identifiers cannot redirect authorized operations.|—|UNVERIFIED|Locate independent assertion or test directly
77|Modified linked resource identifiers cannot bypass checks.|Peer|PARTIALLY VERIFIED|Check full scope beyond cited assertion
78|Concurrent permission revocation is handled consistently.|Review|PARTIALLY VERIFIED|Check full scope beyond cited assertion
79|Authorization failure leaves no partial resources.|Peer|PARTIALLY VERIFIED|Check full scope beyond cited assertion
80|Authorization failure does not create false successful deployments.|VM|PARTIALLY VERIFIED|Check full scope beyond cited assertion
81|Successful actions have correct caller attribution.|68|PARTIALLY VERIFIED|Check full scope beyond cited assertion
82|Failed authorization is distinct from ordinary validation.|—|UNVERIFIED|Locate independent assertion or test directly
83|Failed authorization is distinct from simulator limitations.|VM|PARTIALLY VERIFIED|Check full scope beyond cited assertion
84|No unexpected runtime network requests occur.|120|PARTIALLY VERIFIED|Check full scope beyond cited assertion
85|Existing AS-01 and AS-02 protections remain intact.|Group|PARTIALLY VERIFIED|Check full scope beyond cited assertion
