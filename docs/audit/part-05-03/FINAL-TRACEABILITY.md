# Final traceability · 372 unchanged criteria

[Part 5.1](../part-05-01/REQUIREMENTS-TRACEABILITY.md) → [Part 5.2](../part-05-02/UPDATED-TRACEABILITY.md) → targeted Part 5.3. All rows not listed below retain their 5.2 result, evidence and test links. No denominator changes or scope removals. Completion measures acceptance criteria, not AZ-104 coverage.

Phase | Complete | Partial | Broken | Unverified | Verified
---|---:|---:|---:|---:|---:
5.1|268|86|2|16|72.0%
5.2|333|39|0|0|89.5%
5.3|350|22|0|0|94.1%

Missing, not connected and out of scope remain zero. Of 24 criteria needing checks, 17 are now complete and seven retain partial visual evidence. The other 15 are [12 simulation limits](SIMULATION-LIMITATIONS.md) and [three deferred features](DEFERRED-FUNCTIONALITY.md). See [measured results](results.txt) and [visual comparisons](VISUAL-REVIEW.md). All visual acceptance remains with the owner.

ID|Original criterion|5.2|5.3|Implementation, evidence or remaining gap
---|---|---|---|---
7.19|English UI is maintained.|PARTIAL|COMPLETE|Shared layout and literal English controls · Turkish Chrome locale reported lang=en, English Home and VNet validation. Browser chrome and OS formatting excluded.
11.3|Reference-based navigation width.|PARTIAL|COMPLETE|Portal menu · 216 CSS px compared with 214 px Microsoft menu crop.
11.4|Compact menu rows.|PARTIAL|COMPLETE|Primary links · 31 CSS px compared with roughly 32 px reference spacing.
11.7|Recognizable Azure-style service presentation.|PARTIAL|COMPLETE|Home, All services and NSG list · colored mapped icons, accessible labels and normal service links. Sheet 1 and PortalTests.
11.8|Compact typography.|PARTIAL|COMPLETE|Shared compact type · measured 13px body and inspected dense tables. Exact typeface equivalence excluded.
11.9|Azure-style tables.|PARTIAL|COMPLETE|Shared list and NSG table · matching seven-column sequence, filter interaction and protected defaults. Sheet 2 and mixed.
11.10|Azure-style command bars.|PARTIAL|PARTIAL|NSG toolbar · Refresh/Delete sit above Add and toggle. Native selection and command placement only partially matched.
11.11|Azure-style resource blades.|PARTIAL|PARTIAL|Network and compute blades · compared NIC and NSG navigation. Single-IP inline editing differs and VM reference coverage is incomplete.
11.12|Azure-style creation wizards.|PARTIAL|PARTIAL|Group, VNet and VM wizard · tested tab traversal, validation and commit. Missing screen-specific references for some field order and defaults.
11.13|Correct Home layout.|PARTIAL|PARTIAL|Home · current four-section layout compared with owner profile. Exact current personalized reference unavailable.
11.18|Home shortcut ordering.|PARTIAL|PARTIAL|Index shortcuts · order recorded in results.txt. A current authoritative personalized order was unavailable.
11.20|Marketplace-style Create a resource page.|PARTIAL|PARTIAL|Create a resource · categories, search, products and service actions verified. No current full marketplace comparison.
11.21|Native-style validation messages.|PARTIAL|PARTIAL|CreateNetwork and CreateGroup · disabled submission and English alerts demonstrated. Native message placement and text remain unconfirmed.
12.9|Existing subscription selection.|PARTIAL|COMPLETE|CreateNetwork and network.js · switched between two synthetic subscriptions, cleared prior group, confirmed review and queried persisted secondary owner.
12.11|Virtual network name validation.|PARTIAL|COMPLETE|NetworkResource.Validate · guardrails exercised 1, 2, 64, 65 characters, leading underscore, invalid slash, trailing punctuation and allowed underscore.
14.17|Supported service tags.|PARTIAL|PARTIAL|Documented training limit
14.23|Associated NIC listing where implemented.|PARTIAL|COMPLETE|NSG Network interfaces · mixed searches generated NSG, opens attached NIC from populated list, checks 10.10.1.4.
15.13|Supported connectivity settings.|PARTIAL|PARTIAL|Documented training limit
15.15|Address space dependency validation.|PARTIAL|PARTIAL|Documented training limit
16.19|Supported simulation limitations.|PARTIAL|PARTIAL|Documented training limit
18.7|Management.|PARTIAL|PARTIAL|Deferred VM wizard tab
18.8|Monitoring.|PARTIAL|PARTIAL|Deferred VM wizard tab
18.9|Advanced.|PARTIAL|PARTIAL|Deferred VM wizard tab
18.15|vCPU and memory specifications.|PARTIAL|PARTIAL|Documented training limit
18.16|Image and size compatibility.|PARTIAL|PARTIAL|Documented training limit
18.17|Administrator account configuration.|PARTIAL|PARTIAL|Documented training limit
18.33|Provisioning state.|PARTIAL|PARTIAL|Documented training limit
18.34|Billing concept explanations.|PARTIAL|PARTIAL|Documented training limit
19.4|OS disk management.|PARTIAL|PARTIAL|Documented training limit
19.6|Supported disk types.|PARTIAL|PARTIAL|Documented training limit
22.6|Membership restrictions.|PARTIAL|COMPLETE|ComputeService.Find and set selector · cross-subscription and wrong-region set rejected, valid set used, incompatible selection cleared.
22.8|Availability Zone selection.|PARTIAL|COMPLETE|VM Basics · compute selects Zone 1 and checks Overview, unavailable regional choice disabled.
22.9|Zone compatibility.|PARTIAL|COMPLETE|ComputeCatalog and ComputeService · zone 4, incompatible disk and public IP rejected. Offline profile only.
23.14|Explicit unsupported conditions.|PARTIAL|PARTIAL|Documented training limit
28.8|No unexpected telemetry.|PARTIAL|COMPLETE|Program and runtime asset paths · no configured telemetry exporter found, page request monitoring clean across seven workflows.
28.14|Safe database access.|PARTIAL|COMPLETE|Infrastructure · inspected EF and parameterized writes, encoded tag round trip, rollback, migration and FK checks passed.
28.15|Resource ownership and scope validation.|PARTIAL|COMPLETE|Networks.Create and ComputeService.Find · secondary persisted owner and negative PlacementRejectsIncompatibleScope tests.
28.16|Secure error handling.|PARTIAL|COMPLETE|Program exception handler · ExceptionResponseExcludesInternalDetails confirmed generic 500 with no internal marker.
28.18|Intended local-only security boundaries.|PARTIAL|COMPLETE|LocalBindings and local DB · four loopback startup paths, negative construction tests, no cloud actions. OS-user segregation is outside the local simulator boundary.
