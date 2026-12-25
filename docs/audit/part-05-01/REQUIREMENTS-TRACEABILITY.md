# Acceptance ledger
Reconstructed from Part 5.1 minimum bullets. Original chats unavailable. IDs use section and bullet order. Sections 12.33–41 are entry routes. Section 25 exercises these same criteria and is scored once. Audit procedures are evidence, not extra product credit. Scope exclusions such as cross-subscription peering and guest execution fall outside the enumerated baseline. PARTIAL includes limited test coverage where only part of a compound behavior was demonstrated. UNVERIFIED carries no credit.

Each row inherits its evidence family below. Paths relative to src/AzureScope.* and tests. See build.txt for test cases, browser.txt for routes, finalrun and database evidence for persisted outcomes. For unverified rows these are investigation pointers only.

* F — sln, csproj, Web/Program.cs, Infrastructure/AppDbContext.cs, FoundationTests, startup and build.
* S — Web/Portal/ServiceCatalog.cs, Pages/Index, Shared/_Layout, Service, wwwroot/js/portal.js and preferences.js, localStorage, PortalTests, portal-smoke and service-navigation, inventory and screenshots.
* G — Core/Management/Models.cs, Infrastructure/ManagementStore, Simulation/Management, Pages/CreateGroup and GroupDetail, ManagementTests, journey and finalrun.
* N — Core/Network.cs, Infrastructure/NetworkStore, Simulation/Networks and Policy, Pages/CreateNetwork, Shared/_Network and _NetworkEditor, Traffic, NetworkTests, networking.mjs, journey and finalrun.
* C — Core/Compute.cs, Infrastructure/ComputeStore, Simulation/ComputeService, ComputeCatalog and VmTraffic, Pages/CreateCompute and Shared/_Compute, ComputeTests, compute.mjs, journey and finalrun.
* All UI rows inherit S. G/N/C share AppDbContext and migrations. Cross-layer rows use all three. See AZURE-FIDELITY-AUDIT for limits of external validation.

