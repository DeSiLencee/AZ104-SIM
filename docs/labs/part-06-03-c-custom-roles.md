# AZ-104 practice · Custom Azure roles

Use a disposable AzureScope environment and fictional data. Prepare AzureScope Lab Subscription, RG-Production, RG-Development, VM-Production in RG-Production, users Alex Morgan and Linda Davis, and an assigned security group SG-Helpdesk containing Alex. Record Object IDs. Use distinct lab role names. Remove only records created for the exercise. No switching, cloud credentials or resource enforcement is involved.

## Common procedures

- **Subscription IAM** means [Home](http://localhost:5100/) → Subscriptions → AzureScope Lab Subscription → Access control (IAM). For any named group or VM use Home search → exact resource → Access control (IAM).
- **New** means IAM → Add → Add custom role → Basics → Start from scratch. Enter the specified name and a lab description. On Permissions → Add permissions search for the provider, select it, choose Actions, search for the operation, check each required row and choose Add. Use Data Actions only for data operations. Finish with Review + create → Create.
- **Helpdesk template** means the three Microsoft.Compute/virtualMachines operations read, start/action and restart/action. Use the complete operation strings shown in the [JSON example](../AZURE-CUSTOM-ROLES.md). Create a fresh role from this template when a lab calls for it.
- **Restrict** means Assignable scopes → Remove the subscription → Add assignable scopes → Type → Resource groups → select RG-Production → Select. Verify only the production group path remains.
- **Assign** means target IAM → Add → Add role assignment → Job function roles → search and select the role → Next → Select members → check the principal by Object ID → Save → Next → Review + assign.
- **Check** means IAM → Check access → Check access → select the principal → Current role assignments → AzureScope training only. Expand the relevant operation for matching patterns and scope evidence. Reopen after a change.
- **Cleanup** means original assignment scope → IAM → Role assignments → Scope → This resource → select the specific lab row → Remove → Yes. Then subscription IAM → Roles → Type → CustomRole → matching row → ··· → Delete → Yes. Refresh and check absence. Skip the assignment step for unassigned roles.

## 1. Explore role types

**Objective and prerequisites** Compare built-in Reader with a custom role in the lab subscription.

**Steps** Subscription IAM → Roles → Type → BuiltInRole. Find Reader and open View → JSON. Close it and switch Type to CustomRole.

**Expected result and verification** Reader has an immutable definition ID. An empty custom list is valid. Clear the filter and compare available row commands.

**Cleanup and limit** Clear search. The built-in list is curated.

## 2. Create from scratch

**Objective and prerequisites** Define Lab VM Reader using the subscription.

**Steps** Use New at subscription IAM. Add Microsoft.Compute/virtualMachines/read. Inspect Assignable scopes and keep the subscription. Review and create.

**Expected result and verification** Roles → CustomRole shows Lab VM Reader. Open View and count one action. Verify no assignment was automatically created under Role assignments.

**Cleanup and limit** Delete Lab VM Reader. Creating a role supplies no entitlement.

## 3. Create VM Helpdesk Operator

**Objective and prerequisites** Give a fictional helpdesk a narrow VM operation set. Use RG-Production.

**Steps** Subscription IAM → New → VM Helpdesk Operator. Add the Helpdesk template in one selection. Restrict and create.

**Expected result and verification** RG-Production IAM → Roles → View → Permissions shows exactly the three intended operations. Check that write and delete are absent.

**Cleanup and limit** Delete the role. This does not authorize a real restart.

## 4. Clone a built-in role

**Objective and prerequisites** Use Reader as the source for Lab Reader Copy.

**Steps** Subscription IAM → Roles → Reader → ··· → Clone. Enter Lab Reader Copy. Inspect Permissions and Assignable scopes. Review and create.

**Expected result and verification** Compare both View panes. The new GUID differs, */read remains present and the local subscription replaces the built-in root.

**Cleanup and limit** Delete only Lab Reader Copy. No existing assignments are copied.

## 5. Clone a custom role

**Objective and prerequisites** Create an independent copy of Lab Support using a fresh Helpdesk template.

**Steps** Subscription IAM → Roles → Lab Support → ··· → Clone. Name it Lab Support Copy. Remove restart/action on Permissions and create.

**Expected result and verification** Open both definitions. Only the original includes restart/action. Compare their IDs.

**Cleanup and limit** Delete the copy, then the source. Later edits do not synchronize across clones.

## 6. Add management permissions

**Objective and prerequisites** Extend a role named Lab Network Read in the subscription.

**Steps** Use New and select Microsoft.Network/virtualNetworks/read. Create. Roles → Lab Network Read → ··· → Edit → Permissions → Add permissions → Microsoft.Network → Actions. Add networkInterfaces/read and choose Review + update → Update.

**Expected result and verification** View → JSON shows both reads and no network write or delete. Inspect the empty dataActions list.

**Cleanup and limit** Delete the role. This covers only the two selected network types.

## 7. Configure NotActions

**Objective and prerequisites** Build VM Operations Without Delete in the subscription.

**Steps** Use New and add VM read. JSON → Edit → replace the actions array with `["Microsoft.Compute/virtualMachines/*"]` → Save. Permissions → Exclude permissions → Microsoft.Compute → Actions → virtualMachines/delete → Add. Review and create.

**Expected result and verification** View → JSON retains the wildcard and a separate delete exclusion. Verify the spelling in notActions.

**Cleanup and limit** Delete the role. An independent grant can still supply delete.

## 8. Configure multiple scopes

**Objective and prerequisites** Use both lab groups and a new Helpdesk role named Lab Two Groups.

**Steps** Subscription IAM → New → Permissions. Add the template. Remove the subscription on Assignable scopes. Choose Add assignable scopes → Resource groups, select both lab groups and choose Select. Review and create.

**Expected result and verification** Inspect JSON for two distinct ARM paths. Start Add role assignment in each group and search for the role.

**Cleanup and limit** Cancel both assignment wizards and delete Lab Two Groups. Management groups are unsupported.

## 9. Restrict a role to one group

**Objective and prerequisites** Use RG-Production, RG-Development and VM-Production.

**Steps** Create Lab Production Support from the Helpdesk template. Restrict and create. Start Add role assignment at VM-Production and search for the role. Cancel and repeat at RG-Development.

**Expected result and verification** Production descendants can select the role. The development wizard excludes it. Compare with the subscription Roles management view.

**Cleanup and limit** Cancel and delete the role. Visibility alone supplies no permission.

## 10. Edit JSON safely

**Objective and prerequisites** Use an unassigned Lab JSON Support role from the Helpdesk template.

**Steps** Subscription IAM → Roles → Lab JSON Support → ··· → Edit → JSON → Edit. Change description. Add a trailing comma and choose Save. Correct it, choose Format and Save. Open Basics and then Review + update → Update.

**Expected result and verification** Invalid syntax produces an error. The corrected description appears on Basics and persists under the same GUID.

**Cleanup and limit** Delete the role. Tenant and ID fields cannot be imported.

## 11. Export and import independently

**Objective and prerequisites** Prepare Lab Export with the Helpdesk template.

**Steps** Subscription IAM → Roles → Lab Export → View → Download. Close the pane. Add → Add custom role → Start from JSON → Select a file. Choose the downloaded file, rename the draft Lab Import, review and create.

**Expected result and verification** Compare permission arrays and assignable scopes. The roles have different IDs.

**Cleanup and limit** Delete both definitions and remove the disposable local export if desired. Use the portal properties format only.

## 12. Assign to a user

**Objective and prerequisites** Prepare Lab User Support with the Helpdesk template and Linda Davis.

**Steps** RG-Production IAM → Assign Lab User Support to Linda. Open Check for Linda on RG-Production.

**Expected result and verification** The row shows This resource and no supplying group. Compare Linda’s Object ID with the assignment.

**Cleanup and limit** Remove Linda’s row and delete the definition. No sign-in occurs.

## 13. Assign to a security group

**Objective and prerequisites** Prepare Lab Team Support and SG-Helpdesk containing Alex.

**Steps** RG-Production IAM → Assign Lab Team Support to SG-Helpdesk. Check Alex at RG-Production. Open the group link and inspect Members.

**Expected result and verification** Alex receives the role through SG-Helpdesk. The direct assignment identifies the group and there is no automatic Alex assignment.

**Cleanup and limit** Remove the group assignment and delete the role. Ownership alone supplies no membership.

## 14. Investigate inherited access

**Objective and prerequisites** Use Lab Inherited Support, Alex, SG-Helpdesk and VM-Production.

**Steps** Assign the Helpdesk template role to SG-Helpdesk at RG-Production. VM-Production IAM → Role assignments → Scope → Inherited. Check Alex on the VM.

**Expected result and verification** The source is RG-Production and the supplying group is SG-Helpdesk. Confirm VM start is granted and write is absent with no other grants.

**Cleanup and limit** Follow the source link, remove the assignment and delete the role. Inherited rows cannot be removed at the VM.

## 15. Combine custom and built-in grants

**Objective and prerequisites** Recreate VM Operations Without Delete from exercise 7. Use Alex with no other VM grants.

**Steps** Assign the custom role at VM-Production to Alex. Check VM delete. Add a second assignment there using Privileged administrator roles → Contributor for Alex. Reopen Check.

**Expected result and verification** Delete changes from Not granted to Granted. Expand the operation and identify the independent Contributor grant and custom exclusion.

**Cleanup and limit** Remove Contributor first, confirm delete is no longer granted, remove the custom assignment and delete its definition. The VM is never deleted.

## 16. Modify an assigned role

**Objective and prerequisites** Use a Helpdesk template role named Lab Live Support assigned to SG-Helpdesk at RG-Production.

**Steps** Check Alex at VM-Production and record the deallocate result. RG-Production IAM → Roles → Lab Live Support → ··· → Edit → Permissions. Add Microsoft.Compute/virtualMachines/deallocate/action. Review + update → Update.

**Expected result and verification** Reopen Check and verify deallocate is granted. Compare the definition ID and assignment ID using View and Download role assignments before and after the edit.

**Cleanup and limit** Remove the group row and delete Lab Live Support. Real Azure propagation delays are outside this exercise.

## 17. Troubleshoot deletion dependencies

**Objective and prerequisites** Assign Lab Protected Support to Linda at VM-Production.

**Steps** Subscription IAM → Roles → Lab Protected Support → ··· → Delete → Yes. Inspect the notification. Open VM-Production IAM → Role assignments and locate the direct row.

**Expected result and verification** The dependency blocks deletion. Remove the assignment and retry deletion. Refresh Roles to verify absence.

**Cleanup and limit** Confirm Linda still exists. All references must be cleared, including unresolved identities.

## 18. Investigate definition history

**Objective and prerequisites** Use an unassigned subscription role named Lab History.

**Steps** Create Lab History with VM read. Edit the description and update. Delete the role. Open [Activity log](http://localhost:5100/activity-log) and filter by Microsoft.Authorization/roleDefinitions/write, then Microsoft.Authorization/roleDefinitions/delete. Apply filters after each change.

**Expected result and verification** Compare the two writes and one deletion by role ID. Inspect caller, status, timestamp and correlation.

**Cleanup and limit** Clear filters. The role was deleted during the exercise. Successful simulated events remain in local history.
