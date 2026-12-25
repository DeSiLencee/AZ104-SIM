# Part 6.4A verification · 2026-12-24

## Engineering results

| Check | Result |
|---|---|
| Debug build and xUnit | PASS · zero warnings and errors · 200 of 200 tests |
| Release build and xUnit | PASS · zero warnings and errors · 200 of 200 tests |
| Existing 192 tests | Preserved, including the prior IAM and role tests |
| Identity matrix | [58 passed](IDENTITY-TEST-MATRIX.md), using xUnit and automated browser evidence |
| Existing browser workflows | PASS · mixed, Entra 43 steps, groups 36 steps and extended checks, guardrails, service-navigation, portal-smoke, shell-controls, networking, compute, IAM 46 steps, RBAC 60 steps and custom roles 80 steps |
| New browser workflow | PASS · 90 steps, with two independent contexts and a same-context sibling tab |
| Existing permission matrices | 30 RBAC and 48 custom role cases retained across the prior regression suites |
| Dependency audit | NuGet found no known vulnerable packages, including transitive dependencies, across all five projects |
| SQLite | integrity_check returned ok. foreign_key_check returned zero rows. Eight migrations, three role assignments and one custom definition remained in the new isolated fixture |
| Upgrade and transaction checks | Existing upgrade, rollback and role dependency tests passed. No migration added. Latest remains 20261223000200_CustomRoles. |
| Browser safety | No unexpected HTTP errors, off-origin browser requests or script errors. Three expected direct POST rejections in the new workflow were inspected, two 403 and one stale-generation 400. The independent browser context was also monitored. |
| Learner database | The three byte counts and mtimes were identical before and after this phase, 364544/1798045623, 131072/1797603582 and 4096/1797495163. All verification used disposable environments. |
| Temporary hosts | Both verification ports were checked and no listeners remained. |

The test runner copies sources without learner data or build products. With Chrome, Playwright Core, SQLite and .NET 10 installed, run `node tests/browser/run-regression.mjs`, then run it separately with `--rbac`, `--custom` and `--identity`. The isolated identity run used port 56213. The runner explicitly recovers previous operator sessions after a restart. That exercises the new lifecycle contract and preserves earlier regression assertions.

## Targeted prior-phase review and implementation corrections

The prior evaluator already supported transitive memberships and additive permission evaluation. All 90 prior operation records match the pre-change snapshot. The prior mapping provided only the primary operation for composite workflows. The new requirement service supplies separate scopes and records unresolved dependencies. The validation index still contains 2,402 strings and contributes no implicit grants. Added four verified compute and Activity Log operations.

The prior layout had no active account context and View my access was deferred. Both now use the server session. During integration, the initial account status attribute collided with existing network rule controls and Entra’s global confirmation handler intercepted local recovery. Those regressions were fixed by using a dedicated account attribute and limiting directory confirmation interception. The mixed regression now waits for the deferred network handlers before testing default-rule visibility. The new browser test was corrected to submit the actual VM form, handle reopened access panes, and scope IAM and Activity Log assertions to the intended rows.

## Coverage boundaries

The new run exercised a custom VM helpdesk grant through a nested group, a subscription Reader inherited by Daniel, Linda’s network role, current grant recalculation after a definition edit and membership changes, name and UPN refresh by Object ID, disable and delete invalidation, invalid cookies, stale forms and restart recovery. Disabled account selection was unavailable in the picker. Separate automated account tests covered guest invitation acceptance, foreign IDs, group IDs, deletion, recreation and Owner remaining blocked from Entra writes. The configured idle period was documented and the unavailable-ticket path was exercised through corruption and restart. The test suite did not wait an hour to measure expiration in real time.

The planner tested all ten [composite workflows](COMPOSITE-AUTHORIZATION-MATRIX.md) against supported scope requirements. VM creation, disk attachment and managed cleanup still have unresolved provider requirements. Query batching in the visibility service was verified with independent parent and child read decisions. Production throughput and database profiler measurements are outside these results.

## Local routes

