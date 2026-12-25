# AZ-104 practice • Entra groups

Start locally through **Azure Home → Microsoft Entra ID → Open Microsoft Entra admin center**. In these exercises **All groups** means **Entra ID → Groups → All groups**. Use a disposable practice directory. Through **Entra ID → Users → All users → New user → Create new user**, prepare enabled Alex Morgan and Daniel Miller with Department IT, and Linda Davis with Department HR. Use fictional UPN prefixes alex62, daniel62 and linda62. Set departments on Properties. Review and create each user. Record their object IDs and use the UPNs to distinguish similar names. Retain the lab objects until lab 10.

## 1. Create an assigned security group

**Objective** Identify a security principal and its membership type. **Prerequisite** A local directory.

1. Open **All groups → New group**. Select Security, name it SG-IT-Admins and enter IT practice as the description.
2. Keep Assigned and choose **Create**. Copy the Object ID from Overview.
3. Return to All groups and search for SG-IT-Admins.

**Check** One new group has the recorded ID and no direct members. **Cleanup** Keep it for lab 2. **Limit** Creating a security group grants no resource access here.

## 2. Manage direct members

**Objective** Add and remove assigned users. **Prerequisite** Lab 1 and the three training users.

1. Open **All groups → SG-IT-Admins → Members → Add members**. Search by alex62 and daniel62, check each and choose **Select**.
2. Check Daniel's row, choose **Remove → Confirm**, then add him back.
3. Open Alex through the member link, then choose **Groups**.

**Check** Both are direct members and Alex's view includes the group. **Cleanup** Leave both assigned. **Limit** No devices or synchronized objects participate.

## 3. Separate owners from members

**Objective** Distinguish group administration from membership. **Prerequisite** Lab 2.

1. Open **All groups → SG-IT-Admins → Owners → Add owners**. Select linda62 and choose **Select**.
2. Refresh Owners, then inspect **Members**.

**Check** Linda appears only under Owners. Alex and Daniel remain members. **Cleanup** Leave Linda as owner. **Limit** Ownership has no simulated authorization effect and confers no Azure Owner role.

## 4. Create a Microsoft 365 group

**Objective** Compare mail-enabled collaboration groups with security groups. **Prerequisite** An unused local alias.

1. Open **All groups → New group**. Select Microsoft 365, enter M365-Project-Team and the email prefix project-team. Keep Assigned and choose **Create**.
2. Open **Members → Add members**. Search for SG-IT-Admins, then for linda62. Select Linda and choose **Select**.

**Check** The picker offers users only. Overview shows the training address. **Cleanup** Keep the group. **Limit** No mailbox, Team or site is created.

## 5. Configure nested groups

**Objective** Trace direct and transitive membership. **Prerequisite** SG-IT-Admins from lab 2.

1. Open **All groups → New group** and create an Assigned Security group named SG-Infrastructure.
2. Open **Members → Add members**, select SG-IT-Admins and choose **Select**.
3. Compare **Direct members** with **All members**. Try adding SG-Infrastructure to SG-IT-Admins through Members.

**Check** Only the child is direct. All members also lists Alex and Daniel. The reverse link is rejected. **Cleanup** Retain the valid link only. **Limit** Directory traversal predicts no application or licensing behavior.

## 6. Create a dynamic group

**Objective** Use a profile attribute to calculate membership. **Prerequisite** Original training departments.

1. Open **All groups → New group**. Select Security, enter SG-Dynamic-IT and choose Dynamic User.
2. Under **Add dynamic query** select department, -eq and enter IT without quotes. Choose **Apply expressions**.
3. Verify `(user.department -eq "IT")`, choose **Validate**, then **Create**. Open **Members**.

**Check** Alex and Daniel qualify and Linda does not. There is no manual Add members command. **Cleanup** Keep this rule. **Limit** Local evaluation requires no subscription or license.

## 7. Validate a rule

**Objective** Test a proposed change before saving. **Prerequisite** Lab 6.

1. Open **All groups → SG-Dynamic-IT → Dynamic membership rules**.
2. Enter `(user.department -eq "IT") -and (user.accountEnabled -eq true)`. Choose **Validate Rules (Preview) → Add users**. Check Alex and Linda, choose **Select → Validate**.
3. Compare the two results and choose **Save**. Reopen Dynamic membership rules and try `user.invalid -eq true`. Choose **Validate**, then **Discard**.

**Check** Alex matches, Linda does not and the invalid rule cannot replace the saved rule. **Cleanup** Retain the valid compound rule. **Limit** The editor accepts a documented subset of Microsoft syntax.

## 8. Investigate recalculation

**Objective** Relate profile updates and account status to membership. **Prerequisite** Lab 7.

1. Open **Entra ID → Users → All users → Linda Davis → Edit properties → Job information**. Set Department to IT and save. Repeat for Daniel with Finance.
2. Open **All groups → SG-Dynamic-IT → Members**. Inspect the results.
3. Open Alex from Members. Choose **Disable account → Confirm**. Compare his **Groups** with the dynamic group's Members.

**Check** Only Linda remains among the three in the dynamic group. Alex retains SG-IT-Admins. **Cleanup** Enable Alex and restore Linda to HR and Daniel to IT. **Limit** Refresh reads current data synchronously. Real processing can lag.

## 9. Delete and restore groups

**Objective** Recover supported groups without changing identity. **Prerequisite** Labs 1 and 4.

1. Record both IDs. In **All groups** check only SG-IT-Admins and M365-Project-Team. Choose **Delete → Confirm**.
2. Open **Groups → Deleted groups**. Inspect both dates, check the two groups and choose **Restore group → Confirm**.
3. Reopen each group in All groups and compare IDs, owners and members.

**Check** Original IDs and retained relationships return. **Cleanup** Keep both for audit review. **Limit** Security group recovery models the public-cloud preview. Expired rows require explicit cleanup locally.

### Optional conversion exercise

Use an additional disposable Assigned Security group named SG-Conversion. Add Daniel and set Linda as owner. Record the group ID. In Properties change Membership type to Dynamic User. Under Configure Rules choose department and -in, enter `["HR","Finance"]`, apply expressions and validate. Choose Save and read the warning. Cancel once and verify the original members by reopening the group. Repeat and confirm. With the starting profiles Linda matches and Daniel drops out. Verify the ID and owner. In Properties switch back to Assigned, save and confirm. Linda remains a member independently of ownership. Check Audit logs for both changes and delete SG-Conversion. This synchronous exercise replaces explicit membership and cannot reconstruct earlier links.

## 10. Investigate audit events

**Objective** Correlate group lifecycle and relationship changes. **Prerequisite** Restored SG-IT-Admins.

1. Open **All groups → SG-IT-Admins → Audit logs**. Match Target ID against the recorded ID.
2. Select Activity **Add member**, choose **Apply**, then **Reset filters**. Inspect GroupManagement events including Restore group.
3. Choose **All activities** and distinguish user actions from group actions.

**Check** Target and correlation IDs identify group operations independently of ARM activity. **Cleanup** Delete only the four lab groups, then the three lab users if created for this exercise. Leave them recoverable unless intentional permanent deletion is required. **Limit** Audit contains successful local operations and field names, with no cloud actor or sign-in telemetry.
