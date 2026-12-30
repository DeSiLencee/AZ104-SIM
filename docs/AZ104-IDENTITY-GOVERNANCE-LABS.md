# AZ-104 · Identity and governance labs

**IDENTITY AND GOVERNANCE EXAM ESSENTIALS FINAL IMPLEMENTED — AWAITING OWNER VERIFICATION**

Package 4 Final · Owner baseline in /Users/silence/AzureScope-Governance-UI8amw. Restore succeeded for five projects. Debug built in 9.97 s and Release in 7.45 s with zero warnings or errors. Historical Debug passed 13/13 and full Debug passed 489/489 in 47 s. Full Release awaits owner confirmation. Four new facts give 489 + 4 = 493 expected per configuration. Static review only for this revision. Runtime, upgrade, browser and visual acceptance remain open.

Static coverage · Identity and Governance 14 READY, 1 GUIDED, 0 PARTIAL, 0 MISSING of 15. Overall 62 READY, 3 GUIDED, 0 PARTIAL, 17 MISSING of 82. Covered = 62 + 3 = 65/82 (79.3%). Licensing remains guided. Policy and locks now cover the supported management targets and dependent operations in labs 4 and 5.

Use a disposable synthetic environment as Training Operator. Enter from the existing portal and Microsoft Entra ID. The licensing exercise represents Microsoft 365 admin center. Directory roles govern directory actions, product seats represent entitlements and Azure RBAC governs supported resource operations. Training Operator controls governance administration. Preview tests the resulting permissions. Use generated identities and supplied synthetic recipients.

## Lab 1 — Assign licenses and configure SSPR

**Objective** · Distinguish effective licensing, reset scope and registration.

1. In Microsoft Entra ID → Users create three enabled synthetic members. In Groups create an assigned security group and add the first two directly.
2. Open Licenses, choose the group and the first E3 product and assign. Compare assigned and available seats. Assign the same plan directly to the first member and inspect both paths. Remove the direct source. Try the third user, then the other plan on the first user.
3. Open Password reset → Properties. Select Selected and the group. Enable two methods and require two. Enable registration at sign-in and save. Record one method for the first user, then both. Compare the second and third users. Change to All and recheck the unlicensed user. Reopen the page.

**Expected** · One effective seat per product and user. The group license survives direct removal. The third seat and conflicting plans fail. The enabled, licensed, in-scope member qualifies after registering both methods.

**Troubleshooting** · If removing a license changes nothing, examine group membership and each assignment path. Resolve exhaustion by removing a source or reducing direct group membership. Review assignment errors again after membership changes.

**Limits** · Two seats per synthetic product, one product per source, representative conflicts and a simplified member profile. Registration stores method labels only. No sign-in, personal contacts, code entry, actual reset or directory synchronization.

## Lab 2 — Create a management group hierarchy and organize subscriptions

**Objective** · Organize subscriptions and predict the consequences of moving them.

1. Open All services → Management groups. Find the tenant root. Create Training and a child named Apps. Move an enabled subscription to Apps after reviewing inherited access.
2. Open Subscriptions and follow that subscription to its resource groups. Inspect a child resource and its subscription. Return to Management groups and try moving Training under Apps. Try deleting Apps while it contains the subscription.
3. Move the subscription back to root and delete the empty child after clearing assignments. Recreate it for lab 3.

**Expected** · Cycles, root movement and dependent deletion fail. Moving changes ancestry and preserves resource IDs.

**Troubleshooting** · If deletion fails, remove direct grants and controls and move children first. Unplaced subscriptions belong to the tenant root.

**Limits** · One directory, seeded subscriptions and operator-managed placement. AzureScope generates internal IDs. Billing transfer, cross-directory transfer, cancellation and reactivation are outside this exercise.

## Lab 3 — Assign Azure roles and evaluate inherited access

**Objective** · Trace a permission through four scopes.

1. On Management groups → Access control (IAM) assign Reader to a synthetic member at Training. Review descendant access. Move the subscription beneath Apps.
2. Open its Access control (IAM), then the resource group's and an existing resource's Role assignments. Inspect the source and compare Check access and authorization preview. Add a separate direct role on the resource using existing IAM.
3. Move the subscription back to root. Reopen the resource and compare the direct permission with the lost inherited one. Remove each assignment at its source.

**Expected** · The grant follows current ancestry. A direct assignment persists across moves. Entitlements differ from policy and lock outcomes.

