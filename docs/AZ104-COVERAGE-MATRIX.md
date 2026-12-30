# AZ-104 coverage by skill

[Microsoft Learn English guide effective April 17, 2026](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/az-104). Rows follow the 82 illustrative bullets in published order. Domain weights apply to whole domains. P numbers identify packages and L numbers identify training depth.

READY indicates a usable path supported by static handler, UI and fixture evidence. PARTIAL identifies a specific learner gap after existing behavior. MISSING means no usable path identified in the focused review. GUIDED requires a delivered exercise. DEFERRED applies to extra depth in the separate backlog. The owner verified Compute B at 484/484 in Debug and Release. Every row awaits individual runtime and portal acceptance. Source references use Pages under src/AzureScope.Web and fixtures under tests/AzureScope.Tests.

## Package 4 · Static review

**IDENTITY AND GOVERNANCE EXAM ESSENTIALS FINAL IMPLEMENTED — AWAITING OWNER VERIFICATION**

Package 4 Final · Owner baseline in /Users/silence/AzureScope-Governance-UI8amw. Restore succeeded for five projects. Debug built in 9.97 s and Release in 7.45 s with zero warnings or errors. Historical Debug passed 13/13 and full Debug passed 489/489 in 47 s. Full Release awaits owner confirmation. Four new facts give 489 + 4 = 493 expected per configuration. Static review only for this revision. Runtime, upgrade, browser and visual acceptance remain open.

Static coverage · Identity and Governance 14 READY, 1 GUIDED, 0 PARTIAL, 0 MISSING of 15. Overall 62 READY, 3 GUIDED, 0 PARTIAL, 17 MISSING of 82. Covered = 62 + 3 = 65/82 (79.3%). Licensing remains guided. Policy and locks now cover the supported management targets and dependent operations in labs 4 and 5.

|Domain|READY|GUIDED|PARTIAL|MISSING|Total|
|---|---:|---:|---:|---:|---:|
|Identity and governance|14|1|0|0|15|
|Storage|15|2|0|0|17|
|Compute|19|0|0|5|24|
|Networking|13|0|0|0|13|
|Monitoring and maintenance|1|0|0|12|13|
|Overall|62|3|0|17|82|

The [English Microsoft Learn study guide](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/az-104) lists skills effective April 17, 2026. Compute carries 20–25% of the exam. The guide assigns these bullets in order. The numbers below are local ordinals. The mapping uses concise objective descriptions.

|Compute row|Objective|Static status|Evidence|
|---|---|---|---|
|1|Interpret ARM templates or Bicep files|MISSING|P6 deployment exercises|
|2|Modify an existing ARM template|MISSING|P6 deployment exercises|
|3|Modify an existing Bicep file|MISSING|P6 deployment exercises|
|4|Deploy resources from ARM or Bicep|MISSING|P6 deployment exercises|
|5|Export a deployment as ARM or convert a template to Bicep|MISSING|P6 deployment exercises|
|6|Create a VM|READY|3A · Compute A labs|
|7|Configure VM host encryption|READY|3A · Compute A labs|
|8|Move a VM between groups, subscriptions or regions|READY|3A · lab 6 includes guided regional planning|
|9|Manage VM sizes|READY|3A · Compute A labs|
|10|Manage VM disks|READY|3A · Compute A labs|
|11|Deploy VMs to zones and availability sets|READY|3A · Compute A labs|
|12|Deploy and configure VM scale sets|READY|3A · Compute A labs|
|13|Create and administer Azure Container Registry|READY|Validate a registry and SKU, push and pull by practice role, remove tags and repositories (lab 1)|
|14|Provision a container with Azure Container Instances|READY|Deploy, redeploy and power-cycle a public or private container group (lab 2)|
|15|Provision a container with Azure Container Apps|READY|Create an app, select ingress and shift traffic between revisions (lab 3)|
|16|Size and scale containers across ACI and Container Apps|READY|Resize ACI and evaluate bounded HTTP replicas in Container Apps (labs 2–3)|
|17|Provision an App Service plan|READY|Create and share a regional OS-specific plan (lab 4)|
|18|Configure plan scaling|READY|Change tier, manual capacity and evaluate a synthetic CPU rule (lab 4)|
|19|Create an App Service|READY|Create, deploy and restart a code or container app (lab 4)|
|20|Configure App Service certificates and TLS|READY|Bind synthetic SNI TLS, enforce HTTPS and set minimum TLS (lab 6)|
|21|Map an existing custom DNS name to App Service|READY|Validate CNAME and TXT against existing simulated public DNS (lab 6)|
|22|Configure App Service backup|READY|Select a storage account, save a schedule, back up and restore a release (lab 6)|
|23|Configure App Service networking|READY|Configure inbound rules and outbound regional integration (lab 6)|
|24|Configure App Service deployment slots|READY|Deploy to staging, inspect settings and swap while retaining sticky values (lab 5)|