ID|Requirement|Evidence|Status
---|---|---|---
7.1|AzureScope.sln exists and is valid.|F|COMPLETE
7.2|AzureScope.Web exists.|F|COMPLETE
7.3|AzureScope.Core exists.|F|COMPLETE
7.4|AzureScope.Infrastructure exists.|F|COMPLETE
7.5|AzureScope.Simulation exists.|F|COMPLETE
7.6|AzureScope.Tests exists.|F|COMPLETE
7.7|All five projects participate in Debug builds.|F|COMPLETE
7.8|All five projects participate in Release builds.|F|COMPLETE
7.9|Project references follow the documented architecture.|F|COMPLETE
7.10|Core does not unnecessarily depend on Web or Infrastructure.|F|COMPLETE
7.11|Dependency injection is correctly configured.|F|COMPLETE
7.12|SQLite persistence is operational.|F|COMPLETE
7.13|Stable database path resolution is implemented.|F|COMPLETE
7.14|Database files are outside wwwroot.|F|COMPLETE
7.15|EF Core migrations are correctly registered.|F|COMPLETE
7.16|Application startup works from the documented command.|F|PARTIAL
7.17|Existing data is preserved.|F|COMPLETE
7.18|Loopback-only operation is enforced.|F|PARTIAL
7.19|English UI is maintained.|F|PARTIAL
7.20|No real Azure connection is required.|F|COMPLETE
8.1|Correct solution configuration mappings.|F|COMPLETE
8.2|Debug builds compile all five projects.|F|COMPLETE
8.3|Release builds compile all five projects.|F|COMPLETE
8.4|No falsely successful empty builds.|F|COMPLETE
8.5|NuGet dependency compatibility.|F|COMPLETE
8.6|Known vulnerability audit results.|F|COMPLETE
8.7|No unresolved compilation warnings.|F|COMPLETE
8.8|No unresolved compilation errors.|F|COMPLETE
8.9|Correct SDK compatibility.|F|COMPLETE
8.10|Correct test discovery.|F|COMPLETE
9.1|Azure Portal-style global header.|S|COMPLETE
9.2|Global search.|S|COMPLETE
9.3|Search suggestions.|S|COMPLETE
9.4|Service name search.|S|COMPLETE
9.5|Service alias search.|S|COMPLETE
9.6|Resource name search.|S|COMPLETE
9.7|Home.|S|COMPLETE
9.8|Dashboard.|S|UNVERIFIED
9.9|All services.|S|COMPLETE
9.10|Create a resource.|S|COMPLETE
9.11|Marketplace-style navigation.|S|COMPLETE
9.12|Left navigation.|S|COMPLETE
9.13|Favorites.|S|COMPLETE
9.14|Favorite persistence.|S|COMPLETE
9.15|Recent resources.|S|COMPLETE
9.16|Favorite resources.|S|COMPLETE
9.17|Navigation menu preferences.|S|UNVERIFIED
9.18|Docked menu.|S|COMPLETE
9.19|Flyout menu.|S|COMPLETE
9.20|Theme selection.|S|COMPLETE
9.21|Light theme.|S|COMPLETE
9.22|Dark theme.|S|COMPLETE
9.23|Notification center.|S|COMPLETE
9.24|Settings.|S|COMPLETE
9.25|Help controls.|S|UNVERIFIED
9.26|Fictional account display.|S|COMPLETE
9.27|Cloud Shell placeholder behavior.|S|COMPLETE
9.28|Shared resource lists.|S|COMPLETE
9.29|Shared resource blades.|S|COMPLETE
9.30|Breadcrumb navigation.|S|UNVERIFIED
10.1|Subscription listing.|G|COMPLETE
10.2|Subscription details.|G|COMPLETE
10.3|Resource group listing.|G|COMPLETE
10.4|Resource group creation.|G|COMPLETE
10.5|Create resource group wizard.|G|COMPLETE
10.6|Subscription selection.|G|PARTIAL
10.7|Region selection.|G|COMPLETE
10.8|Resource group naming validation.|G|PARTIAL
10.9|Duplicate name validation.|G|PARTIAL
10.10|Resource group Overview.|G|COMPLETE
10.11|Resource group resource list.|G|COMPLETE
10.12|Resource group deletion.|G|BROKEN
10.13|Deletion confirmation.|G|COMPLETE
10.14|Resource dependency handling.|G|BROKEN
10.15|ARM resource identifier generation.|G|COMPLETE
10.16|Resource hierarchy.|G|COMPLETE
10.17|All resources integration.|G|COMPLETE
10.18|Tags.|G|PARTIAL
10.19|Activity Log.|G|PARTIAL
10.20|Deployment history.|G|COMPLETE
10.21|Resource search.|G|COMPLETE
10.22|Recent resources.|G|COMPLETE
10.23|Resource favorites.|G|COMPLETE
10.24|Persistence after application restart.|G|COMPLETE
10.25|Transaction rollback where required.|G|COMPLETE
10.26|Concurrency protection.|G|COMPLETE
11.1|Azure-blue header.|S|COMPLETE
11.2|Approximately 40px desktop header where appropriate.|S|COMPLETE
11.3|Reference-based navigation width.|S|PARTIAL
11.4|Compact menu rows.|S|PARTIAL
11.5|Service-specific colored icons.|S|COMPLETE
11.6|Centralized icon mapping.|S|COMPLETE
11.7|Recognizable Azure-style service presentation.|S|PARTIAL
11.8|Compact typography.|S|PARTIAL
11.9|Azure-style tables.|S|PARTIAL
11.10|Azure-style command bars.|S|PARTIAL
11.11|Azure-style resource blades.|S|PARTIAL
11.12|Azure-style creation wizards.|S|PARTIAL
11.13|Correct Home layout.|S|PARTIAL
11.14|Azure services section.|S|COMPLETE
11.15|Resources section.|S|COMPLETE
11.16|Navigate section.|S|COMPLETE
11.17|Tools section.|S|COMPLETE
11.18|Home shortcut ordering.|S|PARTIAL
11.19|Recent and Favorite tabs.|S|COMPLETE
11.20|Marketplace-style Create a resource page.|S|PARTIAL
11.21|Native-style validation messages.|S|PARTIAL
11.22|Correct separation of portal design families.|S|COMPLETE
12.1|Virtual networks service registration.|N|COMPLETE
12.2|Virtual networks list page.|N|COMPLETE
12.3|Create virtual network wizard.|N|COMPLETE
12.4|Basics tab.|N|COMPLETE
12.5|Security tab representation.|N|COMPLETE
12.6|IP addresses tab.|N|COMPLETE
12.7|Tags.|N|COMPLETE
12.8|Review + create.|N|COMPLETE
12.9|Existing subscription selection.|N|PARTIAL
12.10|Existing resource group selection.|N|COMPLETE
12.11|Virtual network name validation.|N|PARTIAL
12.12|Region selection.|N|COMPLETE
12.13|Multiple IPv4 address spaces.|N|COMPLETE
12.14|Address space creation.|N|COMPLETE
12.15|Address space modification.|N|PARTIAL
12.16|Address space deletion.|N|UNVERIFIED
12.17|CIDR calculations.|N|COMPLETE
12.18|Address overlap detection.|N|COMPLETE
12.19|Address range containment.|N|COMPLETE
12.20|Virtual network Overview.|N|COMPLETE
12.21|Virtual network Properties.|N|COMPLETE
12.22|Virtual network Address space page.|N|COMPLETE
12.23|Virtual network Subnets page.|N|COMPLETE
12.24|Virtual network Peerings page.|N|COMPLETE
12.25|Activity Log integration.|N|COMPLETE
12.26|Resource deletion.|N|COMPLETE
12.27|Dependency validation.|N|PARTIAL
12.28|Resource search.|N|COMPLETE
12.29|Recent resources.|N|COMPLETE
12.30|Favorites.|N|COMPLETE
12.31|All resources integration.|N|COMPLETE
12.32|Resource group integration.|N|COMPLETE
12.33|Sidebar.|N|COMPLETE
12.34|Home shortcuts.|N|COMPLETE
12.35|All services.|N|COMPLETE
12.36|Global search.|N|COMPLETE
12.37|Create a resource.|N|COMPLETE
12.38|Resource group resource rows.|N|COMPLETE
12.39|All resources.|N|COMPLETE
12.40|Recent resources.|N|COMPLETE
12.41|Favorites.|N|COMPLETE
13.1|Subnet creation.|N|COMPLETE
13.2|Subnet editing.|N|UNVERIFIED
13.3|Subnet deletion.|N|UNVERIFIED
13.4|Subnet address validation.|N|COMPLETE
13.5|Parent VNet address containment.|N|COMPLETE
13.6|Overlap rejection.|N|COMPLETE
13.7|Invalid prefix rejection.|N|COMPLETE
13.8|Azure-reserved IPv4 addresses.|N|COMPLETE
13.9|Correct usable-address calculations.|N|COMPLETE
13.10|NSG association.|N|COMPLETE
13.11|NSG disassociation.|N|COMPLETE
13.12|Dependency-aware deletion.|N|PARTIAL
13.13|Persisted subnet configuration.|N|COMPLETE
13.14|Subnet display within the parent VNet.|N|COMPLETE
14.1|NSG service registration.|N|COMPLETE
14.2|NSG list page.|N|COMPLETE
14.3|NSG creation wizard.|N|COMPLETE
14.4|NSG Overview.|N|COMPLETE
14.5|Inbound security rules.|N|COMPLETE
14.6|Outbound security rules.|N|COMPLETE
14.7|Six default security rules.|N|COMPLETE
14.8|Default rule immutability.|N|COMPLETE
14.9|Custom rule creation.|N|COMPLETE
14.10|Custom rule modification.|N|COMPLETE
14.11|Custom rule deletion.|N|COMPLETE
14.12|Priority requirements.|N|COMPLETE
14.13|Duplicate priority rejection.|N|COMPLETE
14.14|Port validation.|N|PARTIAL
14.15|Protocol validation.|N|PARTIAL
14.16|IPv4 and CIDR matching.|N|PARTIAL
14.17|Supported service tags.|N|PARTIAL
14.18|First-match priority evaluation.|N|COMPLETE
14.19|Stateful response behavior.|N|COMPLETE
14.20|Subnet association.|N|COMPLETE
14.21|Subnet disassociation.|N|COMPLETE
14.22|Associated subnet listing.|N|COMPLETE
14.23|Associated NIC listing where implemented.|N|PARTIAL
14.24|Dependency-aware NSG deletion.|N|COMPLETE
14.25|Activity Log.|N|UNVERIFIED
14.26|Resource search.|N|COMPLETE
14.27|Resource group integration.|N|COMPLETE
15.1|Peerings page.|N|COMPLETE
15.2|Add peering workflow.|N|COMPLETE
15.3|Local peering link.|N|COMPLETE
15.4|Remote peering link.|N|COMPLETE
15.5|Directional peering relationships.|N|COMPLETE
15.6|Same-region peering.|N|COMPLETE
15.7|Supported global peering.|N|UNVERIFIED
15.8|Overlapping address rejection.|N|COMPLETE
15.9|Self-peering rejection.|N|UNVERIFIED
15.10|Duplicate peering rejection.|N|COMPLETE
15.11|Peering lifecycle.|N|COMPLETE
15.12|Peering deletion.|N|COMPLETE
15.13|Supported connectivity settings.|N|PARTIAL
15.14|Non-transitive connectivity.|N|COMPLETE
15.15|Address space dependency validation.|N|PARTIAL
15.16|Activity Log integration.|N|UNVERIFIED
15.17|Persistence after restart.|N|COMPLETE
16.1|Source address selection.|N|COMPLETE
16.2|Destination address selection.|N|COMPLETE
16.3|Source subnet.|N|COMPLETE
16.4|Destination subnet.|N|COMPLETE
16.5|Protocol selection.|N|UNVERIFIED
16.6|Port selection.|N|COMPLETE
16.7|Same-subnet evaluation.|N|PARTIAL
16.8|Cross-subnet evaluation.|N|COMPLETE
16.9|Directly peered VNet evaluation.|N|PARTIAL
16.10|Non-transitive peering evaluation.|N|COMPLETE
16.11|Outbound NSG processing.|N|COMPLETE
16.12|Inbound NSG processing.|N|COMPLETE
16.13|Stateful response evaluation.|N|COMPLETE
16.14|Matched rule identification.|N|COMPLETE
16.15|Allowed outcome.|N|COMPLETE
16.16|Denied outcome.|N|COMPLETE
16.17|Unreachable outcome.|N|PARTIAL
16.18|Indeterminate outcome.|N|PARTIAL
16.19|Supported simulation limitations.|N|PARTIAL
18.1|Virtual machines service registration.|C|COMPLETE
18.2|Virtual machines list.|C|COMPLETE
18.3|Create virtual machine wizard.|C|COMPLETE
18.4|Basics.|C|COMPLETE
18.5|Disks.|C|COMPLETE
18.6|Networking.|C|COMPLETE
18.7|Management.|C|PARTIAL
18.8|Monitoring.|C|PARTIAL
18.9|Advanced.|C|PARTIAL
18.10|Tags.|C|COMPLETE
18.11|Review + create.|C|COMPLETE
18.12|Windows image selection.|C|COMPLETE
18.13|Linux image selection.|C|COMPLETE
18.14|VM size selection.|C|COMPLETE
18.15|vCPU and memory specifications.|C|PARTIAL
18.16|Image and size compatibility.|C|PARTIAL
18.17|Administrator account configuration.|C|PARTIAL
18.18|Training-only credential handling.|C|COMPLETE
18.19|Public inbound port options.|C|COMPLETE
18.20|VM creation.|C|COMPLETE
18.21|VM Overview.|C|COMPLETE
18.22|VM Properties.|C|UNVERIFIED
18.23|VM Networking.|C|COMPLETE
18.24|VM Disks.|C|COMPLETE
18.25|VM Size.|C|COMPLETE
18.26|VM Start.|C|COMPLETE
18.27|VM Stop.|C|COMPLETE
18.28|VM Deallocation.|C|COMPLETE
18.29|VM Restart.|C|COMPLETE
18.30|VM Resize.|C|COMPLETE
18.31|VM Delete.|C|COMPLETE
18.32|Power state persistence.|C|COMPLETE
18.33|Provisioning state.|C|PARTIAL
18.34|Billing concept explanations.|C|PARTIAL
18.35|Resource group integration.|C|COMPLETE
18.36|Activity Log integration.|C|COMPLETE
18.37|Deployment history.|C|COMPLETE
19.1|Disks service registration.|C|COMPLETE
19.2|Managed disks list.|C|COMPLETE
19.3|Managed disk creation.|C|COMPLETE
19.4|OS disk management.|C|PARTIAL
19.5|Data disk management.|C|COMPLETE
19.6|Supported disk types.|C|PARTIAL
19.7|Disk size validation.|C|PARTIAL
19.8|Disk attachment.|C|COMPLETE
19.9|Disk detachment.|C|COMPLETE
19.10|LUN allocation.|C|COMPLETE
19.11|Duplicate LUN rejection.|C|PARTIAL
19.12|Disk expansion.|C|COMPLETE
19.13|Disk shrink rejection.|C|PARTIAL
19.14|VM disk limit validation.|C|PARTIAL
19.15|Attached disk deletion protection.|C|COMPLETE
19.16|Disk retention after VM deletion.|C|PARTIAL
19.17|Resource dependencies.|C|COMPLETE
19.18|Persistence.|C|COMPLETE
19.19|Activity Log.|C|UNVERIFIED
20.1|Network interfaces service registration.|C|COMPLETE
20.2|Network interfaces list.|C|COMPLETE
20.3|Standalone NIC creation.|C|COMPLETE
20.4|NIC configuration.|C|COMPLETE
20.5|Virtual network association.|C|COMPLETE
20.6|Subnet association.|C|COMPLETE
20.7|Dynamic private IP allocation.|C|COMPLETE
20.8|Static private IP allocation.|C|COMPLETE
20.9|Reserved IP rejection.|C|PARTIAL
20.10|Duplicate IP rejection.|C|COMPLETE
20.11|Subnet exhaustion handling.|C|COMPLETE
20.12|Correct subnet available-address counts.|C|COMPLETE
20.13|NIC NSG association.|C|COMPLETE
20.14|NIC NSG disassociation.|C|UNVERIFIED
20.15|NIC VM attachment.|C|COMPLETE
20.16|NIC VM detachment.|C|COMPLETE
20.17|Primary NIC protection.|C|PARTIAL
20.18|Supported multiple NIC behavior.|C|COMPLETE
20.19|NIC deletion protection.|C|PARTIAL
20.20|Private IP retention after VM deallocation.|C|PARTIAL
20.21|Resource group integration.|C|COMPLETE
21.1|Public IP addresses service registration.|C|COMPLETE
21.2|Public IP list.|C|COMPLETE
21.3|Public IP creation.|C|COMPLETE
21.4|Supported Standard SKU representation.|C|COMPLETE
21.5|Static allocation.|C|COMPLETE
21.6|Documentation-only simulated IP ranges.|C|COMPLETE
21.7|Unique simulated public IP allocation.|C|PARTIAL
21.8|Public IP association.|C|COMPLETE
21.9|Public IP disassociation.|C|UNVERIFIED
21.10|Public IP retention.|C|PARTIAL
21.11|Public IP deletion protection.|C|PARTIAL
21.12|Resource dependencies.|C|COMPLETE
22.1|Availability Sets service registration.|C|COMPLETE
22.2|Availability Set creation.|C|COMPLETE
22.3|Update domain configuration.|C|PARTIAL
22.4|Fault domain configuration.|C|PARTIAL
22.5|VM membership.|C|COMPLETE
22.6|Membership restrictions.|C|PARTIAL
22.7|Deletion protection.|C|PARTIAL
22.8|Availability Zone selection.|C|PARTIAL
22.9|Zone compatibility.|C|PARTIAL
22.10|Disk zone compatibility.|C|PARTIAL
22.11|Public IP zone compatibility.|C|PARTIAL
22.12|Availability Set and Zone restrictions.|C|PARTIAL
23.1|NIC-level NSG integration.|FGNC|COMPLETE
23.2|Subnet-level NSG integration.|FGNC|COMPLETE
23.3|Effective security rules.|FGNC|COMPLETE
23.4|Supported NSG processing order.|FGNC|PARTIAL
23.5|Combined outbound evaluation.|FGNC|PARTIAL
23.6|Combined inbound evaluation.|FGNC|PARTIAL
23.7|VM endpoint selection.|FGNC|COMPLETE
23.8|VM-to-VM logical traffic evaluation.|FGNC|COMPLETE
23.9|VM power state consideration.|FGNC|COMPLETE
23.10|Cross-subnet VM connectivity.|FGNC|PARTIAL
23.11|Peered VNet VM connectivity.|FGNC|PARTIAL
23.12|Non-transitive routing restrictions.|FGNC|COMPLETE
23.13|Stateful response logic.|FGNC|COMPLETE
23.14|Explicit unsupported conditions.|FGNC|PARTIAL
27.1|Complete migration history.|FGNC|COMPLETE
27.2|Existing database schema expectations.|FGNC|PARTIAL
27.3|Pending migrations.|FGNC|PARTIAL
27.4|Clean database initialization.|FGNC|COMPLETE
27.5|Upgrade from representative previous schemas.|FGNC|COMPLETE
27.6|Foreign-key integrity.|FGNC|COMPLETE
27.7|SQLite integrity check.|FGNC|COMPLETE
27.8|Resource relationships.|FGNC|COMPLETE
27.9|Duplicate resource prevention.|FGNC|COMPLETE
27.10|Orphaned resource prevention.|FGNC|PARTIAL
27.11|Transaction rollback.|FGNC|COMPLETE
27.12|Persistence after restart.|FGNC|COMPLETE
27.13|Concurrency protection.|FGNC|COMPLETE
28.1|Loopback-only listening.|FGNC|PARTIAL
28.2|No unintended external network exposure.|FGNC|PARTIAL
28.3|No real Azure API calls.|FGNC|COMPLETE
28.4|No real Microsoft authentication.|FGNC|COMPLETE
28.5|No actual cloud provisioning.|FGNC|COMPLETE
28.6|No actual network traffic from training evaluations.|FGNC|COMPLETE
28.7|No remote runtime asset dependencies.|FGNC|COMPLETE
28.8|No unexpected telemetry.|FGNC|PARTIAL
28.9|No plaintext credential storage.|FGNC|COMPLETE
28.10|No credential logging.|FGNC|PARTIAL
28.11|Antiforgery protections.|FGNC|COMPLETE
28.12|Server-side validation.|FGNC|COMPLETE
28.13|Safe output encoding.|FGNC|PARTIAL
28.14|Safe database access.|FGNC|PARTIAL
28.15|Resource ownership and scope validation.|FGNC|PARTIAL
28.16|Secure error handling.|FGNC|PARTIAL
28.17|Database location outside wwwroot.|FGNC|COMPLETE
28.18|Intended local-only security boundaries.|FGNC|PARTIAL
