# Part 3 verification — 2026-12-17

## Baseline and implementation

Reviewed the five-project solution, both configuration mappings, existing package graph, Part 1.1 and Part 2 reports, startup/SQLite initialization, catalog, shared list and blade, notifications and the previous empty Recent resources view. Before changing code, the seven existing tests passed. No blocking foundation issue was found.

The additive `202612170001_ResourceManagement` migration creates typed SQLite tables for tenants, subscriptions, groups, tags, management events, recent access, dependency guards and deployment metadata/operations. The migration test adds a pre-existing marker table, migrates, reopens the database, and verifies the marker, stable IDs and idempotent training seed. Runtime verification used a separate content root; the learner's ordinary database was not used for scenario data.

## Automated verification

Ran restore; Debug and Release builds; Debug and Release xUnit suites; and NuGet.org vulnerability listing including transitive dependencies. Both builds compiled all five projects. Both test configurations ran 22 cases (22 passed, zero failed or skipped). Coverage includes name and tag boundaries, Unicode duplicates, cross-subscription names, isolation, restart persistence, migration, rollback, concurrent create, dependency guard, ARM parsing, antiforgery, empty deployments and catalog/routes. Existing route tests now verify the three activated destinations rather than expecting them to remain planned; other planned/unsupported and no-provisioning checks still run. NuGet reported no vulnerable packages, and no new packages or configuration overrides were introduced.

## Browser, restart and practice

The isolated app responded with HTTP 200 at localhost:5100. The browser exercised creation with West Europe and two tags, rejected invalid review and a differently cased duplicate, edited tags, inspected provisioning properties and an ARM ID, created the same name in the secondary subscription in East US, and verified the scoped list. It checked notification text after creation, resource search, Recent resources, Activity log and empty Deployments. An incorrect deletion confirmation was rejected; the correct confirmation removed the secondary resource group and its recent entry while keeping its delete event. Restarting the app using the same disposable database in Release preserved both subscription IDs, the remaining group, its tag values (including whitespace) and the delete event.

The final browser checks saw no console errors, local asset failures or unexpected outbound requests. The Part 2 browser smoke test also passed again against Release (navigation, aliases, keyboard search, favorites, notifications, theme reload and Cloud Shell). The Resource groups list had no horizontal overflow at 1366×768, 1920×1080 and 2560×1440. This is not a comprehensive keyboard or screen-reader audit. Exercise instructions are in [PART-03-PRACTICE.md](../../training/PART-03-PRACTICE.md).

## Screen comparison

Use the [official reference index](../../REFERENCES.md) for the Microsoft Learn sources reviewed on 2026-12-17. No authenticated portal session or live tenant-specific layout was verified. The images below are AzureScope captures only.

| Screen and capture | Azure Portal training path | AzureScope path and differences |
| --- | --- | --- |
| [Subscriptions](screenshots/01-subscriptions.png), [Overview](screenshots/02-subscription-overview.png) | All services → Subscriptions → select subscription | `/services/subscriptions` → detail blade. Local simulator-only secondary setup, no billing/transfer or directory settings. Exact column order and menu placement unverified. |
| [Group list](screenshots/03-resource-groups-empty.png), [Subscription filter](screenshots/15-subscription-filter.png) | Resource groups → select/filter subscription and location | `/services/resource-groups`; remembered local checkbox filter, not Azure directory and subscription filtering UI. |
| [Basics](screenshots/04-basics.png), [Validation](screenshots/05-validation-error.png), [Tags](screenshots/06-tags-step.png), [Review](screenshots/07-review.png) | Resource groups → Create → Basics → Tags → Review + create | `/resource-groups/create`; matching workflow stages, subset of public cloud regions and simple form controls. No policy or authorization evaluation. |
| [Overview](screenshots/08-group-overview.png), [Edit tags](screenshots/10-edit-tags.png) | Resource groups → select group → Overview / Tags | Local group blade; empty contained-resources table. Only local supported actions work; IAM, Policies, Locks and Resource visualizer explain unavailability. Exact menu ordering unverified. |
| [Notifications](screenshots/09-notification.png) | Header → Notifications | Local operation outcome, not Azure deployment progress or tenant notifications. |
| [Activity log](screenshots/11-activity-log.png), [Dark](screenshots/17-dark-activity.png) | Group/subscription → Activity log | `/activity-log` with local filters and expandable details. No Azure Monitor ingestion, retention emulation or export. |
| [Deployments](screenshots/12-deployments.png) | Resource group → Deployments | Empty state; direct resource group writes do not create template deployment records. |
| [Recent](screenshots/13-recent.png), [Search](screenshots/14-resource-search.png) | Home → Recent resources / header search | Persisted group accesses, and distinct local resource results. No service history masquerading as Azure resources. |
| [Delete](screenshots/16-delete-confirmation.png) | Resource group → Delete resource group → confirm name | Blade confirmation and restrictive empty-group deletion. No cascade orchestration for future child resource types. |
| [Restart](screenshots/18-restart-tags.png) | Resource group → Tags | Screenshot after Release restart using the same disposable SQLite database. |

## Limitations

No virtual networks or other Part 4+ resources, Entra directory administration, RBAC, billing, policy evaluation, locks, CLI execution or real ARM template deployments. The migration is hand-authored and additive; future migrations should baseline the existing mapped schema before scaffolding schema changes. Windows runtime and live portal parity were not tested.
