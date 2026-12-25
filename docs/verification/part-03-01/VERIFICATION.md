# Part 3.1 verification — 2026-12-17

## Baseline and scope

Reviewed the existing Razor views, shell, tokens, SVG sprite, interactions, list/blade partials, resource-group wizard and Part 2/3 evidence. The baseline xUnit suite passed all 22 cases. Part 3's resource management remains in place; this phase changes presentation and browser navigation preferences only. There were no schema, migrations, package, server-side validation, management service or learner data changes. Browser work used a disposable content root rather than the learner database.

## Reference and screenshot evidence

The [reference index](REFERENCE-SOURCES.md) lists official sources. The [discrepancy register](UI-DISCREPANCIES.md) distinguishes documented behavior, simulator approximations, and aspects of authenticated screens that remain unverified. The [permanent standard](../../MICROSOFT-PORTAL-DESIGN-STANDARD.md) defines separate portal families and evidence requirements.

- [Before captures](screenshots/before/) and [after captures](screenshots/after/) show AzureScope, not redistributed Microsoft assets. They were run against the same isolated, initially empty database, matching routes, requested 1366×768 viewport and corresponding light/dark states. The integrated browser did not consistently finish resizing its content viewport before the earliest baseline captures: some images have right/bottom clipping or blank area. Treat these as qualitative comparisons, not coordinate or pixel measurements.
- Inspected the [before Basics](screenshots/before/07-basics.png), [after Basics](screenshots/after/07-basics.png) and [after flyout](screenshots/after/02-menu.png) images. The latter two show compact header controls, the active step, labeled required fields, a contextual breadcrumb and a narrower flyout. [Blade capture](screenshots/after/13-blade.png) shows the title and parent path after creating an isolated training group.
- The live authenticated portal, exact label and command placement for tenant-specific screens, exact palettes, official service icon parity and Windows font rendering were not verified. This phase does not claim a pixel-perfect replica. Use redacted live references if a future correction depends on those details.

## Regression

Restore succeeded. Debug and Release each compiled all five projects with zero warnings and zero errors, and each ran 22 tests with no failures or skips. The NuGet.org direct/transitive security check reported no vulnerable package. The Part 2 browser smoke script passed against Release, covering search and keyboard opening, favorites, notices, themes and Cloud Shell.

Separate browser checks verified menu dock/collapse/expand, persistence after reload, and narrow flyout fallback; changing wizard steps preserved entered fields, review succeeded, the group was created and its parent breadcrumb worked, and explicit deletion returned the filtered list to its empty state. Home, Resource groups and the creation form returned HTTP 200 and did not overflow horizontally at actual 1366×768, 1920×1080 and 2560×1440 viewports. The successful browser verification recorded no console errors, missing local assets or unexpected outbound requests.

Local Release responded with HTTP 200 at localhost:5100 and listened only on 127.0.0.1 and ::1. The isolated SQLite integrity check returned `ok`, with no remaining test groups or deployment records. The verification process was stopped and port 5100 was confirmed free. No Part 4 work was performed.