Readiness is a source-level assessment. Treat all 3B rows as pending functional and visual acceptance. The artifacts, releases, guided commands, DNS checks, capacity evaluations, storage restore points and navigation must be exercised before accepting this revision. Confirm that a fresh app and an app sharing a plan survive a second open. Test inbound restrictions separately from outbound VNet integration and verify that a failed slot or image action leaves saved configuration intact.

## Identity and governance (20–25%)

DirectoryTests, Entra/Users and Groups, Iam, AuthorizationPreview, GroupDetail, SubscriptionDetail, ManagementTests

[Portal paths and owner checks](AZ104-IDENTITY-GOVERNANCE-LABS.md) · English guide effective April 17, 2026. Rows 1–5 cover Entra users and groups, 6–8 access to Azure resources, and 9–15 subscriptions and governance. Ordinals are local.

|Skill|Objective|Static status|Evidence or remaining action|
|---|---|---|---|
|1|Create users and groups|READY|Reuse Entra Users and Groups|
|2|Manage user and group properties|READY|Reopen and edit both object types|
|3|Manage licenses in Microsoft Entra ID|GUIDED|Guided Microsoft 365 licensing, assignment paths, conflicts and seat limits (lab 1)|
|4|Manage external users|READY|Reuse guest invitations and redemption|
|5|Configure self-service password reset (SSPR)|READY|Select a security group, configure methods and evaluate synthetic registrations (lab 1)|
|6|Manage built-in Azure roles|READY|Inspect the existing role catalog|
|7|Assign roles at different scopes|READY|Assign at management group, subscription, group and resource (lab 3)|
|8|Interpret access assignments|READY|Compare inherited and direct grants after a move (lab 3)|
|9|Implement and manage Azure Policy|READY|Lab 4 · Compare group and resource compliance with inherited deny, exclusions and correction. GovernanceState and Governance reporting tests.|
|10|Configure resource locks|READY|Lab 5 · Reject dependent deletes and firewall cleanup atomically. Compare storage management with blob upload. Governance cascade and storage facts.|
|11|Apply and manage tags on resources|READY|Edit and filter subscription, group and resource tags (lab 5)|
|12|Manage resource groups|READY|Create a resource group and resolve dependencies|
|13|Manage subscriptions|READY|Inspect enabled subscriptions, manage IAM and change parent (lab 2)|
|14|Manage costs by using alerts, budgets, and Azure Advisor recommendations|READY|Compare actual and forecast alerts with synthetic spend and act on a cost finding (lab 6)|
|15|Configure management groups|READY|Create, move, assign and remove empty groups (lab 2)|

## Storage (15–20%)

Shared/_StorageNetwork, _StorageSecurity, _Storage, _StorageBrowser, _StoragePolicies, StorageNetworkClosureTests, StorageDataTests, StorageHistoryTests, StorageReplicationTests

