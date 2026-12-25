# Architecture

`AzureScope.Web` hosts Razor Pages, startup, dependency injection and static assets. `AzureScope.Core` is reserved for domain abstractions and has no project dependencies. `AzureScope.Infrastructure` owns EF Core, SQLite configuration and database initialization. `AzureScope.Simulation` will own explicitly simulated Azure behavior. `AzureScope.Tests` contains unit and integration verification.

Part 1 creates an empty EF Core context intentionally; Azure resource schema belongs to later phases. From the web content root the resolver looks for the solution root and places the database at `data/azurescope.db` there. A deployment without a solution file uses its content root instead. Startup uses `EnsureCreated` for the empty database; switch to EF Core migrations before introducing a resource schema.

Part 2 is entirely in the Web presentation layer. Razor Pages use a centralized typed service catalog and shared layout, resource-list and blade partials. The shell serializes only catalog metadata for offline filtering and search; browser-local preferences never enter the simulation database. See [Portal UI](PORTAL-UI.md).

Part 3 replaces the empty startup schema with an additive SQLite migration. Core defines the hierarchy and store contract, Infrastructure implements persistence, Simulation owns lifecycle validation and operations, and Web hosts the Razor workflows. The search shell now includes persisted local group projections. See [Resource management](RESOURCE-MANAGEMENT.md).

## Part 4

[Networking](NETWORKING.md) uses a typed network aggregate and relational children in Core, scoped EF stores in Infrastructure, Networks and Policy in Simulation, and Razor forms and lists in Web. ManagementStore and NetworkStore share the request DbContext. A single SaveChanges commits mutations, events and creation records together. Resource versions guard child updates. Hypothetical endpoint IDs reference subnets. Future device allocations can use Cidr.Available before separate allocation and dependency checks. No devices or data-plane calls are present.

## Part 5

Core defines typed compute resources and the store contract. Infrastructure adds the ComputeResources table, versioned relationships and allocation indexes. Simulation handles ComputeService, ComputeCatalog, Allocation and VmTraffic. Web provides list projections, creation forms and service-specific blades. See [compute](COMPUTE.md).

## Directory administration

[Microsoft Entra](ENTRA.md) runs in the same host and SQLite database. Pages/Entra selects its own layout, CSS, navigation and scripts. The Azure catalog overview remains in the Azure layout. DirectoryService uses IDirectoryStore and TimeProvider. DirectoryStore persists tenant-linked users and directory events in the same transaction. User lifecycle operations have no ARM resource scope or authorization effects.
