# Part 3.3 · 18 December 2026

**Partially verified** against public Azure Portal references. Owner visual approval pending. Part 4 has not started.

[Before](screenshots/before/) · [After](screenshots/after/) · [Comparison sheets](screenshots/comparison/) · [Screen findings and reference dimensions](UI-DISCREPANCIES.md) · [Icon sources](ICON-SOURCES.md)

Inspected 28 pairs through contact sheets and focused checks, including docked Home, flyout, Marketplace, lists, populated group and subscription blades, wizard steps, settings, search, notifications and dark theme. The first pass revealed a wrapping notice at 1140px. Retested after shortening it. The baseline favicon request returned 404. The revised layout specifies an empty local data icon.

The [Azure portal](https://portal.azure.com/) authenticated UI was unavailable. Public [Azure documentation](https://learn.microsoft.com/en-us/azure/azure-portal/) screenshots listed in the findings were downloaded for temporary inspection. Secondary sources included [Fluent 2](https://fluent2.microsoft.design/), [Fluent React](https://react.fluentui.dev/), [Fluent UI](https://github.com/microsoft/fluentui) and [AZ-104 labs](https://github.com/MicrosoftLearning/AZ-104-MicrosoftAzureAdministrator). They do not establish live screen parity.

## Regression results

- Solution restore succeeded. Debug and Release builds with --no-restore compiled all five projects with zero warnings and errors.
- Debug and Release tests with --no-build --no-restore each passed 24/24. The original 23 tests remain. The added test checks sprite IDs, marketplace availability and strip removal.
- dotnet list AzureScope.sln package --vulnerable --include-transitive reported no known vulnerable packages across the five projects.
- Ran dotnet run --project src/AzureScope.Web from separate temporary solution copies with their own data folders and only the port changed for isolation. Port 5100 was occupied. Baseline 5133, intermediate 5134 and final 5135 listened on 127.0.0.1 and ::1 only. Home returned HTTP 200. No learner database testing or migration changes.
- Chrome via Playwright passed [portal smoke](../../../tests/browser/portal-smoke.mjs). Additional browser runs exercised category and alias filtering, direct review validation, wizard navigation, creation, populated lists, properties, tags, deletion and activity history. Final run observed no console errors, failed HTTP responses or unexpected external requests.
- Tested Home, Create a resource, All services, Resource groups, Basics, Subscriptions, All resources and Activity log at 1140×522, 1366×768, 1759×832, 1920×1080, 2560×1440 and 910×418. Header measured 40 CSS pixels with no document horizontal overflow. Smaller viewport testing approximates zoom effects. Native zoom and other browsers were not tested.
- Existing learner preferences and service availability remain in place. The Marketplace subset is a training selection. No new provisioning, authentication, telemetry, external runtime assets or portal families were introduced.
