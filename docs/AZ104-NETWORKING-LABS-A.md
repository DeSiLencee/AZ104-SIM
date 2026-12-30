# Networking Exam Essentials A

Owner baseline /Users/silence/AzureScope-StorageEssentials-PQS0ry restored five projects. Both configurations built cleanly and passed 449/449 with no skips. Automated Storage acceptance stands. Its browser acceptance remains pending. This handoff is based on static review. Five authored cases give an expected 454 per configuration.

## HF2 awaiting owner verification

HF1 restored all five projects and built Debug cleanly. Debug tests passed 453/454 with zero skips. Release was unreached. Static review traced the first failure in AllServicesLinksToEveryRegisteredDestination to /services/route-tables. The test assumed Planned always renders a placeholder. Training Operator redirects Route tables to /network-watcher#routes, Bastion to /network-watcher#host and Network Watcher to /network-watcher. Other identities retain Planned landings.

HF2 checks each exact redirect and follows the catalog link to check the Network Watcher heading and service control. All catalog links and existing fallback checks remain covered. Test and documentation only. No migration changes. Last verified baseline 449. Run the owner commands in a fresh isolated HF2 copy and require 454/454 with zero skips in both configurations.

## HF1 owner verification

Owner copy `/Users/silence/AzureScope-NetworkingA-vaCpNk` restored five projects. Debug stopped with zero warnings and one error.

```text
src/AzureScope.Infrastructure/NetworkPracticeStore.cs(3,18): error CS0234: The type or namespace name 'Simulation' does not exist in the namespace 'AzureScope'.
```

Tests and Release were unreached. HF1 removed the unused `using AzureScope.Simulation.Networking;`. Core.Networking supplies NetworkError. The Web callers NetworkWatcher and Traffic supply EffectiveRoute to generic Read<T>. Infrastructure and Simulation each reference Core. The migration and regression inventory are unchanged. Verified baseline 449, expected 454. Static review only. Repeat the owner commands below from a fresh copy including HF1.

## Entry and lab preparation

Use Training Operator. Search for Network Watcher, Route tables or Bastion. The VNet, NSG, VM and NIC resource pages also link to Network Watcher. Use the simulator's local training subscription and an enabled group. Set up a VNet 10.0.0.0/16, Web subnet 10.0.1.0/24 and App subnet 10.0.2.0/24. Attach a running VM to each subnet. Record both private IPs. Use standard resource editors for subnet and NIC NSG assignments. The exercise records live in a separate dependency-checked table. Manage ASG-specific rules in Network Watcher. The ordinary NSG editor lists native simulator rules.

### 1 · Application security groups

Create WebGroup and AppGroup on that VNet. Add the corresponding NIC IP configurations. Try adding a NIC from a second VNet and expect rejection. Associate an NSG with App subnet. Add inbound TCP 443 from WebGroup to AppGroup at 110. Add an inbound Any-to-Any deny at 120 in the ordinary NSG editor. Use Web as local NIC, local port 50000, remote port 443 and App as target. Connection troubleshoot should allow. Change to 80 and expect the 120 deny. Detach Web membership and test 443 again. Restore membership. Rename a group and check matching by identity.

### 2 · Effective security rules

Attach a second NSG to the App NIC. Deny inbound TCP 443 at priority 300. Select App as local NIC, inbound TCP, local 443 and remote Web IP port 50000. IP flow verify should show the subnet allow then the NIC deny. Check effective rules for the default entries. Remove the NIC deny and retry. Switch to outbound with the ports reversed and check evaluation order. Use Evaluate traffic for the established reply. A fresh reverse connection requires its own evaluation.

### 3 · User-defined routes

Create edge, inspect gateway propagation and associate the Web subnet. Add 10.0.2.0/24 to None. Inspect Web effective routes and use App private IP in Next hop. Expect a user discard. Add a /32 for that IP via a virtual appliance at 10.0.1.10. The longer prefix wins. Replace that hop with None. Delete both routes and verify the system VNet hop. Try 8.8.8.8 for the Internet default. Check a directly accessible peer prefix if available. Detach the association before deleting the table.

### 4 · Bastion

