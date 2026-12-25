# R3 authorization
All new assertions await execution. No role-name branches in production.

|Requirement|Status|Evidence and remaining work|
|---|---|---|
|Account read, write, delete and IAM|IMPLEMENTED BUT PARTIALLY VERIFIED|PortalInventory.Compute, ResourceCommands.ApplyCompute and IamService.Evaluate. Exercise denied commands through real session and IAM blade.|
|Proposed group account and optional blob service|VERIFIED|StorageCreationChecksProposedAccountAndOptionalChild checks canonical targets and invalid tenant/operation. ResourceCommands.CreateCompute requests both for BlobDays. Execution denial still needs integration test.|
|Direct resource grant, sibling isolation, revocation, group and subscription inheritance, nested groups|VERIFIED|StorageReadIsolationAndMixedGroupDeletion and StorageLifecycleAndInheritedManagementAccess cover evaluator scope only.|
|Dynamic groups, custom roles, disabled/deleted identities, session switch, cross-subscription, stale submission|EVIDENCE GAP|Exercise ResourceCommands with identity changes, recheck transaction, antiforgery and no success rows.|
|Counts, alternative discovery and exports|IMPLEMENTED BUT PARTIALLY VERIFIED|PortalInventory.Visible filters before returning Compute. Verify consumers, history and direct routes.|
|Actions minus NotActions and DataActions minus NotDataActions|IMPLEMENTED BUT PARTIALLY VERIFIED|Evaluation.cs Permissions.Inspect selects registered plane per block. Test actual exclusions with custom roles and additive grants.|
|Six built-ins|IMPLEMENTED BUT PARTIALLY VERIFIED|roles.json, operations.json, StorageRolePlanesAtAccountAndDescendants uses real account assignments and Analysis child types. No persisted blobs.|
|Child event|DEFECTIVE|Previously parent ID. Corrected to blobServices/default with lifecycle assertion and blade inclusion. Existing rows preserved.|

Expected grants from local catalog for tested operations

Role | Account read | Account write/delete and listKeys | Container read/write | Blob read/write
---|---|---|---|---
Owner, Contributor, Storage Account Contributor | yes | yes | both | neither
Reader | yes | no | read | neither
Storage Blob Data Reader | no | no | read | read
Storage Blob Data Contributor | no | no | both | both

Entra preference supplies no grant. Account keys can enable indirect access where permitted and Owner can assign roles. Data roles include container management and delegation key action in roles.json. No actual tokens, keys or data issued. Child analysis evaluates permissions only.