**Troubleshooting** · A second group or direct assignment can still grant an operation. Inspect every source before concluding a move failed.

**Limits** · Built-in catalog at management groups. Existing custom roles retain their supported assignable scopes. The operator manages grants and movement. Permission checks use the existing operation evaluator and security membership.

## Lab 4 — Assign Azure Policy, evaluate compliance and perform representative remediation

**Objective** · Distinguish evaluation, deny and remediation.

1. Create a test group with two resources. Open Policy → Assignments. Choose that group and Audit tag with parameter Environment. Exclude one resource. Refresh Compliance and compare scope and origin.
2. Assign Require tag for Environment. Try editing an unrelated tag on a noncompliant resource. Inspect persisted tags after rejection. Add the required tag, refresh compliance and remove the assignment. Compare Allowed locations or Allowed resource types with observed metadata. Try the Environment + location initiative.
3. On Tags apply CostCenter=Lab to the group. Assign Inherit tag with parameter CostCenter at the group. Run remediation, inspect compliance and check tag source. Remove practice assignments.
4. At a management group above the subscription require a lab tag missing from the existing group. Exclude one child. Refresh Compliance and locate the group and included child. Attempt a group edit missing that key and a new untagged resource. Refresh after rejection and check that the old tags and inventory persist. Correct the group and child through Tags. Verify both rows become compliant and the excluded child stays absent. Remove the assignment. If an edit still fails, inspect other inherited assignments and locks.

**Expected** · Audit reports drift. Deny rejects covered writes, including an attempt by a role holder. An exclusion affects only its assignment. Remediation fills absent keys on eligible children.

**Troubleshooting** · If zero resources change, check the parent key, exclusions, existing values and locks. Refresh a stale form.

**Limits** · Group tag audit and requirement use the group itself. Location, type, initiative and inheritance exercises use inventory resources. Subscription tags are local. One exclusion and manual inheritance remediation are supported. Compliance refresh reads current state. Child operations evaluate the represented parent.

## Lab 5 — Apply resource locks and manage tags

**Objective** · Determine effective restrictions and distinguish explicit tags from remediation.

1. On a test subscription, group and resource use Tags to apply, edit and remove a key. Filter by key or key=value. Verify that a parent tag alone does not copy to a child.
2. On an empty group add a Delete lock, then try deleting it from Resource groups. Remove the lock. Add a read-only lock at subscription scope, inspect inherited locks on a resource and try to change a tag. Remove the lock at its source, then repeat the tag change.
3. Add a resource lock. Compare direct and inherited origins. Switch to a preview identity, try to open the lock editor, and return to Training Operator. Remove the lock and inspect Activity log.
4. Create two independent virtual networks in a disposable group. Lock one against deletion. Confirm group deletion with current versions. Reopen the group and verify both networks and their subnets survive. Repeat with a VM and a disk marked for deletion with that VM. Check that its direct Delete lock prevents the whole operation. Remove practice locks at their source.
5. Connect a storage firewall to a service-enabled subnet in a second group. Apply ReadOnly to the account group. Try deleting the network and editing the firewall. Refresh both groups and verify the rule remains. Upload a small blob to an existing container with data permission. If upload fails, check endpoint access and the data role. Remove the lock, retry network deletion and verify cleanup. A Delete lock alone permits a configuration update.

**Expected** · A delete lock preserves the object. Read-only blocks covered writes. A preview user cannot administer locks. Removing one lock leaves every other applicable lock in effect.

**Troubleshooting** · A subscription lock or a deny assignment can still block a write after a direct lock is removed. Inspect both lists and resource dependencies.

**Limits** · The simulator treats container and share administration, service policies, firewall edits and failover as management operations. Object and file content use separate data permissions. Provider-specific exceptions and data access via real keys are outside this profile.

## Lab 6 — Configure budgets, evaluate cost alerts and review Advisor recommendations

**Objective** · Interpret spend and decide when an alert would fire.

1. Open Cost Management → Cost analysis. Group by subscription, resource group, service and tag. Use a resource with a CostCenter tag and another without it.
2. Open Budgets. Select the subscription and a monthly amount about 110% of its synthetic cost. Set actual and forecast to 100% and select a synthetic recipient. Create and evaluate. Reduce the amount below the total, save and evaluate again.
3. Compare both results in Activity log. Check the VM power state. Open Advisor, find a missing allocation tag and apply CostCenter from Tags. Refresh Advisor.

