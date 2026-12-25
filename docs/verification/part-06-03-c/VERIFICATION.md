# Part 6.3C engineering verification · 2026-12-23

## Compatibility inspection

The prior evaluation service already matched permission blocks independently on the correct plane, with additive grants, explicit indeterminate results and current directory traversal. No functional regression in its previously supported built-in behavior was confirmed. The static definition lookup, role filters and selection path required extension for custom IDs. Origin, assignment creation and role details now use current tenant definitions. The 14-entry built-in snapshot is unchanged. Missing definitions cannot produce a grant.

During implementation two tests initially failed. Official Backup Contributor and Backup Reader definitions contain repeated entries. Validation now preserves the arrays and checks distinct strings for support. An isolated foreign-tenant fixture also exposed missing EF relationship metadata that allowed inserts in the wrong order. Matching tenant and subscription relationships were configured. Both failures passed on rerun.

## Verification results

| Check | Observed |
|---|---|
| .NET 10 Debug and Release | PASS, zero warnings and errors in each |
| xUnit Debug and Release | PASS, 192 of 192 each, no skips. Previous 184 retained. |
| [Custom cases](CUSTOM-ROLE-TEST-MATRIX.md) | 48 of 48 passed across domain and automated browser tests |
| [Previous permission cases](../part-06-03-b/PERMISSION-TEST-MATRIX.md) | 30 of 30 retained. Exact original 43 IDs asserted alongside 90 distinct current IDs. |
| Chrome existing workflows | PASS for mixed, Entra 43 steps, groups 36 steps plus membership checks, guardrails, service navigation, portal smoke, shell controls, networking, compute and IAM 46 steps |
| Chrome RBAC | PASS for 60 steps plus mixed selection, grouping, 23-row paging and CSV |
| Chrome custom roles | PASS for all 80 steps below. Also checked add and remove of a blob DataAction through the graphical selector and JSON. |
| Security | Antiforgery, immutable metadata, invalid role IDs, stale versions, JSON limits, modified out-of-scope POST, tenant boundaries, AS-01 and AS-02 passed. No unexpected off-origin browser traffic, console errors, page exceptions or HTTP errors reported. |
| Dependency audit | NuGet reported no known vulnerable packages including transitives across five projects. |
| Upgrade | Populated RoleAssignments → CustomRoles preserved prior grants. Prior migration tests passed. No released migration edited. |
| Persistence | Three creations, one update, one deletion. All remaining custom definitions and role assignments matched across restart. Two definitions remained, Imported help and Operations without delete. |
| SQLite | integrity_check returned ok and foreign_key_check returned no violations. Trigger rejection rolled back definition creation. |
| Learner data | Only disposable copies were used. Three learner files retained original byte sizes and modification timestamps of 249856/1797603860, 131072/1797603582 and 4096/1797495163. |
| Shutdown | Both temporary loopback listeners stopped. No runtime cloud dependencies added. |

The final test run used an isolated source copy without data, bin or obj. To reproduce, run dotnet build and dotnet test on AzureScope.sln with -c Debug and -c Release in a disposable copy. With local Chrome, Playwright Core and SQLite available, run `node tests/browser/run-regression.mjs`, then the same command with `--rbac` and separately `--custom`. Each creates a fresh database. A temporary copy used port 56213 for the parallel custom run. The harness performs the restart and SQLite comparison. Step 55 submits a modified form through browser fetch with its antiforgery token. Remaining navigation uses portal controls. The checks cover local simulation and observed browser requests only.

## Mandatory training scenarios

