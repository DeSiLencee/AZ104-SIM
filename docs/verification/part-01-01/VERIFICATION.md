# Part 1.1 — Foundation verification

Verified on 2026-12-17 on macOS arm64 with .NET SDK 10.0.404 and .NET/ASP.NET Core runtime 10.0.15. Windows execution was not tested.

## Release correction

The solution declared Release but had only Debug project mappings. MSBuild emitted one MSB4121 per project and returned success without compiling any projects. Added Release `ActiveCfg` and `Build.0` mappings for all five projects; existing Debug mappings, GUIDs, project references and solution format are unchanged.

## Clean builds and tests

Cleaned both configurations, restored, then built each with `--no-restore`. Both builds had zero warnings (including no MSB4121) and zero errors. Each build printed the output for all five projects. The following assemblies were also confirmed on disk, in each project's own `bin/Debug/net10.0/` and `bin/Release/net10.0/`:

- `AzureScope.Web.dll`
- `AzureScope.Core.dll`
- `AzureScope.Infrastructure.dll`
- `AzureScope.Simulation.dll`
- `AzureScope.Tests.dll`

Ran the existing xUnit suite via VSTest with `--no-build --no-restore`.

| Configuration | Discovered and executed | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: | ---: |
| Debug | 3 | 3 | 0 | 0 |
| Release | 3 | 3 | 0 | 0 |

## NuGet audit

Ran the full direct/transitive package inventory and vulnerability listing against [NuGet.org](https://api.nuget.org/v3/index.json). The baseline reported three affected packages, all transitive: 13 unique high-severity advisories and one moderate advisory. SQLite was reported in Infrastructure, Web and Tests; the cryptography packages were reported only in Infrastructure.

- SQLite path: `Microsoft.EntityFrameworkCore.Sqlite` → `SQLitePCLRaw.bundle_e_sqlite3` → `SQLitePCLRaw.lib.e_sqlite3` 2.1.11.
- Cryptography path: `Microsoft.EntityFrameworkCore.Design` → `Microsoft.Build.Tasks.Core` 17.14.28 → `System.Security.Cryptography.Pkcs` and `System.Security.Cryptography.Xml` 9.0.0. Xml also depends on Pkcs. This was a design-time graph, not an AzureScope application endpoint.

Affected ranges and first patched versions below refer to the previously installed package branch. Pkcs and Xml are abbreviated.

| Package | Severity | Affected | Patched | Advisories |
| --- | --- | --- | --- | --- |
+| SQLitePCLRaw.lib.e_sqlite3 | High | ≤ 2.1.11 | None listed in the advisory; resolved native package 2.1.14 ships SQLite 3.54.0 (upstream fix ≥ 3.50.2) | [GHSA-2m69-gcr7-jv3q](https://github.com/advisories/GHSA-2m69-gcr7-jv3q) |
| Pkcs | Moderate | 9.0.0–9.0.20 | 9.0.21 | [GHSA-2fmv-rv2c-59x7](https://github.com/advisories/GHSA-2fmv-rv2c-59x7) |
| Pkcs | High | 9.0.0–9.0.20 | 9.0.21 | [GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx) |
| Xml | High | 9.0.0–9.0.14 | 9.0.15 | [GHSA-37gx-xxp4-5rgx](https://github.com/advisories/GHSA-37gx-xxp4-5rgx), [GHSA-6588-8gv4-xfgh](https://github.com/advisories/GHSA-6588-8gv4-xfgh), [GHSA-w3x6-4m5h-cxqf](https://github.com/advisories/GHSA-w3x6-4m5h-cxqf) |
| Xml | High | 9.0.0–9.0.17 | 9.0.18 | [GHSA-23rf-6693-g89p](https://github.com/advisories/GHSA-23rf-6693-g89p), [GHSA-8q5v-6pqq-x66h](https://github.com/advisories/GHSA-8q5v-6pqq-x66h), [GHSA-cvvh-rhrc-wg4q](https://github.com/advisories/GHSA-cvvh-rhrc-wg4q), [GHSA-g8r8-53c2-pm3f](https://github.com/advisories/GHSA-g8r8-53c2-pm3f), [GHSA-mmjf-rqrv-855v](https://github.com/advisories/GHSA-mmjf-rqrv-855v) |
| Xml | High | 9.0.0–9.0.20 | 9.0.21 | [GHSA-7hqp-7c5m-4vq6](https://github.com/advisories/GHSA-7hqp-7c5m-4vq6), [GHSA-c399-9853-6jmj](https://github.com/advisories/GHSA-c399-9853-6jmj), [GHSA-r955-8q5j-3h83](https://github.com/advisories/GHSA-r955-8q5j-3h83) |

Updated EF Core [Sqlite](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Sqlite/10.0.16), [Design](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Design/10.0.16) and InMemory from 10.0.0 to stable 10.0.16, keeping the EF packages aligned on the .NET 10 line. No new direct dependencies or audit overrides were added. The resolved SQLite bundle and native package are 2.1.14; the macOS arm64 native asset contains SQLite 3.54.0. The two affected cryptography package IDs no longer appear in the Infrastructure NuGet graph.

The post-change NuGet audit retrieved results and reported no vulnerable packages for any of the five projects. No audit or build warnings remain. This is a point-in-time dependency audit, not an audit of the installed SDK, shared runtime or operating system.

## Release runtime and SQLite

Started with `dotnet run --project src/AzureScope.Web -c Release --no-build --no-restore` after confirming port 5100 was free. The process listened only on `127.0.0.1:5100` and `[::1]:5100`. An actual request to `http://localhost:5100/` returned HTTP 200 with “Azure Training Simulator” and “Unofficial educational simulator.” The local CSS returned 200. No sign-in, credentials or Azure resources were required.

Startup successfully queried the existing root SQLite database. Read-only `PRAGMA integrity_check` returned `ok`, and `sqlite_schema` had zero entries, as expected for the foundation. The existing startup test also confirmed fresh database creation in a temporary directory. The root database is outside the web root and its HTTP path returned 404. Only the launched application was stopped; port 5100 was confirmed free afterward.

No application features, Azure services, credentials or cloud integration were added. Part 2 was not started.
