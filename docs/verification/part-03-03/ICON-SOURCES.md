# Icon provenance

The [Azure icon guidance](https://learn.microsoft.com/en-us/azure/architecture/icons/) describes architecture diagrams and documentation. Permission to redistribute the package as interactive simulator controls was not established. No Microsoft icon files, fonts or diagrams were bundled.

[Local sprite](../../../src/AzureScope.Web/wwwroot/icons/portal.svg) contains original 24-unit vector symbols. [ServiceCatalog](../../../src/AzureScope.Web/Portal/ServiceCatalog.cs) maps each service ID to the matching svc- symbol. The older Icon property remains for category compatibility. The same local file supplies existing action outlines. No runtime fetch outside localhost is required.

| Services | Visual convention |
|---|---|
| Virtual machines, disks, storage accounts | Monitor with cube, platter, storage table |
| Resource groups, subscriptions, All resources | Bracketed cube, gold key, green tiles |
| Entra, Defender, Policy, network security groups | Faceted identity, shield with check, policy sheet, locked shield |
| Virtual networks, load balancers, interfaces, public IP | Network brackets, routing diamond, adapter, IP globe |
| App Services, Functions, SQL, Cosmos | Connected globe, bolt, database cylinder, orbit |
| Monitor, Advisor, Cost Management, Backup | Pulse gauge, light bulb, bars, clock |
| Other catalog entries | Original shapes or short labels, including DNS and VPN |

**Partially verified** for visual recognition. Exact brand shapes and colors are unverified. Short labels are less legible at menu size. Local system fonts determine text rendering.
