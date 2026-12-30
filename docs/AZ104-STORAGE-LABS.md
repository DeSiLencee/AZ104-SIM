# Storage Exam Essentials handoff

Owner baseline AzureScope-AZ104-Baseline-eITdUx restored five projects and passed 446/446 Debug and Release with zero skips and one xUnit2013 warning each. Static review only for this package. Two GroupTests and one EnforcementTests addition give 449 expected. The preservation assertion now uses Assert.Single.

## Portal walkthrough

Start as Training Operator in an enabled subscription on a Standard GPv2 account with public access from all networks. Create two private containers and one SMB share. Local practice credentials are account-scoped references evaluated on this blade. Existing portal data handlers enforce the active identity independently. Never enter actual credentials.

1. Security + networking → Access keys. Show and copy key1. Connect, rotate the active key and see the denial. Switch to key2 and regenerate key1 safely. Repeat in reverse. Disable Shared Key in Configuration and check again.
2. Shared access signature. Select the Blob service through a container. Generate a read token, test write, another container and a time after expiry. Compare account scope and service scope. Regenerate the signer and compare with Blob user delegation. Revoke delegation. Check HTTPS and source IP. This subset uses one service per account SAS, object read/write, a simulated operator delegation and one optional IPv4. Issuing a 26th local example removes the oldest.
3. Containers or File shares → open resource → Access policy. Save a read identifier. Link a service SAS, change permissions to write, then delete the identifier. Repeat read after each step. Policy changes apply immediately in training.
4. Identity-based access. Save one source. Select an SMB share. Compare Reader and Contributor with directory permission on and off. Use share IAM to assign Storage File Data Privileged Reader to a training user. Switch identities and use the share Identity-based access link to reach diagnosis via the files exercise. Portal privileged checks and example directory rights are separate training inputs. Configuration affects the training scenario only.
5. Encryption → Customer-managed keys exercise. Select protected vault, identity and key access, then remove each individually and inspect feedback. Existing server-side encryption remains visible.
6. Storage Explorer and AzCopy. Upload and download lab.txt using the linked browser. Compare sign-in, switched client and a read SAS. Test expired and insufficient permissions. Select copy and a second container. Command feedback checks the plan only. Verify source and destination permission separately.

Existing account networking rules, object replication, lifecycle evaluation, version recovery, deleted containers and share snapshots have learner paths in the storage browser and policy blades. Recheck a blocked request, a delivered change, a lifecycle candidate and restored content in owner acceptance.

## References and limits

[Microsoft SAS overview](https://learn.microsoft.com/en-us/azure/storage/common/storage-sas-overview) and [stored policies](https://learn.microsoft.com/en-us/rest/api/storageservices/define-stored-access-policy) inform the service-only policy link and five identifier limit. [Manage keys](https://learn.microsoft.com/en-us/azure/storage/common/storage-account-keys-manage) documents Show, Copy and rotation. [Portal reference image](https://learn.microsoft.com/en-us/azure/storage/common/media/storage-account-keys-manage/portal-connection-string.png). Layout and icons are Unverified. The exercises use English resource navigation, local identifiers, no-store responses and POST forms. Practice state uses the existing Settings JSON with optional PracticeState and account concurrency version. No schema migration. Operator-only issuance simplifies Azure permissions. Transfers and customer-managed encryption use guided examples.

## Owner verification

From a fresh isolated source root run in order.

```sh
dotnet restore AzureScope.sln
dotnet build AzureScope.sln -c Debug --no-restore -m:1
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~StoragePractice'
dotnet test AzureScope.sln -c Debug --no-build --filter 'FullyQualifiedName~Storage'
dotnet test AzureScope.sln -c Debug --no-build
dotnet build AzureScope.sln -c Release --no-restore -m:1
dotnet test AzureScope.sln -c Release --no-build
```

Verify normal navigation, role switching, form feedback, persistence on reload, keyboard interaction, clipboard behavior and both themes. Next package covers logical routing, effective security, ASGs, Bastion, private endpoints, DNS, load balancing and connectivity diagnosis.
