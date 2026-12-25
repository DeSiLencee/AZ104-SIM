# Part 3 — Manual AZ-104 practice

Use a disposable AzureScope database for verification. Do not complete these scenarios against a real Azure account. To isolate an exercise, pass `-- --contentRoot <empty directory outside the repository> --webroot <absolute path to AzureScope.Web/wwwroot>` to the documented startup command.

1. **Create:** Resource groups → Create → Basics. Choose AzureScope Lab Subscription, `rg-az104-network`, West Europe. Add Environment=Training and Department=IT on Tags. Review and create. Check the overview, ARM ID, tags, local notification, Activity log and empty Deployments.
2. **Duplicates:** Review the same name, and then `RG-AZ104-NETWORK`, in the same subscription. Both must be rejected and Create must remain disabled.
3. **Multiple subscriptions:** Add the simulator-only secondary subscription. Create the same name in it and filter the list to that subscription. Clear all selections and apply to see both.
4. **Region:** Use East US for the secondary group. Check its metadata location; it does not constrain future contained resource regions.
5. **Tags:** Add Owner, change Department and remove Environment. Apply and reopen the blade. Check the tag write event.
6. **Deletion:** Open the secondary group's Delete resource group blade. Try a wrong confirmation, then type the displayed name exactly and delete. Verify the list and Recent resources no longer show it, and Activity log still does.
7. **Restart:** Stop only the simulator process. Restart it with the same disposable content root. Check both subscriptions, the surviving West Europe group, tags and the historical delete event.
