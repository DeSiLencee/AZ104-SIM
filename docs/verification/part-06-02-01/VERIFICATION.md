# Part 6.2.1 • 2026-12-23

The [prior evidence](../part-06-02/results.txt) recorded 165 tests and nine workflows. All original cases remained in place. Seven additional cases brought Debug and Release to **172 passed, zero skipped or failed in each**. All five projects built with zero warnings and errors. [Captured results](results.txt) include the original 43-step identity and 36-step group runs and the new restart checkpoint. See [test matrix](MEMBERSHIP-TEST-MATRIX.md), [defects](DEFECT-REGISTER.md), [contract](RBAC-READINESS.md) and [limitations](REMAINING-LIMITATIONS.md).

## Verification conditions

Used a disposable source copy excluding data, bin and obj on macOS. Reproduction uses the [previous build commands](../part-06-02/VERIFICATION.md) and node tests/browser/run-regression.mjs. No dependency or migration changes were needed. The last migration remains 20261222000300_DirectoryGroups. Tests include upgrades from the compute and directory schemas, forced transactional rollback, stale revision rejection, cross-tenant boundaries, antiforgery and loopback restrictions.

All nine browser modules passed on the isolated 127.0.0.1:56212 host. Nested paths, alternate paths, owner independence, dynamic changes, conversion cancellation and confirmation, deletion and restoration, list rule validation, restart persistence and existing Azure resources were exercised through ordinary navigation. SQLite integrity returned ok and foreign-key checks had no violations. No unexpected page requests, console errors, HTTP errors or page exceptions were reported. AS-01 live peering deletion and AS-02 binding protections remained covered. The host and Chrome were stopped. Three learner database files retained their original sizes and timestamps. These checks cover simulator behavior and browser traffic, not a host-wide security audit.

## Reference review

Public references were accessible on 2026-12-23. [Users and groups](https://learn.microsoft.com/en-us/entra/identity/users/) and [manage groups](https://learn.microsoft.com/en-us/entra/fundamentals/how-to-manage-groups) describe ordinary cloud group administration, separate owners and restricted security group nesting. [Dynamic rules](https://learn.microsoft.com/en-us/entra/identity/users/groups-dynamic-membership) and [validation](https://learn.microsoft.com/en-us/entra/identity/users/groups-dynamic-rule-validation) guide supported attributes, case, lists and licensing. Dynamic user membership generally requires appropriate P1 coverage. No cloud entitlement is simulated beyond local training availability.

[Change membership type](https://learn.microsoft.com/en-us/entra/identity/users/groups-change-type) documents Properties, stable IDs and recalculation on conversion to dynamic. Its reverse example stops processing without replacing members. The local retention rule and paused edge cases are explicit in the [guide](../../ENTRA-GROUPS.md). [Recovery](https://learn.microsoft.com/en-us/entra/architecture/recover-from-deletions) and [deleted groups](https://learn.microsoft.com/en-us/entra/identity/users/groups-restore-deleted) distinguish ordinary Microsoft 365 recovery from preview cloud security recovery. [Azure RBAC](https://learn.microsoft.com/en-us/azure/role-based-access-control/) and the linked eligibility sources in the contract govern terminology only.

## Owner review

Compared with the [eight prior Microsoft screenshots](../part-06-02/REFERENCES.md). Checked page width at 1366 × 768, 1920 × 1080 and 2560 × 1440. Sheets use 1366 captures from the regression run. The additional conversion test scrolls within Properties to the rule editor.

- [Groups](visual-review/01-groups.jpg) • Partially verified. All groups, creation, Overview, Properties, Members and Owners retain the Entra shell. Add now aligns with the other desktop commands. Processing controls identify the action.
- [Membership](visual-review/02-membership.jpg) • Partially verified. Add members and Add owners use the right picker. The deleted view identifies preview scope. Exact selection pane spacing remains unverified.
- [Rules](visual-review/03-rules.jpg) • Partially verified. Includes builder, syntax, selected-user validation, membership change and confirmation. Exact native warning presentation remains unverified.

Technical checks passed. Owner review remains open. No Part 6.3 implementation is included.
