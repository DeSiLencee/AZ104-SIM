# Part 3.2 verification — 2026-12-17

## Evidence and scope

Used the [Azure Portal overview](https://learn.microsoft.com/en-us/azure/azure-portal/azure-portal-overview) and [portal preferences](https://learn.microsoft.com/en-us/azure/azure-portal/set-preferences); downloaded and visually inspected the docked-navigation and Appearance screenshots in a temporary directory. Measured their image bounds with `sips`. No Microsoft image was committed. [Fluent 2](https://fluent2.microsoft.design/) was reviewed as a supplementary design reference. [Manage resource groups](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/manage-resource-groups-portal) and [Microsoft AZ-104 labs](https://github.com/MicrosoftLearning/AZ-104-MicrosoftAzureAdministrator) informed workflow naming; see the earlier screen-specific [Part 3 report](../part-03/VERIFICATION.md) for source coverage of the remaining resource views. Entra, Microsoft 365, Intune and Defender reference families remain documented, not implemented.

[UI comparison](UI-COMPARISON.md) records image sizes, evidence limits and the paired captures. Menu organization is verified against official references; full Home and authenticated blade appearance are partially verified. The four-section Home and initial service ordering follow the supplied training profile. The shared Razor layout applies the compact chrome to existing pages without changing their internal workflow, server handlers, migrations or storage.

## Regression

- Restore succeeded. Debug and Release built all five projects, each with zero warnings and errors. Both xUnit configurations passed 23 tests with zero failures or skips: the 22 existing test cases were retained and Home coverage was added. The catalog invariant was updated for ten navigation-only destinations.
- NuGet.org reported no known vulnerable project packages including transitives. No dependencies were added.
- In an isolated localhost Release session, Playwright verified Home, the training favorites default, sequential G then / search, keyboard Recent/Favorite selection, resource group create/delete, a recent resource's star, favorite persistence after reload, and disappearance after deletion. The existing portal smoke also passed on the isolated origin: menu and global search, favorite service toggling/persistence, notifications, dark theme and Cloud Shell. The successful runs reported no browser console errors, failed asset responses or unexpected outbound requests.
- The normal 5100 process was already in use and remained untouched. The updated Release build was verified on a separate loopback endpoint, port 5101, with its own SQLite directory and without changing the application's default port.

No Part 4 work was performed. Awaiting owner visual approval.