**Expected** · At 110% of actual only the forecast alert fires. Below actual both fire. Allocation changes the grouping and recommendation. Workloads keep their state.

**Troubleshooting** · Empty scopes have zero spend. Check the subscription, reset period, exact tag name and threshold percentages.

**Limits** · Fixed synthetic USD costs per resource type multiplied by months with a 1.25 forecast factor. One budget per subscription. Alerts are explicit local evaluations. Advisor provides an allocation scenario. There is no billing, email, utilization telemetry or provider scoring.

## Owner verification

Four additional facts exercise inherited policy and correction, locked sibling rollback, surviving account firewall cleanup, and a blob write under a read-only lock followed by authorized lock removal. Discovery should find 493 cases, including 13 historical cases.

Use a clean isolated source copy with synthetic data only. Run from the solution directory.

~~~sh
cd /Users/silence/AzureScope-Governance-UI8amw
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore -m:1
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter "FullyQualifiedName~Governance|FullyQualifiedName~ManagementTests|FullyQualifiedName~PortalTests|FullyQualifiedName~EnforcementTests|FullyQualifiedName~DirectoryTests|FullyQualifiedName~GroupTests|FullyQualifiedName~IamTests"
dotnet test AzureScope.sln -c Debug --no-build -m:1 --filter "FullyQualifiedName~UpgradeFromCompute|FullyQualifiedName~DirectoryDataSurvivesIamMigration|FullyQualifiedName~RoleMigration|FullyQualifiedName~StorageUpgrade"
dotnet test AzureScope.sln -c Debug --no-build -m:1
dotnet build AzureScope.sln -c Release --no-restore -m:1
dotnet test AzureScope.sln -c Release --no-build -m:1 --filter "FullyQualifiedName~Governance|FullyQualifiedName~ManagementTests|FullyQualifiedName~PortalTests|FullyQualifiedName~EnforcementTests|FullyQualifiedName~DirectoryTests|FullyQualifiedName~GroupTests|FullyQualifiedName~IamTests"
dotnet test AzureScope.sln -c Release --no-build -m:1 --filter "FullyQualifiedName~UpgradeFromCompute|FullyQualifiedName~DirectoryDataSurvivesIamMigration|FullyQualifiedName~RoleMigration|FullyQualifiedName~StorageUpgrade"
dotnet test AzureScope.sln -c Release --no-build -m:1
~~~

Record both build summaries, discovery, skips, failures and exit codes. Expect 13 historical and 493 full per configuration. Check normal navigation, search, stale revisions, preview denial, activity, reload and all six labs. Capture screenshots of each flow for owner approval.

Migration 21, 20270105000100_Governance, adds the Governance table. One versioned JSON document per training tenant stores assignments, hierarchy, controls, subscription tags, registration metadata and budgets. Other tags and management events use existing tables. The initializer retains upgrade safeguards. Downgrade throws. Historical fixture copy direction stays unchanged. After automated checks, open a disposable copy of a synthetic migration-20 fixture through normal initialization. Verify migration order, preserved resource and role identifiers, memberships, tags, activity and hosting data. Save, close and reopen each scope. Check a fresh installation as well. Preserve the original fixture.

## Static review and reference evidence

[AZ-104 guide](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/az-104) · April 17, 2026 edition, Identity and governance 20–25%. The matrix maps each bullet in sequence. Automated, visual, interactive and upgrade acceptance await the owner.

**Partially verified** for official navigation, labels and field order. Sizes describe inspected proportional thumbnails. Local typography, spacing, density, icons, hierarchy, layout and interactions are **Unverified**. The owner excluded browser execution. Obtain redacted reference captures for unresolved screens before visual approval.