Create AzureBastionSubnet 10.0.3.0/26 using VNet Subnets. Try /27 to see validation. Create a free Standard static public IP in the same subscription and region. Choose Standard in Bastions and supply the dedicated subnet and public IP. Select the host, local App NIC and remote TCP 22 for SSH or 3389 for RDP. A subnet deny from lab 1 should block the host. Add a higher-precedence allow from 10.0.3.0/26 for the chosen service and retry. Stop App and compare. The target uses its private IP. The host example assumes a public deployment. Developer and private-only Premium have different deployment requirements.

### 5 · Troubleshooting

Restore the running state and HTTPS allow. Recreate the Web discard from lab 3. On Web verify outbound TCP to App with local 50000 and remote 443. Expect a security allow. Check Next hop, effective routes and effective rules. Connection troubleshoot should identify the discard. Delete it and retry. Check both directions for custom routes and both endpoint policies. An allowed result still requires an actual listener, credentials and guest firewall compatibility in Azure.

## Scope and static review

The simulator uses existing address validation, inventory, VNet peering, compute state, NSG rules, topology and stateful reverse flow. Training Operator owns the practice configuration. Preview identities are denied at the handler. The practice records use local GUIDs with VNet ownership and one modeled NIC IP configuration. ASG and table names are scoped to the selected VNet. Direct IPv4 peering and system routes cover these examples. A selected gateway or appliance gives configuration feedback only. Gateway propagation is a saved preference. No BGP updates, packet capture, guest software, live transport, credential exchange or latency measurement. Azure service tag expansion and public egress are simplified.

The additive NetworkPractice migration adds an empty table for persistent membership, rules, host reservations, routes and associations. Foreign keys restrict removal of referenced resources. Remove dependent exercise rows before deleting infrastructure. Public IP triggers protect host reservations and a subnet trigger preserves deployed host capacity. Retain the existing upgrade opt-in. Use a fresh isolated source checkout and disposable test databases. No learner database was opened for this review.

Production under src/AzureScope.* includes Simulation/{NetworkExam,Networks,ComputeService,Policy}.cs, Infrastructure/NetworkPracticeStore.cs and Migrations/*NetworkPractice.cs, Web/Pages/{NetworkWatcher,Traffic}.cshtml and code-behind, Service.cshtml and code-behind, Shared/_Compute.cshtml and Shared/_Network.cshtml. Tests under tests/AzureScope.Tests include NetworkTests.cs (group selectors and priorities, route precedence, reserved capacity, association reopen and dependency removal), EnforcementTests.cs (identity denial) and ManagementTests.cs (existing migration sequence assertions). Static review checked route names, POST fields, evaluation order, FK ownership, migration ordering and expected fixture names. Compilation and execution await owner review.

## Owner commands

Run from the isolated solution root. The focused groups overlap.

```sh
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore -m:1
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~PortalTests.AllServicesLinksToEveryRegisteredDestination'
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~NetworkPractice'
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~NetworkTests|FullyQualifiedName~ComputeTests|FullyQualifiedName~ManagementTests|FullyQualifiedName~EnforcementTests'
dotnet test AzureScope.sln -c Debug --no-build
dotnet build AzureScope.sln -c Release --no-restore -m:1
dotnet test AzureScope.sln -c Release --no-build
```

Inspect each lab through normal navigation, refresh saved associations, check both themes, tab order, validation, dependency removal and delegated denial. Visual status **Unverified**. The simulator combines administration and diagnostics on a single resource-focused page. Microsoft Learn's portal image links did not yield measurable screen dimensions during this review.

## Microsoft references

- [Application security group membership and selectors](https://learn.microsoft.com/en-us/azure/virtual-network/application-security-groups)
- [NSG order and state](https://learn.microsoft.com/en-us/azure/virtual-network/network-security-group-how-it-works)
- [Routing and route source preference](https://learn.microsoft.com/en-us/azure/virtual-network/virtual-networks-udr-overview)
- [Dedicated host configuration](https://learn.microsoft.com/en-us/azure/bastion/configuration-settings)
- [IP flow verify](https://learn.microsoft.com/en-us/azure/network-watcher/ip-flow-verify-overview)

Package 2B starts at private endpoints, remaining service endpoints, Azure DNS and Private DNS, load balancing and Connection Monitor.
