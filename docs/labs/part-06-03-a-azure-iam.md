# AZ-104 practice · Azure Access control (IAM)

Use the local [AzureScope home](http://localhost:5100/) and fictional records only. Use a practice subscription with no pre-existing assignments for the combinations below. Record the original rows before each exercise. Never remove a row you did not create.

## Shared procedures

**Find a scope.** In Home search, type the exact name below, select the matching resource and check its type and subscription. Choose Access control (IAM) in its resource menu.

**Assign.** Choose Add → Add role assignment. Choose the indicated role family, search for the exact role, select its radio button and choose Next. On Members, choose Select members, search for the principal, check its Object ID, select it and choose Save. Enter the lab number in Description. Choose Next, check the role, member and ARM scope on Review + assign and choose Review + assign. Inspect the notification and Refresh.

**Clean up.** Open Role assignments at the original scope. Match the description, principal ID and role. Select only the lab rows, choose Remove → Yes, then Refresh. This leaves the directory and Activity log intact.

## 1. Explore subscription IAM

**Objective** Locate the controls for direct assignments. **Prerequisites and data** Use AzureScope Lab Subscription.

**Navigation and steps** Home → Subscriptions → AzureScope Lab Subscription → Access control (IAM). Inspect Role assignments, Roles, then return to Role assignments and choose Refresh.

**Expected result and verification** The subscription name appears above a list scoped to this resource. Record the row count and compare it after refreshing.

**Cleanup** Close the blade. **Limit** Check access and Deny assignments are unavailable.

## 2. Inspect a built-in role

**Objective** Distinguish management operations from data operations. **Prerequisites and data** Use the training subscription and Storage Blob Data Reader.

**Navigation and steps** Subscriptions → AzureScope Lab Subscription → Access control (IAM) → Roles. Filter Category to Storage. Search for Storage Blob Data Reader, choose View, inspect Permissions and open JSON.

**Expected result and verification** Find a blob read operation under dataActions and compare the name field with the [catalog GUID](../AZURE-RBAC-ROLE-CATALOG.md).

**Cleanup** Close the pane and clear filters. **Limit** No storage account or data access is involved.

## 3. Compare Owner, Contributor and Reader

**Objective** Identify management-plane differences. **Prerequisites and data** Use the three named roles in AzureScope Lab Subscription.

**Navigation and steps** Subscriptions → AzureScope Lab Subscription → Access control (IAM) → Roles. Search each exact name and choose View → JSON. Record actions and notActions.

**Expected result and verification** Owner has a wildcard, Contributor excludes authorization writes and Reader has a read wildcard. Verify the entries in the first permissions block of each.

**Cleanup** Close the pane. **Limit** Exclusions do not establish a deny assignment.

## 4. Assign Reader to an individual

**Objective** Link a user directly to a resource group. **Prerequisites and data** Have Daniel Miller and RG-Development available.

**Navigation and steps** Home search → RG-Development → Access control (IAM). Follow Assign with Job function roles → Reader and Daniel Miller.

**Expected result and verification** Search for Daniel under Role assignments. Check User, Reader and This resource. Follow his name and compare the Entra Object ID.

**Cleanup** Remove the lab 4 row at RG-Development. **Limit** This does not test sign-in.

## 5. Assign Contributor to a security group

**Objective** Distinguish a group grant from individual grants. **Prerequisites and data** Use RG-Production and security group SG-Developers containing Linda Davis.

**Navigation and steps** Home search → RG-Production → Access control (IAM). Follow Assign with Privileged administrator roles → Contributor and SG-Developers. Review the warning.

**Expected result and verification** Filter Type to Group. Confirm a single Contributor row for SG-Developers. Open its name and check Members for Linda.

**Cleanup** Remove the lab 5 row. **Limit** No individual grant is created for Linda.

## 6. Assign at subscription scope

**Objective** Recognize the subscription ARM path. **Prerequisites and data** Use AzureScope Lab Subscription and SG-Auditors.

**Navigation and steps** Subscriptions → AzureScope Lab Subscription → Access control (IAM). Follow Assign with Job function roles → Monitoring Reader and SG-Auditors.

**Expected result and verification** The review path ends with the subscription GUID. Refresh and filter by Monitoring Reader to verify the group.

**Cleanup** Remove the lab 6 row at the subscription. **Limit** Child blades show direct assignments only.

## 7. Assign at resource group scope

**Objective** Compare exact scopes. **Prerequisites and data** Use SG-Auditors, RG-Production and RG-Development.

**Navigation and steps** Home search → RG-Production → Access control (IAM). Follow Assign with Job function roles → Reader and SG-Auditors. Open RG-Development → Access control (IAM) → Role assignments.

**Expected result and verification** Only RG-Production contains the lab 7 row. Return there and verify the group ID.

**Cleanup** Remove the lab 7 grant from RG-Production. **Limit** Absence from a direct list says nothing about effective access.

## 8. Assign Virtual Machine Contributor

**Objective** Target an individual VM. **Prerequisites and data** Use VM iamvm63 in RG-Production and Linda Davis.

**Navigation and steps** Virtual machines → iamvm63 → Access control (IAM). Follow Assign with Job function roles → Virtual Machine Contributor and Linda Davis.

**Expected result and verification** Review the path ending in virtualMachines/iamvm63. Refresh the VM list of assignments and confirm Linda’s user ID.

**Cleanup** Remove the lab 8 row on iamvm63. **Limit** The assignment does not change VM power or authorize actions.

## 9. Assign Network Contributor

**Objective** Identify a virtual network scope. **Prerequisites and data** Use Alex Morgan and virtual network iamnet63.

**Navigation and steps** Virtual networks → iamnet63 → Access control (IAM). Follow Assign with Job function roles → Network Contributor and Alex Morgan.

**Expected result and verification** Confirm the path ends in virtualNetworks/iamnet63. Open the role from Alex’s row and find network operations.

**Cleanup** Remove the lab 9 row on iamnet63. **Limit** Subnets have no standalone IAM blade here.

## 10. Investigate duplicates

**Objective** Test uniqueness. **Prerequisites and data** Use Alex Morgan, Reader and both practice groups RG-Production and RG-Development.

**Navigation and steps** Home search → RG-Production → Access control (IAM). Follow Assign twice with Job function roles → Reader and Alex. Change only the description on the second attempt. Repeat once at RG-Development.

**Expected result and verification** The second attempt reports an existing assignment. Refresh each group and count one Alex Reader row per scope.

**Cleanup** Remove the two new rows at their respective scopes. **Limit** Only unconditional records are compared.

## 11. Remove selected assignments

**Objective** Preserve unrelated grants. **Prerequisites and data** Use RG-Development, Linda Davis, Daniel Miller and SG-Auditors.

**Navigation and steps** Home search → RG-Development → Access control (IAM). Follow Assign with Reader under Job function roles. Select all three principals before Save. On Role assignments select only the two users, choose Remove, inspect the confirmation and choose Yes.

**Expected result and verification** Refresh and verify the group row remains. Follow its link and inspect Members.

**Cleanup** Remove the remaining lab 11 group grant. **Limit** Local batch changes commit together.

## 12. Investigate Activity log

**Objective** Correlate an assignment with its removal. **Prerequisites and data** Use RG-Production, Daniel Miller and Reader.

**Navigation and steps** Home search → RG-Production → Access control (IAM). Follow Assign with Job function roles → Reader and Daniel. Remove this row. Open RG-Production → Activity log. Filter Operation by Microsoft.Authorization/roleAssignments/write, apply filters, then repeat for Microsoft.Authorization/roleAssignments/delete.

**Expected result and verification** Expand both successful events. Match the assignment resource ID, principal and role definition. Compare timestamps and correlation IDs for the separate operations.

**Cleanup** Clear filters. The assignment was removed during the exercise. **Limit** Local Activity log records are separate from Entra directory audits.
