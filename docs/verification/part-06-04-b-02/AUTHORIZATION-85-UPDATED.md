# Part 6.4B.2 authorization evidence

Original wording and prior references from ../part-06-04-b-01/AUTHORIZATION-85-MATRIX.md. Historical numbers refer to enforcement.mjs records. Retained classifications inherit their prior evidence limits. New Debug keys resolve to methods in TARGETED-TEST-RESULTS.md. A passing selection establishes only its asserted conditions.

Queue A sufficient within supported fixture, B extend assertion, C focused regression or evidence lookup, D confirmed correction, E simulator boundary review, F browser follow-up. No confirmed D. All unlisted classifications zero.

{'VERIFIED': 26, 'PARTIALLY VERIFIED': 34, 'UNVERIFIED': 25}

ID|Requirement|Previous|Current|Prior anchor|Debug evidence|Queue|Scope or outstanding action
---|---|---|---|---|---|---|---
01|Training Operator retains existing functionality.|VERIFIED|VERIFIED|Historical 9|—|A|Covered within fixture
02|Reader can enter an eligible simulated session.|VERIFIED|VERIFIED|Historical 18|—|A|Covered within fixture
03|Disabled user cannot execute resource operations.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 102|—|C|Check full scope beyond cited assertion
04|Deleted user cannot execute resource operations.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
05|Session expiry never elevates privileges.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical expiry|—|C|Check full scope beyond cited assertion
06|Stale forms are rejected after switching.|VERIFIED|VERIFIED|Historical 108|Session PASS|A|Independent clients, stale form rejection and recovery
07|Independent browser sessions remain isolated.|VERIFIED|VERIFIED|Historical 57–62|Session PASS|A|Independent clients, stale form rejection and recovery
08|Same-session tab switching invalidates outdated mutation forms.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 108|—|F|Check full scope beyond cited assertion
09|Explicit recovery remains available.|VERIFIED|VERIFIED|Historical 15|Session PASS|A|Independent clients, stale form rejection and recovery
10|Renamed identities preserve Object IDs and attribution.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
11|Subscription Reader discovers authorized resources.|PARTIALLY VERIFIED|VERIFIED|Historical 18|Inventory PASS|A|Four scope levels, sibling and foreign list/detail checks
12|Resource group Reader cannot discover unrelated resources.|UNVERIFIED|VERIFIED|—|Inventory PASS|A|Four scope levels, sibling and foreign list/detail checks
13|Resource-level Reader accesses the assigned resource.|VERIFIED|VERIFIED|Historical 33|Inventory PASS|A|Four scope levels, sibling and foreign list/detail checks
14|Resource-level Reader cannot access unauthorized siblings.|VERIFIED|VERIFIED|Historical 35|Inventory PASS|A|Four scope levels, sibling and foreign list/detail checks
15|No-access identity receives an appropriate empty state.|VERIFIED|VERIFIED|Historical 11|Inventory PASS|A|Checks fixture names only. Retain browser empty state evidence
16|Search excludes unauthorized resources.|VERIFIED|VERIFIED|Historical 37|—|A|Covered within fixture
17|Recent resources exclude unauthorized resources.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|—|—|F|Check full scope beyond cited assertion
18|CSV exports exclude unauthorized resource information.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 28|—|F|Check full scope beyond cited assertion
19|Pagination counts exclude hidden resources.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 38|Scale PASS|F|Stable visible length and query counts. Check actual page boundaries
20|Direct URLs cannot disclose unauthorized resource content.|VERIFIED|VERIFIED|Historical 14|Inventory PASS|A|Four scope levels, sibling and foreign list/detail checks
21|Related resources respect independent authorization.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical VM|VM PASS|B|Hidden network and disk under VM read grant. Other links open
22|Resource selectors filter unauthorized candidates.|UNVERIFIED|UNVERIFIED|—|—|F|Locate independent assertion or test directly
23|Activity Log visibility respects authorization.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 29|—|F|Check full scope beyond cited assertion
24|Deployment history respects authorization.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 38|—|F|Check full scope beyond cited assertion
25|Identity switching prevents stale cached resource exposure.|UNVERIFIED|UNVERIFIED|—|—|F|Locate independent assertion or test directly
26|Helpdesk user reads an authorized VM.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 47|—|C|Check full scope beyond cited assertion
27|Helpdesk user starts an authorized VM.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 47|—|C|Check full scope beyond cited assertion
28|Helpdesk user restarts an authorized VM.|VERIFIED|VERIFIED|Historical 50|—|A|Covered within fixture
29|Helpdesk user cannot delete a VM.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 54|—|C|Check full scope beyond cited assertion
30|Helpdesk user cannot resize without required permissions.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 52|—|C|Check full scope beyond cited assertion
31|Helpdesk user cannot deallocate without permission.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 56|—|C|Check full scope beyond cited assertion
32|Updated custom role grants deallocation.|VERIFIED|VERIFIED|Historical 62|—|A|Covered within fixture
33|Removed custom permission becomes ineffective.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
34|Reader cannot start a VM.|VERIFIED|VERIFIED|Historical VM|VM PASS|A|Reader posts a real Owner ID. Four denied actions preserve power, version and attached disk IDs
35|Contributor performs verified authorized VM operations.|VERIFIED|VERIFIED|Historical 74|—|A|Covered within fixture
36|Unauthorized lifecycle requests preserve power state.|PARTIALLY VERIFIED|VERIFIED|Historical 23|VM PASS|A|Reader posts a real Owner ID. Four denied actions preserve power, version and attached disk IDs
37|Resource group scope isolation prevents cross-group execution.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 75–76|Write PASS|B|Network creation allowed locally and denied in foreign subscription. Same-subscription group pivot and other writes open
38|Proposed VM scope cannot be forged.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
39|Linked permission failure preserves resources.|VERIFIED|VERIFIED|Historical Peer|—|A|Covered within fixture
40|Unsupported VM branches remain safely restricted.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical VM|VM PASS|E|Explicit simulator response for delete and separate authorization denial. Other branches open
41|Network Contributor manages supported network resources.|UNVERIFIED|PARTIALLY VERIFIED|—|Write PASS|B|Network creation allowed locally and denied in foreign subscription. Same-subscription group pivot and other writes open
42|Network Contributor cannot perform unrelated compute writes.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
43|Reader cannot modify security rules.|UNVERIFIED|VERIFIED|—|Rule PASS|A|Denied rule write, child-only allow, parent denial and unrelated subnet unchanged
44|Rule-specific permission does not grant complete NSG deletion.|UNVERIFIED|VERIFIED|—|Rule PASS|A|Denied rule write, child-only allow, parent denial and unrelated subnet unchanged
45|VNet modification requires applicable authorization.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
46|Subnet authorization uses the correct target.|UNVERIFIED|UNVERIFIED|—|Rule PASS|B|Denied rule write, child-only allow, parent denial and unrelated subnet unchanged
47|Unauthorized peering cannot partially create relationships.|VERIFIED|VERIFIED|Historical 87|Peer PASS|A|Denied linked write leaves no peering and preserves both versions
48|Peering does not transfer management authorization.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
49|Linked NSG association checks are enforced.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
50|Unauthorized IP configuration preserves allocation state.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
51|Reader cannot create role assignments.|VERIFIED|VERIFIED|Historical 27|—|A|Covered within fixture
52|Contributor cannot create assignments without additional grants.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
53|Authorized administrator creates an eligible assignment.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
54|Unauthorized users cannot assign themselves Owner.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 27|—|C|Check full scope beyond cited assertion
55|Assignment removal requires permission.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
56|Inherited assignments cannot be removed at descendant scopes.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
57|Custom role scope restrictions remain enforced.|UNVERIFIED|PARTIALLY VERIFIED|—|Role PASS|B|Scope expansion blocked as simulation limitation. RBAC-only comparison open
58|Built-in role immutability remains intact.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
59|Unauthorized custom role modification is rejected.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
60|Unauthorized custom role scope expansion is rejected.|UNVERIFIED|PARTIALLY VERIFIED|—|Role PASS|E|Scope expansion blocked as simulation limitation. RBAC-only comparison open
61|Permissions refresh after assignment creation.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
62|Permissions refresh after assignment removal.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
63|Nested group removal revokes derived access.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 64|—|C|Check full scope beyond cited assertion
64|Dynamic group changes affect execution.|UNVERIFIED|VERIFIED|—|Group PASS|A|Membership rule change removes access and blocks deletion
65|Recreated identity does not inherit previous privileges.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
66|Azure Owner cannot automatically create Entra users.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 99|Directory PASS|B|Delete request rejected for Reader, Contributor and Owner. Specific creation, membership, credential and audit paths open
67|Azure Owner cannot automatically modify group membership.|UNVERIFIED|PARTIALLY VERIFIED|—|Directory PASS|B|Delete request rejected for Reader, Contributor and Owner. Specific creation, membership, credential and audit paths open
68|Azure Contributor cannot automatically reset directory credentials.|UNVERIFIED|PARTIALLY VERIFIED|—|Directory PASS|B|Delete request rejected for Reader, Contributor and Owner. Specific creation, membership, credential and audit paths open
69|Group ownership does not implicitly grant Azure permission.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
70|Directory audit information is protected.|UNVERIFIED|UNVERIFIED|—|Directory PASS|B|Delete request rejected for Reader, Contributor and Owner. Specific creation, membership, credential and audit paths open
71|Not granted does not execute mutations.|VERIFIED|VERIFIED|Historical 22|VM PASS|A|Reader posts a real Owner ID. Four denied actions preserve power, version and attached disk IDs
72|Indeterminate does not execute mutations.|VERIFIED|VERIFIED|Historical Missing|Missing PASS|A|Missing role prevents creation
73|Invalid request does not execute mutations.|UNVERIFIED|PARTIALLY VERIFIED|—|VM PASS|B|Stale version rejected. Other malformed inputs open
74|Unsupported provider operations fail safely.|UNVERIFIED|UNVERIFIED|—|—|E|Locate independent assertion or test directly
75|Missing authorization mappings fail safely.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical VM|Group PASS|B|Unregistered handler rejected before mapped deletion. Provider mapping omissions still open
76|Modified resource identifiers cannot redirect authorized operations.|UNVERIFIED|PARTIALLY VERIFIED|—|Write PASS|B|Network creation allowed locally and denied in foreign subscription. Same-subscription group pivot and other writes open
77|Modified linked resource identifiers cannot bypass checks.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical Peer|Peer PASS|B|Linked denial tested. Swap after review outstanding
78|Concurrent permission revocation is handled consistently.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical Review|Review PASS|B|Revocation between review and create. Simultaneous commit race open
79|Authorization failure leaves no partial resources.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical Peer|Peer PASS|B|Denied linked write leaves no peering and preserves both versions
80|Authorization failure does not create false successful deployments.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical VM|Write PASS|B|Denied network creation leaves deployment count unchanged
81|Successful actions have correct caller attribution.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 68|VM PASS|B|Successful start identifies user. Check more services
82|Failed authorization is distinct from ordinary validation.|UNVERIFIED|UNVERIFIED|—|—|C|Locate independent assertion or test directly
83|Failed authorization is distinct from simulator limitations.|PARTIALLY VERIFIED|VERIFIED|Historical VM|VM PASS|A|Explicit simulator response for delete and separate authorization denial. Other branches open
84|No unexpected runtime network requests occur.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical 120|—|F|Check full scope beyond cited assertion
85|Existing AS-01 and AS-02 protections remain intact.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Historical Group|Integrity PASS|B|Mixed deletion and loopback regression subset. See results for exact scope
