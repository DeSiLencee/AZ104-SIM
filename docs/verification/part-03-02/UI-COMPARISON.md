# Part 3.2 — Reference comparison

## Baseline audit (before implementation)

Inspected Microsoft Learn's [docked-menu image](https://learn.microsoft.com/en-us/azure/azure-portal/media/azure-portal-overview/azure-portal-overview-portal-menu-expandcollapse.png) (273 × 270 px) and [Appearance image](https://learn.microsoft.com/en-us/azure/azure-portal/media/set-preferences/azure-portal-settings-appearance.png) (954 × 567 px) on 2026-12-17. The menu crop shows a white surface, left-aligned small icons, unboxed rows, a Favorites divider and collapse control. Appearance shows both menu modes. Neither image establishes a CSS-pixel width for a full current Home page.

| Area | Baseline discrepancy |
| --- | --- |
| Header | Tall, dark navy bar; not the compact blue global chrome used in the training target |
| Navigation | Wider dock and explicit opt-in; no default training service profile |
| Home | Standalone Home title; only three content sections; old service order |
| Resources | Recent-only table, no separate Favorite view or centered empty-state action |
| Navigate and Tools | Stacked launcher treatment in Navigate; no Tools links |
| Shared pages | Old background, chrome and menu width inherited across resource workflows |

The public screenshots inform menu structure and visual density. The owner's specified four-section Home and service ordering are the training profile, not a claim that every live Azure tenant has this Home layout.

## Implemented comparison

| Viewport | Before | After |
| --- | --- | --- |
| 1366 × 768 | [Before](screenshots/before/1366x768.png) | [After](screenshots/after/1366x768.png) |
| 1759 × 832 | [Before](screenshots/before/1759x832.png) | [After](screenshots/after/1759x832.png) |
| 1920 × 1080 | [Before](screenshots/before/1920x1080.png) | [After](screenshots/after/1920x1080.png) |
| 2560 × 1440 | [Before](screenshots/before/2560x1440.png) | [After](screenshots/after/2560x1440.png) |

After inspection, the header is compact, the notice no longer sits underneath the dock, and Home has the four specified sections with a compact empty-state action. DOM measurements at all four configured viewports: 40 px header, 216 px dock, 31 px navigation rows, ten service links on one row and no horizontal overflow. Earlier integrated-browser before captures sometimes show blank right-hand space because the screenshot viewport resized before the embedded renderer; compare them qualitatively, not via a pixel score. The isolated environment was empty for both capture sets.

The AzureScope blue, typography fallback, original monochrome service symbols, simulator notice and account are intentional differences. Microsoft Learn's [icon guidance](https://learn.microsoft.com/en-us/azure/architecture/icons) is for diagrams and documentation, so the icon pack was not reused as product UI. Some launcher symbols represent a family rather than a specific service. No Microsoft screenshot or font is shipped. Authenticated tenant layouts, full Home geometry, preview toolbar composition and Windows font rendering are unverified.
