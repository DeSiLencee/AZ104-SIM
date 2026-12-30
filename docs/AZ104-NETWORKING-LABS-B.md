# Networking B · Final completion HF1 · Awaiting owner verification

Owner verified Networking Essentials B at `/Users/silence/AzureScope-NetworkingB-KOoowi`. All five projects restored. Debug and Release each built with zero errors and warnings and passed 458/458 with zero skips. This final change adds five facts for an expected 463 per configuration. Static assessment only. Browser acceptance and existing database upgrade acceptance are pending.

Use Training Operator → All services → DNS zones, Private DNS zones, Private endpoints, Load balancers or Network Watcher. AzureScope groups the exercises on Network Watcher. Use Connection troubleshoot for one check and Connection Monitor for saved checks. Delete dependents in Associations and dependencies. Use disposable simulated resources and running source VMs.

## 1 · Compare Storage paths

Enable Microsoft.Storage on the client subnet and allow that subnet in a same-region account with selected public networks. Check `account.blob.core.windows.net` using the real simulated account name. Remove the rule and compare the public firewall decision. Disable public network access. Create a Blob endpoint on a free IP in a second subnet. Choose Create matching private zone and link the endpoint VNet. Inspect the managed A record and check the normal hostname before and after approval. Expect Pending then a private TCP 443 path. Repeat with File, its own zone and TCP 445. Network success leaves Storage data authorization to the existing permissions exercises.

## 2 · DNS isolation

Detach the Blob zone group. Check for a missing A record in the linked zone. Add a manual account A record pointing to an unused address and diagnose the incorrect IP. Attempt to attach the group and verify conflict protection. Remove the manual record and attach the matching existing zone. Unlink the client network and expect public resolution. Relink it without VM registration. From a peered network link the client VNet separately. Delete one endpoint and confirm that its managed record disappears while unrelated records and links survive.

Create public `lab.test` with web A 192.0.2.4, web AAAA 2001:db8::4 and alias CNAME web.lab.test. Check alias.lab.test with CNAME, A and AAAA. Query absent.lab.test. Create a private zone with the same name and a different web A. Compare linked and unlinked sources, including the missing private alias. Enable auto registration in a separate private zone and look up a running primary VM. Explain where parent NS delegation would be required. Remove records and links before zones.

## 3 · Public frontend

Create a public Standard frontend using a free regional public IP, TCP 80 rule, backend TCP 80 and probe TCP 8080. Add two running VM NICs as Healthy. Allow probe traffic from AzureLoadBalancer and client traffic from the external test address. Check a new external flow. Mark one application unhealthy and identify the remaining backend. Stop its VM and observe an empty eligible pool. Restart and restore application health. Compare an inbound NAT mapping on 5022 to SSH 22 with pool selection. Explain why inbound rules alone do not define outbound connectivity.

## 4 · Internal frontend

Use a regular subnet and free private address. Add a healthy backend and repeat from an independent VM in the frontend network. Compare with the external client rejection. Create a public A record referencing the simulated frontend address and test from the internal VM with the TCP port specified. A name resolving to a private IP still needs internal access. Compare the selected route with a discard route on the client subnet and remove the route.

## 5 · Fault isolation

Use a linked client in a directly peered VNet. Disable peering access, retry the Storage check and repair access. Try a pending or rejected endpoint. Associate a route table with the client subnet and add an endpoint IP /32 with next hop None. Compare disabled endpoint subnet policies with RouteTableEnabled. Remove the route. Deny TCP 443 inbound on the endpoint subnet NSG and compare Disabled with NetworkSecurityGroupEnabled. Remove the deny and check again. Use a source outbound deny independently. Reset subnet policies to Disabled before deleting the subnet.

With one healthy backend, deny AzureLoadBalancer inbound TCP 8080 above the default rule. Inspect the blocked probe and empty pool. Correct the rule or save a permitted probe port and rerun. Deny only client TCP 80 and observe a passing probe followed by a denied client. Restore access. Use IP flow verify and Next hop to explain ordinary VM failures alongside these results.

## 6 · Connection Monitor

Save a source NIC, Blob hostname and TCP 443. Run the check explicitly. Detach the group, rerun and inspect the DNS failure. Restore the group and run again. Repeat with File TCP 445, an internal frontend IP and a DNS alias targeting that frontend. Block the health probe and rerun. Repair and verify the latest result after reload. Explain how scheduled tests and thresholds could distinguish persistent failures in Azure. AzureScope stores only the latest manual check.

