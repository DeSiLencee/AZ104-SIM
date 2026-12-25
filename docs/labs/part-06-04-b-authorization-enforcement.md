# Azure RBAC practice in AzureScope

Use a disposable local training environment. Open the account menu in the blue AzureScope header to **Switch simulated identity** or **Return to Training Operator**. Keep a second, independent browser profile open as Training Operator. Tabs in one profile share a selection. Use the second profile for setup and cleanup.

Prepare one enabled training subscription. Under **Resource groups → Create**, create RG-Production, RG-Development, RG-Network and RG-Restricted in East US. As Training Operator, create a VNet with a subnet and a VM in each of the first two groups. Name the VMs VM-PROD-01 and VM-DEV-01. Create another VM named VM-PROD-02 in production. Use the Microsoft Entra ID service → Open Microsoft Entra admin center → Users → New user to create the fictional learners below. Create security groups in **Groups → All groups → New group**. For each assignment below, open the named scope → **Access control (IAM) → Add → Add role assignment**, choose the role, select the member and complete **Review + assign**. Direct assignment removal is available at its original scope.

### 01 · Compare operator and user execution

Use Emma Taylor with no assignments. In the operator profile open **All resources** and record the three VM names. In the learner profile switch to Emma and open **All resources** again. Expect an empty list, an accessible account menu and no matching VM in global search. Verify the original profile still opens a VM. Return the learner profile to Training Operator. Operator recovery is a simulator capability.

### 02 · Configure subscription Reader

Assign Reader to Daniel Miller at **Subscriptions → AzureScope Lab Subscription**. As Daniel open **Virtual machines → VM-PROD-01** and inspect Essentials. Expect both production and development VMs in search, with lifecycle writes unavailable. Open **Access control (IAM) → Check access → View my access** to verify the inherited assignment. Remove Daniel’s direct assignment at the subscription when finished. The catalog covers the supported local services.

### 03 · Configure group Contributor

Assign Contributor to Sarah Wilson at RG-Development. As Sarah open **Virtual machines → VM-DEV-01**, stop and confirm deallocation, then start it again. Verify the state after refresh. Open RG-Development → **Access control (IAM)** and verify that assignment creation is unavailable. Production VMs are outside this grant. Remove the direct assignment. State transitions complete locally.

### 04 · Assign Reader on one VM

Assign Reader to James Anderson at VM-PROD-01 itself. In James’s profile open **All resources** and the VM’s Overview. Expect a single visible VM. Try the previously recorded VM-PROD-02 URL and verify its contents stay hidden. Remove the assignment from VM-PROD-01. The visible VM’s resource ID contains its group name and subscription GUID.

### 05 · Investigate discovery restrictions

Give James the grant from exercise 04. As operator visit both production VMs to populate recent resources. As James open **Home → Recent**, **Favorite**, global search and **Virtual machines**. Verify the sibling’s link is absent in each place. A bookmarked sibling URL is also inaccessible. Remove the grant. Recent timestamps come from local simulator records.

### 06 · Investigate inherited roles

Assign Reader to Daniel at RG-Production. Open **VM-PROD-01 → Access control (IAM) → Role assignments** as Daniel. Inspect the inherited scope and verify that removal is unavailable there. The operator can remove the assignment at RG-Production. Refresh as Daniel and verify loss of visibility. AzureScope models subscription, group and resource scope.

### 07 · Investigate nested groups

Create SG-Helpdesk with Alex Morgan as a member and SG-Infrastructure with SG-Helpdesk as a member. Assign Reader to SG-Infrastructure at RG-Production. As Alex open **VM-PROD-01 → Access control (IAM) → Check access → View my access**. Inspect the source group and training diagnostics. Remove Alex through **Entra → Groups → SG-Helpdesk → Members**, refresh, and verify the VM disappears. Restore the membership for exercise 09 or remove the assignment and both test groups. Group ownership alone grants no Azure role.

### 08 · Investigate dynamic membership

Set Alex’s department to IT in **Entra → Users → Alex → Edit properties**. Create a dynamic user security group with rule `user.department -eq "IT"` and assign Contributor at RG-Development. As Alex, restart the running VM-DEV-01. Change Alex’s department in the operator profile, refresh and verify the grant disappears. Restore the original department, remove the assignment and delete the test group. This exercise uses AzureScope’s supported local rule language and active processing.

### 09 · Create VM Helpdesk Operator

Use the nested groups from exercise 07. Remove any broader production Reader assignment to isolate the custom grant. Open **RG-Production → Access control (IAM) → Add → Add custom role**. Create VM Helpdesk Operator with the VM operations read, instanceView/read, start/action and restart/action under Microsoft.Compute/virtualMachines. Set RG-Production as the assignable scope. Assign the role to SG-Infrastructure. Verify Alex’s **View my access** shows the custom role and a missing VM write grant. Keep it for exercises 10–13, then remove assignments before deleting the definition. Instance-view read enables the runtime status display.

