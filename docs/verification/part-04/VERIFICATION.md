# Part 4 verification · 18 December 2026

Part 3.3 approval was supplied in the Part 4 request. Part 5 was not started. See [references](REFERENCE-SOURCES.md), [visual comparisons](UI-COMPARISON.md), [screenshots](screenshots/), [design](../../NETWORKING.md), [scope limits](../../NETWORKING-SIMULATION-LIMITATIONS.md) and [labs](../../labs/part-04-networking.md).

## Automated verification

Initial and final commands at the solution root

```sh
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore
dotnet build AzureScope.sln -c Release --no-restore
dotnet test AzureScope.sln -c Debug --no-build --no-restore
dotnet test AzureScope.sln -c Release --no-build --no-restore
dotnet list AzureScope.sln package --vulnerable --include-transitive
```

Both builds compiled all five projects with zero warnings or errors. The baseline passed 24 cases per configuration. Final Debug and Release each passed 65 with zero failures or skips. The existing tests remain, with the catalog, creation link and migration count expectations advanced to Part 4. The [new tests](../../../tests/AzureScope.Tests/NetworkTests.cs) add 41 cases. NuGet.org reported no known vulnerable packages in the direct or transitive graph for any project.

Migration verification applied the previous migration SQL and history entry to a temporary database, created a tagged group, reopened with the new migration, checked the prior tag and verified no networking seed rows. This avoids targeting a legacy twelve-digit migration ID unsupported by EF's normal target lookup. SQLite integrity returned ok and the foreign key check returned no violations. A rejecting event trigger rolled back network and deployment writes. Additional tests cover stale versions, association region checks, cascade with internal dependencies and rejection for external references. A regression check caught an overly broad SQLite constraint handler during development. The final handler distinguishes foreign key failures from audit trigger failures.

## Chrome and Playwright

Used isolated solution copies with their own SQLite files. Only the temporary localhost port changed, using 5140 for initial verification and 5141 for final verification. Started with dotnet run --project src/AzureScope.Web. Home returned HTTP 200. Listener inspection showed 127.0.0.1 and ::1 only. No learner database copy, mutation or learner process restart was required.

[Portal smoke](../../../tests/browser/portal-smoke.mjs) and [networking workflow](../../../tests/browser/networking.mjs) passed on the final build. The latter requires a disposable server and a new Playwright page. Pass the local base URL and output directory to verifyNetworking. It creates its own resource group and removes it after exercising wizard creation, subnet errors, address changes, tags, custom rule edits and deletion, default protection, associations, blocked deletion, paired links, overlap rejection, direct deletion and group cascade. It also checks traffic, search, favorites, recent resources, deployment history and theme. No console or page errors, HTTP failures or unexpected outbound requests were observed.

The final 42 PNGs include rule and subnet tables at 1140×522, 1366×768, 1759×832, 1920×1080 and 2560×1440. No document overflow was reported for recorded views. Screens were inspected using contact sheets. The final database contained zero groups and networks, four simulated deployment history records, 29 succeeded and three deliberately failed management events. SQLite integrity returned ok with no foreign key violations.

## File map

- Core added Network.cs. Simulation added Networks.cs and Policy.cs.
- Infrastructure added NetworkStore.cs and Migrations/202612180001_Networking.cs. AppDbContext and ManagementStore register entities and enforce dependencies.
- Web added CreateNetwork, Network and Traffic Razor page pairs, _Network, _NetworkEditor and _Deployments partials, and network.js. Updated Program, ServiceCatalog, ResourceViews, shared imports, layout, blade, resource list, tag and group partials, Home, CreateResource, Service, ActivityLog, GroupDetail and site.css.
- Tests added NetworkTests.cs and networking.mjs and updated ManagementTests.cs and PortalTests.cs.
- Documentation updated README, ARCHITECTURE, ROADMAP, SERVICE-CATALOG and AZURE-FIDELITY, with networking guides, exercises, evidence and captures linked above.
