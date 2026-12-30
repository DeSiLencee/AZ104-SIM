# Compute Exam Essentials A · Virtual machines

## Scope and acceptance

Networking Final Completion HF1 was verified by the owner in \`/Users/silence/AzureScope-NetworkingFinal-HF1-PL4fpU\`. Restore covered five projects. Debug and Release had zero warnings or errors, each passing 463/463 without skips. The focused authorization pair passed 2/2. This is the accepted automated baseline.

The [coverage matrix](AZ104-COVERAGE-MATRIX.md) assigns objectives 6–12 to 3A. VM deployment, movement, host encryption, sizing, disks, placement and scale sets account for 7 of 24 Compute rows. The template deployment objectives 1–5 remain in P6. Compute 13–24 remain for 3B. Static classification across 82 rows is 43 READY, 2 GUIDED, 2 PARTIAL and 35 MISSING. Automated acceptance, existing learner upgrade and visual acceptance for this increment are pending.

Use **Training Operator** in an isolated simulator copy. Start from **All services → Compute** or **Create a resource**. Use only fictional lab accounts. All VM, disk and traffic state is local. Resource ID, group and region matter even when display names match. Tag lab resources and use a disposable dedicated group. Default exercise region is eastus. Prepare a second group and enable the secondary training subscription for lab 6. Use an existing regular subnet with enough free addresses. No command below targets an Azure subscription.

The existing resource command boundary enforces identity mode and the original preview permissions. Training Operator is the simulator permission for new cross-resource operations, host settings, snapshots, recovery, moves and scale sets. This is a narrower exercise authorization model than Azure. In Azure evaluate RBAC at all affected scopes, linked join permissions, provider registration, locks and policy before deployment. Inspect direct and inherited access after any move.

## Lab 1 — Deploy and administer a virtual machine

**Configure.** Open Virtual machines → Create. Choose the enabled lab subscription and group, eastus, a short VM name and a Windows Server image. Select a supported size and a fictional username with Password. Select managed OS storage. In Networking choose a new VNet with a non-overlapping prefix and workload subnet or select an existing subnet. Compare no public address with a new public address. Use an existing NSG with Advanced or create Basic rules. Review dependencies and create. Open Networking, inspect the primary NIC, addresses, effective rules and attached NSG.

Create an independent NIC on the same VNet. Deploy a Linux VM using SSH public key and this unattached NIC. Keep the subnet consistent and clear conflicting overrides. Compare the NIC ID and private IP with the originals. Restart, simulate guest shutdown, then start. From Bastion use the private NIC as the target and select 22 or 3389 as appropriate. Use Network Watcher IP flow verify and connection troubleshoot to locate a deliberate NSG denial, then fix it. Delete the Linux VM with the retention override and verify the freed NIC and disk. Reuse or explicitly delete them.

**Expected.** The OS family controls the simulated authentication choices. An in-use NIC cannot be a second VM’s primary NIC. Restart returns to Running. Retained resources keep their IDs and addresses. A blocked path reports the relevant rule.

**Limits.** No live guest, secrets, SSH, RDP or real IP allocation. A secondary NIC uses the existing deallocated attach workflow. The retention override applies to the whole dependency list.

## Lab 2 — Resize, stop and deallocate a virtual machine

**Configure.** Open the standalone VM’s Overview. Compare simulated guest shutdown with Stop. Record the power label, private address and managed disk IDs after each transition. Try changing Size before deallocation. Deallocate, inspect the available SKU table, select a compatible size and apply. Attach an extra interface or additional data disks and attempt a size with fewer supported attachments. Remove the conflicting dependency or pick a larger size. Start again.

**Expected.** Guest shutdown keeps allocation. Stop releases compute allocation. Persistent disks survive both states. Temporary disk capability, placement, acceleration, encryption and device limits can reject a resize. A successful change persists after refresh.

**Limits.** The offline catalog is a teaching subset. Deallocation is required for every lab resize. Azure can resize some running VMs with a restart. Real host capacity, quotas, charges and OS behavior are outside the exercise.

## Lab 3 — Attach, resize and recover managed disks using snapshots

**Configure.** From Disks create a 32 GiB Standard SSD in the VM’s region and zone. On VM → Disks attach the existing disk with an unused LUN. Try a duplicate LUN and deleting an attached disk. Deallocate, edit the disk’s host cache and expand it to 64 GiB. Detach, capture a named snapshot and use Snapshots → snapshot → Create disk. Choose a new name and compatible zone. Reattach the restored copy. Compare IDs and LUNs.

While the VM is deallocated, open the OS disk, choose Create snapshot, complete Review + create, then create a disk from that snapshot. Return to VM → Disks → Swap OS disk. Choose the unattached replacement and review its deletion behavior. Check the old OS disk remains available. Start the VM and inspect the current attachments. Delete the snapshot and verify the restored disk survives.

**Expected.** The snapshot is an independent point-in-time resource. The replacement must match OS family, size, subscription, region and zone in this exercise. OS disks cannot be attached as empty data disks. Expansion cannot shrink a disk. The old OS disk becomes unattached and retained. Size changes require separate guest volume expansion in Azure.

**Limits.** Copies preserve disk configuration only. There are no bytes, guest filesystems, simultaneous multi-disk consistency or backup vault jobs. A snapshot is a single disk recovery source. Azure Backup provides protection policy, retained recovery points and restore orchestration. Deallocation is a conservative exercise prerequisite. Keep simulated disk and snapshot names distinct within a resource group.

## Lab 4 — Configure Availability Sets and Availability Zones

**Configure.** Create an availability set in eastus with two fault domains and five update domains. Inspect the limits by trying an unsupported count. Select the set when creating two VMs in the same group and region. Inspect membership and each VM’s placement. Attempt to delete the populated set. Compare with two separate VM deployments in supported zones 1 and 2, using zone-compatible disks and public IPs. Attempt an incompatible zonal disk attachment.

**Expected.** Set membership is chosen at creation and conflicts with zonal placement. Member links prevent set removal. A fault domain represents shared infrastructure risk. An update domain groups planned restarts. Placing independent VM copies in separate zones addresses a larger failure boundary.

**Limits.** Domain rotation and region support are illustrative. No hardware placement, failover, uptime calculation or automatic data replication occurs. Explain the separate need for an application traffic path and recoverable state.

## Lab 5 — Configure VM Scale Sets, Load Balancer integration and autoscale rules

**Configure.** Create an internal load balancer on the chosen VNet with private frontend, TCP 80 rule and TCP 8080 probe. Open Virtual machine scale sets → Create. Use prefix webset, Flexible, one instance, an image, a compatible accelerated size, sufficient OS capacity and a regular subnet. Select the backend pool. Review and create. Inspect Instances, then test the private frontend from an independent running VM. If probe or client traffic is denied, examine the rule and correct it.

Deallocate one Flexible instance and resize it to a compatible size. Start it again. Under Scaling manually increase to two. Inspect new VM, OS disk, NIC and private address. Confirm new capacity uses the saved model. Change to custom autoscale with min 1, default 2, max 3, scale-out above 75 and scale-in below 25. Save, then evaluate 91, 91, 50 and 12 as separate simulated CPU samples. Refresh Instances and retest the pool after each change. Clear the metric and explain the fallback. Switch to manual, reduce to zero, verify address release and restore to one.

Try deleting the linked frontend. Detach it from the set, retry and remove remaining dependencies. Create another small set in Uniform mode. Compare common sizing and protected membership with Flexible. Use the instance link to stop, start or restart a member. Try direct member deletion and use capacity instead.

**Expected.** Capacity from two progresses 3, 3, 3, 2. The second increase hits the upper limit. A missing metric can raise capacity to the default and cannot force scale-in. Stopped VMs still count toward capacity and fail backend eligibility. Scale-in removes the newest generated instances and owned disks and NICs. A direct link protects the frontend. Independent monitoring, group references or direct grants can block removal.

**Limits.** One regional or single-zone profile, 0–10 manual instances, 1–10 automatic limits and one pair of rules. Flexible and Uniform share one stored template and simulated instance blades. Azure Flexible exposes standard VM resources and Uniform uses a shared model and child instance APIs. Compare where to administer an individual VM and where to change a model. No rolling upgrades, reimage, agent, background sampling, cooldown timers or actual CPU data. There is one representative backend pool per exercise. The fictional guest is assumed healthy while running and the probe must pass simulated policy.

## Lab 6 — Move VM resources and troubleshoot dependencies

**Configure.** Create an independent VM and a dedicated VNet in the same group. Keep its OS disk and NIC attached. Record their IDs, location, private address and tags. Stop to deallocate. Open the VM’s Move blade, choose a different group in the same subscription and try to submit without dependency acknowledgement. Confirm the VM name, include dependencies and repeat. Inspect the VM, disk and NIC under the destination. The VNet can stay in its original group for a group-only move.

For a second VM, keep the whole graph in one source group. Try a destination in the secondary subscription with a public IP attached or a second workload sharing the VNet. Inspect the specific validation error. Detach the address, isolate the network and remove direct assignments or practice dependencies as indicated. Retry with a dedicated VNet and its NSGs. Check the new subscription and group on each resource. Recheck the NIC, subnet address, disk associations, inherited access, event history and simulated connectivity.

**Guided regional exercise.** For a source in eastus and proposed target in a different region, list the server, disks, NICs, VNet, NSGs and public connectivity. In Azure Resource Mover plan Add resources, validate dependencies, resolve missing resources, prepare replication, initiate move, test the target, decide whether to discard or commit, then review source cleanup and DNS. Record the target SKU and zone checks and the rollback point before commit. Explain why changing a resource group cannot change location. This is a decision exercise because a real transfer needs replication and guest cutover.

**Expected.** Validation failures preserve the source graph. Successful moves change scope and resource IDs while preserving local identities, placement, tags and resource links. Subscription moves need enabled subscriptions in the same directory. Check source move permission, destination write permission and access to the resulting IDs. Direct grants require deliberate reassessment.

**Limits.** Training Operator only. Supported moves use standalone deallocated VMs, a dedicated network for cross-subscription moves, and explicit dependency acknowledgement. Resolve conflicting names, shared networks, peering, storage links, direct scoped grants, practice references and public IPs first. The exercise does not recreate historical event IDs, simulate provider registration, transfer identity grants or replicate regional data.

## Lab 7 — Configure encryption at host and compare encryption options

**Configure.** Create a VM on a supported Dsv5 or Esv5 training size. Enable Encryption at host on Disks. Review its status, then open Configuration. Compare the running and deallocated controls. Save a configuration change after deallocation, start the VM and check the property after refresh. Attempt to resize the protected VM to an ineligible training SKU and identify the compatibility check.

**Expected.** The option persists through allocation changes. Managed disks already use server-side encryption at rest. Host encryption adds protection for temporary disks and host caches. Explain why customer-managed keys add rotation, access and availability responsibilities. For that design draw the dependency between a disk encryption set, its managed identity and a key vault. Predict what loss of access to the key would mean for the workload.

**Limits.** Offline eligibility is an allowlist. No real registration, keys, cryptographic processing, guest extensions or secret inputs. Host encryption remains separate from guest disk encryption.

## Evidence and portal comparison

Azure portal is the reference family. These exercises use the English resource list, existing create wizard, resource blade, command bar, grouped navigation and activity log. The scale set flow orders Basics, Disks, Networking, Scaling, Tags and Review + create. Snapshot creation uses project, region, source and review. The AzureScope shortcut for scale membership, move validation and manual CPU evaluation simplifies Azure’s blades. The current simulator keeps its own branding and disclaimer.

**Partially verified** against Learn workflow text for field sequence, creation choices and supported operations. **Unverified** for rendered navigation and hierarchy, typography, spacing, density, exact portal labels, icons, dimensions, validation rendering and interactions. Official screenshot links were located for VM basics, host encryption, VMSS basics and networking, autoscale, snapshot creation and move destination. The image content could not be inspected in this environment. No measurable image proportions or local browser evidence are claimed. Owner comparison needs rendered learner navigation and redacted screenshots where the sources remain unavailable.

- [Windows creation](https://learn.microsoft.com/en-us/azure/virtual-machines/windows/quick-create-portal), [Linux creation](https://learn.microsoft.com/en-us/azure/virtual-machines/linux/quick-create-portal), [size changes](https://learn.microsoft.com/en-us/azure/virtual-machines/resize-vm) and [availability sets](https://learn.microsoft.com/en-us/azure/virtual-machines/availability-set-overview).
- [Snapshot](https://learn.microsoft.com/en-us/azure/virtual-machines/snapshot-copy-managed-disk), [OS disk swap](https://learn.microsoft.com/en-us/azure/virtual-machines/windows/os-disk-swap), [managed disks](https://learn.microsoft.com/en-us/azure/virtual-machines/disks-types) and [host encryption](https://learn.microsoft.com/en-us/azure/virtual-machines/disks-enable-host-based-encryption-portal).
- [Move validation](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/move-resource-group-and-subscription), [VM dependencies](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/move-limitations/virtual-machines-move-limitations) and [regional relocation](https://learn.microsoft.com/en-us/azure/resource-mover/tutorial-move-region-virtual-machines).
- [Scale set creation](https://learn.microsoft.com/en-us/azure/virtual-machine-scale-sets/flexible-virtual-machine-scale-sets-portal), [orchestration](https://learn.microsoft.com/en-us/azure/virtual-machine-scale-sets/virtual-machine-scale-sets-orchestration-modes), [networking](https://learn.microsoft.com/en-us/azure/virtual-machine-scale-sets/virtual-machine-scale-sets-networking) and [autoscale](https://learn.microsoft.com/en-us/azure/virtual-machine-scale-sets/virtual-machine-scale-sets-autoscale-portal).

## Static review and owner handoff

**Status.** Implementation reviewed at source level. No builds, tests, database changes, app launch, browser automation or learner access in this pass. No commit or push. Owner checks remain the release gate.

**Existing paths reused.** The create review and deployment service handles images, lab authentication, power transitions, sizing, disk ownership, NSG checks, activity records, group scope and optimistic versions. Existing compute and network stores supply disk parents, NIC ownership and address allocation. The scale set model persists instance rows with a parent FK. The load balancer derives backend membership from the model and NIC graph. The existing command service, antiforgery forms and execution boundary enforce the operator gate. No additional project references or service registrations are required.

**Static dependency review.** Core carries records and the compute store contract. Simulation holds placement, recovery, movement and scaling logic. Infrastructure supplies EF mapping, dependency queries and SQLite migration. Web supplies the existing request command boundary and Razor navigation. Review covered command names, input members, operating modes, service availability, create links, persistence, subnet and pool references, dependencies, case counts and identity alias reuse. Compilation remains an owner check. Existing IAM and Storage data handlers retain their own scopes.

**Migration 19** · \`20270103000100_ComputeEssentials\` adds a resource discriminator and backfills original rows from Kind. It retains the previous family constraint, foreign keys, tags, version tokens, Storage settings and triggers. Snapshot and disk names share the legacy disk family. Scale set and availability set names share the legacy set family. Additional columns hold encryption state, copy provenance, capacity, OS metadata, scale profile, subnet and frontend links. Restrictive foreign keys block removal of the model subnet and balancer. There is no destructive downgrade path. Preserve an isolated pre-upgrade fixture before acceptance.

**Changed production files**

- \`src/AzureScope.Core/Compute.cs\`
- \`src/AzureScope.Core/Storage.cs\`
- \`src/AzureScope.Core/Network.cs\`
- \`src/AzureScope.Simulation/ComputeService.cs\`
- \`src/AzureScope.Simulation/ComputeCatalog.cs\`
- \`src/AzureScope.Simulation/ComputeEssentials.cs\`
- \`src/AzureScope.Infrastructure/ComputeStore.cs\`
- \`src/AzureScope.Infrastructure/Migrations/20270103000100_ComputeEssentials.cs\`
- \`src/AzureScope.Web/Identity/ResourceCommands.cs\`
- \`src/AzureScope.Web/Portal/PortalInventory.cs\`
- \`src/AzureScope.Web/Portal/ServiceCatalog.cs\`
- \`src/AzureScope.Web/Portal/ComputeViews.cs\`
- \`src/AzureScope.Web/Pages/CreateResource.cshtml\`
- \`src/AzureScope.Web/Pages/CreateCompute.cshtml\`
- \`src/AzureScope.Web/Pages/CreateCompute.cshtml.cs\`
- \`src/AzureScope.Web/Pages/Compute.cshtml.cs\`
- \`src/AzureScope.Web/Pages/Shared/_Compute.cshtml\`
- \`src/AzureScope.Web/Pages/Shared/_ScaleSet.cshtml\`
- \`src/AzureScope.Web/Pages/Shared/_ScaleRules.cshtml\`
- \`src/AzureScope.Web/Pages/NetworkWatcher.Balancer.cs\`
- \`src/AzureScope.Web/Pages/NetworkWatcher.Dns.cs\`
- \`src/AzureScope.Web/Pages/NetworkWatcher.cshtml\`
- \`src/AzureScope.Web/wwwroot/icons/portal.svg\`

**Changed fixtures**

- \`tests/AzureScope.Tests/ComputeTests.cs\`
- \`tests/AzureScope.Tests/EnforcementTests.cs\`
- \`tests/AzureScope.Tests/PortalTests.cs\`
- \`tests/AzureScope.Tests/ManagementTests.cs\`

The count is 463 preserved + eight Compute facts + one authorization fact + two additional service navigation rows = 474 expected per configuration. The existing catalog and migration history assertions remain active. The preview alias is unique among the shared test setup aliases. Run its class with both networking preview checks.

## Compute A HF1 · Compilation resolved

The owner restored all five projects in /Users/silence/AzureScope-ComputeA-k9RRHL. Debug Web compilation stopped at NetworkWatcher.cshtml(276,67) with CS1503 and zero warnings. Debug tests and Release verification were never reached.

Razor ended the implicit expression at the generic type argument and passed the OfType method group to the writer. The page model declares Assets as List<ComputeResource>. The explicit expression renders the integer count of virtual machines whose ParentId matches the linked scale set ID.

```razor
@Model.Assets.OfType<VirtualMachine>().Count(v => v.ParentId == pool.Id)
@(Model.Assets.OfType<VirtualMachine>().Count(v => v.ParentId == pool.Id))
```

The lines above show the original and corrected expressions in order. HF1 changes only Razor parsing in production. Static review only. Migration 19, dependencies and all 474 expected cases per configuration are unchanged.

## Compute A HF2 · Test compilation failed

The owner restored five projects and built Debug with zero warnings or errors. Focused Compute passed 139/139. Full Debug passed 461, failed 13 and skipped zero of 474. Release was never reached. The verified baseline remains 463. HF2 received static review only.

The owner log at /Users/silence/AzureScope-ComputeA-HF1-gQvJqF/full-debug.log records two causes.

- DirectoryTests.UpgradeFromComputeKeepsSubscriptionAndResourceHistory failed during EF translation. Kind remains a physical column mapped to ResourceFamily. The derived NIC test also relies on ResourceKind, which first appears in Migration 19. The snapshot now reads legacy columns directly and checks group ownership, disk and NIC parents, public IP and subnet links. The final snapshot still loads the current hierarchy through ComputeStore.
- Twelve GroupTests initialized the latest database and attempted to downgrade through ComputeEssentials.Down. The guard protects scale sets, snapshots and encryption settings. These tests failed before their forward upgrade assertions.

- StorageUpgradeRecoveryPreservesContinuityEvidenceWithoutInventingIntegrity
- StorageUpgradeRecoveryLegacyPartialEvidencePermitsOnlyIntactPayload
- StorageUpgradeFromAccountsPreservesFirewallAndSubnet
- StorageUpgradeIntervalStartPreservesUnknownHistory
- StorageUpgradeContinuityKeepsJournalWithoutInventingCheckpoint
- RoleMigrationPreservesPriorGrantsAndTenantBoundary
- StorageUpgradeFromNetworksKeepsSettingsAndAddsEmptyCollections
- DirectoryDataSurvivesIamMigration
- StorageUpgradeRecoveryAuthenticatedPreCopiesDirectory
- StorageUpgradePreservesLinkedResourcesAndDirectGrants
- StorageUpgradeRecoveryLegacySafeguardRetainsPinsButCannotSupplyTrustedPaths
- StorageUpgradeFromDataPreservesLiveAndSnapshotWithoutInventingChanges

Each GroupTests upgrade case migrates a fresh historical.db directly to its original target and checks the last applied migration. Current services generate synthetic rows in a separate test.db because they require later columns. The fixture copies historical columns in one transaction, excludes migration metadata, loads entries before collections to avoid duplicating journal events, and checks foreign keys before commit. It clears tracking and redirects the context and reopens to historical.db for the remaining legacy inserts and normal startup upgrade. Both files use the per-test temporary directory with pooling disabled. Context disposal closes the attached file and fixture disposal removes the directory.

All original checks remain, including direct grants, tenant boundaries, subscription and resource history, ownership, links, checksums, payload bytes, pins and unknown history. Production, Migration 19 and dependencies are unchanged. Expect 474 cases per full configuration.

Changed tests under tests/AzureScope.Tests include CustomRoleTests.cs, DirectoryTests.cs, GroupTests.cs, HistoricalSchemaFixtures.cs, IamTests.cs, StorageContinuityTests.cs, StorageDataTests.cs, StorageHistoryTests.cs, StorageIntervalTests.cs, StorageRecoveryTests.cs, StorageTests.cs. Documentation changes are this handoff and docs/verification/part-07/MASTER-CONTINUATION.md.

## Compute A HF3 · Awaiting owner verification

The HF2 owner run in /Users/silence/AzureScope-ComputeA-HF2-u7fvCX restored all five projects and compiled Core, Infrastructure, Simulation and Web. Test compilation stopped with CS0103 at HistoricalSchemaFixtures.cs lines 77, 106 and 113. The file lacked the Xunit import required by Assert.Equal, Assert.NotEmpty and Assert.Empty.

HF3 adds only `using Xunit;` to that fixture. All assertions and HF2 migration behavior remain intact. Static review only. Expect 13/13 historical and 474/474 full in both Debug and Release with zero errors, warnings or skips.

## Owner verification commands

Use an isolated source copy of this revision with a new data directory. Exclude existing databases, learner data, bin and obj. Run from the directory containing the solution. Stop on failure. Keep the verified HF1 copy intact.

\`\`\`sh
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore -m:1
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter "FullyQualifiedName~ComputeEssentials|FullyQualifiedName~ComputeTests|FullyQualifiedName~PortalTests|FullyQualifiedName~ManagementTests|FullyQualifiedName~EnforcementTests"
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter "FullyQualifiedName~UpgradeFromCompute|FullyQualifiedName~DirectoryDataSurvivesIamMigration|FullyQualifiedName~RoleMigration|FullyQualifiedName~StorageUpgrade"
dotnet test AzureScope.sln -c Debug --no-build -m:1
dotnet build AzureScope.sln -c Release --no-restore -m:1
dotnet test AzureScope.sln -c Release --no-build -m:1 --filter "FullyQualifiedName~UpgradeFromCompute|FullyQualifiedName~DirectoryDataSurvivesIamMigration|FullyQualifiedName~RoleMigration|FullyQualifiedName~StorageUpgrade"
dotnet test AzureScope.sln -c Release --no-build -m:1
\`\`\`

Confirm the historical filter discovers all 13 named cases in each configuration. Record build warnings, discovery, pass, fail and skip totals separately. Expect five restored projects, clean builds and 474/474 in each full suite. On a disposable synthetic migration-18 copy, compare an existing VM with an attached OS disk, NIC, public IP, storage account and network relationships before and after normal initialization. Reopen once more, compare IDs and tags and check IP conflict prevention. Keep real learner data out of the fixture. Check the portal from normal entry points and repeat the seven labs with browser captures. Record the viewport, field order, button and tab labels, validation behavior, commit or rollback result, then mark each screen independently.

## Next boundary

After owner acceptance, proposed Compute Essentials B covers 13–24. Start with registry access, ACI, Container Apps and representative scaling. Continue through App Service plan and app deployment, scale, certificates, hostname, backup, networking and slots. Keep template interpretation and deployment with the deployment package. Stop at 3A here.
