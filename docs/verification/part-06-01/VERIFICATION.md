# Part 6.1 verification

2026-12-22 · macOS · .NET SDK 10.0.404 · Chrome at 1366 × 768

## Execution

- The isolated baseline had 140 passing tests and seven permanent browser workflows. Earlier owner acceptance remains outstanding. No previous audit status changed.
- The final Debug and Release builds each reported zero warnings and zero errors. The xUnit runs each passed 152 tests with no skips. The twelve new cases cover an upgrade from the compute schema, stable subscription and directory identity, persistence, profile and manager relationships, invalid names, preview, duplicate and stale writes, disabled users, guest reset restrictions, redemption, restore conflicts and the precise UTC expiration boundary.
- The full browser regression passed mixed topology and restart, guardrails, service navigation, portal smoke, shell controls, networking, compute and Entra. The runner checked unrelated resource preservation, SQLite integrity and foreign keys. No off-origin browser requests, page errors or HTTP errors were reported.
- After the visual adjustments, the expanded Entra workflow passed separately. It navigates from Azure Home, checks recent services and alias search, edits the tenant, checks persistent navigation, creates and edits a member, toggles status, simulates reset, invites and redeems a guest, checks columns, sorting, filtering, escaped CSV, batch deletion and restoration, permanent deletion and directory audit. A final targeted run added 20 fictional users via the local form endpoint to the remaining guest and verified selection across two pages and filtering.
- Builds and browsers ran against disposable source copies excluding data, bin and obj. The three working-tree database files retained their original sizes and modification times. No learner database migration was run during testing. No Windows run, live tenant comparison or owner approval is claimed.

Reproduce using the [README](../../../README.md) test and browser commands. See the [workflow and validation rules](../../ENTRA.md) and [Microsoft sources and image dimensions](REFERENCES.md). The request ended mid-list after Timestamp in section 30. Additional event fields are local design decisions. No later phase is included.

## Visual comparison

The [22 local captures](screenshots/) use fictional data. The repeated CSV punctuation is intentional test input. Screens were reviewed at desktop size using reduced previews. Comparisons use published screenshots and article text, without authenticated portal access.

| Area | Status | Evidence and differences |
|---|---|---|
| Azure entry and tenant | Partially verified | [Azure](screenshots/azure.png), [Home](screenshots/home.png), [Overview](screenshots/overview.png), [Properties](screenshots/tenant-edit.png). Basic information, copy action and directory navigation are present. The local transition and name-only form are approximations. |
| Directory shell and Users | Partially verified | [Users](screenshots/users.png). Dark search header, gray expandable rail, secondary menu, selection, initials, filters and table. The command bar was tightened and contextual actions hidden until selection. Search scope, icons, type fallback, spacing, row density, column subset and narrow layouts differ or lack independent confirmation. |
| Wizard tab sequence and core identity labels | Verified against official reference | [Basics](screenshots/basics.png) and [Invite](screenshots/invite.png). Compared with the two Basics images. Stacked guest inputs and footer spacing were corrected. Training text replaces credential handling. |
| Wizard panels | Partially verified | [Properties](screenshots/properties.png), [Assignments](screenshots/assignments.png), [Review](screenshots/review.png). Field groups follow documentation. Exact internal field placement, manager picker, validation copy and footer behavior vary. Assignments have no selectors. |
| User details | Partially verified | [Overview](screenshots/detail.png), [Properties](screenshots/profile.png), [Edit](screenshots/edit.png). Secondary navigation, commands, tabs and editable groups are supported. Basic information uses a compact definition list. The photo area and unsupported panels are omitted. |
| Lifecycle and audit presentation | Unverified | [Deleted](screenshots/deleted.png), [Restore](screenshots/Restore-user.png), [Permanent deletion](screenshots/Permanently-delete.png), [Reset](screenshots/Reset-password.png), [Audit](screenshots/audit.png). Functional checks passed. Exact native dialogs, notification placement, retention columns and audit layout need current redacted references. Redemption is a simulator-only action. |

Visual acceptance remains open. Redacted owner screenshots of tenant editing, Deleted users, confirmation panels and Audit logs would allow closer comparison.

## Part 6.1.1 follow-up • 2026-12-22

The [traceability matrix](REQUIREMENTS-TRACEABILITY.md) records the restored instructions, upgrade checks and 43 steps. The [five contact sheets](visual-review/) reuse earlier captures with a refreshed audit view and larger desktop examples. The figures above describe the earlier baseline.

The [follow-up output](results-06-01-01.txt) includes both configurations and the configured NuGet check. All five projects built in each configuration with zero warnings and errors. All 152 previous cases and six additional cases passed in each. The first overlapping-write assertion omitted the extra UPN event and was corrected. The browser initially could not locate Alex by accessible name because initials prefixed the label. The user link now exposes the display name explicitly.

The existing eight browser modules ran in Chrome on temporary loopback port 56212. The nested Entra workflow uses the mixed test's restart while the topology exists. No unexpected page errors, console errors, HTTP errors, off-origin page requests or SQLite integrity or foreign-key failures were observed. The runner closes the host and browser in its finally block. The three learner database files retained their original sizes and timestamps. These checks cover the local simulator, not machine-wide traffic or a production security assessment.

From a clean disposable copy without data, bin or obj, run `dotnet restore AzureScope.sln`, then `dotnet build AzureScope.sln -c Debug --no-restore` and `dotnet test AzureScope.sln -c Debug --no-build --no-restore`. Repeat for Release. Run `dotnet list AzureScope.sln package --vulnerable --include-transitive` and `node tests/browser/run-regression.mjs` with the README prerequisites. The configured nuget.org source reported no known vulnerable direct or transitive dependency in any project.
