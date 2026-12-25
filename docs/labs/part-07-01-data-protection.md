# AZ-104 storage protection practice

All exercises use AzureScope offline. Browser evidence is pending. Use disposable resources. AzureScope stores management settings only. No objects are deleted, restored, versioned or billed. Use a fresh flat Standard GPv2 account with restore and immutability off unless the exercise states otherwise.

Read requires account and applicable child reads. Blob and File add the respective blobServices/write or fileServices/write. Both adds both writes and Activity log read. Create requires a simulated resource group with account creation and applicable service writes. Split requires two preconfigured simulated readers as described below.

For edits record initial values, select Save and reopen through the same path to verify. Restore original values after each exercise, clearing restore before disabling prerequisites. Discard abandons unsaved changes. Exit wizard comparisons without creating. Delete only disposable lab accounts with account delete permission after checking dependencies.

## Lab 01 — Find recovery settings

Storage accounts → select lab account → Data management → Data protection (Read)

Open Recovery and note the blob retention. Compare the displayed value with Overview. Service settings live under Data management.

## Lab 02 — Create a GPv2 account

Storage accounts → Create → Basics → Data protection (Create)

Choose an enabled subscription, an existing lab group, eastus, a free name such as labprotect104, Standard GPv2 and LRS. Keep all three seven-day values. Review + create, then Create. Open the new blade and verify each seven-day value. Creation can require service permissions.

## Lab 03 — Protect blobs

Storage accounts → select lab account → Data management → Data protection (Blob)

Set blob retention to 14. Verify 14 and unchanged container retention. Blob retention covers individual objects.

## Lab 04 — Protect containers

Storage accounts → select lab account → Data management → Data protection (Blob)

Set container retention to 21. Verify 21 and unchanged blob retention. Containers have a separate recovery period.

## Lab 05 — Protect shares

Storage accounts → select lab account → Data management → Data protection (File)

Set file share retention to 30. Verify 30 and unchanged blob retention. Azure Files has its own service properties.

## Lab 06 — Toggle versioning

Storage accounts → select lab account → Data management → Data protection (Blob)

Enable versioning, save and reopen. Clear versioning and save again on an account without restore or immutability. Verify each persisted selection. Disabling tracking applies to future changes.

## Lab 07 — Limit change feed

Storage accounts → select lab account → Data management → Data protection (Blob)

Enable change feed and enter 30 days. Verify 30 after saving. Retention limits change history.

## Lab 08 — Keep history indefinitely

Storage accounts → select lab account → Data management → Data protection (Blob)

Start with a 30-day feed. Clear the period and keep change feed selected. Verify a checked box and empty period. Indefinite retention differs from disabled tracking.

## Lab 09 — Configure restore

Storage accounts → select lab account → Data management → Data protection (Blob)

Use a fresh flat account. Set blob retention to 14, enable versioning and change feed, leave feed retention blank and set restore to 7. Verify all four values. The restore window must fit within soft delete.

## Lab 10 — Break a dependency

Storage accounts → select lab account → Data management → Data protection (Blob)

Start with lab 09 and reduce blob retention to 7. Expect rejection. Reload and confirm 14 and 7. Equal windows are invalid.

## Lab 11 — Compare namespaces

Storage accounts → Create → Basics → Data protection (Create)

Compare Standard GPv2 with Advanced → hierarchical namespace off and on. Revisit Data protection each time. Check that tracking disappears with HNS while soft delete remains. Namespace affects feature eligibility.

## Lab 12 — Compare Premium profiles

Storage accounts → Create → Basics → Data protection (Create)

On Basics choose Premium. Compare Block blobs, File shares and Page blobs in turn. Check for blob controls, share retention alone and neither respectively. Performance alone cannot determine eligibility.

## Lab 13 — Investigate immutability

Storage accounts → Create → Basics → Data protection (Create)

Use flat Standard GPv2. Enable versioning and version-level immutability. Inspect Review + create. Check both values and exit before creation. Account support is permanent in this lab. It does not apply a retention policy.

## Lab 14 — Compare child rights

Storage accounts → select lab account → Data management → Data protection (Split)

Use a simulated account reader with both service reads and only Blob write. Change blob days to 11. Repeat with only File write and share days 12. Check the other service is read-only and preserved after each save. Child management grants can differ.

## Lab 15 — Trace a mixed save

Storage accounts → select lab account → Data management → Data protection (Both)

Set container days to 13 and share days to 16. Save and open Activity log on the account. Find both child writes for the same save. One user action can affect multiple service targets.

## Lab 16 — Detect stale edits

Storage accounts → select lab account → Data management → Data protection (Blob)

Open the same blade in two tabs. Save container days 10 in A then submit 15 in B. Expect a conflict in B. Reload and confirm 10. A stale version cannot replace a newer save.

## Lab 17 — Correct review

Storage accounts → Create → Basics → Data protection (Create)

On flat Standard GPv2 enter blob days 7 and restore days 7 with versioning and change feed on. Review, return to Data protection and enter restore days 6. Check the first error and corrected review. Exit before Create. Validate prerequisites again after changing retention.
