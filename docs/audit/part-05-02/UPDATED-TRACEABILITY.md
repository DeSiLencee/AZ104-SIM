# Part 5.2 acceptance ledger
IDs and evidence families inherit the [unchanged baseline](../part-05-01/REQUIREMENTS-TRACEABILITY.md). Build and suite logs accompany REGRESSION-RESULTS. A marks defects, B missing in scope, C verification, D documented simulation boundary, E future work. D and E retain PARTIAL. No original partial was identified as a wholly missing in-scope function. A row with no change retains its baseline evidence. A test in a partial row covers only the tested subset. Newly verified means supported behavior, not unrestricted Azure equivalence.

ID|Requirement|Original|Updated|Review|Family|Evidence, change and relevant test|Remaining limitation
---|---|---|---|---|---|---|---
7.1|AzureScope.sln exists and is valid.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.2|AzureScope.Web exists.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.3|AzureScope.Core exists.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.4|AzureScope.Infrastructure exists.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.5|AzureScope.Simulation exists.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.6|AzureScope.Tests exists.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.7|All five projects participate in Debug builds.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.8|All five projects participate in Release builds.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.9|Project references follow the documented architecture.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.10|Core does not unnecessarily depend on Web or Infrastructure.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.11|Dependency injection is correctly configured.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.12|SQLite persistence is operational.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.13|Stable database path resolution is implemented.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.14|Database files are outside wwwroot.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.15|EF Core migrations are correctly registered.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.16|Application startup works from the documented command.|PARTIAL|COMPLETE|C|F|Documented command on disposable copy · security.txt|—
7.17|Existing data is preserved.|COMPLETE|COMPLETE|—|F|FoundationTests|—
7.18|Loopback-only operation is enforced.|PARTIAL|COMPLETE|A|F|AS-02 explicit loopback binding · BindingTests and live local host|—
7.19|English UI is maintained.|PARTIAL|PARTIAL|C|F|FoundationTests|English sampled, locale-dependent messages not exhaustively checked
7.20|No real Azure connection is required.|COMPLETE|COMPLETE|—|F|FoundationTests|—
8.1|Correct solution configuration mappings.|COMPLETE|COMPLETE|—|F|build.txt|—
8.2|Debug builds compile all five projects.|COMPLETE|COMPLETE|—|F|build.txt|—
8.3|Release builds compile all five projects.|COMPLETE|COMPLETE|—|F|build.txt|—
8.4|No falsely successful empty builds.|COMPLETE|COMPLETE|—|F|build.txt|—
8.5|NuGet dependency compatibility.|COMPLETE|COMPLETE|—|F|build.txt|—
8.6|Known vulnerability audit results.|COMPLETE|COMPLETE|—|F|build.txt|—
8.7|No unresolved compilation warnings.|COMPLETE|COMPLETE|—|F|build.txt|—
8.8|No unresolved compilation errors.|COMPLETE|COMPLETE|—|F|build.txt|—
8.9|Correct SDK compatibility.|COMPLETE|COMPLETE|—|F|build.txt|—
8.10|Correct test discovery.|COMPLETE|COMPLETE|—|F|build.txt|—
9.1|Azure Portal-style global header.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.2|Global search.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.3|Search suggestions.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.4|Service name search.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.5|Service alias search.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.6|Resource name search.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.7|Home.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.8|Dashboard.|UNVERIFIED|COMPLETE|—|S|shell-controls · dashboard empty state, dock reload, Help and Home breadcrumb|—
9.9|All services.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.10|Create a resource.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.11|Marketplace-style navigation.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.12|Left navigation.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.13|Favorites.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.14|Favorite persistence.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.15|Recent resources.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.16|Favorite resources.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.17|Navigation menu preferences.|UNVERIFIED|COMPLETE|—|S|shell-controls · dashboard empty state, dock reload, Help and Home breadcrumb|—
9.18|Docked menu.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.19|Flyout menu.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.20|Theme selection.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.21|Light theme.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.22|Dark theme.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.23|Notification center.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.24|Settings.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.25|Help controls.|UNVERIFIED|COMPLETE|—|S|shell-controls · dashboard empty state, dock reload, Help and Home breadcrumb|—
9.26|Fictional account display.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.27|Cloud Shell placeholder behavior.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.28|Shared resource lists.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.29|Shared resource blades.|COMPLETE|COMPLETE|—|S|portal-smoke, service-navigation|—
9.30|Breadcrumb navigation.|UNVERIFIED|COMPLETE|—|S|shell-controls · dashboard empty state, dock reload, Help and Home breadcrumb|—
10.1|Subscription listing.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.2|Subscription details.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.3|Resource group listing.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.4|Resource group creation.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.5|Create resource group wizard.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.6|Subscription selection.|PARTIAL|COMPLETE|C|G|guardrails · subscription, invalid and duplicate rejection, encoded tag reload, scoped activity|—
10.7|Region selection.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.8|Resource group naming validation.|PARTIAL|COMPLETE|C|G|guardrails · subscription, invalid and duplicate rejection, encoded tag reload, scoped activity|—
10.9|Duplicate name validation.|PARTIAL|COMPLETE|C|G|guardrails · subscription, invalid and duplicate rejection, encoded tag reload, scoped activity|—
10.10|Resource group Overview.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.11|Resource group resource list.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.12|Resource group deletion.|BROKEN|COMPLETE|A|G|AS-01 ordered deletion · ConfirmedGraphDeletion and mixed|—
10.13|Deletion confirmation.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.14|Resource dependency handling.|BROKEN|COMPLETE|A|G|AS-01 ordered deletion · ConfirmedGraphDeletion and mixed|—
10.15|ARM resource identifier generation.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.16|Resource hierarchy.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.17|All resources integration.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.18|Tags.|PARTIAL|COMPLETE|C|G|guardrails · subscription, invalid and duplicate rejection, encoded tag reload, scoped activity|—
10.19|Activity Log.|PARTIAL|COMPLETE|C|G|guardrails · subscription, invalid and duplicate rejection, encoded tag reload, scoped activity|—
10.20|Deployment history.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.21|Resource search.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.22|Recent resources.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.23|Resource favorites.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.24|Persistence after application restart.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.25|Transaction rollback where required.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
10.26|Concurrency protection.|COMPLETE|COMPLETE|—|G|ManagementTests, mixed|—
11.1|Azure-blue header.|COMPLETE|COMPLETE|—|S|PortalTests, service-navigation and screenshots|—
11.2|Approximately 40px desktop header where appropriate.|COMPLETE|COMPLETE|—|S|PortalTests, service-navigation and screenshots|—
11.3|Reference-based navigation width.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.4|Compact menu rows.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.5|Service-specific colored icons.|COMPLETE|COMPLETE|—|S|PortalTests, service-navigation and screenshots|—
11.6|Centralized icon mapping.|COMPLETE|COMPLETE|—|S|PortalTests, service-navigation and screenshots|—
11.7|Recognizable Azure-style service presentation.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.8|Compact typography.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.9|Azure-style tables.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.10|Azure-style command bars.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.11|Azure-style resource blades.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.12|Azure-style creation wizards.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.13|Correct Home layout.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.14|Azure services section.|COMPLETE|COMPLETE|—|S|PortalTests, service-navigation and screenshots|—
11.15|Resources section.|COMPLETE|COMPLETE|—|S|PortalTests, service-navigation and screenshots|—
11.16|Navigate section.|COMPLETE|COMPLETE|—|S|PortalTests, service-navigation and screenshots|—
11.17|Tools section.|COMPLETE|COMPLETE|—|S|PortalTests, service-navigation and screenshots|—
11.18|Home shortcut ordering.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.19|Recent and Favorite tabs.|COMPLETE|COMPLETE|—|S|PortalTests, service-navigation and screenshots|—
11.20|Marketplace-style Create a resource page.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.21|Native-style validation messages.|PARTIAL|PARTIAL|C|S|PortalTests, service-navigation and screenshots|Screen-specific comparison incomplete
11.22|Correct separation of portal design families.|COMPLETE|COMPLETE|—|S|PortalTests, service-navigation and screenshots|—
12.1|Virtual networks service registration.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.2|Virtual networks list page.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.3|Create virtual network wizard.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.4|Basics tab.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.5|Security tab representation.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.6|IP addresses tab.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.7|Tags.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.8|Review + create.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.9|Existing subscription selection.|PARTIAL|PARTIAL|C|N|NetworkTests, networking, mixed|Single seeded subscription only
12.10|Existing resource group selection.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.11|Virtual network name validation.|PARTIAL|PARTIAL|C|N|NetworkTests, networking, mixed|InvalidNames covers domain cases, not all form boundaries
12.12|Region selection.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.13|Multiple IPv4 address spaces.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.14|Address space creation.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.15|Address space modification.|PARTIAL|COMPLETE|C|N|networking · remove secondary range, resize subnet, delete and reload|—
12.16|Address space deletion.|UNVERIFIED|COMPLETE|—|N|networking · remove secondary range, resize subnet, delete and reload|—
12.17|CIDR calculations.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.18|Address overlap detection.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.19|Address range containment.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.20|Virtual network Overview.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.21|Virtual network Properties.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.22|Virtual network Address space page.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.23|Virtual network Subnets page.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.24|Virtual network Peerings page.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.25|Activity Log integration.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.26|Resource deletion.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.27|Dependency validation.|PARTIAL|COMPLETE|C|N|AS-01 ordered deletion · ConfirmedGraphDeletion and mixed|—
12.28|Resource search.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.29|Recent resources.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.30|Favorites.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.31|All resources integration.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.32|Resource group integration.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.33|Sidebar.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.34|Home shortcuts.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.35|All services.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.36|Global search.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.37|Create a resource.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.38|Resource group resource rows.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.39|All resources.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.40|Recent resources.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
12.41|Favorites.|COMPLETE|COMPLETE|—|N|NetworkTests, networking, mixed|—
13.1|Subnet creation.|COMPLETE|COMPLETE|—|N|SubnetGuards, DependencyProtection, networking|—
13.2|Subnet editing.|UNVERIFIED|COMPLETE|—|N|networking · remove secondary range, resize subnet, delete and reload|—
13.3|Subnet deletion.|UNVERIFIED|COMPLETE|—|N|networking · remove secondary range, resize subnet, delete and reload|—
13.4|Subnet address validation.|COMPLETE|COMPLETE|—|N|SubnetGuards, DependencyProtection, networking|—
13.5|Parent VNet address containment.|COMPLETE|COMPLETE|—|N|SubnetGuards, DependencyProtection, networking|—
13.6|Overlap rejection.|COMPLETE|COMPLETE|—|N|SubnetGuards, DependencyProtection, networking|—
13.7|Invalid prefix rejection.|COMPLETE|COMPLETE|—|N|SubnetGuards, DependencyProtection, networking|—
13.8|Azure-reserved IPv4 addresses.|COMPLETE|COMPLETE|—|N|SubnetGuards, DependencyProtection, networking|—
13.9|Correct usable-address calculations.|COMPLETE|COMPLETE|—|N|SubnetGuards, DependencyProtection, networking|—
13.10|NSG association.|COMPLETE|COMPLETE|—|N|SubnetGuards, DependencyProtection, networking|—
13.11|NSG disassociation.|COMPLETE|COMPLETE|—|N|SubnetGuards, DependencyProtection, networking|—
13.12|Dependency-aware deletion.|PARTIAL|COMPLETE|C|N|DependencyProtection rejects NIC-bound removal and networking deletes an unused subnet|—
13.13|Persisted subnet configuration.|COMPLETE|COMPLETE|—|N|SubnetGuards, DependencyProtection, networking|—
13.14|Subnet display within the parent VNet.|COMPLETE|COMPLETE|—|N|SubnetGuards, DependencyProtection, networking|—
14.1|NSG service registration.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.2|NSG list page.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.3|NSG creation wizard.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.4|NSG Overview.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.5|Inbound security rules.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.6|Outbound security rules.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.7|Six default security rules.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.8|Default rule immutability.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.9|Custom rule creation.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.10|Custom rule modification.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.11|Custom rule deletion.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.12|Priority requirements.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.13|Duplicate priority rejection.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.14|Port validation.|PARTIAL|COMPLETE|C|N|InvalidRules and mixed · invalid ranges, protocols and valid TCP 443|—
14.15|Protocol validation.|PARTIAL|COMPLETE|C|N|InvalidRules and mixed · invalid ranges, protocols and valid TCP 443|—
14.16|IPv4 and CIDR matching.|PARTIAL|COMPLETE|C|N|PolicyAndAssociation · IPv4 destination, CIDR source and nonmatching destination|—
14.17|Supported service tags.|PARTIAL|PARTIAL|D|N|PolicyAndAssociation, networking|See documented training exclusions
14.18|First-match priority evaluation.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.19|Stateful response behavior.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.20|Subnet association.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.21|Subnet disassociation.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.22|Associated subnet listing.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.23|Associated NIC listing where implemented.|PARTIAL|PARTIAL|C|N|PolicyAndAssociation, networking|Empty blade checked, populated list not asserted
14.24|Dependency-aware NSG deletion.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.25|Activity Log.|UNVERIFIED|COMPLETE|—|N|mixed · NSG and disk activity, peering write, UDP/TCP results and VM Properties|—
14.26|Resource search.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
14.27|Resource group integration.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, networking|—
15.1|Peerings page.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
15.2|Add peering workflow.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
15.3|Local peering link.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
15.4|Remote peering link.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
15.5|Directional peering relationships.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
15.6|Same-region peering.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
15.7|Supported global peering.|UNVERIFIED|COMPLETE|—|N|PeeringLifecycle · eastus to westus2, direct allow, no transit and disconnected routes|—
15.8|Overlapping address rejection.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
15.9|Self-peering rejection.|UNVERIFIED|COMPLETE|—|N|SelfPeeringRejected · no persisted link|—
15.10|Duplicate peering rejection.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
15.11|Peering lifecycle.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
15.12|Peering deletion.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
15.13|Supported connectivity settings.|PARTIAL|PARTIAL|D|N|PeeringLifecycle, mixed|See documented training exclusions
15.14|Non-transitive connectivity.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
15.15|Address space dependency validation.|PARTIAL|PARTIAL|D|N|PeeringLifecycle, mixed|Peered edits conservatively blocked
15.16|Activity Log integration.|UNVERIFIED|COMPLETE|—|N|mixed · NSG and disk activity, peering write, UDP/TCP results and VM Properties|—
15.17|Persistence after restart.|COMPLETE|COMPLETE|—|N|PeeringLifecycle, mixed|—
16.1|Source address selection.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.2|Destination address selection.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.3|Source subnet.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.4|Destination subnet.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.5|Protocol selection.|UNVERIFIED|COMPLETE|—|N|mixed · NSG and disk activity, peering write, UDP/TCP results and VM Properties|—
16.6|Port selection.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.7|Same-subnet evaluation.|PARTIAL|COMPLETE|C|N|SameSubnetAndUnknownTagMembership · allowed and indeterminate|—
16.8|Cross-subnet evaluation.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.9|Directly peered VNet evaluation.|PARTIAL|COMPLETE|C|N|PeeringLifecycle · eastus to westus2, direct allow, no transit and disconnected routes|—
16.10|Non-transitive peering evaluation.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.11|Outbound NSG processing.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.12|Inbound NSG processing.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.13|Stateful response evaluation.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.14|Matched rule identification.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.15|Allowed outcome.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.16|Denied outcome.|COMPLETE|COMPLETE|—|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|—
16.17|Unreachable outcome.|PARTIAL|COMPLETE|C|N|PeeringLifecycle · eastus to westus2, direct allow, no transit and disconnected routes|—
16.18|Indeterminate outcome.|PARTIAL|COMPLETE|C|N|SameSubnetAndUnknownTagMembership · allowed and indeterminate|—
16.19|Supported simulation limitations.|PARTIAL|PARTIAL|D|N|PolicyAndAssociation, SameSubnetAndUnknownTagMembership|See documented training exclusions
18.1|Virtual machines service registration.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.2|Virtual machines list.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.3|Create virtual machine wizard.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.4|Basics.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.5|Disks.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.6|Networking.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.7|Management.|PARTIAL|PARTIAL|E|C|ComputeTests, mixed and compute|See documented training exclusions
18.8|Monitoring.|PARTIAL|PARTIAL|E|C|ComputeTests, mixed and compute|See documented training exclusions
18.9|Advanced.|PARTIAL|PARTIAL|E|C|ComputeTests, mixed and compute|See documented training exclusions
18.10|Tags.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.11|Review + create.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.12|Windows image selection.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.13|Linux image selection.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.14|VM size selection.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.15|vCPU and memory specifications.|PARTIAL|PARTIAL|D|C|ComputeTests, mixed and compute|Catalog profiles only
18.16|Image and size compatibility.|PARTIAL|PARTIAL|D|C|ComputeTests, mixed and compute|Training images and sizes only
18.17|Administrator account configuration.|PARTIAL|PARTIAL|D|C|ComputeTests, mixed and compute|Fictional fixed accounts
18.18|Training-only credential handling.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.19|Public inbound port options.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.20|VM creation.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.21|VM Overview.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.22|VM Properties.|UNVERIFIED|COMPLETE|—|C|mixed · NSG and disk activity, peering write, UDP/TCP results and VM Properties|—
18.23|VM Networking.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.24|VM Disks.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.25|VM Size.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.26|VM Start.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.27|VM Stop.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.28|VM Deallocation.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.29|VM Restart.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.30|VM Resize.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.31|VM Delete.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.32|Power state persistence.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.33|Provisioning state.|PARTIAL|PARTIAL|D|C|ComputeTests, mixed and compute|Synchronous successful creation only
18.34|Billing concept explanations.|PARTIAL|PARTIAL|D|C|ComputeTests, mixed and compute|Conceptual billing only
18.35|Resource group integration.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.36|Activity Log integration.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
18.37|Deployment history.|COMPLETE|COMPLETE|—|C|ComputeTests, mixed and compute|—
19.1|Disks service registration.|COMPLETE|COMPLETE|—|C|DiskLifecycle, DiskGuards, compute|—
19.2|Managed disks list.|COMPLETE|COMPLETE|—|C|DiskLifecycle, DiskGuards, compute|—
19.3|Managed disk creation.|COMPLETE|COMPLETE|—|C|DiskLifecycle, DiskGuards, compute|—
19.4|OS disk management.|PARTIAL|PARTIAL|D|C|DiskLifecycle, DiskGuards, compute|Image-derived OS disks only
19.5|Data disk management.|COMPLETE|COMPLETE|—|C|DiskLifecycle, DiskGuards, compute|—
19.6|Supported disk types.|PARTIAL|PARTIAL|D|C|DiskLifecycle, DiskGuards, compute|Three storage profiles
19.7|Disk size validation.|PARTIAL|COMPLETE|C|C|DiskSizeBoundaries and DiskLifecycle · reject zero and 32768, persist allowed expansion|—
19.8|Disk attachment.|COMPLETE|COMPLETE|—|C|DiskLifecycle, DiskGuards, compute|—
19.9|Disk detachment.|COMPLETE|COMPLETE|—|C|DiskLifecycle, DiskGuards, compute|—
19.10|LUN allocation.|COMPLETE|COMPLETE|—|C|DiskLifecycle, DiskGuards, compute|—
19.11|Duplicate LUN rejection.|PARTIAL|COMPLETE|C|C|DuplicateLunBeforeDiskLimitAndShrinkRejected · conflict before capacity, detached shrink blocked|—
19.12|Disk expansion.|COMPLETE|COMPLETE|—|C|DiskLifecycle, DiskGuards, compute|—
19.13|Disk shrink rejection.|PARTIAL|COMPLETE|C|C|DuplicateLunBeforeDiskLimitAndShrinkRejected · conflict before capacity, detached shrink blocked|—
19.14|VM disk limit validation.|PARTIAL|COMPLETE|C|C|DiskGuards · fifth disk denied on four-disk profile|—
19.15|Attached disk deletion protection.|COMPLETE|COMPLETE|—|C|DiskLifecycle, DiskGuards, compute|—
19.16|Disk retention after VM deletion.|PARTIAL|COMPLETE|C|C|DeleteWithVmRemovesGeneratedCompanionsOnly · retained OS disk is unattached|—
19.17|Resource dependencies.|COMPLETE|COMPLETE|—|C|DiskLifecycle, DiskGuards, compute|—
19.18|Persistence.|COMPLETE|COMPLETE|—|C|DiskLifecycle, DiskGuards, compute|—
19.19|Activity Log.|UNVERIFIED|COMPLETE|—|C|mixed · NSG and disk activity, peering write, UDP/TCP results and VM Properties|—
20.1|Network interfaces service registration.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.2|Network interfaces list.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.3|Standalone NIC creation.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.4|NIC configuration.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.5|Virtual network association.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.6|Subnet association.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.7|Dynamic private IP allocation.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.8|Static private IP allocation.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.9|Reserved IP rejection.|PARTIAL|COMPLETE|C|C|SmallSubnetAndPoolExhaustion · reserved last address rejected|—
20.10|Duplicate IP rejection.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.11|Subnet exhaustion handling.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.12|Correct subnet available-address counts.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.13|NIC NSG association.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.14|NIC NSG disassociation.|UNVERIFIED|COMPLETE|—|C|compute · disassociate, reload, verify and reassociate|—
20.15|NIC VM attachment.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.16|NIC VM detachment.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.17|Primary NIC protection.|PARTIAL|COMPLETE|C|C|AddressesRetainedAndPrimaryProtected · different IPs and persisted VM associations after Stop|—
20.18|Supported multiple NIC behavior.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
20.19|NIC deletion protection.|PARTIAL|COMPLETE|C|C|ForeignZoneDiskAndAttachedNicProtected · persisted attachment and disk state after rejection|—
20.20|Private IP retention after VM deallocation.|PARTIAL|COMPLETE|C|C|AddressesRetainedAndPrimaryProtected · different IPs and persisted VM associations after Stop|—
20.21|Resource group integration.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, DependencyProtection, compute|—
21.1|Public IP addresses service registration.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, compute|—
21.2|Public IP list.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, compute|—
21.3|Public IP creation.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, compute|—
21.4|Supported Standard SKU representation.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, compute|—
21.5|Static allocation.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, compute|—
21.6|Documentation-only simulated IP ranges.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, compute|—
21.7|Unique simulated public IP allocation.|PARTIAL|COMPLETE|C|C|AddressesRetainedAndPrimaryProtected · different IPs and persisted VM associations after Stop|—
21.8|Public IP association.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, compute|—
21.9|Public IP disassociation.|UNVERIFIED|COMPLETE|—|C|compute · disassociate, reload, verify and reassociate|—
21.10|Public IP retention.|PARTIAL|COMPLETE|C|C|AddressesRetainedAndPrimaryProtected · different IPs and persisted VM associations after Stop|—
21.11|Public IP deletion protection.|PARTIAL|COMPLETE|C|C|DependencyProtection · attached public IP deletion blocked|—
21.12|Resource dependencies.|COMPLETE|COMPLETE|—|C|NicAndPublicIp, compute|—
22.1|Availability Sets service registration.|COMPLETE|COMPLETE|—|C|AvailabilityAndGroupDeletion, ZoneIncompatibility|—
22.2|Availability Set creation.|COMPLETE|COMPLETE|—|C|AvailabilityAndGroupDeletion, ZoneIncompatibility|—
22.3|Update domain configuration.|PARTIAL|COMPLETE|C|C|InvalidDomainsDoNotPersist and DomainAndPlacementGuards · invalid combinations, persisted counts, occupied set protected|—
22.4|Fault domain configuration.|PARTIAL|COMPLETE|C|C|InvalidDomainsDoNotPersist and DomainAndPlacementGuards · invalid combinations, persisted counts, occupied set protected|—
22.5|VM membership.|COMPLETE|COMPLETE|—|C|AvailabilityAndGroupDeletion, ZoneIncompatibility|—
22.6|Membership restrictions.|PARTIAL|PARTIAL|C|C|AvailabilityAndGroupDeletion, ZoneIncompatibility|Offline placement and domain cases sampled
22.7|Deletion protection.|PARTIAL|COMPLETE|C|C|InvalidDomainsDoNotPersist and DomainAndPlacementGuards · invalid combinations, persisted counts, occupied set protected|—
22.8|Availability Zone selection.|PARTIAL|PARTIAL|C|C|AvailabilityAndGroupDeletion, ZoneIncompatibility|Offline placement and domain cases sampled
22.9|Zone compatibility.|PARTIAL|PARTIAL|C|C|AvailabilityAndGroupDeletion, ZoneIncompatibility|Offline placement and domain cases sampled
22.10|Disk zone compatibility.|PARTIAL|COMPLETE|C|C|ForeignZoneDiskAndAttachedNicProtected · persisted attachment and disk state after rejection|—
22.11|Public IP zone compatibility.|PARTIAL|COMPLETE|C|C|ZoneIncompatibility · zone 1 public IP rejected for zone 2 VM|—
22.12|Availability Set and Zone restrictions.|PARTIAL|COMPLETE|C|C|InvalidDomainsDoNotPersist and DomainAndPlacementGuards · invalid combinations, persisted counts, occupied set protected|—
23.1|NIC-level NSG integration.|COMPLETE|COMPLETE|—|FGNC|EffectivePolicyAndState, VmPeeringDoesNotCreateTransit|—
23.2|Subnet-level NSG integration.|COMPLETE|COMPLETE|—|FGNC|EffectivePolicyAndState, VmPeeringDoesNotCreateTransit|—
23.3|Effective security rules.|COMPLETE|COMPLETE|—|FGNC|EffectivePolicyAndState, VmPeeringDoesNotCreateTransit|—
23.4|Supported NSG processing order.|PARTIAL|COMPLETE|C|FGNC|CrossSubnetLayerOrder · four ordered decisions, independent inbound and outbound denies|—
23.5|Combined outbound evaluation.|PARTIAL|COMPLETE|C|FGNC|CrossSubnetLayerOrder · four ordered decisions, independent inbound and outbound denies|—
23.6|Combined inbound evaluation.|PARTIAL|COMPLETE|C|FGNC|CrossSubnetLayerOrder · four ordered decisions, independent inbound and outbound denies|—
23.7|VM endpoint selection.|COMPLETE|COMPLETE|—|FGNC|EffectivePolicyAndState, VmPeeringDoesNotCreateTransit|—
23.8|VM-to-VM logical traffic evaluation.|COMPLETE|COMPLETE|—|FGNC|EffectivePolicyAndState, VmPeeringDoesNotCreateTransit|—
23.9|VM power state consideration.|COMPLETE|COMPLETE|—|FGNC|EffectivePolicyAndState, VmPeeringDoesNotCreateTransit|—
23.10|Cross-subnet VM connectivity.|PARTIAL|COMPLETE|C|FGNC|CrossSubnetLayerOrder · four ordered decisions, independent inbound and outbound denies|—
23.11|Peered VNet VM connectivity.|PARTIAL|COMPLETE|C|FGNC|VmPeeringDoesNotCreateTransit · direct VM peer allowed and third network unreachable|—
23.12|Non-transitive routing restrictions.|COMPLETE|COMPLETE|—|FGNC|EffectivePolicyAndState, VmPeeringDoesNotCreateTransit|—
23.13|Stateful response logic.|COMPLETE|COMPLETE|—|FGNC|EffectivePolicyAndState, VmPeeringDoesNotCreateTransit|—
23.14|Explicit unsupported conditions.|PARTIAL|PARTIAL|D|FGNC|EffectivePolicyAndState, VmPeeringDoesNotCreateTransit|See documented training exclusions
27.1|Complete migration history.|COMPLETE|COMPLETE|—|FGNC|ConfirmedGraphDeletion and upgrade tests|—
27.2|Existing database schema expectations.|PARTIAL|COMPLETE|C|FGNC|PreviousSchemaUpgradeAndIntegrity, PreviousSchemaMigratesWithExistingTopology and ConfirmedGraphDeletion · current migrations applied|—
27.3|Pending migrations.|PARTIAL|COMPLETE|C|FGNC|PreviousSchemaUpgradeAndIntegrity, PreviousSchemaMigratesWithExistingTopology and ConfirmedGraphDeletion · current migrations applied|—
27.4|Clean database initialization.|COMPLETE|COMPLETE|—|FGNC|ConfirmedGraphDeletion and upgrade tests|—
27.5|Upgrade from representative previous schemas.|COMPLETE|COMPLETE|—|FGNC|ConfirmedGraphDeletion and upgrade tests|—
27.6|Foreign-key integrity.|COMPLETE|COMPLETE|—|FGNC|ConfirmedGraphDeletion and upgrade tests|—
27.7|SQLite integrity check.|COMPLETE|COMPLETE|—|FGNC|ConfirmedGraphDeletion and upgrade tests|—
27.8|Resource relationships.|COMPLETE|COMPLETE|—|FGNC|ConfirmedGraphDeletion and upgrade tests|—
27.9|Duplicate resource prevention.|COMPLETE|COMPLETE|—|FGNC|ConfirmedGraphDeletion and upgrade tests|—
27.10|Orphaned resource prevention.|PARTIAL|COMPLETE|C|FGNC|AS-01 ordered deletion · ConfirmedGraphDeletion and mixed|—
27.11|Transaction rollback.|COMPLETE|COMPLETE|—|FGNC|ConfirmedGraphDeletion and upgrade tests|—
27.12|Persistence after restart.|COMPLETE|COMPLETE|—|FGNC|ConfirmedGraphDeletion and upgrade tests|—
27.13|Concurrency protection.|COMPLETE|COMPLETE|—|FGNC|ConfirmedGraphDeletion and upgrade tests|—
28.1|Loopback-only listening.|PARTIAL|COMPLETE|A|FGNC|AS-02 explicit loopback binding · BindingTests and live local host|—
28.2|No unintended external network exposure.|PARTIAL|COMPLETE|A|FGNC|AS-02 explicit loopback binding · BindingTests and live local host|—
28.3|No real Azure API calls.|COMPLETE|COMPLETE|—|FGNC|BindingTests, PortalTests, security.txt|—
28.4|No real Microsoft authentication.|COMPLETE|COMPLETE|—|FGNC|BindingTests, PortalTests, security.txt|—
28.5|No actual cloud provisioning.|COMPLETE|COMPLETE|—|FGNC|BindingTests, PortalTests, security.txt|—
28.6|No actual network traffic from training evaluations.|COMPLETE|COMPLETE|—|FGNC|BindingTests, PortalTests, security.txt|—
28.7|No remote runtime asset dependencies.|COMPLETE|COMPLETE|—|FGNC|BindingTests, PortalTests, security.txt|—
28.8|No unexpected telemetry.|PARTIAL|PARTIAL|C|FGNC|BindingTests, PortalTests, security.txt|No telemetry observed in monitored paths
28.9|No plaintext credential storage.|COMPLETE|COMPLETE|—|FGNC|BindingTests, PortalTests, security.txt|—
28.10|No credential logging.|PARTIAL|COMPLETE|C|FGNC|DeploymentAndCredentials and security.txt · fictional form marker absent from logs|—
28.11|Antiforgery protections.|COMPLETE|COMPLETE|—|FGNC|BindingTests, PortalTests, security.txt|—
28.12|Server-side validation.|COMPLETE|COMPLETE|—|FGNC|BindingTests, PortalTests, security.txt|—
28.13|Safe output encoding.|PARTIAL|COMPLETE|C|FGNC|guardrails · subscription, invalid and duplicate rejection, encoded tag reload, scoped activity|—
28.14|Safe database access.|PARTIAL|PARTIAL|C|FGNC|BindingTests, PortalTests, security.txt|EF and parameterized SQL reviewed selectively
28.15|Resource ownership and scope validation.|PARTIAL|PARTIAL|C|FGNC|BindingTests, PortalTests, security.txt|Scope checks sampled across dependency cases
28.16|Secure error handling.|PARTIAL|PARTIAL|C|FGNC|BindingTests, PortalTests, security.txt|Production error path sampled
28.17|Database location outside wwwroot.|COMPLETE|COMPLETE|—|FGNC|BindingTests, PortalTests, security.txt|—
28.18|Intended local-only security boundaries.|PARTIAL|PARTIAL|C|FGNC|BindingTests, PortalTests, security.txt|No isolation between OS users
