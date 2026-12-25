# Compute practice in AzureScope

Use Virtual machines, Disks, Network interfaces, Public IP addresses or Availability sets. Each service includes a resource list and Create command. Resources appear under their subscription and group, in All resources, global search, Home recent items and favorites. Tags and administrative history use existing portal patterns.

## Resource model

Core contains the ComputeResource hierarchy. Infrastructure maps it to the additive ComputeResources table using an EF discriminator and group foreign key. The subscription comes from the group. An optional ParentId stores the VM's availability set or a disk/NIC's VM. ManagedDisk stores role, capacity, storage, optional LUN and caching. A NIC owns one primary IPv4 configuration, including subnet, address, allocation method, optional NSG and public address. Unique constraints protect names within group and type, LUNs per VM, one primary NIC, one-to-one public address associations, public addresses and subnet-local private addresses. Updates use version tokens. ARM paths use Microsoft.Compute/virtualMachines, disks and availabilitySets or Microsoft.Network/networkInterfaces and publicIPAddresses under the group path.

Simulation supplies catalog selection, allocation, lifecycle, deployment and VM endpoint resolution. The Razor pages use the existing shell and resource blade. Review runs domain checks and clears staged changes. Create repeats validation and saves the deployment record, operations, events and resources together. A failed save cannot leave half a VM. No learner resources are seeded.

## VM creation

1. Choose a subscription, resource group, name, region and placement. Choose a supported [image](VM-IMAGE-CATALOG.md) and [size](VM-SIZE-CATALOG.md).
2. Choose fictional authentication metadata. Only the fixed training account labels and authentication type are accepted. No secret or key input exists. Public inbound ports default to None.
3. Configure an image-derived OS disk, optionally one data disk, caching and deletion choices. Network configuration supports an existing subnet or one new VNet and subnet, a generated primary NIC, optional Standard public IP and optional security group. Basic creates an NSG and a selected TCP allow rule at priority 300. Advanced selects an existing compatible NSG. These settings produce no public connectivity.
4. Review the unavailable Management, Monitoring and Advanced features, set tags, validate and create. Inspect the group deployment and the VM's linked resources.

## Operations

Start changes a stopped or deallocated VM to Running. Restart requires Running. Simulator guest shutdown results in Stopped with allocation retained. Portal Stop deallocates. Provisioning success is independent of power. In Azure, allocated running and stopped VMs incur compute charges. Deallocation ends compute charges while storage and some network resources can still cost money. AzureScope never incurs Azure charges. See [Azure power states](https://learn.microsoft.com/en-us/azure/virtual-machines/states-billing).

Use Size after deallocation. VM Disks supports new or existing data disks, automatic or explicit LUNs, caching and detachment. Disk Size + performance only expands capacity. A guest partition would need separate expansion. OS disks cannot be detached as data disks. Network interface changes require deallocation and the same VNet. The primary NIC stays attached. Set membership is chosen at creation and cannot be combined with zonal placement. Fault domains group shared infrastructure failure risks and update domains describe planned restart boundaries.

The allocator sorts occupied addresses and finds the first gap after four reserved addresses. It excludes the final address and never walks the whole subnet. Static choices require an available address. NICs retain IPs through VM deallocation. Simulated public addresses use 192.0.2.1–254, 198.51.100.1–254 and 203.0.113.1–254. They remain allocated to the resource until deletion.

Use NIC → Effective security rules for the running VM's layer inventory. Use the separate simulator traffic tool for a specific flow. It resolves actual selected NICs and verifies running endpoints and Part 4 topology. Each NSG uses its own ordered priority list. The path is source NIC outbound → source subnet outbound → destination subnet inbound → destination NIC inbound. Every applicable layer must permit a new flow. The immediate reversed response uses the established exchange. Application readiness is unknown.

VM deletion previews each disk, NIC and associated public address. Generated resources follow the creation choices. Existing public IPs, independent NSGs and VNets are retained. Retained disks and NICs become unattached. Group deletion checks the exact confirmed versions, blocks external dependencies and removes owned devices before subnets. Activity log events and creation history remain.

[Practice exercises](labs/part-05-compute.md) · [Scope limits](COMPUTE-SIMULATION-LIMITATIONS.md) · [Evidence](verification/part-05/REFERENCE-SOURCES.md)

On Basics, use Public inbound ports → Allow selected ports → Select inbound ports to choose one simulated service. None requests no new inbound rule. The simulator models policy only. No guest listener or external network connection is created.
