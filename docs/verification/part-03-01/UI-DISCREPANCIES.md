# Screen-by-screen discrepancy register

Comparison date: 2026-12-17. The reference family is Azure Portal for all implemented screens. Source abbreviations: [Overview](https://learn.microsoft.com/en-us/azure/azure-portal/azure-portal-overview), [Settings](https://learn.microsoft.com/en-us/azure/azure-portal/set-preferences), [Lists](https://learn.microsoft.com/en-us/azure/azure-portal/manage-filter-resource-views), [Groups](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/manage-resource-groups-portal). See [reference sources](REFERENCE-SOURCES.md) for image links and additional references. A documented workflow is not a verified pixel match.

| Screen or control / navigation | Reference | Discrepancy classes and correction | Status and residual |
| --- | --- | --- | --- |
| Global header / every page | Overview | Spacing, iconography, hierarchy: compact height and icon pitch, near-central bounded search, visible desktop training account | Partially verified; AzureScope navy and controls remain distinct, no Copilot or feedback |
| Global search / header search | Overview | Spacing and layout: compact field and results aligned to it; kept resource/service/docs groups | Partially verified; local search ranking and keyboard treatment differ |
| Portal menu / header → Portal menu | Overview, Settings | Interaction, density: real desktop docked mode plus flyout and collapse; narrow screens use flyout | Verified against official reference for menu modes; exact geometry partially verified |
| Home / Home | Overview | Layout, spacing: flattened icon-over-label launcher, compact sections | Partially verified; shortcut order is training-specific |
| All services / menu → All services | Overview | Density and typography: standardized category navigation and service rows | Partially verified; exact live category taxonomy and Azure icons unverified |
| Favorites / All services → star → Portal menu | Overview | Interaction: preserve favorite addition order; kept visible selected states | Partially verified; no drag reordering or cross-device sync |
| Recent resources / Home | Overview | Table design: compact aligned header and rows | Partially verified; only real local viewed group rows |
| Create a resource / portal menu | Overview | Layout and typography: aligned existing shortcuts; no marketplace controls added | Partially verified; marketplace unsupported |
| Dashboard / portal menu | Dashboard guide | Unsupported functionality: existing empty workspace preserved with compact sizing | Partially verified; no dashboard editor or tiles |
| Subscriptions / All services → Subscriptions | Lists | Table density, command alignment: shared compact table and command row | Partially verified; exact live columns and sequence unverified |
| Subscription overview / Subscriptions → select | Overview | Hierarchy, spacing: parent breadcrumb, title block and dense navigation | Partially verified; billing and transfer unsupported; tenant-specific blade unavailable |
| Resource groups / All services → Resource groups | Groups, Lists | Table design and iconography: compact columns, distinct Create and Refresh icons | Partially verified; local subscription filter and empty rendering retained |
| RG wizard / Resource groups → Create → Basics, Tags, Review + create | Groups | Layout, labels and interaction: ordered step strip, required indicators, aligned fields, Previous and primary Next/Create, distinct validation states | Partially verified; browser-native dropdown, exact current Azure validation text unverified |
| RG overview / Resource groups → select → Overview | Groups, Overview | Breadcrumb and hierarchy: group parent, local semantic icon, compact commands and navigation | Partially verified; no child Azure resources |
| Tags / Resource group → Tags | Groups | Typography and spacing: existing blade editor preserved in new shell | Partially verified; exact editor and command arrangement unverified |
| Properties / Resource group → Properties | Groups | Layout: existing essentials retained in compact blade | Partially verified; live property ordering unverified |
| Activity log / grouping or subscription → Activity log | Activity Log guide | Density: shared command typography and filters | Partially verified; local details and event status, not Azure Monitor |
| Deployments / resource group → Deployments | Deployment history | Unsupported workflow: retained empty state rather than inventing deployments | Partially verified; no template deployment execution |
| All resources / All services → All resources | Lists | Table design: compact headers, filters and commands | Partially verified; no ordinary resource rows in this scope |
| Delete / resource group → Delete resource group | Groups, deletion article | Warning, hierarchy: semantic warning/error colors and destructive submit; explicit typed confirmation retained | Partially verified; uses blade rather than claiming current dialog geometry |
| Notifications / header | Overview | Density: divided local notifications and compact panel | Unverified live appearance; local outcomes preserved |
| Settings / header | Settings | Interaction: persisted docked and flyout modes, light and dark | Partially verified; compact simulator panel, not full Azure settings |
| Cloud Shell / header | Cloud Shell overview | Unsupported behavior: existing terminal-like panel and no execution | Partially verified; no interactive session, launch prompt or authentication |
| Light / dark themes / Settings | Settings | Colors and typography: scoped tokens, readable state accents, local Segoe UI fallback | Partially verified; no official palette claimed; system font differs by platform |
| Error, developer blade preview, and planned services | Overview (structure only) | No canonical Azure equivalent for local placeholders; styled consistently | Unverified exact appearance; no new functionality |
