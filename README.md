# AzureScope — Azure Training Simulator

[Part 6.4B authorization enforcement](docs/AZURE-AUTHORIZATION-ENFORCEMENT.md) · [Twenty local RBAC labs](docs/labs/part-06-04-b-authorization-enforcement.md) · [Verification](docs/verification/part-06-04-b/VERIFICATION.md)

AzureScope is an unofficial, local and offline-capable educational simulator for AZ-104 preparation, Azure Portal navigation practice and infrastructure administration training. It never connects to Azure or provisions real resources.

## Stack and prerequisites

- .NET SDK 10.0
- ASP.NET Core Razor Pages, C#, EF Core 10 and SQLite
- macOS or Windows

## Commands

```sh
dotnet restore
dotnet build
dotnet test
dotnet run --project src/AzureScope.Web
```

Open <http://localhost:5100>. For a Release run, use `dotnet run --project src/AzureScope.Web -c Release`. Startup creates the `data/` directory as needed and applies additive migrations at `data/azurescope.db`, outside `wwwroot`. The fictional training directory and primary subscription are seeded once. No example resource groups are created.

## Status and limitations

Part 6.1 adds a [local Microsoft Entra directory](docs/ENTRA.md). Open **Home → Microsoft Entra ID → Open Microsoft Entra admin center**. Practice with fictional users only. [Verification and screenshots](docs/verification/part-06-01/VERIFICATION.md) cover the directory and regression tests.

Part 3 adds local subscriptions, resource group creation, tags, empty-group deletion, recent resources and management history to the Part 2 portal. No Azure authentication, credentials, management APIs or CLI processes are used. Part 4 adds [IPv4 networks, NSGs and peering](docs/NETWORKING.md), child resources, confirmed group deletion and local creation records. Try the [seven practice exercises](docs/labs/part-04-networking.md).

[Part 1.1 verification](docs/verification/part-01-01/VERIFICATION.md) records the Debug and Release builds, tests, NuGet audit, and local Release smoke test.

See [Portal UI](docs/PORTAL-UI.md), [Service catalog](docs/SERVICE-CATALOG.md) and [Part 2 verification](docs/verification/part-02/VERIFICATION.md).

See the [Part 3 practice checklist](docs/training/PART-03-PRACTICE.md), [management foundation](docs/RESOURCE-MANAGEMENT.md) and [verification](docs/verification/part-03/VERIFICATION.md).

Part 3.1 establishes the [Microsoft portal design standard](docs/MICROSOFT-PORTAL-DESIGN-STANDARD.md) and records the [UI audit and regression verification](docs/verification/part-03-01/VERIFICATION.md). The correction is presentation-only; it adds no resource types or database migrations.

### Local startup and regression (Part 5.2)

Run `dotnet run --project src/AzureScope.Web` from the solution directory. The default is http://localhost:5100. For another local port use `dotnet run --project src/AzureScope.Web -- --urls http://127.0.0.1:55100`. A different port still uses the same database. Startup logs the Web module build identifier.

Only explicit HTTP loopback URLs with a port are supported. Use localhost, IPv4 loopback or bracketed IPv6 loopback. Semicolon-separated URLs and named Kestrel endpoint URLs are checked at startup. Endpoint URLs take precedence. Wildcards, port-only configuration, paths, credentials, HTTPS and nonlocal hosts are rejected. Restart to change bindings.

Optional developer regression tooling requires Node, playwright-core, installed Chrome, sqlite3 CLI and .NET 10. From the solution root run `node tests/browser/run-regression.mjs`. It builds a fresh temporary source copy, uses 127.0.0.1:56212, stops its own host and prints the disposable evidence directory. Never target a learner instance with individual browser scripts. See [Part 5.2](docs/audit/part-05-02/REMEDIATION-REPORT.md).

Part 6.1.1 adds [ten Entra practice labs](docs/labs/part-06-01-entra-users.md), [requirement traceability](docs/verification/part-06-01/REQUIREMENTS-TRACEABILITY.md) and [owner review sheets](docs/verification/part-06-01/visual-review/).

Part 6.2 adds [Entra groups and membership rules](docs/ENTRA-GROUPS.md), [ten group labs](docs/labs/part-06-02-entra-groups.md) and [group verification](docs/verification/part-06-02/VERIFICATION.md). Open Microsoft Entra ID → Open Microsoft Entra admin center → Entra ID → Groups → All groups.
