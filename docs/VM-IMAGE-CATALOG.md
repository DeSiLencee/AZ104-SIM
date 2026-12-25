# Training image catalog 2026.12

The [central catalog](../src/AzureScope.Simulation/ComputeCatalog.cs) uses the following publisher:offer:sku:version selectors. All entries use the x64 Gen2 Standard security training profile. No Marketplace query, image download, purchase, licensing or guest operation takes place.

| Image | Selector | Training OS disk floor |
|---|---|---|
| Windows Server 2022 Datacenter Azure Edition | MicrosoftWindowsServer:WindowsServer:2022-datacenter-azure-edition:latest | 128 GiB |
| Windows Server 2025 Datacenter Azure Edition | MicrosoftWindowsServer:WindowsServer:2025-datacenter-azure-edition:latest | 128 GiB |
| Ubuntu Server 22.04 LTS | Canonical:0001-com-ubuntu-server-jammy:22_04-lts-gen2:latest | 32 GiB |
| Ubuntu Server 24.04 LTS | Canonical:ubuntu-24_04-lts:server:latest | 32 GiB |
| Debian 12 | Debian:debian-12:12-gen2:latest | 32 GiB |

The version label identifies the AzureScope catalog. The latest selector is stored literally. No live regional inventory, current build, image-specific minimum size or security entitlement was queried. Disk floors are conservative training limits. All sizes in the selected profile support the modeled architecture. Trusted launch, Secure Boot, vTPM and Arm64 are unavailable.

Evidence includes Microsoft's [image selector table](https://learn.microsoft.com/en-us/azure/virtual-machines/windows/cli-ps-findimage), [Azure Edition SKU table](https://learn.microsoft.com/en-us/azure/azure-local/manage/virtual-machine-image-azure-marketplace), [Canonical 24.04 example](https://learn.microsoft.com/en-us/azure/batch/batch-spot-vms) and [Debian support matrix](https://learn.microsoft.com/en-us/azure/update-manager/support-matrix-updates). Cross-product identifier examples establish naming only. The complete combination of marketplace version, region and size remains an offline training assumption.
