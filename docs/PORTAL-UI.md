# Portal UI

The Razor layout renders the English header, fixed navigation, breadcrumbs, local account and panel containers. The portal JavaScript module handles panel dismissal, keyboard search, local notifications and preferences. CSS design tokens cover light and dark surfaces, state colors, typography and spacing. There are no external runtime assets.

| Path | Behavior |
| --- | --- |
| `/` | Home: Azure services, recently viewed local resource groups, Navigate |
| `/all-services` | Browse by category, filter and toggle favorites |
| `/services/{id}` | Registered service destination; unknown IDs return 404 |
| `/services/all-resources` | Empty shared resource list with search, filters and refresh |
| `/create` | Service shortcuts and link to the resource group wizard |
| `/dashboard` | Empty workspace; editing and sharing are unsupported |
| `/development/blade-preview` | Development-only test layout, invisible in portal navigation |

Favorites, theme and menu startup preference use `azurescope.*` browser localStorage on the local origin. They survive reload and server restart in the same browser profile, but do not synchronize across browsers. Favorites are deduplicated by ID. If localStorage is restricted, changes work in memory for the current page. Favorite changes generate actual local notifications; deployment notifications do not exist. Local notifications are page-scoped.

Global search ranks exact titles and aliases, then prefix and substring matches. Documentation results point to registered Microsoft Learn URLs and open only when selected; no remote search occurs. Future resource modules should add a separate resource results section based on actual simulated resource inventory and populate Recent resources from resource accesses, never service navigation.

Part 3 uses a separate Resources result section backed by persisted groups. Recent resources show viewed group blades, not service navigation. Subscription list/detail, resource group list/create/detail, and Activity log use the existing shell. The browser cookie for subscription filters does not change the directory or authorize operations. Resource operation notifications are carried across the immediate redirect via TempData and remain dismissible in the local panel.

Use the shared resource-list partial with service-specific column and filter names, rows, and an optional real local Create route. Its client module handles row filtering and pagination. Use the blade partial with grouped links, active entries and contextual commands supplied by the service. The preview demonstrates the layout, not the menu of any real Azure resource.

The local SVG sprite contains original outline symbols. Microsoft documents its Azure icon set for architecture diagrams and documentation; this project conservatively uses category-level fallback symbols instead of redistributing those icons as product UI. Colors, branding and iconography intentionally distinguish the simulator from Microsoft's portal.

In Part 3.1 the Razor shell declares the Azure family through `data-portal="azure"`; its token palette is scoped to that family. The existing menu preference now chooses a persistent docked menu on desktop, while narrow viewports use the flyout. Favorite order follows local insertion order. The resource group wizard retains the same server handlers and validation; the presentation separates steps, form content and actions. Follow the [family boundaries and evidence workflow](MICROSOFT-PORTAL-DESIGN-STANDARD.md) for future portals.
