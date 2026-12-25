# Part 2 verification — 2026-12-17

## Foundation and regression

Before edits, verified all five Debug/Release solution mappings, existing architecture and SQLite startup configuration. The baseline Debug build compiled five projects without warnings, all three existing tests passed, and the NuGet.org audit reported no known vulnerable packages.

After implementation, ran restore, Debug and Release builds, Debug and Release tests, and the transitive NuGet audit. Each build emitted all five DLLs, with zero errors or warnings and no MSB4121. In each configuration, all seven xUnit tests were discovered and passed (zero failed/skipped). The NuGet.org audit reported no vulnerable dependencies in any project. Existing tests and the SQLite model were unchanged.

`dotnet run --project src/AzureScope.Web` starts the local application at [localhost:5100](http://localhost:5100). Browser navigation to Home, All services, and All resources returned HTTP 200. The tests walked all 33 service routes, checked planned/unsupported messaging, and confirmed 404 for an unregistered service, the production blade preview, and attempts to retrieve the SQLite file through static serving.

## Browser checks

Executed in the integrated browser via Playwright, with no console errors, failed local asset responses, or unexpected outbound requests during the interaction run. Tested menu navigation, category and service filtering, favorite add/remove and reload persistence, notifications and dismissal, settings and dark theme reload persistence, search by name and aliases, empty results, keyboard selection and click-outside dismissal, Cloud Shell open/close and non-execution notice, and blade navigation/filtering. Home, All services, and All resources had no horizontal document overflow at 1366×768, 1920×1080, 2560×1440, or 390×844.

Preferences are localStorage-backed; reload persistence was exercised. A separate browser-process restart was not tested. The reusable [browser smoke script](../../../tests/browser/portal-smoke.mjs) can be called with a Playwright page in a fresh context against the running app. Playwright is not an app dependency.

## References and screen comparison

Reviewed Microsoft Learn and MicrosoftLearning sources documented in [REFERENCES.md](../../REFERENCES.md) on 2026-12-17. The signed-in live portal was not inspectable, and no credentials were requested. Comparisons concern documented navigation and published reference examples, not live tenant settings or measured pixel parity.

| Screen | AzureScope path | Official reference | Implemented / difference |
| --- | --- | --- | --- |
| [Home](screenshots/01-home.png) | Home | [Portal overview](https://learn.microsoft.com/en-us/azure/azure-portal/azure-portal-overview) | Service shortcuts and recent resources; no tenant content, counts or account-specific links. Exact shortcut arrangement unverified. |
| [Navigation](screenshots/02-navigation.png) | Header → Portal menu | Portal overview | Global flyout and separate Favorites; reduced fixed entries, unverified tenant favorites defaults. |
| [All services](screenshots/03-all-services.png) | Menu → All services | Portal overview | Browsable categories, filter and favorites; taxonomy, iconography and order differ or are unverified. |
| [Search](screenshots/04-search.png) | Header search | Portal overview | Service and external documentation sections; local alias ranking only, no Azure index or resource results. |
| [Service](screenshots/05-service.png) | All services → Virtual machines | Portal overview, [AZ-104 labs](https://github.com/MicrosoftLearning/AZ-104-MicrosoftAzureAdministrator) | Service title and availability notice, no real configuration pane. |
| [Resource list](screenshots/06-resource-list.png) | All services → All resources | [Resource filtering](https://learn.microsoft.com/en-us/azure/azure-portal/manage-filter-resource-views) | Context bar, filters and empty table; saved views, export and Resource Graph omitted. |
| [Blade preview](screenshots/07-blade-preview.png) | Development-only route | Portal overview | Left grouped menu, active section, filter, detail pane; not a claimed menu for a real resource type. |
| [Create](screenshots/08-create.png) | Menu → Create a resource | Portal overview | Service shortcuts only, no marketplace search, offers or creation wizards. |
| [Dashboard](screenshots/09-dashboard.png) | Menu → Dashboard | [Dashboard guide](https://learn.microsoft.com/en-us/azure/azure-portal/azure-portal-dashboards) | Empty workspace; no tiles, editing or sharing. |
| [Notifications](screenshots/10-notifications.png) | Header → Notifications | Portal overview | Local page-scoped notices only; live notice styling and layout unverified. |
| [Settings](screenshots/11-settings.png) | Header → Settings | [Portal settings](https://learn.microsoft.com/en-us/azure/azure-portal/set-preferences) | Local appearance and menu preference only; compact panel, no directory switching. |
| [Cloud Shell](screenshots/12-cloud-shell.png) | Header → Cloud Shell | [Cloud Shell overview](https://learn.microsoft.com/en-us/azure/cloud-shell/overview) | Lower terminal-style panel; no prompt, selector, storage, authentication or execution. |
| [Dark theme](screenshots/13-dark.png) | Settings → Dark | Portal settings | Local token palette; colors intentionally distinct from the Azure Portal. |

Screenshots show AzureScope only. AzureScope branding, navy header, layout measurements, fallback symbols and empty states are not exact Azure Portal replicas. Windows browser execution, live portal pixel parity, individual authenticated service workflows and exhaustive accessibility auditing were not verified.

## Acceptance

Part 1.1 mappings and dependency fixes remain intact. The shell, local navigation, preferences, panels, and reusable views are implemented without new dependencies, credentials, Azure management requests, fake resources or command execution. The UI is English. Part 3 and all resource simulation are outside this implementation.
