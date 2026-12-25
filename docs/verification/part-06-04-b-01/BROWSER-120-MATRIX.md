# BROWSER-120

Supplied brief numbering. Reconstructed correspondence. Numeric references point to tests/browser/enforcement.mjs record IDs in gateflow PASS. They are candidate anchors only for partial rows. VM, Peer, Missing, Review and Group point to EnforcementTests.cs methods beginning VmResource, LinkedPeering, MissingRole, NetworkCreation and DynamicGroup respectively (gatebuild). Expiry uses lastexpiry. See TARGETED-TEST-RESULTS for provenance. Implementation areas follow the brief sections in Web/Identity (IdentitySession, ResourceCommands), Simulation/Iam (ReadVisibility) and service handlers. A dash indicates no independently established match.

{'PARTIALLY VERIFIED': 29, 'VERIFIED': 71, 'UNVERIFIED': 20}. All other classifications zero.

ID|Requirement|Evidence|Status|Gap and action
---|---|---|---|---
01|Open Azure Portal as Training Operator.|1|PARTIALLY VERIFIED|Check full scope beyond cited assertion
02|Prepare subscription and resource groups.|2|PARTIALLY VERIFIED|Check full scope beyond cited assertion
03|Create production and development infrastructure.|3|PARTIALLY VERIFIED|Check full scope beyond cited assertion
04|Prepare training identities.|4|PARTIALLY VERIFIED|Check full scope beyond cited assertion
05|Prepare security groups.|5|PARTIALLY VERIFIED|Check full scope beyond cited assertion
06|Configure nested memberships.|6|PARTIALLY VERIFIED|Check full scope beyond cited assertion
07|Create VM Helpdesk custom role.|7|PARTIALLY VERIFIED|Check full scope beyond cited assertion
08|Configure role assignments.|8|VERIFIED|Covered within fixture
09|Verify unrestricted Training Operator inventory.|9|VERIFIED|Covered within fixture
10|Select Emma.|10|VERIFIED|Covered within fixture
11|Verify no-access experience.|11|VERIFIED|Covered within fixture
12|Verify unrestricted resource data is not disclosed.|12|VERIFIED|Covered within fixture
13|Verify global resource search.|13|VERIFIED|Covered within fixture
14|Verify direct resource navigation protection.|14|VERIFIED|Covered within fixture
15|Verify explicit recovery.|15|VERIFIED|Covered within fixture
16|Select Daniel.|16|VERIFIED|Covered within fixture
17|Open All resources.|17|VERIFIED|Covered within fixture
18|Verify authorized visibility.|18|VERIFIED|Covered within fixture
19|Open VM-PROD-01.|19|VERIFIED|Covered within fixture
20|Verify read-only information.|20|PARTIALLY VERIFIED|Check full scope beyond cited assertion
21|Attempt VM start.|21|VERIFIED|Covered within fixture
22|Verify denial.|22|VERIFIED|Covered within fixture
23|Verify VM state remains unchanged.|23|PARTIALLY VERIFIED|Check full scope beyond cited assertion
24|Attempt VM deletion.|24|VERIFIED|Covered within fixture
25|Verify denial.|25|VERIFIED|Covered within fixture
26|Attempt IAM assignment creation.|26|VERIFIED|Covered within fixture
27|Verify denial.|27|VERIFIED|Covered within fixture
28|Verify protected CSV export behavior.|28|VERIFIED|Covered within fixture
29|Inspect authorized Activity Log information.|29|PARTIALLY VERIFIED|Check full scope beyond cited assertion
30|Return to Training Operator.|30|VERIFIED|Covered within fixture
31|Select James.|31|VERIFIED|Covered within fixture
32|Navigate directly to VM-PROD-01.|32|VERIFIED|Covered within fixture
33|Verify authorized access.|33|VERIFIED|Covered within fixture
34|Navigate to VM-PROD-02.|34|VERIFIED|Covered within fixture
35|Verify unauthorized access is rejected.|35|VERIFIED|Covered within fixture
36|Search for VM-PROD-02.|36|VERIFIED|Covered within fixture
37|Verify unauthorized results are absent.|37|VERIFIED|Covered within fixture
38|Verify resource-specific navigation.|38|PARTIALLY VERIFIED|Check full scope beyond cited assertion
39|Verify unrelated resource information remains protected.|39|VERIFIED|Covered within fixture
40|Return to Training Operator.|40|VERIFIED|Covered within fixture
41|Select Alex.|—|UNVERIFIED|Locate independent assertion or test directly
42|Verify active identity.|—|UNVERIFIED|Locate independent assertion or test directly
43|Inspect authorized production resources.|—|UNVERIFIED|Locate independent assertion or test directly
44|Open VM-PROD-01.|—|UNVERIFIED|Locate independent assertion or test directly
45|Open View my access.|—|UNVERIFIED|Locate independent assertion or test directly
46|Verify nested group-derived custom role evidence.|—|UNVERIFIED|Locate independent assertion or test directly
47|Start an eligible VM.|47|PARTIALLY VERIFIED|Check full scope beyond cited assertion
48|Verify actual simulated state transition.|48|PARTIALLY VERIFIED|Check full scope beyond cited assertion
49|Restart the VM.|49|VERIFIED|Covered within fixture
50|Verify successful operation.|50|VERIFIED|Covered within fixture
51|Attempt VM resize.|51|VERIFIED|Covered within fixture
52|Verify denial.|52|VERIFIED|Covered within fixture
53|Attempt VM deletion.|53|VERIFIED|Covered within fixture
54|Verify denial.|54|VERIFIED|Covered within fixture
55|Attempt deallocation.|55|VERIFIED|Covered within fixture
56|Verify denial.|56|VERIFIED|Covered within fixture
57|Open independent context B.|57|VERIFIED|Covered within fixture
58|Modify custom role to grant deallocation.|58|VERIFIED|Covered within fixture
59|Return to context A.|59|VERIFIED|Covered within fixture
60|Refresh authorization state.|60|VERIFIED|Covered within fixture
61|Deallocate the VM.|61|VERIFIED|Covered within fixture
62|Verify successful transition.|62|VERIFIED|Covered within fixture
63|Remove Alex from the appropriate group using context B.|63|VERIFIED|Covered within fixture
64|Verify access revocation in context A.|64|PARTIALLY VERIFIED|Check full scope beyond cited assertion
65|Restore membership.|65|VERIFIED|Covered within fixture
66|Verify access restoration.|66|VERIFIED|Covered within fixture
67|Perform an authorized operation.|67|PARTIALLY VERIFIED|Check full scope beyond cited assertion
68|Verify audit attribution through an authorized viewer.|68|VERIFIED|Covered within fixture
69|Verify unrelated resource group isolation.|69|VERIFIED|Covered within fixture
70|Return to Training Operator.|70|VERIFIED|Covered within fixture
71|Select Sarah.|71|VERIFIED|Covered within fixture
72|Verify development resource access.|72|VERIFIED|Covered within fixture
73|Perform an authorized development VM operation.|73|VERIFIED|Covered within fixture
74|Verify resulting state.|74|VERIFIED|Covered within fixture
75|Attempt a production VM operation.|75|VERIFIED|Covered within fixture
76|Verify denial.|76|VERIFIED|Covered within fixture
77|Attempt unauthorized IAM assignment.|—|UNVERIFIED|Locate independent assertion or test directly
78|Verify denial.|—|UNVERIFIED|Locate independent assertion or test directly
79|Select Linda.|—|UNVERIFIED|Locate independent assertion or test directly
80|Verify RG-Network resource visibility.|—|UNVERIFIED|Locate independent assertion or test directly
81|Create an authorized network resource.|—|UNVERIFIED|Locate independent assertion or test directly
82|Modify an authorized NSG rule.|—|UNVERIFIED|Locate independent assertion or test directly
83|Verify persisted result.|—|UNVERIFIED|Locate independent assertion or test directly
84|Attempt unauthorized compute operation.|—|UNVERIFIED|Locate independent assertion or test directly
85|Verify denial.|—|UNVERIFIED|Locate independent assertion or test directly
86|Exercise authorized and unauthorized linked network operations.|86|PARTIALLY VERIFIED|Check full scope beyond cited assertion
87|Verify denied operations leave no partial changes.|87|PARTIALLY VERIFIED|Check full scope beyond cited assertion
88|Return to Training Operator.|88|VERIFIED|Covered within fixture
89|Select Olivia.|89|VERIFIED|Covered within fixture
90|Perform an authorized assignment.|90|PARTIALLY VERIFIED|Check full scope beyond cited assertion
91|Verify target user's access changes.|—|UNVERIFIED|Locate independent assertion or test directly
92|Remove the assignment.|—|UNVERIFIED|Locate independent assertion or test directly
93|Verify access revocation.|—|UNVERIFIED|Locate independent assertion or test directly
94|Attempt administration outside assigned scope.|—|UNVERIFIED|Locate independent assertion or test directly
95|Verify denial.|—|UNVERIFIED|Locate independent assertion or test directly
96|Select Michael.|96|VERIFIED|Covered within fixture
97|Verify Owner behavior within assigned scope.|97|PARTIALLY VERIFIED|Check full scope beyond cited assertion
98|Attempt directory administration.|98|VERIFIED|Covered within fixture
99|Verify Entra mutation protection.|99|VERIFIED|Covered within fixture
100|Verify built-in role immutability.|100|PARTIALLY VERIFIED|Check full scope beyond cited assertion
101|Disable active identity using context B.|101|VERIFIED|Covered within fixture
102|Verify identity invalidation.|102|VERIFIED|Covered within fixture
103|Verify no automatic elevation.|103|PARTIALLY VERIFIED|Check full scope beyond cited assertion
104|Recover explicitly.|104|VERIFIED|Covered within fixture
105|Verify no learner resource loss.|105|PARTIALLY VERIFIED|Check full scope beyond cited assertion
106|Submit unauthorized modified direct mutation request.|106|VERIFIED|Covered within fixture
107|Verify server-side denial.|107|VERIFIED|Covered within fixture
108|Submit outdated form after switching.|108|VERIFIED|Covered within fixture
109|Verify rejection.|109|VERIFIED|Covered within fixture
110|Verify protected discovery endpoints.|110|VERIFIED|Covered within fixture
111|Verify unauthorized export protection.|111|PARTIALLY VERIFIED|Check full scope beyond cited assertion
112|Verify failed authorization evidence.|112|VERIFIED|Covered within fixture
113|Verify successful operation attribution.|113|PARTIALLY VERIFIED|Check full scope beyond cited assertion
114|Restart isolated application.|114|VERIFIED|Covered within fixture
115|Verify safe identity recovery.|115|VERIFIED|Covered within fixture
116|Verify resource persistence.|116|PARTIALLY VERIFIED|Check full scope beyond cited assertion
117|Verify assignment persistence.|117|PARTIALLY VERIFIED|Check full scope beyond cited assertion
118|Verify custom role definitions.|118|PARTIALLY VERIFIED|Check full scope beyond cited assertion
119|Verify existing networking and compute functionality.|119|PARTIALLY VERIFIED|Check full scope beyond cited assertion
120|Verify final database integrity.|120|PARTIALLY VERIFIED|Check full scope beyond cited assertion