| Scenario | Result and evidence |
|---|---|
| A · VM Helpdesk Operator | PASS in Chrome. Read, start and restart granted. Delete and general write absent. |
| B · VM Operations Without Delete | PASS in Chrome and xUnit. VM wildcard retained, delete excluded, write granted. |
| C · Network Read Only | PASS in xUnit. VNet read allowed without write or delete. |
| D · NSG Rule Operator | PASS in xUnit. Rule write matched without VNet write. Rule child operation fixture only. Parent reads and linked permissions are addressed in the [map](../../AZURE-RBAC-APPLICATION-OPERATION-MAP.md). |
| E · Storage Blob Data Role | PASS in xUnit. Blob read and write, excluded delete, no account write. No storage resource created. |
| F · Combined roles | PASS in Chrome and xUnit. Independent Contributor or custom permission restores a separately excluded operation. |
| G · Restricted scope | PASS in Chrome and xUnit. Production group and descendants eligible. Development rejected even after request modification. |
| H · Assigned role update | PASS in Chrome and xUnit. Same role and assignment IDs, updated VM deallocate result. |

## Local navigation

For your own learner objects open [Subscriptions](http://localhost:5100/services/subscriptions) or [Resource groups](http://localhost:5100/services/resource-groups) and use Access control (IAM). These exact screenshot-run URLs refer to the stopped disposable host and its generated IDs.

- http://127.0.0.1:56213/subscriptions/36116d55-2c1a-45dc-93d2-d61cffbe2a65?section=iam&view=roles
- http://127.0.0.1:56213/custom-roles/36116d55-2c1a-45dc-93d2-d61cffbe2a65
- http://127.0.0.1:56213/resource-groups/4cb2101f-8de7-4281-bbb0-95fcfb90a721?section=iam&view=roles
- http://127.0.0.1:56213/custom-roles/4cb2101f-8de7-4281-bbb0-95fcfb90a721/e38c1288-0a43-4fc0-989c-ecca374f4f0f
- http://127.0.0.1:56213/compute/5d3ab3dc-144b-4047-8fc7-643b0299074f?tab=Access%20control%20%28IAM%29&view=check
- http://127.0.0.1:56213/activity-log

## Visual review

Compared [reference screenshots](REFERENCES.md) with [25 screenshots](screenshots/) and four [owner sheets](visual-review/). The harness checked document width at 1366 × 768, 1920 × 1080 and 2560 × 1440. Manual review used the retained 1366 × 768 captures. The wizard uses the existing shell, a sticky footer, two-column permission and JSON layouts and scrollable right panes. Captured dark list and Activity log plus light wizard states. No document overflow was observed.

| Dimension | Status | Finding |
|---|---|---|
| Navigation, labels and information hierarchy | Verified against official reference | Add menu, Roles row actions, five wizard tabs and review sequence match inspected reference patterns. |
| Layout, typography, icons, density, spacing | Partially verified | Local symbols, textual Remove, provider tiles and table wrapping differ. The editor uses a plain monospaced text area. |
| Interactions | Partially verified | Graphical edits, JSON validation, discard and save, review, assignment and deletion exercised. Clipboard and every scroll position were not independently tested. |
| Exact dimensions, larger-size visual comparison and all dark wizard states | Unverified | Automated width checks have narrower coverage than visual inspection. No owner approval. |

## Browser workflow

| Step | Result | Checked action |
|---|---|---|
| 01 | PASS | Start AzureScope. |
| 02 | PASS | Open Azure Portal Home. |
| 03 | PASS | Open Microsoft Entra Admin Center. |
| 04 | PASS | Create Alex Morgan. |
| 05 | PASS | Create Linda Davis. |
| 06 | PASS | Create SG-Helpdesk. |
| 07 | PASS | Add Alex to SG-Helpdesk. |
| 08 | PASS | Return to Azure Portal. |
| 09 | PASS | Select a training subscription. |
| 10 | PASS | Create RG-Production. |
| 11 | PASS | Create RG-Development. |
| 12 | PASS | Create a production virtual network. |
| 13 | PASS | Create VM-Production. |
| 14 | PASS | Open subscription Access control (IAM). |
| 15 | PASS | Open the Roles tab. |
| 16 | PASS | Verify existing built-in roles. |
| 17 | PASS | Start Add custom role. |
| 18 | PASS | Select Start from scratch. |
| 19 | PASS | Enter VM Helpdesk Operator. |
| 20 | PASS | Enter a description. |
| 21 | PASS | Navigate to Permissions. |
| 22 | PASS | Open Add permissions. |
| 23 | PASS | Search for Microsoft.Compute. |
| 24 | PASS | Select supported virtual machine read permission. |
| 25 | PASS | Select supported virtual machine start permission. |
| 26 | PASS | Select supported virtual machine restart permission. |
| 27 | PASS | Confirm selected permissions. |
| 28 | PASS | Navigate to Assignable scopes. |
| 29 | PASS | Configure RG-Production as the supported intended scope. |
| 30 | PASS | Verify assignable scope selection. |
| 31 | PASS | Navigate to JSON. |
| 32 | PASS | Verify the generated role definition. |
| 33 | PASS | Edit a supported JSON property. |
| 34 | PASS | Save JSON changes. |
| 35 | PASS | Verify synchronization with the graphical wizard. |
| 36 | PASS | Navigate to Review + create. |
| 37 | PASS | Create the custom role. |
| 38 | PASS | Verify the custom role appears in the correct role list. |
| 39 | PASS | Open RG-Production IAM. |
| 40 | PASS | Start Add role assignment. |
| 41 | PASS | Search for VM Helpdesk Operator. |
| 42 | PASS | Assign it to SG-Helpdesk. |
| 43 | PASS | Verify the direct group assignment. |
| 44 | PASS | Navigate to VM-Production. |
| 45 | PASS | Open Check access. |
| 46 | PASS | Select Alex. |
| 47 | PASS | Verify the inherited group-based custom role assignment. |
| 48 | PASS | Verify VM read entitlement. |
| 49 | PASS | Verify VM start entitlement. |
| 50 | PASS | Verify VM restart entitlement. |
| 51 | PASS | Verify VM deletion is not granted solely through this role. |
| 52 | PASS | Verify general VM write is not granted solely through this role. |
| 53 | PASS | Navigate to RG-Development. |
| 54 | PASS | Verify the production-restricted role cannot be improperly assigned there. |
| 55 | PASS | Attempt equivalent invalid assignment through a modified request. |
| 56 | PASS | Confirm server-side rejection. |
| 57 | PASS | Return to the custom role definition. |
| 58 | PASS | Edit the custom role. |
| 59 | PASS | Add a verified VM deallocation permission. |
| 60 | PASS | Save role changes. |
| 61 | PASS | Verify the original role definition GUID is preserved. |
| 62 | PASS | Verify the original role assignment remains linked. |
| 63 | PASS | Verify the updated entitlement through diagnostics. |
| 64 | PASS | Export the role definition JSON. |
| 65 | PASS | Import it as an independent custom role using a new valid name. |
| 66 | PASS | Verify the independent definition identifier. |
| 67 | PASS | Clone an existing built-in role. |
| 68 | PASS | Verify the source built-in role remains unchanged. |
| 69 | PASS | Create and verify a supported exclusion scenario. |
| 70 | PASS | Verify additive permissions through another independent grant. |
| 71 | PASS | Attempt deletion of the assigned custom role. |
| 72 | PASS | Verify dependency-aware rejection. |
| 73 | PASS | Remove the custom role assignment. |
| 74 | PASS | Verify the original user entitlement is removed in the absence of independent grants. |
| 75 | PASS | Delete the now-unassigned custom role. |
| 76 | PASS | Verify the deleted role is unavailable. |
| 77 | PASS | Restart the isolated application. |
| 78 | PASS | Verify remaining custom role persistence. |
| 79 | PASS | Verify existing built-in roles and assignments. |
| 80 | PASS | Verify Activity Log, networking, compute and directory functionality remain intact. |
