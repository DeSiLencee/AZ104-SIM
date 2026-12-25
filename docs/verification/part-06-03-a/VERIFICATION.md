# Part 6.3A verification · 2026-12-23

Debug and Release builds each succeeded with zero warnings and errors. Both xUnit runs passed 178 of 178 including the previous 172. IamTests covers the role snapshot, atomic rollback, stale versions, invalid input, principal lifecycle, similar scopes, recreation and populated DirectoryGroups upgrade. PortalTests checks antiforgery. NuGet reported no known vulnerable packages including transitive dependencies across the five projects.

Chrome ran tests/browser/run-regression.mjs against a temporary source copy excluding data, bin and obj. Mixed, Entra (43 steps), groups (36 steps plus membership integrity), guardrails, service-navigation, portal-smoke, shell-controls, networking, compute and IAM passed. AS-01 peering deletion and AS-02 binding protections remain covered. No unexpected off-origin browser requests, console errors, page exceptions or HTTP errors were reported. These checks cover the simulator and observed browser traffic only.

Full run SQLite integrity_check returned ok and foreign_key_check returned no rows. Six writes and one delete left five assignments. All assignment columns matched across restart. Three learner files retained their original byte counts and modification times (249856/1797603860, 131072/1797603582, 4096/1797495163). No learner database was used for verification. The runner stops Chrome and the temporary host in finally.

## Browser workflow

| Step | Result | Action or observation |
|---|---|---|
| 1 | PASS | Start AzureScope. |
| 2 | PASS | Open Azure Portal Home. |
| 3 | PASS | Navigate to Microsoft Entra Admin Center. |
| 4 | PASS | Create Alex Morgan. |
| 5 | PASS | Create Linda Davis. |
| 6 | PASS | Create Daniel Miller. |
| 7 | PASS | Create the SG-Azure-Admins security group. |
| 8 | PASS | Create the SG-Developers security group. |
| 9 | PASS | Create the SG-Auditors security group. |
| 10 | PASS | Add Alex to SG-Azure-Admins. |
| 11 | PASS | Add Linda to SG-Developers. |
| 12 | PASS | Add Daniel to SG-Auditors. |
| 13 | PASS | Return to Azure Portal. |
| 14 | PASS | Create or select a training subscription. |
| 15 | PASS | Create RG-Production. |
| 16 | PASS | Create RG-Development. |
| 17 | PASS | Create a supported virtual network in RG-Production. |
| 18 | PASS | Create a supported virtual machine in RG-Production. |
| 19 | PASS | Navigate to subscription Access control (IAM). |
| 20 | PASS | Open the Roles tab. |
| 21 | PASS | Search for Owner. |
| 22 | PASS | Inspect role definition details. |
| 23 | PASS | Add an Owner role assignment to SG-Azure-Admins at subscription scope. |
| 24 | PASS | Verify the direct assignment. |
| 25 | PASS | Navigate to RG-Production Access control (IAM). |
| 26 | PASS | Assign Contributor to SG-Developers. |
| 27 | PASS | Assign Reader to SG-Auditors. |
| 28 | PASS | Verify both direct assignments. |
| 29 | PASS | Navigate to RG-Development Access control (IAM). |
| 30 | PASS | Assign Reader to SG-Developers. |
| 31 | PASS | Navigate to the virtual machine Access control (IAM). |
| 32 | PASS | Assign Virtual Machine Contributor directly to Linda. |
| 33 | PASS | Navigate to the virtual network Access control (IAM). |
| 34 | PASS | Assign Network Contributor directly to Alex. |
| 35 | PASS | Attempt an exact duplicate role assignment. |
| 36 | PASS | Verify duplicate rejection. |
| 37 | PASS | Verify distinct scope assignment preservation. |
| 38 | PASS | Remove one selected direct role assignment. |
| 39 | PASS | Verify unrelated assignments remain unchanged. |
| 40 | PASS | Rename an assigned directory user. |
| 41 | PASS | Verify the assignment remains linked to the original Object ID. |
| 42 | PASS | Inspect Azure Activity Log role assignment operations. |
| 43 | PASS | Restart the isolated application. |
| 44 | PASS | Verify persistent role assignments. |
| 45 | PASS | Verify existing Entra directory relationships. |
| 46 | PASS | Verify existing networking and compute management remains functional. |

The first isolated run used a UPN assertion against a membership table displaying names and IDs. The corrected run checked the renamed Alex by ID and Linda and Daniel by display name. Step 46 reopened both resource overviews and IAM. Separate networking and compute workflows exercised mutations. Effective access was outside this test.

## Exact evidence routes

These addresses refer to the disposable full run. Its host has stopped. Use [local navigation](../../AZURE-IAM.md) for your own resource IDs.

- http://127.0.0.1:56212/subscriptions/0f0db8b3-dc76-48b2-9f22-79d0e53cdc29?section=iam
- http://127.0.0.1:56212/resource-groups/6a55927c-d13c-431d-9cc9-bbbb9c298629?section=iam
- http://127.0.0.1:56212/resource-groups/ab1d74f6-9e59-4d7a-a2f3-2a42fc87b351?section=iam
- http://127.0.0.1:56212/compute/f1d1a5cf-35a7-46e7-b20a-4167e32c6f9d?tab=Access%20control%20%28IAM%29
- http://127.0.0.1:56212/network/12ca1ba3-d7e9-4ce6-9f2a-e278423c45a2?tab=Access%20control%20%28IAM%29

## Visual comparison

The 18 [captures](screenshots/) and three [review sheets](visual-review/) cover all requested states. Chrome checked document overflow at 1366 × 768, 1920 × 1080 and 2560 × 1440. Captures retained at 1366 × 768 show readable labels and aligned controls. Larger sizes received automated width checks only.

| Dimension | Status | Observation |
|---|---|---|
| Navigation, hierarchy and labels | Verified against official reference | IAM placement, command order, tabs and wizard sequence checked against [references](REFERENCES.md). |
| Layout and interactions | Partially verified | The shared blade, right panes, review and confirmation worked. Check access is disabled. Direct rows use a flat list. |
| Typography, density, spacing and icons | Partially verified | Compact local shell, wrapping filters, local symbols and extra object IDs differ from Azure. |
| Exact dimensions and theme parity | Unverified | No live authenticated comparison, exhaustive scrolling check or owner approval. |


After visual comparison the picker footer was moved to the bottom. A focused IAM rerun passed with explicit assertions for both Activity log operations. The retained 18 screenshots and contact sheets correspond to that fresh run, whose generated object IDs differ from the full-run examples above. The corrected picker was visually inspected. Both hosts stopped.
