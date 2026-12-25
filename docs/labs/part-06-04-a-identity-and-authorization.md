# AZ-104 labs · Training identities and authorization preview

Use a disposable local AzureScope environment with fictional directory data. Begin in Training Operator. Keep an independent browser profile for lab setup when a different browser previews a user. All operation results in these labs describe calculated entitlement. Resource and directory changes require switching back to the operator.

## Navigation used throughout

- **Account** means the upper-right account control in [AzureScope](http://localhost:5100/). Switch simulated identity → search by UPN or Object ID → select result → Switch identity. **Recover** means Account → Return to Training Operator. Recovery is also available on the picker page.
- **IAM** means Home → search exact resource name → resource → Access control (IAM). **My access** means IAM → Check access → View my access. Expand **AzureScope training only** to inspect the operations. Reopen after each change.
- **Assign** means IAM → Add → Add role assignment → select role → Next → Select members → select the intended Object ID → Save → Next → Review + assign. Choose Privileged administrator roles for Contributor. For subscription scope open Subscriptions → AzureScope Lab Subscription → IAM.
- **Remove** means original scope → IAM → Role assignments → Scope → This resource → select the recorded lab assignment → Remove → Yes. Use [Entra group navigation](part-06-02-entra-groups.md) for membership management.
- **Analyze** means My access → AzureScope training only → Analyze an operation and its dependencies. Select a workflow, enter any related local GUID and choose Evaluate. Copy a GUID from the blade URL or its properties. A GUID resolves to a model in the local training tenant.

## 1. Prepare the environment

**Objective and prerequisites** Set up a directory and resource hierarchy in a clean Training Operator session.

**Steps** Open Home → Microsoft Entra ID → Open Microsoft Entra admin center. Under Users create Alex Morgan, Linda Davis and Daniel Miller with distinct fictional UPNs. Under Groups create SG-Helpdesk and SG-Infrastructure. Return to Azure. Open Resource groups → Create and add RG-Production and RG-Development. Create one VNet and one VM in each group through the Virtual networks and Virtual machines service pages.

**Expected result and verification** Check both VM Overview pages and copy the network and VM IDs. Confirm the users appear in Entra.

**Cleanup and limit** Retain the fixture through lab 15, then remove practice grants and resources following normal dependency checks. Setup is a local operator capability.

## 2. Switch identities

**Objective and prerequisites** Select Alex and then Linda from the lab directory.

**Steps** Open Account → Switch simulated identity. Search Alex’s name, select and confirm. Refresh Home and open Microsoft Entra Admin Center. Use the Entra account menu to switch to Linda by UPN.

**Expected result and verification** The header and account panel show the selected person in both shells. Confirm Linda’s UPN and Permission preview.

**Cleanup and limit** Recover through Account. A context selection is local to the browser session.

## 3. Open View my access

**Objective and prerequisites** Inspect VM-Production with Alex after assigning Reader to him at that VM.

**Steps** Switch to Alex. Open VM-Production → IAM → Check access → View my access. Open Reader details and inspect the JSON tab.

**Expected result and verification** The assignment says This resource. No manual user lookup is needed. Expand diagnostics and verify VM read is granted.

**Cleanup and limit** Recover and remove the VM Reader assignment. The operator itself has no Azure assignment in My access.

## 4. Compare Reader and Contributor

**Objective and prerequisites** Compare two users on VM-Production. Assign Reader to Alex and Contributor to Linda there.

**Steps** Select Alex and open My access. Check VM start and read under diagnostics. Select Linda and repeat.

**Expected result and verification** Both users receive read. Linda receives start. Attempting a resource change from preview shows Training Operator required if the current form is submitted.

**Cleanup and limit** Recover and remove both VM grants. Preview blocks mutations even with a calculated grant.

## 5. Investigate direct grants

**Objective and prerequisites** Distinguish Linda’s direct network grant from group assignments. Use the production VNet.

**Steps** Assign Network Contributor directly to Linda on the VNet. Switch to Linda. Open VNet My access. Inspect This resource and the group assignment column.

**Expected result and verification** Direct assignment identifies Linda by Object ID. Virtual network write is granted in diagnostics. VM-Production write is absent from this grant.

**Cleanup and limit** Recover and remove the VNet grant. Network roles do not govern Entra.

## 6. Follow inheritance

**Objective and prerequisites** Give Daniel Reader at AzureScope Lab Subscription only.

**Steps** Switch to Daniel. Open VM-Development My access. Follow the inherited source link. Open VM-Production My access and compare.

**Expected result and verification** Both VM blades show the same subscription source. Check read evidence in each panel.

**Cleanup and limit** Recover and remove the source assignment. Inherited rows cannot be removed at the VM.

## 7. Trace nested memberships

**Objective and prerequisites** Use Alex, SG-Helpdesk and SG-Infrastructure.

**Steps** In Entra add Alex to SG-Helpdesk and nest that group inside SG-Infrastructure. Assign Reader at RG-Production to SG-Infrastructure. Switch to Alex and open VM-Production My access.

**Expected result and verification** Reader comes from the production group scope through SG-Infrastructure. Expand the displayed membership links and verify both hops.

**Cleanup and limit** Recover, remove the role assignment and reverse the two lab links. Ownership alone supplies no role entitlement.

## 8. Change dynamic membership

**Objective and prerequisites** Use Daniel and an independent operator context.

**Steps** Set Daniel’s Department to IT. Create SG-Dynamic-IT as a Dynamic User security group with `(user.department -eq "IT")`. Assign it Reader at RG-Production. Preview Daniel at VM-Production. In the operator context change Department to Finance. Refresh My access.

**Expected result and verification** The group assignment disappears from Daniel’s view. Verify Members in Entra from the operator context.

**Cleanup and limit** Remove the lab Reader assignment, restore the profile and delete only the lab group. Timing is immediate in fresh local requests.

## 9. Evaluate a helpdesk custom role

**Objective and prerequisites** Apply the VM Helpdesk Operator template to Alex or SG-Helpdesk in RG-Production.

**Steps** Create the role from [the JSON guide](../AZURE-CUSTOM-ROLES.md), assign it at RG-Production and switch to Alex. Open VM-Production My access and inspect VM read, start, restart, write and delete.

**Expected result and verification** Read, start and restart are granted. Write and delete are absent without an independent grant. Compare the evidence to the original scope.

**Cleanup and limit** Recover, remove assignment and delete the lab definition. No VM command needs to run.

## 10. Compare production and development

**Objective and prerequisites** Use Alex with a production-only Reader assignment.

**Steps** Assign Reader on RG-Production. Switch to Alex and open My access on each VM.

**Expected result and verification** Production receives inherited Reader. Development shows no applicable supported assignments. Development remains visible because response filtering is deferred.

**Cleanup and limit** Recover and remove the production assignment. Read visibility and operation entitlement are separate in this phase.

## 11. Compare independent browser sessions

**Objective and prerequisites** Use two browser profiles and Alex and Daniel.

**Steps** In context A select Alex. In B open AzureScope Home, verify Training Operator and select Daniel. In A refresh the same page and open a new tab. Recover only B.

**Expected result and verification** A’s tabs both use Alex. B uses Daniel until explicit recovery. Review the account panels to confirm neither change crosses contexts.

**Cleanup and limit** Recover A and B. Tabs in one browser context share one selected identity.

## 12. Disable and recover

**Objective and prerequisites** Use Alex in context A and an operator in B.

**Steps** In B open Entra → Users → Alex Morgan → Disable account and confirm. In A refresh Home and open Account. Verify Recovery required and choose Return to Training Operator. Re-enable Alex in B.

**Expected result and verification** A does not return to the operator until recovery. Verify Alex appears as selectable after re-enable.

**Cleanup and limit** Keep Alex enabled and recover both contexts. Azure authentication token timing is outside this exercise.

## 13. Delete and recover

**Objective and prerequisites** Use a disposable fictional user Casey Lab in A and an operator in B.

**Steps** Select Casey in A. In B open Users → Casey Lab → Delete and confirm. Refresh A, open Account and choose Return to Training Operator. Restore Casey through Entra → Users → Deleted users.

**Expected result and verification** A reports deletion and allows explicit recovery. The restored object is eligible for a fresh selection if enabled. Compare its Object ID with your original record.

**Cleanup and limit** Leave the learner’s other users intact. Delete only Casey when finished. Permanent deletion cannot be restored.

## 14. Inspect linked scope requirements

**Objective and prerequisites** Use Alex, the two lab VNets with nonoverlapping address ranges and no existing peering.

**Steps** Assign Network Contributor at the production VNet to Alex. Switch to Alex. Open the VNet My access → Analyze. Select PeerNetworks, enter the development VNet GUID, enter peer-lab-local and peer-lab-remote as peering names, select reciprocal peering and evaluate.

**Expected result and verification** The plan includes separate local and remote operations. The remote requirement has no applicable grant. In an operator context add Network Contributor at the development VNet and reevaluate.

**Cleanup and limit** Recover and remove both grants. No peering is created.

## 15. Inspect multiple creation permissions

**Objective and prerequisites** Use Linda, RG-Production and its existing subnet. Open the production VNet → Subnets → select your subnet. Copy the GUID after `child=` in the local URL.

**Steps** Assign a suitable role granting VM write at RG-Production. Switch to Linda. Open RG-Production My access → Analyze. Choose CreateVm, enter the existing subnet Object ID and a new fictional VM name. Evaluate and read the scoped requirements. Add a relevant Network Contributor grant from the operator context and evaluate again.

**Expected result and verification** A VM write alone never establishes whole-workflow entitlement. Check separate NIC and subnet permissions and the unresolved deployment note. The proposed VM path uses the current group.

**Cleanup and limit** Recover, remove the lab grants and leave the existing subnet intact. This exercise analyzes proposed targets and does not create resources.