|Skill|Status|Package / level|Practice outcome or remaining work|
|---|---|---|---|
|1|READY|P1 L1|Restrict a firewall to a subnet and compare access|
|2|READY|P1 L1|Issue a scoped SAS and test expiry|
|3|READY|P1 L1|Link a service SAS to a stored policy and revoke it|
|4|READY|P1 L1|Rotate two account keys with a client cutover|
|5|READY|P1 L1|Save the practice identity source and compare a share role with directory rights|
|6|READY|P1 L1|Create an account and edit configuration|
|7|READY|P1 L2|Choose redundancy and inspect secondary state|
|8|READY|P1 L2|Connect eligible containers and deliver a change|
|9|GUIDED|P1 L3|Diagnose missing identity and Key Vault permissions|
|10|GUIDED|P1 L3|Browse with Storage Explorer and predict AzCopy transfer results|
|11|READY|P1 L1|Create a share and check its quota|
|12|READY|P1 L1|Create a container and upload a blob|
|13|READY|P1 L1|Change tier and inspect availability|
|14|READY|P1 L1|Delete and recover a blob and container|
|15|READY|P1 L1|Restore a share snapshot and recover a deleted share|
|16|READY|P1 L2|Apply a filtered lifecycle rule and inspect candidates|
|17|READY|P1 L1|Enable versioning and recover an earlier revision|


P1 static assessment includes StoragePracticeModel, _StoragePractice and StoragePracticeTests. 15 READY and 2 GUIDED. Owner acceptance pending.

## Compute (20–25%)

CreateCompute, HostingService, HostingSites, Shared/_Hosting, Shared/_HostingSite, Shared/_Compute, Shared/_ScaleSet, ComputeService, ComputeEssentials, ComputeTests, EnforcementTests, PortalTests

|Skill|Status|Package / level|Practice outcome or remaining work|
|---|---|---|---|
|1|MISSING|P6 L3|Interpret ARM templates or Bicep files · Interpret ARM or Bicep dependencies and predict deployment order|
|2|MISSING|P6 L3|Modify an existing ARM template · Edit ARM parameters and validate output|
|3|MISSING|P6 L3|Modify an existing Bicep file · Edit Bicep resource references|
|4|MISSING|P6 L3|Deploy resources from ARM or Bicep · Deploy a sample and inspect resulting resources|
|5|MISSING|P6 L3|Export a deployment as ARM or convert a template to Bicep · Export a deployment as ARM or convert an existing ARM template to Bicep|
|6|READY|P3A L1|Create a VM · Deploy Windows and Linux images with simulated authentication and a primary NIC, power-cycle and retain dependencies (labs 1–2)|
|7|READY|P3A L1|Configure VM host encryption · Choose an eligible SKU and configure encryption at host on creation or after deallocation (lab 7)|
|8|READY|P3A L1|Move a VM between groups, subscriptions or regions · Move a standalone VM graph between groups and subscriptions and rehearse a regional relocation (lab 6)|
|9|READY|P3A L1|Manage VM sizes · Resize with attachment, acceleration, temporary disk and host encryption checks (lab 2)|
|10|READY|P3A L1|Manage VM disks · Manage LUNs, caches, expansion, snapshots, restoration and OS disk exchange (lab 3)|
|11|READY|P3A L1|Deploy VMs to zones and availability sets · Deploy in a set or supported zone, check member and disk placement, and reason about failures (lab 4)|
|12|READY|P3A L2|Deploy and configure VM scale sets · Deploy a scale set, connect a pool, inspect instance ownership and evaluate bounded scaling (lab 5)|
|13|READY|P3B L2|Create and administer Azure Container Registry · Validate a registry and SKU, push and pull by practice role, remove tags and repositories (lab 1)|
|14|READY|P3B L2|Provision a container with Azure Container Instances · Deploy, redeploy and power-cycle a public or private container group (lab 2)|
|15|READY|P3B L2|Provision a container with Azure Container Apps · Create an app, select ingress and shift traffic between revisions (lab 3)|
|16|READY|P3B L2|Size and scale containers across ACI and Container Apps · Resize ACI and evaluate bounded HTTP replicas in Container Apps (labs 2–3)|
|17|READY|P3B L2|Provision an App Service plan · Create and share a regional OS-specific plan (lab 4)|
|18|READY|P3B L2|Configure plan scaling · Change tier, manual capacity and evaluate a synthetic CPU rule (lab 4)|
|19|READY|P3B L2|Create an App Service · Create, deploy and restart a code or container app (lab 4)|
|20|READY|P3B L2|Configure App Service certificates and TLS · Bind synthetic SNI TLS, enforce HTTPS and set minimum TLS (lab 6)|
|21|READY|P3B L2|Map an existing custom DNS name to App Service · Validate CNAME and TXT against existing simulated public DNS (lab 6)|
|22|READY|P3B L2|Configure App Service backup · Select a storage account, save a schedule, back up and restore a release (lab 6)|
|23|READY|P3B L2|Configure App Service networking · Configure inbound rules and outbound regional integration (lab 6)|
|24|READY|P3B L2|Configure App Service deployment slots · Deploy to staging, inspect settings and swap while retaining sticky values (lab 5)|

