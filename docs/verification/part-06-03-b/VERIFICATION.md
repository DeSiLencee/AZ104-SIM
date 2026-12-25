# Part 6.3B verification · 2026-12-23

## Baseline and corrections

Read the existing IAM, role, membership, verification and readiness documents. Inspected the five IAM tests and PortalTests antiforgery case added in Part 6.3A. They assert read-only catalog structure and Reader semantics, duplicate and stale rejection, atomic rollback via a trigger, identity changes, precise scope, physical deletion, upgrade from populated DirectoryGroups and missing-token rejection. The earlier IAM browser run also verifies persistence. No defect in the supported 6.3A direct-assignment scenarios was reproduced. The old role list assumed every definition existed. An unresolved definition now renders Role unavailable and makes evaluation indeterminate. This is defensive handling for missing dependencies.

The earlier tests did not prove cross-scope aggregation, transitive grant paths or mixed inherited removal. New cases exercise these gaps. Existing IAM browser checks now target direct rows explicitly so that expected direct counts are preserved alongside inherited rows. The initial visual review found narrow role columns and wrapped headings. These were widened before the final captures. Source-table review identified Metrics/Write as a DataAction. The corrected catalog and plane assertion passed both test runs.

## Engineering checks

- Debug and Release builds each had zero warnings and errors. Both test runs passed 184/184 including the baseline 178. [30 expected and observed results](PERMISSION-TEST-MATRIX.md).
- Existing Chrome modules passed for mixed resources, Entra (43 steps), groups (36 steps plus membership integrity), guardrails, service navigation, portal smoke, shell controls, networking, compute and IAM (46 steps). AS-01 and AS-02 protections remain covered.
- Run the existing browser harness with `node tests/browser/run-regression.mjs`. Run the independent fresh-directory scenario with `node tests/browser/run-regression.mjs --rbac`. Prerequisites are .NET 10, Chrome, Playwright Core and sqlite3. Source copies omit data, bin and obj. The verification-only copy used a separate loopback port for concurrent execution. The final catalog-only classification correction was checked with xUnit. Metrics fixtures do not appear in any portal operation picker.
- The RBAC run recorded three direct assignments before restart. Every stored column matched after restart. No inherited row was persisted. The additional fixture then added 20 direct rows. SQL integrity_check returned ok and foreign_key_check returned zero violations. Upgrade tests passed. No migration was added. The latest remains 20261223000100_RoleAssignments.
- The browser harness rejected unexpected external requests, HTTP errors, console errors and script exceptions. A modified POST combining direct and inherited IDs was rejected with all IDs unchanged. Existing antiforgery and rollback tests passed. No credentials, cloud API calls or runtime network dependencies were added. NuGet reported no vulnerable packages including transitive dependencies in all five projects.
- Three learner database byte counts and modification timestamps stayed unchanged (249856/1797603860, 131072/1797603582 and 4096/1797495163). The temporary hosts stopped. Both verification ports were checked for remaining listeners.

## Determinism and scale

The bounded xUnit fixture used a local user, foreign user, one child group, 24 parents, a VNet and 24 subscription grants. It retained 25 membership edges and exactly 24 ordered rows over three additional reads after a rename, then zero grants after membership removal. The browser fixture showed 20 and 3 rows on consecutive pages, 23 unique IDs, two inherited rows after filtering, role grouping and escaped formula-leading CSV descriptions.

Discovery issues one exact direct query per supported hierarchy level (at most three by code inspection). Target and directory loading perform additional bounded reads, including repeated validation. Operations reuse the resolved Access and run in memory. Membership expansion still scans the local directory and resource resolution can load a topology. No SQL profiler, throughput comparison or production-scale benchmark was used. Final xUnit runs each reported five seconds on this local macOS environment.

## Browser results

Steps 54–55 used the harness to restart and compare persisted data. Step 58 used SQLite row counts alongside browser evidence. Step 59 reopened both resource overviews. Existing compute and networking modules separately tested changes. Diagnostics were exercised in the browser.