### 10 · Start and restart with least privilege

Use Alex and the custom role from exercise 09. Have the operator deallocate VM-PROD-01. As Alex, open its Overview, select **Start**, refresh and confirm Running. Select **Restart** and confirm. Expect **Stop** to be unavailable. Verify the two successful operations in the operator’s Activity log. Restore the desired power state as operator. The simulator completes the actions synchronously.

### 11 · Investigate unauthorized VM deletion

Use Alex with the same four permissions. Open **VM-PROD-01 → Delete** and inspect the confirmation blade. Verify the command is disabled and the VM remains present after refresh. As operator inspect its disks and NICs and confirm the links survived. Keep the fixture for exercise 12. Provider-managed VM deletion with dependencies is reserved for Training Operator even when the user holds VM delete.

### 12 · Change permissions in a live session

As operator open **RG-Production → Access control (IAM) → Roles → VM Helpdesk Operator → Edit**. Add Microsoft.Compute/virtualMachines/deallocate/action and save. In Alex’s existing session refresh the running VM, select **Stop** and verify deallocation. Remove the permission, start the VM and verify that Stop becomes unavailable again. Leave the original four-operation role in place. A previously rendered command never supplies the execution decision.

### 13 · Revoke an assignment

Keep Alex signed in on VM-PROD-01. As operator open **RG-Production → Access control (IAM) → Role assignments**, select SG-Infrastructure’s direct helpdesk assignment and remove it. Refresh **All resources** as Alex. Verify the production VM disappears and its direct URL is unavailable. Restore the assignment only if later exercises need it. Other independent grants can preserve access and should be removed from this disposable fixture before testing.

### 14 · Configure Network Contributor

Assign Network Contributor to Linda Davis at RG-Network. As Linda open **Network security groups → Create**, choose RG-Network, East US and NSG-Linda. Review and create, then choose **Inbound security rules → Add**. Create AllowHttps on TCP port 443 at priority 220. Refresh and verify it persists. VM lifecycle controls in another group are outside this grant. Delete the unassociated NSG and remove the assignment after exercise 15. Rule evaluation models supported IPv4 fields.

### 15 · Investigate linked network authorization

As operator create nonoverlapping VNets in RG-Network and RG-Development. Give Linda Network Contributor on the first VNet and Reader on the second. Open the first VNet → **Peerings → Add**, enter local and remote link names, choose the second VNet and submit. Expect LinkedAuthorizationFailed and no peering in either VNet. Add Network Contributor at the second VNet, repeat and verify both directions. Remove each directional link and the test grants. The exercise supports same-subscription peers.

### 16 · Compare Contributor and assignment administration

Give Sarah Contributor at RG-Development. Give Olivia Martin User Access Administrator at RG-Restricted. As Sarah inspect **RG-Development → Access control (IAM)** and verify Add role assignment is unavailable. As Olivia use the same command at RG-Restricted to assign Reader to Emma. Verify access in Emma’s profile, then remove the assignment and refresh Emma’s view. Remove both administrators’ test grants. Use unconditional, permanent assignments.

### 17 · Separate Azure Owner and directory administration

Give Michael Brown Owner at RG-Restricted. As Michael open that group’s **Access control (IAM) → Roles** and inspect the role catalog. Open **Microsoft Entra ID** and try opening the directory users page. Expect the simulator’s Training Operator requirement. Check the users list in the operator profile and verify no directory change occurred. Remove Michael’s assignment. Entra directory roles are outside the simulation.

### 18 · Troubleshoot AuthorizationFailed

Assign Daniel Reader on a VM and note its subscription. As Daniel open the VM’s **Access control (IAM) → Check access → View my access → Permission diagnostics** and inspect Microsoft.Compute/virtualMachines/start/action. Verify the missing grant and disabled lifecycle command. Inspect an existing denied attempt in **Activity log** as operator or use the disposable enforcement browser fixture to generate one. Compare the action and correlation ID with the permitted scope. Remove the Reader assignment. Disabled commands stop before an HTTP request and create no failure record.

### 19 · Inspect management activity

Use the successful and failed requests from exercises 10 and 18 or the isolated browser fixture. Give Daniel subscription Reader. Open **Activity log**, choose the subscription and filter by operation or status. Expand an event to verify its caller, Object ID, correlation ID, target and outcome. Switch to Emma without an Activity Log grant and verify those entries disappear. Remove Daniel’s assignment. Failed permission checks are recorded as local authorization evidence. Entra directory audit has its own page.

### 20 · Recover a disabled identity

Give Alex a limited role, open his VM in one profile and keep the second profile as operator. In **Entra → Users → Alex**, disable the account and confirm. Refresh the first profile and inspect the account menu. Verify Recovery required, and select **Return to Training Operator** explicitly. Confirm the VM and assignment still exist. Re-enable Alex through Entra and remove the training assignment. Processes and sessions are local. A restart also requires recovery for a previously issued session ticket.
