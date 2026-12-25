# AZ-104 practice · Inheritance and Check access

Use a disposable local directory and the fictional AzureScope Lab Subscription. Prepare RG-Production with VM-Production and virtual network prodnet, and RG-Development with virtual network devnet. Prepare Alex Morgan, Linda Davis and Daniel Miller with unique UPNs. Create empty assigned security groups SG-Developers, SG-Infrastructure and SG-Auditors. Use [group setup](part-06-02-entra-groups.md) and [assignment practice](part-06-03-a-azure-iam.md) if needed. Start each lab with no other grants to the relevant principals. Record Object IDs and original membership before making changes.

## Procedures used below

- **IAM** means [Home](http://localhost:5100/) → search the exact resource name → select the resource → Access control (IAM). For subscription IAM use Subscriptions → AzureScope Lab Subscription → Access control (IAM).
- **Assign** means IAM → Add → Add role assignment. Select Privileged administrator roles for Contributor or Owner, otherwise Job function roles. Search the exact role, select it, then Next → Select members → search and check the Object ID → Save. Enter the exercise number as Description. Choose Next. For Owner explicitly select unrestricted delegation in this simulator only. Review the scope and select Review + assign.
- **Check** means IAM → Check access → Check access → search the exact principal → select the matching result → Current role assignments. Use the AzureScope training disclosure for operation results. Reopen Check after changes. A grant is a calculated entitlement. No operation is enforced or sent to Azure.
- **Remove** means source IAM → Role assignments → Scope → This resource → select the recorded lab row → Remove → Yes → Refresh. Leave unrelated assignments intact.
- **Groups** means Home → Microsoft Entra ID → Open Microsoft Entra admin center → Entra ID → Groups → All groups. Open the named group → Members → Add members to create a link. Select a member → Remove members → Confirm to reverse it. **Users** means Entra ID → Users → All users.

## 1. Follow a subscription assignment

**Objective** Trace one source into two resource groups. **Prerequisites** Linda Davis and both practice networks.

**Steps** Assign Reader to Linda at subscription IAM. Open prodnet IAM → Role assignments → Scope → Inherited. Check Linda on devnet.

**Expected result and verification** Both show the subscription as the inherited source. Follow the scope link and confirm one direct row at the subscription.

**Cleanup** Remove Linda’s subscription Reader. **Limit** Management groups are unavailable.

## 2. Find the resource group boundary

**Objective** Compare sibling groups. **Prerequisites** Daniel Miller, VM-Production and devnet.

**Steps** Assign Contributor to Daniel at RG-Production IAM. Check Daniel on VM-Production and devnet.

**Expected result and verification** The VM shows Contributor from RG-Production. The development network has no such assignment. Verify the source link and compare the resource group names.

**Cleanup** Remove Contributor at RG-Production. **Limit** The comparison covers the local hierarchy only.

## 3. Separate dependencies from scope

**Objective** Distinguish a VM from its network. **Prerequisites** Alex Morgan and VM-Production connected to prodnet.

**Steps** Assign Virtual Machine Contributor to Alex at VM-Production IAM. Check Alex on that VM, prodnet and RG-Production.

**Expected result and verification** The VM displays This resource. Neither its network nor its parent group receives this row. Find the VM deallocate action in diagnostics.

**Cleanup** Remove the VM assignment. **Limit** A single action result does not predict every deployment dependency.

## 4. Compare Reader and Contributor

**Objective** Observe a management write difference. **Prerequisites** Alex and VM-Production.

**Steps** Assign Reader at VM-Production to Alex. Check Alex and expand diagnostics. Compare Microsoft.Compute/virtualMachines/read and Microsoft.Compute/virtualMachines/write. Remove Reader and repeat with Contributor.

**Expected result and verification** Both grant read. Only Contributor grants write in these isolated tests. Expand the write operation to inspect the matching pattern.

**Cleanup** Remove Contributor. **Limit** No VM setting changes.

## 5. Compare Contributor and Owner

**Objective** Investigate delegation. **Prerequisites** Linda and a disposable RG-Development.

**Steps** Assign Contributor to Linda at RG-Development IAM. Check Linda and locate Microsoft.Authorization/roleAssignments/write. Remove Contributor and repeat with Owner.

**Expected result and verification** Contributor excludes the write. Owner grants it through a management wildcard. Expand each result and compare the evidence.

**Cleanup** Remove Owner immediately. **Limit** This exercise uses only unconditional local records and creates no real administrator.

## 6. Combine direct and inherited assignments

**Objective** Prove that narrower read access does not cancel a write grant. **Prerequisites** Alex and VM-Production.

**Steps** Assign Contributor to Alex at RG-Production. Assign Reader to Alex at VM-Production. Check Alex on the VM.

**Expected result and verification** Find two rows with different scopes. Expand the VM write operation and identify the inherited contributor as its source.

**Cleanup** Remove Reader from the VM and Contributor from the group. **Limit** There is no strongest-role ranking.

## 7. Test independent memberships

**Objective** Diagnose a retained grant. **Prerequisites** Linda, SG-Developers and SG-Auditors.

**Steps** In Groups add Linda to both groups. Assign Reader to both at RG-Production. Check Linda on prodnet. Remove Linda from SG-Developers and check again.

**Expected result and verification** Two initial group assignments become one. Confirm the surviving group is SG-Auditors and virtual network read remains granted.

**Cleanup** Remove both source rows and Linda’s remaining lab membership. **Limit** Group ownership alone supplies no grant.

## 8. Trace a nested group

**Objective** Follow a two-link membership path. **Prerequisites** Alex and the two assigned security groups SG-Developers and SG-Infrastructure.

**Steps** In Groups add Alex to SG-Developers, then add SG-Developers to SG-Infrastructure. Assign Contributor to SG-Infrastructure at RG-Production. Check Alex on VM-Production.

**Expected result and verification** Group assignment identifies SG-Infrastructure. Expand diagnostics and trace both membership links. Verify VM write is granted.

**Cleanup** Remove Contributor and reverse the two membership links. **Limit** The graph uses supported local security groups only.

## 9. Recalculate a dynamic grant

**Objective** Connect a profile edit to a grant. **Prerequisites** Daniel with Department IT and no other Reader grants.

**Steps** Groups → New group → Security → SG-Dynamic-IT → Dynamic User. Configure `(user.department -eq "IT")` and create the group. Assign it Reader at RG-Production. Check Daniel on the VM. In Users → Daniel Miller → Edit properties change Department to Finance and save. Reopen Check.

**Expected result and verification** The original group row disappears. Open SG-Dynamic-IT → Members and confirm Daniel is absent.

**Cleanup** Remove Reader, restore Daniel’s original department and delete only the practice group. **Limit** Local reevaluation does not model Azure propagation delays.

## 10. Remove at the correct scope

**Objective** Identify where an inherited row can be removed. **Prerequisites** Linda and prodnet.

**Steps** Assign Reader to Linda at RG-Production. Open prodnet IAM → Role assignments → Scope → Inherited. Inspect the disabled checkbox, then follow RG-Production (Inherited) and remove the source row.

**Expected result and verification** The child cannot remove the inherited row. Refresh prodnet IAM and confirm the row is gone.

**Cleanup** The source was removed during the exercise. **Limit** No inherited copies exist in the database.

## 11. Understand NotActions

**Objective** Test whether an exclusion vetoes a separate grant. **Prerequisites** Daniel and RG-Development.

**Steps** Assign Contributor at RG-Development to Daniel. Open IAM → Roles → Contributor → View → JSON and locate the authorization write exclusion. Check Daniel. Add User Access Administrator at the same group using the privileged role family and the explicit unrestricted choice. Check again.

**Expected result and verification** Microsoft.Authorization/roleAssignments/write changes to Granted. Expand it and identify the excluded Contributor match and separate positive grant.

**Cleanup** Remove both roles at RG-Development. **Limit** A role exclusion is distinct from a deny assignment. Deny evaluation is unavailable.

## 12. Compare management and data actions

**Objective** Read the correct permission collection. **Prerequisites** The offline role catalog in subscription IAM.

**Steps** Open Roles. Search Owner, Storage Account Contributor, Storage Blob Data Reader and Storage Blob Data Contributor in turn. Choose View → JSON. Compare actions and dataActions. Find the blob read and write paths.

**Expected result and verification** Owner’s management wildcard does not supply a direct blob data grant. Blob Data Reader includes read and Blob Data Contributor includes write. Compare [matrix cases 11–13](../verification/part-06-03-b/PERMISSION-TEST-MATRIX.md).

**Cleanup** Close the pane and clear filters. **Limit** This is definition inspection. Storage resources, keys and indirect access are outside the exercise.

## 13. Investigate a principal

**Objective** Separate group origin from scope origin. **Prerequisites** Alex and SG-Auditors.

**Steps** Add Alex to SG-Auditors. Assign Reader to the group at subscription IAM. Check Alex on VM-Production using the UPN. Open the role, close it and check SG-Auditors itself.

**Expected result and verification** Alex’s group column names SG-Auditors. The group’s own result identifies its direct principal assignment. Both show the inherited subscription scope.

**Cleanup** Remove the subscription grant and membership. **Limit** View my access is unavailable for the training operator.

## 14. Troubleshoot unexpected retained access

**Objective** Find a second grant after removal. **Prerequisites** Daniel and devnet.

**Steps** Assign Reader to Daniel at the subscription and Network Contributor at devnet. Remove the devnet row. Check Daniel on devnet and expand diagnostics.

**Expected result and verification** Virtual network read remains granted through the subscription. Virtual network write is no longer granted. Follow the surviving scope link.

**Cleanup** Remove the subscription Reader. **Limit** The result describes only the supported operations and local grants.

## 15. Restore the original identity

**Objective** Relate assignment resolution to Object ID. **Prerequisites** A disposable fictional user named Casey Lab. Record the UPN and Object ID.

**Steps** Assign Reader to Casey at RG-Development. In Users select Casey → Delete user → Confirm. Refresh RG-Development IAM → Role assignments. In Entra ID → Users → Deleted users select the original Casey → Restore user → Confirm. Reopen Check at RG-Development.

**Expected result and verification** The unresolved row shows Identity not found during deletion. After restoration compare the resolved row with the original ID and verify Reader appears.

**Cleanup** Remove Reader and return the practice user to its original state. **Limit** Permanent deletion cannot be reversed. A replacement user with the same name has a different ID.