- [Management groups](https://learn.microsoft.com/en-us/azure/governance/management-groups/create-management-group-portal) shows a roughly 1:4 menu to work area, command bar and expandable name, ID and subscription columns. AzureScope uses a parent and assignment table with review controls and generated IDs.
- [Locks](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/lock-resources) shows paired name and type, then Notes and OK/Cancel. [Tags](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/tag-resources-portal) shows name and value above resource selection. AzureScope uses explicit scope selection.
- [Policy](https://learn.microsoft.com/en-us/azure/governance/policy/assign-policy-portal) shows Assignments, Assign policy and a list. Parameters and compliance share one blade here.
- [SSPR](https://learn.microsoft.com/en-us/entra/identity/authentication/tutorial-enable-sspr) shows Properties, None, Selected, All and group selection. Methods and Registration appear in the same exercise here. [License administration](https://learn.microsoft.com/en-us/microsoft-365/admin/manage/assign-licenses-to-users) describes Microsoft 365 assignment. The Entra link opens guided practice. License field geometry remains **Unverified**.
- [Budgets](https://learn.microsoft.com/en-us/azure/cost-management-billing/costs/tutorial-acm-create-budgets) shows actual and forecast rows above recipients and a chart to the right. [Cost analysis](https://learn.microsoft.com/en-us/azure/cost-management-billing/costs/quick-acm-cost-analysis) shows scope and grouping above spend. [Advisor](https://learn.microsoft.com/en-us/azure/advisor/advisor-get-started) groups findings by category. AzureScope uses summary tables and a local recommendation.

Changed source areas include Core Management/Governance and IAM, Infrastructure context, migration, assignment, network practice and management stores, Simulation IAM evaluation and visibility, Web Governance model and view, Entra and resource navigation, service catalog and routes, Activity log and error handling. PortalTests and ManagementTests retain catalog and migration checks. EnforcementTests reuse the existing test host and antiforgery helpers. Static review covered project references, DI, preview interception, server forms, tenant scoping, ancestry, optimistic versions, mutation guards, migrations, Xunit imports, Razor bindings and case inventory. Directory, membership, tenant, role, permission, inventory, tag and resource-group logic reuse existing components.

Owner acceptance is pending. The scope ends at Package 4 Final.

## Earlier Package 4 file manifest

- Core · AzureScope.Core/Management/Governance.cs and Iam.cs.
- Infrastructure · AppDbContext.cs, AssignmentStore.cs, ManagementStore.cs, NetworkPracticeStore.cs and Migrations/20270105000100_Governance.cs.
- Simulation · Iam/Evaluation.cs and Iam/ReadVisibility.cs.
- Web · Program.cs, Portal/ServiceCatalog.cs, Pages/Service.cshtml.cs, Pages/ActivityLog.cshtml.cs, Pages/Governance.cshtml, Pages/Governance.cshtml.cs, Pages/Shared/_ResourceBlade.cshtml and Pages/Entra/_EntraLayout.cshtml.
- Tests · EnforcementTests.cs, ManagementTests.cs and PortalTests.cs.
- Documentation · These labs, the coverage matrix, focused roadmap, deferred backlog, Compute B count correction and active part-07 master continuation.

The learner should also compare a subscription's IAM, direct labels and effective access after revisiting from All resources. Resolve all required portal findings before accepting a static READY entry. Review subscription access under preview, then return to Training Operator for administrative changes.

## Package 4 Final · Static handoff

The compliance blade previously iterated only compute and network inventory. Group tag writes also passed through the deny guard. The shared applicability predicate now selects the same tenant hierarchy, exclusions and eligible types for the compliance table, remediation and write evaluation. The original definitions retain their effects. Existing drift appears on refresh and audit allows the write.

The save hook previously filtered on top-level entities and skipped token-only account changes. Subnet removal can drop a surviving account firewall rule by foreign key. Management children, direct SQL and token-only service actions also need an explicit parent check. The save guard checks affected accounts and network children before persistence alongside tracked compute, network and group deletes. SQL-backed network practice and storage management use preflight checks in their existing transactions. Training Operator follows the same guard. Lock administration still uses its existing authorized path.

References · [Lock inheritance, group deletion and control plane](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/lock-resources), [Deny and existing resources](https://learn.microsoft.com/en-us/azure/governance/policy/concepts/effect-deny), [Policy scope](https://learn.microsoft.com/en-us/azure/governance/policy/concepts/scope). The simulator models a bounded inventory and local effects. No policy language, live provider enforcement or asynchronous compliance service. Visual and runtime status · Unverified.

Final changes · Core Management/Governance.cs, Infrastructure AppDbContext.cs and NetworkPracticeStore.cs, Web Pages Governance.cshtml, Governance.cshtml.cs, StorageBrowser.cshtml.cs and StoragePolicies.cshtml.cs, the storage network closure fixture, this lab guide, coverage matrix, focused roadmap, deferred backlog and active master continuation. Migration 21, downgrade protections and shared host aliases are preserved.

Owner gate · Use the owner verification directory only after copying this revision into its isolated synthetic checkout. The focused filter includes the four new Governance facts. Keep full Release pending until the owner supplies the run summary. No builds, tests, migrations, app startup or browser checks were executed during this edit.
