# Training VM sizes 2026.12

| Microsoft size series | SKU | vCPU | GiB | Data disks | NICs | Local temporary disk | Accelerated networking |
|---|---|---:|---:|---:|---:|---|---|
| [Bsv2](https://learn.microsoft.com/en-us/azure/virtual-machines/sizes/general-purpose/bsv2-series) | Standard_B2s_v2 | 2 | 8 | 4 | 2 | No | Supported |
| [Dsv5](https://learn.microsoft.com/en-us/azure/virtual-machines/sizes/general-purpose/dsv5-series) | Standard_D2s_v5 | 2 | 8 | 4 | 2 | No | Required |
| Dsv5 | Standard_D8s_v5 | 8 | 32 | 16 | 4 | No | Required |
| [Esv5](https://learn.microsoft.com/en-us/azure/virtual-machines/sizes/memory-optimized/esv5-series) | Standard_E2s_v5 | 2 | 16 | 4 | 2 | No | Required |
| [Fsv2](https://learn.microsoft.com/en-us/azure/virtual-machines/sizes/compute-optimized/fsv2-series) | Standard_F2s_v2 | 2 | 4 | 4 | 2 | Yes | Supported |

All entries support Premium storage and the catalog's x64 Gen2 Standard profile. No throughput, temporary disk contents, CPU credits, guest drivers or performance are simulated. The size selector checks attachment counts and acceleration. Resizing across temporary disk capabilities is excluded. See [resize guidance](https://learn.microsoft.com/en-us/azure/virtual-machines/resize-vm).

## Offline placement profile

East US and West Europe expose logical zones 1, 2 and 3. West US 2 exposes only regional placement for practice. F2s_v2 is selectable only in regional East US. The simulator caps managed fault domains at three in East US and two in the other training regions. Update domains range from one to twenty. These deliberately limited profiles do not assert live Azure availability, capacity, price, quota or physical placement.
