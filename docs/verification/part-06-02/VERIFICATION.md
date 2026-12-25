# Part 6.2 verification • 2026-12-22

The previous verification recorded 158 passing tests and eight browser modules. The five projects remain unchanged in structure. The follow-up adds seven group tests, extends the antiforgery test and runs a ninth browser module within the mixed topology. See [results](results.txt), [requirements](REQUIREMENTS-TRACEABILITY.md), [implementation and limitations](../../ENTRA-GROUPS.md) and [references](REFERENCES.md).

## Execution

A temporary copy excluded data, bin and obj. The browser runner creates another clean copy, binds 127.0.0.1:56212 and closes its Chrome and .NET processes. The three existing learner database files retained their sizes and modification times. The upgrade tests use disposable SQLite databases. No existing migration was edited.

Reproduce in an isolated source copy with the prerequisites in the [README](../../../README.md).

```sh
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore
dotnet test AzureScope.sln -c Debug --no-build --no-restore
dotnet build AzureScope.sln -c Release --no-restore
dotnet test AzureScope.sln -c Release --no-build --no-restore
dotnet list AzureScope.sln package --vulnerable --include-transitive
node tests/browser/run-regression.mjs
```

Both configurations built all five projects without errors or warnings. All 165 tests passed in both. The configured NuGet source reported no known vulnerable direct or transitive packages. The runner checked SQLite integrity, foreign keys, off-origin page requests, response errors and browser errors. All nine modules passed, including the 43-step identity workflow. These checks cover local simulation on macOS. No Windows execution or owner approval is claimed.

The first group run exposed EF treating new application-keyed links as existing. Configuring link keys as application-generated, redirecting after failed mutations and checking the persisted result corrected that defect. The builder also needed explicit initialization while hidden and rehydration for saved flat syntax. Final validation repeated the workflow after those changes.

## Normal navigation workflow

All 36 steps passed. No skipped or unsupported step. The existing mixed lab retained live VM, disk, IP, interface and VNet dependencies through both restarts.

| Steps | Verified result |
|---|---|
| 1–2 | Azure Home → Microsoft Entra ID → Open Microsoft Entra admin center → Groups → All groups. Empty list visible. |
| 3–5 | Created Alex Morgan (IT), Linda Davis (HR), Daniel Miller (IT) using distinct training UPNs through the wizard. |
| 6–9 | Created assigned Security SG-IT-Admins, selected Alex and Daniel, added Linda as owner and verified the separate lists. |
| 10–13 | Created SG-Infrastructure, added the first group, compared direct and expanded results and saw circular membership rejected. |
| 14–15 | Created Microsoft 365 M365-Project-Team and verified the member picker excluded groups. |
| 16–19 | Created SG-Dynamic-IT through the builder with department IT. Only Alex and Daniel matched. |
| 20–23 | Edited Linda to IT and Daniel to Finance. Checked the full member list after each change. |
| 24–27 | Reopened the saved rule, appended accountEnabled equals true, validated Linda and saved. Disabled Alex. Only Linda matched dynamically. Alex and Daniel remained assigned. |
| 28–30 | Rejected an unknown rule property, checked manual commands were absent on dynamic Members and verified Alex's direct and transitive group discovery. |
| 31–32 | Exercised group CSV download and membership type filter, deleted and restored the assigned security and Microsoft 365 groups together and inspected the group-specific Restore group event. |
| 33–34 | Restarted the host. Verified all four groups, owners, direct and nested links, rule syntax and dynamic result. |
| 35–36 | Returned via Azure portal and opened vnet-audit-prod Essentials and running win51221 via search. Existing resource cleanup and regression checks then ran. |

## Visual review

Chrome checked page width at 1366 × 768, 1920 × 1080 and 2560 × 1440. [Screenshots](screenshots/) contain 12 views at 1366 plus the rule editor at 1920. Scrollable tables can extend within a pane. Comparisons used reduced previews and the linked Microsoft examples.

| Screens | Status | Review notes |
|---|---|---|
| All groups and Deleted groups | Partially verified | Preserved primary and secondary navigation, search, selection, table hierarchy and actions. Column subset, icons and exact toolbar spacing differ. |
| New group and picker | Partially verified | Corrected stacked labels and right-hand selection. Local selected items use a text summary. Role assignment and devices are unavailable. |
| Overview, Properties, Members, Owners | Partially verified | Basic information, direct counts, Manage links and direct versus all tabs are present. Compact local forms omit unsupported settings. Separate owner and property pane details remain unverified. |
| Dynamic membership rules and validation | Partially verified | Configuration, builder, text and selected-user results follow the published hierarchy. Applied expressions are explicit. Save placement and advanced validation details differ. |
| User memberships and group audit | Partially verified | Local directory context and target filters work. Exact native user membership selector and confirmation dialogs are Unverified. |

No exact parity claim. Owner visual review remains open. No work on the next phase was started.