[Compute A labs](AZ104-COMPUTE-LABS-A.md) and [Compute B labs](AZ104-COMPUTE-LABS-B.md) · 19 READY, 5 MISSING. Rows 1–5 await P6. Rows 6–12 retain the HF3 classification. Regional relocation uses guided planning alongside group and subscription moves. Rows 13–24 have static portal and service paths. Training Operator administers them. All twelve require individual owner execution and visual review.

## Networking (15–20%)

CreateNetwork, Shared/_NetworkEditor, Traffic, NetworkTests, ComputeTests, StorageNetworkClosureTests

|Skill|Status|Package / level|Practice outcome or remaining work|
|---|---|---|---|
|1|READY|P2 L1|Create a VNet, size subnets and reject overlaps|
|2|READY|P2 L1|Set up direct peering and diagnose nontransitive paths|
|3|READY|P2 L1|Associate, inspect and detach a public IP|
|4|READY|P2A L1|Associate a route table, edit prefixes and check the selected next hop|
|5|READY|P2B L5|Isolate missing links, incorrect addresses, approval, peering, routes and NSG faults|
|6|READY|P2A L1|Group VM interfaces and apply source and destination ASG rules|
|7|READY|P2A L1|Inspect NIC and subnet NSGs and find the matching priority|
|8|READY|P2A L1|Deploy dedicated public Bastion and verify a private SSH or RDP path|
|9|READY|P2 L1|Enable the Storage service endpoint and authorize its subnet|
|10|READY|P2B L1|Configure Blob and File endpoints, manage DNS groups, approve and check private paths|
|11|READY|P2B L2|Resolve A, AAAA and CNAME, link VNets and compare public and private answers|
|12|READY|P2B L3|Configure public and internal frontends, pools, probes, rules and inbound NAT|
|13|READY|P2B L5|Distinguish VM, application, probe and client failures and repair access|


[Package 2B labs](AZ104-NETWORKING-LABS-B.md) · All 13 READY. Owner verified HF1 at 463/463 in both configurations. Visual and existing learner upgrade acceptance are pending.

## Monitoring and maintenance (10–15%)

ActivityLog, Traffic, StorageContinuity and part-05-03 deferred VM tabs provide adjacent examples. Dedicated monitoring and vault workflows lack evidence

|Skill|Status|Package / level|Practice outcome or remaining work|
|---|---|---|---|
|1|MISSING|P5 L2|Interpret CPU metrics by aggregation and time range|
|2|MISSING|P5 L2|Route diagnostic categories to a workspace|
|3|MISSING|P5 L3|Filter and summarize sample logs with KQL|
|4|MISSING|P5 L2|Link an alert to an action group and suppress a notification|
|5|MISSING|P5 L2|Enable and interpret VM storage and network Insights|
|6|READY|P5 L2|Use Network Watcher and save, run and repeat a simulated Connection Monitor test after repairs. See B lab 6.|
|7|MISSING|P5 L2|Create a Recovery Services vault and choose workload|
|8|MISSING|P5 L2|Create a Backup vault and choose data source|
|9|MISSING|P5 L2|Set schedule and retention on a backup policy|
|10|MISSING|P5 L2|Back up a workload and restore a recovery point|
|11|MISSING|P5 L2|Configure Site Recovery replication|
|12|MISSING|P5 L2|Run a secondary region test failover and inspect state|
|13|MISSING|P5 L2|Interpret a backup report and configure failure alerts|
