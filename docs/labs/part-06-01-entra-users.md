# AZ-104 practice • Microsoft Entra users

Run AzureScope locally. Use a fresh practice environment or choose unused names and substitute them throughout. Use fictional data only. Each lab gives its starting point. **All users** means **Entra ID → Users → All users** in the Entra left menu. Expand the menu with ☰ if necessary. Keep the practice objects between labs. Never delete an object you did not create.

## 1. Explore the tenant

**Objective and concept** Identify the directory boundary and distinguish a tenant ID from a subscription ID.

**Prerequisite and data** Start at Azure Home with the default AzureScope Training tenant.

1. Open **Microsoft Entra ID** and note **Tenant ID** and **Primary domain**.
2. Choose **Open Microsoft Entra admin center → Entra ID → Overview**. Copy the tenant ID and record the user count.
3. Refresh and compare both IDs and the domain.

**Expected result and validation** Both views show the same GUID and azurescopelab.onmicrosoft.com. Refresh leaves the ID unchanged.

**Cleanup and difference** No changes. The training domain and license imply no registration or entitlement.

## 2. Create a cloud user

**Objective and concept** Create a member with a user principal name (UPN).

**Prerequisite and data** Lab 1. Use Alex Morgan and the unused local name alex.

1. Open **All users → New user → Create new user**.
2. On **Basics**, enter alex, retain the tenant suffix and derived nickname, enter Alex Morgan and leave **Account enabled** checked.
3. Choose **Review + create**, inspect the member and UPN, then choose **Create**.
4. Copy **Object ID** and search All users for alex@.

**Expected result and validation** The enabled member appears once with the reviewed UPN. The tenant count increases by one.

**Cleanup and difference** Keep Alex through lab 10. No password is generated or entered.

## 3. Configure a profile

**Objective and concept** Distinguish usage location from a contact address.

**Prerequisite and data** Lab 2. Use IT, System Administrator and United States.

1. Open **All users → Alex Morgan → Edit properties → Job information**. Set **Department** to IT and **Job title** to System Administrator.
2. Select **Settings** and choose United States for **Usage location**. Choose **Save**.
3. Refresh the profile and select **Properties**.

**Expected result and validation** The two job fields and usage location persist. The street address remains empty.

**Cleanup and difference** Retain the profile. No license assignment or eligibility check runs.

## 4. Rename the user

**Objective and concept** Distinguish a mutable UPN from a stable directory object ID.

**Prerequisite and data** Lab 2 and its recorded ID. Use alex.morgan.

1. Open **All users → Alex Morgan → Edit properties → Identity**.
2. Change the UPN prefix to alex.morgan. Leave **Mail nickname** unchanged. Choose **Save**.
3. Search **All users** for alex.morgan@ and open Alex Morgan.

**Expected result and validation** The UPN changes and Object ID matches lab 2. The user-specific **Audit logs** include Change UPN.

**Cleanup and difference** Keep the new UPN. No downstream sign-in or mailbox synchronization occurs.

## 5. Disable and re-enable

**Objective and concept** Block account use while retaining the object.

**Prerequisite and data** Enabled Alex Morgan from lab 2.

1. Open **All users → Alex Morgan → Disable account**. Check the identity and choose **Confirm**.
2. Open **All users → Add filter → Account status → Disabled**. Find Alex.
3. Close the filter menu and open **Alex Morgan → Enable account → Confirm**.

**Expected result and validation** Overview returns to Enabled with the original ID. Both activities appear in Audit logs.

**Cleanup and difference** Leave enabled. No real sessions or tokens exist.

## 6. Simulate an administrative reset

**Objective and concept** Recognize the change-at-next-sign-in state.

**Prerequisite and data** Alex Morgan, a local member.

1. Open **All users → Alex Morgan → Reset password**. Verify Alex's UPN before choosing **Confirm**.
2. Open **Properties**. Inspect **Last simulated reset** and **Change at next sign-in**.
3. Select **Audit logs** and locate Reset password.

**Expected result and validation** A new reset time and Yes appear. No password appears in the event.

**Cleanup and difference** Keep the timestamp. There is no sign-in, delivery or credential to discard.

## 7. Invite an external guest

**Objective and concept** Identify an external identity and invitation state.

**Prerequisite and data** An unused consultant@example.com address. Leave Display name blank.

1. Open **All users → New user → Invite external user**. Enter the address and leave **Send invite message** unchecked.
2. Choose **Review + invite → Invite**. Inspect **User type**, **External user state** and the UPN.
3. Verify that **Reset password** is disabled. Optionally use **Training only · Simulate redemption → Confirm**.

**Expected result and validation** The Guest has a #EXT# UPN and Pending acceptance changes to Accepted only after simulated redemption.

**Cleanup and difference** Keep for lab 8. Neither email nor real redemption occurs.

## 8. Assign and remove a manager

**Objective and concept** Manage an organizational relationship without granting access.

**Prerequisite and data** Enabled Alex Morgan and consultant@example.com from labs 5 and 7.

1. Open **All users → consultant@example.com → Edit properties → Job information**.
2. Search for Alex, select Alex Morgan as **Manager** and choose **Save**. Open **Properties** and verify the manager link.
3. Repeat the edit, select **No manager**, then **Save**.

**Expected result and validation** The link disappears. The guest's **Audit logs** show Assign manager and Remove manager.

**Cleanup and difference** Leave the relationship removed. The local picker restricts new selections to enabled users. No roles or permissions change.

## 9. Delete and restore

**Objective and concept** Recover a soft-deleted user within the retention window.

**Prerequisite and data** Alex Morgan and the lab 2 ID. Keep the UPN available.

1. Open **All users → Alex Morgan → Delete → Confirm**. Verify Alex is absent from All users.
2. Open **Entra ID → Users → Deleted users**. Search for Alex and inspect the deletion date and remaining days.
3. Select only Alex. Choose **Restore user → Confirm**. Reopen Alex in All users.

**Expected result and validation** The previous UPN, profile, enabled state and original ID return.

**Cleanup and difference** Leave Alex restored. Restoration stops at 30 days UTC. Expired rows require manual purge and deleted manager links stay removed.

## 10. Investigate directory events

**Objective and concept** Trace identity operations separately from Azure resource management.

**Prerequisite and data** Alex's lab 2 ID and the changes from labs 4–9.

1. Open **All users → Alex Morgan → Audit logs**. Compare the target ID with your record.
2. Locate Change UPN and its Update user event. Scroll horizontally to compare correlation IDs, modified property names and the training actor.
3. Choose **All activities**. Locate Invite external user and compare its target with Alex's ID.

**Expected result and validation** The rename events share a correlation ID. The guest has a different target. Directory actions have no corresponding ARM deployment.

**Cleanup and difference** If finished, select only your two practice users in All users and choose **Delete user → Confirm**. Leave them recoverable or use **Deleted users → Permanently delete → Confirm** only for your disposable records. Permanent deletion cannot be undone. This log retains successful local events and field names without profile values or live administrator identities.