## Evidence and limits

**Partially verified** for technical behavior against Microsoft Learn on [DNS zone groups and links](https://learn.microsoft.com/en-us/azure/private-link/private-endpoint-dns-integration), [network policies](https://learn.microsoft.com/en-us/azure/private-link/disable-private-endpoint-network-policy), [Storage DNS and firewall behavior](https://learn.microsoft.com/en-us/azure/storage/common/storage-private-endpoints), [DNS records](https://learn.microsoft.com/en-us/azure/dns/dns-getstarted-portal), [health probes](https://learn.microsoft.com/en-us/azure/load-balancer/load-balancer-custom-probe-overview) and [Connection Monitor](https://learn.microsoft.com/en-us/azure/network-watcher/connection-monitor-create-using-portal). The linked screenshot files could not be inspected. **Unverified** for visual layout, navigation, hierarchy, typography, spacing, density, labels, icons, workflow and interactions in a rendered browser. AzureScope uses shared exercise forms and simulated approval. Owner browser comparison and redacted reference captures remain pending.

One managed IPv4 set per account and service per zone. Conflicting manual sets or other managers block attachment. Group removal preserves zone links. VM registration is derived. Lookups use local records with alias loop detection and representative Storage aliases. No live delegation, recursion outside inventory or caching. Generic addresses without a modeled target yield DNS evidence only. Private paths support same-VNet and direct mutual peering, a representative endpoint /32 override, eligible user routes and applicable NSGs. Indirect forwarding stops at its next hop. Public Storage uses the existing firewall and service endpoint decision. One TCP pool rule and probe per frontend, explicit application state, sample hash, same-network internal clients and an external public test client. No guest listeners, probe timers, forwarding, measured latency, packet loss or background collection.

## Final package file inventory

Changed production files are Simulation/NetworkExam.cs and Web/Pages/NetworkWatcher.Dns.cs, NetworkWatcher.Balancer.cs, NetworkWatcher.cshtml.cs and NetworkWatcher.cshtml. Tests are in NetworkTests.cs and EnforcementTests.cs. Documentation includes these labs, the skill matrix, roadmap, deferred backlog and active master continuation. Existing Razor Pages, scoped PortalInventory, AppDbContext and NetworkPracticeStore serve the handlers. Existing practice rows hold subnet policies and group-managed records. Record Owner references the zone and SourceGroup references the managing endpoint under the existing restrictive self-reference. No new project dependency, service registration, migration or backfill. Existing manual records stay manual. Five additional facts cover ownership and dependency protection, DNS views, monitor and endpoint policies, backend probes and preview access control.

## HF1 · Owner verification

Networking Final restored five projects and built Debug with zero warnings and errors. Full Debug returned 462 passed, one failed and zero skipped. Release was unreached. The last fully verified baseline remains 458 per configuration.

Both `EnforcementTests` facts called `Setup("networkexam104")`. Each test creates a client and scope, but the class fixture shares one PortalHost and temporary SQLite database. The first user remains active, so the second save conflicts on `networkexam104@azurescopelab.onmicrosoft.com`. The owner saw the failure during DNS setup, before the authorization request.

HF1 changes only the DNS fact’s alias to `networkdns104`. The original lookup fact keeps `networkexam104`. Preview identity selection, the token-protected Attach POST with integration new and the HTTP 403 assertion are intact. The existing read and ASG write assertions remain intact. No production, fixture lifecycle, schema, migration or dependency changes. Static review only.

Use a clean isolated source copy excluding databases, data, bin and obj. Stop on failure. After the Debug build run both facts together and expect 2/2. Expect 463 passed and zero skipped in each full suite.

```sh
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore -m:1
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter 'FullyQualifiedName=AzureScope.Tests.EnforcementTests.NetworkPracticeDnsMutationRejectsPreviewIdentity|FullyQualifiedName=AzureScope.Tests.EnforcementTests.NetworkPracticeRejectsPreviewIdentityBeforeResourceLookup'
dotnet test AzureScope.sln -c Debug --no-build -m:1
dotnet build AzureScope.sln -c Release --no-restore -m:1
dotnet test AzureScope.sln -c Release --no-build -m:1
```