| Step | Result | Observation |
|---|---|---|
| 1 | PASS | Start AzureScope. |
| 2 | PASS | Open Azure Portal Home. |
| 3 | PASS | Open Microsoft Entra Admin Center. |
| 4 | PASS | Create Alex Morgan. |
| 5 | PASS | Create Linda Davis. |
| 6 | PASS | Create Daniel Miller. |
| 7 | PASS | Create SG-Developers. |
| 8 | PASS | Create SG-Infrastructure. |
| 9 | PASS | Create SG-Auditors. |
| 10 | PASS | Create SG-Dynamic-IT using the department attribute. |
| 11 | PASS | Add Alex to SG-Developers. |
| 12 | PASS | Add SG-Developers to SG-Infrastructure. |
| 13 | PASS | Add Linda to SG-Auditors. |
| 14 | PASS | Configure Daniel with Department = IT. |
| 15 | PASS | Verify Daniel's dynamic group membership. |
| 16 | PASS | Return to Azure Portal. |
| 17 | PASS | Select a training subscription. |
| 18 | PASS | Create RG-Production. |
| 19 | PASS | Create RG-Development. |
| 20 | PASS | Create a production virtual network. |
| 21 | PASS | Create VM-Production. |
| 22 | PASS | Create an independent development resource. |
| 23 | PASS | Assign Reader to SG-Auditors at subscription scope. |
| 24 | PASS | Assign Contributor to SG-Infrastructure at RG-Production. |
| 25 | PASS | Assign Reader to SG-Dynamic-IT at RG-Production. |
| 26 | PASS | Assign Reader directly to Alex at VM-Production. |
| 27 | PASS | Open VM-Production Access control (IAM). |
| 28 | PASS | Open Role assignments. |
| 29 | PASS | Verify direct assignment visibility. |
| 30 | PASS | Verify inherited resource group assignment visibility. |
| 31 | PASS | Verify inherited subscription assignment visibility. |
| 32 | PASS | Verify source scope information. |
| 33 | PASS | Verify inherited assignment removal restrictions. |
| 34 | PASS | Open Check access. |
| 35 | PASS | Select Alex. |
| 36 | PASS | Verify Alex's direct Reader assignment. |
| 37 | PASS | Verify Alex's nested group-based Contributor assignment. |
| 38 | PASS | Verify Contributor permissions remain effective despite the direct Reader assignment. |
| 39 | PASS | Select Linda. |
| 40 | PASS | Verify inherited subscription Reader assignment. |
| 41 | PASS | Select Daniel. |
| 42 | PASS | Verify dynamic group-based Reader assignment. |
| 43 | PASS | Change Daniel's department from IT to Finance. |
| 44 | PASS | Verify recalculated membership and applicable assignment discovery. |
| 45 | PASS | Remove Alex from SG-Developers. |
| 46 | PASS | Verify Alex loses group-derived Contributor entitlement. |
| 47 | PASS | Verify Alex's direct Reader entitlement remains. |
| 48 | PASS | Restore Alex's membership. |
| 49 | PASS | Verify group-derived entitlement returns. |
| 50 | PASS | Open the independent development resource. |
| 51 | PASS | Verify RG-Production assignments do not leak into RG-Development. |
| 52 | PASS | Remove the Contributor assignment at its original source scope. |
| 53 | PASS | Verify recalculation at VM-Production. |
| 54 | PASS | Restart the isolated application. |
| 55 | PASS | Verify role assignment persistence. |
| 56 | PASS | Verify membership persistence. |
| 57 | PASS | Verify effective permissions after restart. |
| 58 | PASS | Verify no inherited assignment records were incorrectly persisted. |
| 59 | PASS | Verify existing compute and networking management remains functional. |
| 60 | PASS | Verify existing directory and Azure Activity Log functionality remains intact. |

## Local routes

Open [AzureScope](http://localhost:5100/) and select an existing resource. IDs vary by database. [Path templates](../../AZURE-IAM.md) describe the default host. The following exact addresses identify the disposable screenshot run. Its host is stopped.

- http://127.0.0.1:56213/subscriptions/e04f1c03-92cd-45a5-89be-f2785b5584f7?section=iam
- http://127.0.0.1:56213/resource-groups/e0b82c3c-ed85-4e63-a008-e4e11cde187f?section=iam
- http://127.0.0.1:56213/resource-groups/21faa187-2093-43e3-9ee0-925b20678df5?section=iam
- http://127.0.0.1:56213/compute/6dae526a-5837-4a1a-9505-413c70599517?tab=Access%20control%20%28IAM%29&view=check
- http://127.0.0.1:56213/network/2feadfa0-647f-404f-9074-2b705a4ee53f?tab=Access%20control%20%28IAM%29
- http://127.0.0.1:56213/activity-log

## Visual review

Compared [Microsoft references](REFERENCES.md) with [17 captures](screenshots/) and three [contact sheets](visual-review/). Automated document width checks passed at 1366 × 768, 1920 × 1080 and 2560 × 1440. Captures and manual comparison used 1366 × 768. Diagnostics scrolled within the panel and assignment results remained reachable. A dark list and light workflow were checked.

| Aspect | Status | Finding |
|---|---|---|
| Navigation, hierarchy, labels | Verified against official reference | IAM, Check access, My access, Find and result column order follow the inspected screenshots. |
| Layout, density, spacing, typography and icons | Partially verified | Long descriptions wrap, local IDs increase row height, and controls use the existing AzureScope shell. |
| Workflow and interaction | Partially verified | Selection, source navigation, diagnostic expansion and removal restrictions were exercised. Unsupported controls are disabled. |
| Exact native dimensions, all theme variants and owner approval | Unverified | No live signed-in comparison or owner acceptance. |
