# Service catalog

The typed catalog lives in the Web project's [ServiceCatalog.cs](../src/AzureScope.Web/Portal/ServiceCatalog.cs). Its 43 destinations span general/governance, identity, compute, containers, networking, storage and management/monitoring. These groups organize training content; they are not an assertion about the current Azure portal category list.

To register a service, add a unique stable lowercase slug and an entry with a verified service title, training category, description, icon symbol, lowercase aliases, AZ-104 relevance, implementation status and Microsoft Learn path. Routes are generated from IDs. Add the ID to the Home shortcuts only when relevant. All services, global search and favorite navigation consume the same catalog. Keep IDs stable to preserve saved favorites.

`Planned` means that simulation is not available and does not guarantee all product capabilities will be implemented. `Unsupported` indicates deliberate exclusion (currently Cost Management + Billing). Part 4 makes Virtual networks and Network security groups available alongside Subscriptions, Resource groups and All resources. The new lists show persisted top-level resources. Subnets, rules and peerings live on their parent blades. Network Watcher remains unavailable. The traffic tool belongs to AzureScope.

## Part 5

Available now includes Virtual machines, Disks, Network interfaces, Public IP addresses and Availability sets. All five use stable catalog IDs, existing colored symbols, scoped lists, global search and favorites. Other service statuses are unchanged.

## Part 6.1

Microsoft Entra ID is available under Identity with the stable ID `entra`. The Azure overview links to the [directory workflows](ENTRA.md). Search aliases include AAD, Azure AD, Azure Active Directory and Entra admin center. Recent services use browser-local storage.
