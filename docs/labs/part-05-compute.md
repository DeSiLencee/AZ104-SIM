# AZ-104 compute exercises

Use a new group **rg-compute-lab**, East US, regional placement and a dedicated VNet **vnet-lab** with **10.0.0.0/16** and **default 10.0.0.0/24**. Create these locally via Resource groups and Virtual networks. Use only the fictional account choices. No real secrets are required.

1. **Windows.** Virtual machines → Create. Name the VM **win-lab**, choose Windows Server 2022 and Standard_B2s_v2. Use the 128 GiB Standard SSD OS disk. Select the existing subnet, Basic NIC security and no public IP. Review and create. Compare Overview, Networking, Disks and group Deployments.
2. **Linux.** Create **lin-lab** in that subnet using Ubuntu 24.04, SSH public key metadata and a 32 GiB OS disk. Review its VM size, OS, managed disk, NIC and private address. No key is generated.
3. **Allocation.** Network interfaces → Create. Add **extra-one** and **extra-two** dynamically on default. Check distinct addresses and available IP count. On extra-one → IP configurations try .3 and extra-two's address. Both fail. Set 10.0.0.80 if free.
4. **Power.** From win-lab restart, simulate guest shutdown, then Start and Stop. Compare Stopped with Stopped (deallocated). Verify that NIC, IPs and disks persist. In real Azure allocated compute and deallocated compute have different billing. Start again.
5. **Storage.** Disks → Create **data-lab**, 32 GiB Standard SSD. In win-lab → Disks attach that disk at LUN 0. Stop the VM. Expand via data-lab → Size + performance to 64 GiB. Try shrinking, then detach. Verify Unattached and retained size. Guest partitions are separate.
6. **Resize.** Keep win-lab deallocated. Select Standard_D8s_v5 and Resize. Attach both extra NICs with accelerated networking enabled. A resize back to B2s_v2 fails with three NICs. Detach one and retry. Review attachment limits before starting.
7. **Policy.** Start both VMs. In win-lab's NIC NSG allow inbound TCP 443 at 200. Attach a different NSG to default with inbound Deny TCP 443 at 300. In the simulator traffic page select lin-lab and win-lab primary NICs and destination port 443. Observe subnet Deny despite NIC Allow. Inspect Effective security rules. Remove the deny and evaluate connection and response.
8. **Availability.** Create **as-lab** with two fault and five update domains. Create two compatible regional VMs selecting as-lab during Basics. Compare membership with a separate VM in East US zone 1. Review why fault domains and maintenance groups differ from zones.
9. **Public IP.** Create **ip-lab**, Standard static IPv4. Configuration → Associate with win-lab's primary NIC. Stop the VM and confirm the simulated address remains associated. Disassociate and delete ip-lab.
10. **Retention.** Review deletion choices on a new VM with OS disk and NIC deletion unchecked. Delete the VM using the exact resource name. Verify retained resources, delete unused devices, then inspect the entire dedicated group before confirming group deletion.

These exercises are manual. No challenge engine or automatic resource insertion is included.
