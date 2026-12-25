# Browser acceptance

[Original matrix](../part-06-04-b-01/BROWSER-120-MATRIX.md). The current tests/browser/enforcement.mjs run recorded every number once in its completion set. Numbers below refer to those records. Setup 01–07 uses identity.mjs assertions and subsequent resource checks. Historical anchors retain the B.1 definitions. Totals include retained evidence. No failed requirements confirmed.

VERIFIED 112, PARTIALLY VERIFIED 8, UNVERIFIED 0. Baseline 71 verified, 29 partial, 20 unverified.

ID|Requirement|Baseline|Final|Evidence or remaining gap
---|---|---|---|---
01|Open Azure Portal as Training Operator.|PARTIALLY VERIFIED|VERIFIED|Operator header account and inventory
02|Prepare subscription and resource groups.|PARTIALLY VERIFIED|VERIFIED|Subscription navigation and four resource group submissions
03|Create production and development infrastructure.|PARTIALLY VERIFIED|VERIFIED|Both topology calls and inventory 09
04|Prepare training identities.|PARTIALLY VERIFIED|VERIFIED|User success loop and identity selections
05|Prepare security groups.|PARTIALLY VERIFIED|VERIFIED|Security groups created and subsequently selected
06|Configure nested memberships.|PARTIALLY VERIFIED|VERIFIED|join inner and outer groups, 46 and 63–67
07|Create VM Helpdesk custom role.|PARTIALLY VERIFIED|VERIFIED|Scoped helpdesk role creation, 46 and 118
08|Configure role assignments.|VERIFIED|VERIFIED|Retained B.1 evidence 8 within original fixture
09|Verify unrestricted Training Operator inventory.|VERIFIED|VERIFIED|Retained B.1 evidence 9 within original fixture
10|Select Emma.|VERIFIED|VERIFIED|Retained B.1 evidence 10 within original fixture
11|Verify no-access experience.|VERIFIED|VERIFIED|Retained B.1 evidence 11 within original fixture
12|Verify unrestricted resource data is not disclosed.|VERIFIED|VERIFIED|Retained B.1 evidence 12 within original fixture
13|Verify global resource search.|VERIFIED|VERIFIED|Retained B.1 evidence 13 within original fixture
14|Verify direct resource navigation protection.|VERIFIED|VERIFIED|Retained B.1 evidence 14 within original fixture
15|Verify explicit recovery.|VERIFIED|VERIFIED|Retained B.1 evidence 15 within original fixture
16|Select Daniel.|VERIFIED|VERIFIED|Retained B.1 evidence 16 within original fixture
17|Open All resources.|VERIFIED|VERIFIED|Retained B.1 evidence 17 within original fixture
18|Verify authorized visibility.|VERIFIED|VERIFIED|Retained B.1 evidence 18 within original fixture
19|Open VM-PROD-01.|VERIFIED|VERIFIED|Retained B.1 evidence 19 within original fixture
20|Verify read-only information.|PARTIALLY VERIFIED|VERIFIED|Running and disabled Restart
21|Attempt VM start.|VERIFIED|VERIFIED|Retained B.1 evidence 21 within original fixture
22|Verify denial.|VERIFIED|VERIFIED|Retained B.1 evidence 22 within original fixture
23|Verify VM state remains unchanged.|PARTIALLY VERIFIED|VERIFIED|Reload and identical VM version
24|Attempt VM deletion.|VERIFIED|VERIFIED|Retained B.1 evidence 24 within original fixture
25|Verify denial.|VERIFIED|VERIFIED|Retained B.1 evidence 25 within original fixture
26|Attempt IAM assignment creation.|VERIFIED|VERIFIED|Retained B.1 evidence 26 within original fixture
27|Verify denial.|VERIFIED|VERIFIED|Retained B.1 evidence 27 within original fixture
28|Verify protected CSV export behavior.|VERIFIED|VERIFIED|Retained B.1 evidence 28 within original fixture
29|Inspect authorized Activity Log information.|PARTIALLY VERIFIED|VERIFIED|Reader expands authorization failure event
30|Return to Training Operator.|VERIFIED|VERIFIED|Retained B.1 evidence 30 within original fixture
31|Select James.|VERIFIED|VERIFIED|Retained B.1 evidence 31 within original fixture
32|Navigate directly to VM-PROD-01.|VERIFIED|VERIFIED|Retained B.1 evidence 32 within original fixture
33|Verify authorized access.|VERIFIED|VERIFIED|Retained B.1 evidence 33 within original fixture
34|Navigate to VM-PROD-02.|VERIFIED|VERIFIED|Retained B.1 evidence 34 within original fixture
35|Verify unauthorized access is rejected.|VERIFIED|VERIFIED|Retained B.1 evidence 35 within original fixture
36|Search for VM-PROD-02.|VERIFIED|VERIFIED|Retained B.1 evidence 36 within original fixture
37|Verify unauthorized results are absent.|VERIFIED|VERIFIED|Retained B.1 evidence 37 within original fixture
38|Verify resource-specific navigation.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Direct VM GET and inventory verified, no resource-only navigation link exercised
39|Verify unrelated resource information remains protected.|VERIFIED|VERIFIED|Retained B.1 evidence 39 within original fixture
40|Return to Training Operator.|VERIFIED|VERIFIED|Retained B.1 evidence 40 within original fixture
41|Select Alex.|UNVERIFIED|VERIFIED|Identity switch to Alex
42|Verify active identity.|UNVERIFIED|VERIFIED|Account label assertion
43|Inspect authorized production resources.|UNVERIFIED|VERIFIED|Production VM visible and development VM absent in list
44|Open VM-PROD-01.|UNVERIFIED|VERIFIED|VM inventory link then IAM
45|Open View my access.|UNVERIFIED|VERIFIED|Check access then View my access
46|Verify nested group-derived custom role evidence.|UNVERIFIED|VERIFIED|access result includes helpdesk role, group scope and outer team, with nested setup in 06
47|Start an eligible VM.|PARTIALLY VERIFIED|VERIFIED|Operator deallocates before helpdesk Start
48|Verify actual simulated state transition.|PARTIALLY VERIFIED|VERIFIED|Running after Start
49|Restart the VM.|VERIFIED|VERIFIED|Retained B.1 evidence 49 within original fixture
50|Verify successful operation.|VERIFIED|VERIFIED|Retained B.1 evidence 50 within original fixture
51|Attempt VM resize.|VERIFIED|VERIFIED|Retained B.1 evidence 51 within original fixture
52|Verify denial.|VERIFIED|VERIFIED|Retained B.1 evidence 52 within original fixture
53|Attempt VM deletion.|VERIFIED|VERIFIED|Retained B.1 evidence 53 within original fixture
54|Verify denial.|VERIFIED|VERIFIED|Retained B.1 evidence 54 within original fixture
55|Attempt deallocation.|VERIFIED|VERIFIED|Retained B.1 evidence 55 within original fixture
56|Verify denial.|VERIFIED|VERIFIED|Retained B.1 evidence 56 within original fixture
57|Open independent context B.|VERIFIED|VERIFIED|Retained B.1 evidence 57 within original fixture
58|Modify custom role to grant deallocation.|VERIFIED|VERIFIED|Retained B.1 evidence 58 within original fixture
59|Return to context A.|VERIFIED|VERIFIED|Retained B.1 evidence 59 within original fixture
60|Refresh authorization state.|VERIFIED|VERIFIED|Retained B.1 evidence 60 within original fixture
61|Deallocate the VM.|VERIFIED|VERIFIED|Retained B.1 evidence 61 within original fixture
62|Verify successful transition.|VERIFIED|VERIFIED|Retained B.1 evidence 62 within original fixture
63|Remove Alex from the appropriate group using context B.|VERIFIED|VERIFIED|Retained B.1 evidence 63 within original fixture
64|Verify access revocation in context A.|PARTIALLY VERIFIED|VERIFIED|Inventory and direct URL concealed, Start 403 after removal
65|Restore membership.|VERIFIED|VERIFIED|Retained B.1 evidence 65 within original fixture
66|Verify access restoration.|VERIFIED|VERIFIED|Retained B.1 evidence 66 within original fixture
67|Perform an authorized operation.|PARTIALLY VERIFIED|VERIFIED|Restored user starts VM and observes Running
68|Verify audit attribution through an authorized viewer.|VERIFIED|VERIFIED|Retained B.1 evidence 68 within original fixture
69|Verify unrelated resource group isolation.|VERIFIED|VERIFIED|Retained B.1 evidence 69 within original fixture
70|Return to Training Operator.|VERIFIED|VERIFIED|Retained B.1 evidence 70 within original fixture
71|Select Sarah.|VERIFIED|VERIFIED|Retained B.1 evidence 71 within original fixture
72|Verify development resource access.|VERIFIED|VERIFIED|Retained B.1 evidence 72 within original fixture
73|Perform an authorized development VM operation.|VERIFIED|VERIFIED|Retained B.1 evidence 73 within original fixture
74|Verify resulting state.|VERIFIED|VERIFIED|Retained B.1 evidence 74 within original fixture
75|Attempt a production VM operation.|VERIFIED|VERIFIED|Retained B.1 evidence 75 within original fixture
76|Verify denial.|VERIFIED|VERIFIED|Retained B.1 evidence 76 within original fixture
77|Attempt unauthorized IAM assignment.|UNVERIFIED|VERIFIED|Contributor assignment POST
78|Verify denial.|UNVERIFIED|VERIFIED|403 AuthorizationFailed
79|Select Linda.|UNVERIFIED|VERIFIED|Linda selected through picker
80|Verify RG-Network resource visibility.|UNVERIFIED|VERIFIED|Shared VNet in list and network group selectable
81|Create an authorized network resource.|UNVERIFIED|VERIFIED|New NSG and navigation to its rules
82|Modify an authorized NSG rule.|UNVERIFIED|VERIFIED|Inbound HTTPS rule submitted
83|Verify persisted result.|UNVERIFIED|VERIFIED|Rule name survives reload
84|Attempt unauthorized compute operation.|UNVERIFIED|VERIFIED|Restart POST against production
85|Verify denial.|UNVERIFIED|VERIFIED|403 AuthorizationFailed
86|Exercise authorized and unauthorized linked network operations.|PARTIALLY VERIFIED|VERIFIED|Subnet association then LinkedAuthorizationFailed on reciprocal peering
87|Verify denied operations leave no partial changes.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Only local version and absent local peering checked in browser. Remote version covered separately by service tests
88|Return to Training Operator.|VERIFIED|VERIFIED|Retained B.1 evidence 88 within original fixture
89|Select Olivia.|VERIFIED|VERIFIED|Retained B.1 evidence 89 within original fixture
90|Perform an authorized assignment.|PARTIALLY VERIFIED|VERIFIED|Administrator adds Reader, subject access at 91
91|Verify target user's access changes.|UNVERIFIED|VERIFIED|Second profile sees group Essentials
92|Remove the assignment.|UNVERIFIED|VERIFIED|Target selected and removal count one
93|Verify access revocation.|UNVERIFIED|VERIFIED|Same group GET becomes 404
94|Attempt administration outside assigned scope.|UNVERIFIED|VERIFIED|Assignment attempt on production VM beyond administrator group
95|Verify denial.|UNVERIFIED|VERIFIED|403 AuthorizationFailed
96|Select Michael.|VERIFIED|VERIFIED|Retained B.1 evidence 96 within original fixture
97|Verify Owner behavior within assigned scope.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Owner catalog visibility only, scoped resource write open
98|Attempt directory administration.|VERIFIED|VERIFIED|Retained B.1 evidence 98 within original fixture
99|Verify Entra mutation protection.|VERIFIED|VERIFIED|Retained B.1 evidence 99 within original fixture
100|Verify built-in role immutability.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Delete control absent. Direct edits open
101|Disable active identity using context B.|VERIFIED|VERIFIED|Retained B.1 evidence 101 within original fixture
102|Verify identity invalidation.|VERIFIED|VERIFIED|Retained B.1 evidence 102 within original fixture
103|Verify no automatic elevation.|PARTIALLY VERIFIED|VERIFIED|Recovery required before manual recovery
104|Recover explicitly.|VERIFIED|VERIFIED|Retained B.1 evidence 104 within original fixture
105|Verify no learner resource loss.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|One running VM checked, full inventory comparison open
106|Submit unauthorized modified direct mutation request.|VERIFIED|VERIFIED|Retained B.1 evidence 106 within original fixture
107|Verify server-side denial.|VERIFIED|VERIFIED|Retained B.1 evidence 107 within original fixture
108|Submit outdated form after switching.|VERIFIED|VERIFIED|Retained B.1 evidence 108 within original fixture
109|Verify rejection.|VERIFIED|VERIFIED|Retained B.1 evidence 109 within original fixture
110|Verify protected discovery endpoints.|VERIFIED|VERIFIED|Retained B.1 evidence 110 within original fixture
111|Verify unauthorized export protection.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|IAM CSV content checked at 28. Step 111 tests a concealed route. No-access export bytes untested
112|Verify failed authorization evidence.|VERIFIED|VERIFIED|Retained B.1 evidence 112 within original fixture
113|Verify successful operation attribution.|PARTIALLY VERIFIED|VERIFIED|Caller and success in Activity Log, also start action at 68
114|Restart isolated application.|VERIFIED|VERIFIED|Retained B.1 evidence 114 within original fixture
115|Verify safe identity recovery.|VERIFIED|VERIFIED|Retained B.1 evidence 115 within original fixture
116|Verify resource persistence.|PARTIALLY VERIFIED|VERIFIED|Running VM after restart
117|Verify assignment persistence.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Group name in IAM after restart. Role and scope tuple open
118|Verify custom role definitions.|PARTIALLY VERIFIED|PARTIALLY VERIFIED|Role name after restart. Full permission set open
119|Verify existing networking and compute functionality.|PARTIALLY VERIFIED|VERIFIED|VM state at 116 and persisted inbound rule at 119
120|Verify final database integrity.|PARTIALLY VERIFIED|VERIFIED|Runner PRAGMAs and post-stop immutable SQLite check