Open [AzureScope Home](http://localhost:5100/) and choose Account → Switch simulated identity. Account recovery uses a POST. These exact resource paths refer to the stopped verification host and its disposable database.

- http://localhost:5100/training-identity
- http://localhost:5100/entra/overview
- http://localhost:5100/activity-log
- http://127.0.0.1:56213/subscriptions/b0689fab-6520-4254-826e-6e419aa1298e?section=iam&view=check
- http://127.0.0.1:56213/resource-groups/f2978cd7-3deb-4204-a340-96e2afb054a2?section=iam
- http://127.0.0.1:56213/compute/4e1b5dce-9dfa-4535-b2e3-7917daa950d?tab=Access%20control%20%28IAM%29&view=check&my=true
- http://127.0.0.1:56213/authorization-preview/4e1b5dce-9dfa-4535-b2e3-7917daa950d
- http://127.0.0.1:56213/compute/021499e9-ed20-4c21-9899-8ac70b190e46

## Visual review

Viewed the official [portal account and access references](REFERENCES.md) and reviewed [17 local screenshots](screenshots/) plus [four review sheets](visual-review/). Automated document width checks passed at 1366 × 768, 1920 × 1080 and 2560 × 1440. Manual captures used 1366 × 768. The keyboard Enter path worked from the selected picker row. The dark capture shows the active account menu. The picker and recovery UI are explicitly simulator-specific.

| Area | Status | Observation |
|---|---|---|
| Account placement, My access hierarchy and assignment labels | Verified against official reference | Top-right account placement and existing Find and assignment pane conventions |
| Layout, table density, spacing and typography | Partially verified | Local account text, compact picker, result pane and footer rendered. Native account menu entries differ. |
| Workflow and interactions | Partially verified | Search, selected row, handoff, dark-theme menu, account recovery and scope diagnostics captured. |
| Longest-names rendering, every keyboard path, exact dimensions and all dark states | Unverified | Width checks do not establish exhaustive clipping, accessibility or exact similarity. No owner approval. |

## 90-step browser result

The role and group evidence was inspected through View my access. Deliberately modified requests were tested by browser fetch. After restart, the flow explicitly recovered the previous identity session before checking the resource and directory fixtures.

| Step | Status | Action |
|---|---|---|
| 01 | PASS | Start AzureScope. |
| 02 | PASS | Open Azure Portal Home in context A. |
| 03 | PASS | Verify Training Operator context. |
| 04 | PASS | Open Microsoft Entra Admin Center. |
| 05 | PASS | Create Alex Morgan. |
| 06 | PASS | Create Linda Davis. |
| 07 | PASS | Create Daniel Miller. |
| 08 | PASS | Create a disabled training user. |
| 09 | PASS | Create SG-Helpdesk. |
| 10 | PASS | Create SG-Infrastructure. |
| 11 | PASS | Create SG-Auditors. |
| 12 | PASS | Add Alex to SG-Helpdesk. |
| 13 | PASS | Nest SG-Helpdesk in SG-Infrastructure. |
| 14 | PASS | Add Daniel to SG-Auditors. |
| 15 | PASS | Return to Azure Portal. |
| 16 | PASS | Select the training subscription. |
| 17 | PASS | Create RG-Production. |
| 18 | PASS | Create RG-Development. |
| 19 | PASS | Create supported production networking and any required development dependencies. |
| 20 | PASS | Create VM-Production. |
| 21 | PASS | Create VM-Development. |
| 22 | PASS | Create VM Helpdesk Operator custom role with verified VM read, start and restart permissions. |
| 23 | PASS | Assign it to SG-Infrastructure at RG-Production. |
| 24 | PASS | Assign Reader to SG-Auditors at subscription scope. |
| 25 | PASS | Assign an appropriate network role to Linda at RG-Production. |
| 26 | PASS | Open the portal account interface. |
| 27 | PASS | Open the simulated identity picker. |
| 28 | PASS | Search for Alex. |
| 29 | PASS | Select Alex. |
| 30 | PASS | Verify active account presentation. |
| 31 | PASS | Refresh the page. |
| 32 | PASS | Verify identity persistence. |
| 33 | PASS | Navigate to VM-Production. |
| 34 | PASS | Open Access control (IAM). |
| 35 | PASS | Open View my access. |
| 36 | PASS | Verify nested group-based custom role. |
| 37 | PASS | Verify inherited source scope. |
| 38 | PASS | Verify VM read entitlement. |
| 39 | PASS | Verify VM start entitlement. |
| 40 | PASS | Verify VM restart entitlement. |
| 41 | PASS | Verify VM deletion is not granted. |
| 42 | PASS | Verify VM general write is not granted. |
| 43 | PASS | Verify development access is not supplied by the production role. |
| 44 | PASS | Verify preview-mode mutation restrictions. |
| 45 | PASS | Attempt an equivalent direct legacy mutation request. |
| 46 | PASS | Verify server-side rejection and unchanged resource state. |
| 47 | PASS | Open independent browser context B. |
| 48 | PASS | Verify independent context behavior. |
| 49 | PASS | Select Daniel in context B. |
| 50 | PASS | Verify Daniel's subscription Reader entitlement. |
| 51 | PASS | Verify context A still uses Alex. |
| 52 | PASS | Return context B to Training Operator. |
| 53 | PASS | Add VM deallocation permission to the custom role. |
| 54 | PASS | Return to context A. |
| 55 | PASS | Verify updated entitlement. |
| 56 | PASS | Remove Alex from SG-Helpdesk through context B. |
| 57 | PASS | Verify context A loses the entitlement. |
| 58 | PASS | Restore Alex's membership. |
| 59 | PASS | Verify entitlement restoration. |
| 60 | PASS | Rename Alex through context B. |
| 61 | PASS | Verify context A reflects the updated name and stable Object ID. |
| 62 | PASS | Disable Alex through context B. |
| 63 | PASS | Verify context A detects the disabled account. |
| 64 | PASS | Verify no automatic elevation. |
| 65 | PASS | Recover context A through explicit Training Operator action. |
| 66 | PASS | Re-enable Alex. |
| 67 | PASS | Verify eligible selection again. |
| 68 | PASS | Attempt selection of the disabled training user. |
| 69 | PASS | Verify rejection. |
| 70 | PASS | Select Linda. |
| 71 | PASS | Verify network operation entitlements. |
| 72 | PASS | Verify unrelated VM management permissions are not fabricated. |
| 73 | PASS | Verify Azure permissions do not grant directory administration. |
| 74 | PASS | Return context A to Training Operator. |
| 75 | PASS | Create a disposable simulated user. |
| 76 | PASS | Select that user in context A. |
| 77 | PASS | Delete the disposable user through context B. |
| 78 | PASS | Verify invalid identity detection in context A. |
| 79 | PASS | Verify explicit recovery. |
| 80 | PASS | Verify existing resource and directory data remain intact. |
| 81 | PASS | Verify session invalidation behavior. |
| 82 | PASS | Verify stale identity requests cannot execute mutations. |
| 83 | PASS | Restart the isolated application. |
| 84 | PASS | Verify documented safe restart and recovery behavior. |
| 85 | PASS | Verify existing networking functionality. |
| 86 | PASS | Verify existing compute functionality. |
| 87 | PASS | Verify existing IAM functionality. |
| 88 | PASS | Verify existing custom role functionality. |
| 89 | PASS | Verify existing directory functionality. |
| 90 | PASS | Verify existing Activity Log functionality. |