Sources: [Storage roles](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/storage), [ARM blob service](https://learn.microsoft.com/en-us/azure/templates/microsoft.storage/storageaccounts/blobservices). General role expectations reuse EvaluationTests and roles.json.

## R3.2 network authorization addendum
Owner R3.1 focused 21/21 predates these changes. All new evidence below is static. No service endpoint mutation or subnet rule submission is enabled.

Workflow | Scope and operation | Status and evidence
---|---|---
Display / edit | Microsoft.Storage/storageAccounts/read / write | IMPLEMENTED BUT PARTIALLY VERIFIED. PortalInventory filters ComputeModel reads, Can gates Save. ResourceCommands.ApplyCompute resolves persisted account ID and requires its provider write inside Run. ComputeService.Apply checks version and subscription, updates only network fields and logs the account write. No additional VNet permissions for IP-only changes.
Review and create | Proposed Microsoft.Storage/storageAccounts/write, optional blobServices/write | IMPLEMENTED BUT PARTIALLY VERIFIED. Existing CreateStorage path and optional child retained. Network ACL fields participate in the stamp and creation transaction. No separate simulated connectivity success.
Linked discovery | Microsoft.Network/virtualNetworks/read and Microsoft.Network/virtualNetworks/subnets/read | MISSING. Future selection must filter subscription, VNet and subnet visibility before projecting choices. Do not trust names or posted scope. Re-resolve canonical parent and child and check active identity at execution.
Subnet service endpoint join | Microsoft.Network/virtualNetworks/subnets/joinViaServiceEndpoint/action | PARTIAL. Added provider operation metadata to operations.json. Existing Storage Account Contributor actions include this grant at a covering scope. Generic subnet join/action is distinct. NetworkChild resolves existing child in StorageNetworkManagementAndServiceEndpointScopes. No rule-add command. The network provider operation table uses joinViaServiceEndpoint, while a Storage guide says joinViaServiceEndpoint or uses alternate wording. Use the provider identifier and existing role entry.
Enable/change endpoint | Microsoft.Network/virtualNetworks/subnets/write | MISSING. Requires explicit authorized versioned child change with its own history. Subnet write alone cannot alter Storage ACLs. Exact permission requirements for removing a linked rule need further evidence.
Permission tests | StorageNetworkManagementAndServiceEndpointScopes | UNVERIFIED. Canonical existing VNet/child plan, unknown child, account-only grant, revocation and VNet-only Contributor. Still exercise real session denial, nested, custom and revoked linked grants, non-disclosure, caller, correlation, rollback and independent data entitlements in linked workflow.

No role shortcuts or bypass grants added. Storage write leaves data permissions independent. Exceptions describe network boundary preferences only. No Activity Log success should result from unchanged network resubmission. Check actor attribution and error handling on owner execution.

[Network operations](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking), [Storage operations](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage), [Storage roles](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/storage), [Network roles](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/networking), [Storage virtual network permissions](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security-virtual-networks).

## Integrated Storage · Partially verified by source inspection

All paths below require owner execution. Existing identity/session validation, command transaction, grant evaluation and Training Operator handling are reused. No role-name checks added.

| Action | Required management scope |
|---|---|
| Create account | Microsoft.Storage/storageAccounts/write at proposed account plus requested service writes below it |
| Save Data protection | Read applicable services for the combined form. Require write separately for each changed child. Existing target uses the server-resolved account and service/default. |
| Blob and file properties | Microsoft.Storage/storageAccounts/blobServices/read and /write or Microsoft.Storage/storageAccounts/fileServices/read and /write. Events use blobServices/default and fileServices/default. |
| Select and add subnet | Account write, Microsoft.Network/virtualNetworks/read and virtualNetworks/subnets/read plus virtualNetworks/subnets/joinViaServiceEndpoint/action at the resolved subnet. |
| Remove rule | Account write in this lab. Additional provider checks remain an evidence gap. |
| Set or remove endpoint | Existing subnet editor checks Microsoft.Network/virtualNetworks/subnets/write and any applicable NSG link permission. The account link operation does not enable endpoints. |

Three new management operations bring the expected fixture total to 101, with six data operations. [Storage provider permissions](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/storage) and [Network provider permissions](https://learn.microsoft.com/en-us/azure/role-based-access-control/permissions/networking).

Selection uses visible parent inventory and derived child read checks. Overview uses service-specific access flags. Verify any wider inventory projection, summary or event leakage, counts, CSV, group/resource-specific scopes, and read/write splits. Verify disabled or switched users, role changes between review and submit, inherited and nested grants, dynamic groups, custom exclusions and independent grants. Check exact caller, correlation, failed child event attribution, unauthorized subnet error targets, no-op writes and denial rollback. Existing role and isolation suites do not establish these new cases.


## R3.6 partial checkpoint — execution pending

Data protection now checks each applicable child read independently for presentation. The handler derives submitted services from form fields. ResourceCommands checks submitted child reads and compares effective differences before child writes. File-only edits retain blob settings including finite change feed retention. Blob-only edits retain file share retention. The simulation applies the scope again at mutation. Training Operator and restricted identity paths require separate execution.

The network selector uses visible subscriptions and VNet/subnet read checks. Existing command authorization resolves the actual subnet for linked read and endpoint join. Subscription state and directory checks are simulation constraints. The cross-subscription service test exercises persistence without establishing RBAC coverage.

Unverified cases include forged partial forms, revoked permissions, nested and dynamic membership changes, separate deny and grant paths, linked scope authorization across subscriptions, child-specific denial audit targets, inventory and export isolation, and concurrent revocation. Existing child success event assertions were extended with retention persistence. Failed events and deployment correlation still need independent checks.


## R3.7 Storage networking

Storage networking remains **Partially verified**. ResourceCommands resolves the actual parent and child for additions. An enabled same-directory subscription is a local prerequisite. The review hash includes the acting user. Protected removal tokens are scoped to identity, account and version. Final account write and rule membership remain required. Exercise identity switches, group revocation, child-only discovery, token substitution and stale writes. The new EnforcementTests POST covers denial then grant and replay, execution pending. See [networking ledger](NETWORKING-INTEGRATION.md).

## R3.7.1 targeted continuation

Owner baseline for R3.7 was 303 passed in Debug and 303 passed in Release. R3.7.1 uses AuthorizationTarget.ForSubnet for canonical child evaluation with inherited assignments. The command resolves parent, subscription, read and join at submission. Removal requires current readability, session generation, account version, current membership and account write. Review includes the session generation. HTTP cases await execution. Nested group withdrawal, custom role changes, identity disablement, expiration and creation review switching remain open. See the [networking ledger](NETWORKING-INTEGRATION.md).


## R3.7.2 — Partial

OWNER-EXECUTED BASELINE VERIFIED for R3.7.1-HF1. Focused Debug 6/6, full Debug 311/311 and full Release 311/311. All five projects compiled, zero failed or skipped, no warnings detected. R3.7.2 execution pending.

The linked HTTP test combines VNet Reader and Storage Account Contributor for join without subnet write. It removes VNet grants and subscription Reader before resubmitting a protected token. Creation review checks direct grant withdrawal and a round trip through another identity. Custom-role and nested group changes, disabled identities and real two-subscription HTTP tampering remain open.

## R3.8 — Partial

Compute validates the protection token against the session generation, caller, account and submitted version. ResourceCommands reads submitted children and checks changed child writes. Verify mixed rights, revocation and forged submissions over HTTP. Data roles alone do not establish management permissions. [Evidence and gaps](DATA-PROTECTION-MATRIX.md)
