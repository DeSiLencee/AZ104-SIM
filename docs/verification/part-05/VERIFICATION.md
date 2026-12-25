# Part 5 verification · 18 December 2026

[Compute guide](../../COMPUTE.md) · [Scope](../../COMPUTE-SIMULATION-LIMITATIONS.md) · [Images](../../VM-IMAGE-CATALOG.md) · [Sizes](../../VM-SIZE-CATALOG.md) · [Labs](../../labs/part-05-compute.md) · [Official evidence](REFERENCE-SOURCES.md) · [UI comparison](UI-COMPARISON.md) · [Screenshots](screenshots/)

## Builds and tests

Ran the following from the solution root before development and after the final changes.

```sh
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore
dotnet build AzureScope.sln -c Release --no-restore
dotnet test AzureScope.sln -c Debug --no-build --no-restore
dotnet test AzureScope.sln -c Release --no-build --no-restore
dotnet list AzureScope.sln package --vulnerable --include-transitive
```

The five projects built with zero warnings and errors in both configurations. Baseline 65/65. Final 101/101 in each configuration, zero skips and failures. Existing availability and migration-count assertions advanced to Part 5. [ComputeTests](../../../tests/AzureScope.Tests/ComputeTests.cs) adds 36 cases. The NuGet.org audit reported no known vulnerable packages across the five projects including transitive dependencies.

## Data, browser and runtime checks

Applied the two existing migrations and their EF history to a disposable SQLite file. Created a representative subscription, resource group, VNet and subnet. Reopened with 20261218000200_Compute, confirmed the prior VNet identifier, no seeded compute resources, integrity ok and no foreign key violations. No learner database was opened for these tests. Triggered a failed deployment to verify rollback. Tested concurrent private address collision, versioned changes and cascade cleanup. An initial cascade failure was corrected by deleting compute dependents before subnets. The isolated test and browser cleanup subsequently passed.

Ran dotnet run --project src/AzureScope.Web in temporary copies on localhost ports 5151 and 5152, changing only the temporary startup port. Final listener inspection showed 127.0.0.1 and ::1 only. GET / returned HTTP 200. Both temporary listeners stopped. The pre-existing learner application on 5100 was left running unchanged.

Playwright in Chrome passed [portal smoke](../../../tests/browser/portal-smoke.mjs), [networking](../../../tests/browser/networking.mjs) and [compute](../../../tests/browser/compute.mjs) in fresh contexts. Supply verifyCompute with a new page, disposable base URL and screenshot output directory. The script creates and deletes its own group. It checks Windows and Linux workflows, lifecycle, resize, disks, NICs, NSG and effective rules, availability set, public IP, traffic, search, recent resources, favorites, themes and deletion. No unexpected outbound requests, HTTP failures, page errors or console errors were observed on the final run. No password or private key fields, browser traces or real cloud services were used.

The final browser database had zero compute resources, networks and groups after cleanup. Integrity returned ok. The foreign key check returned no rows. Activity history retained 81 successful and four failed events from combined workflows including deliberate invalid operations.

## Change map

- Core added Compute.cs. Infrastructure added ComputeStore and the Compute migration, with AppDbContext and ManagementStore integration.
- Simulation added ComputeService, ComputeCatalog and VmTraffic. Networks and Policy now enforce NIC dependencies, transactional group deletion and four-layer policy checks.
- Web added CreateCompute and Compute Razor pages, _Compute and _DataDisk, ComputeViews and compute.js. Updated DI, catalog, shared blades, lists, group views, search, Home, Marketplace, activity, traffic, networking and styles.
- Tests added ComputeTests and compute.mjs. Documentation covers the supported profile, reference limits, ten manual scenarios and remaining AZ-104 gaps. Part 6 was not started.
