# Custom Azure roles in AzureScope

**Current behavior in Part 6.4B.** Simulated users execute verified commands under scoped RBAC checks. Earlier phase descriptions below document the historical preview implementation. See [execution and consistency](AZURE-AUTHORIZATION-ENFORCEMENT.md), [discovery](AZURE-RESOURCE-VISIBILITY.md) and the [current operation inventory](verification/part-06-04-b/ENFORCEMENT-MATRIX.md).

Use the local Azure portal simulator. No assignment, identity or role is created automatically for the training operator. Role entitlement is educational and does not control resource commands.

## Create, assign and inspect

1. Open [Subscriptions](http://localhost:5100/services/subscriptions) or [Resource groups](http://localhost:5100/services/resource-groups), select a scope and open Access control (IAM) → Add → Add custom role.
2. On Basics, enter a unique custom role name and optional description. Choose Start from scratch, Clone a role or Start from JSON. Alternatively open Roles → ··· → Clone. Choosing a different baseline replaces the draft. A built-in clone starts at the current subscription or group because the built-in root scope cannot be used. Custom clones retain their source scopes.
3. On Permissions choose Add permissions or Exclude permissions, search for a provider, select Actions or Data Actions, check operations and choose Add. The block selector appears for multiple blocks. Remove applies to one list entry. Add wildcards through JSON. Check the [operation index](AZURE-RBAC-OPERATIONS.md) for coverage.
4. On Assignable scopes remove any unwanted default subscription before choosing Add assignable scopes → Resource groups. Select one or more existing entries and choose Select. A group-only role can be managed from its hosting subscription but cannot be assigned there. A subscriber and its descendants are eligible when the subscription is listed. Group entries cover that exact group and its supported descendants. The local picker supports subscriptions and groups in the same training tenant. Individual resources are assignment targets. Root, wildcard and management group scopes are unsupported.
5. Use JSON → Edit → Save to synchronize the graphical fields. Cancel edits restores the previous draft. Review + create revalidates the definition. Choose Create to persist it. Previous returns to the draft.
6. At an eligible scope open Add → Add role assignment → Job function roles. Select the role, choose members and review. Check access shows the source scope and group origin. Expand the training diagnostics to inspect entitlement.
7. Roles → Type → CustomRole → ··· → Edit updates an existing definition. Remove dependent assignments at their original scopes before deleting the definition or excluding their scopes. Roles → ··· → Delete → Yes removes only the unassigned definition.

## Portal JSON contract

The following is a template. Substitute a real local subscription GUID or a group ARM path copied from the graphical editor.

```json
{
  "properties": {
    "roleName": "VM Helpdesk Operator",
    "description": "Read, start and restart virtual machines",
    "assignableScopes": ["/subscriptions/{subscriptionId}/resourceGroups/RG-Production"],
    "permissions": [
      {
        "actions": [
          "Microsoft.Compute/virtualMachines/read",
          "Microsoft.Compute/virtualMachines/start/action",
          "Microsoft.Compute/virtualMachines/restart/action"
        ],
        "notActions": [],
        "dataActions": [],
        "notDataActions": []
      }
    ]
  }
}
```

The [portal editor schema](https://learn.microsoft.com/en-us/azure/role-based-access-control/custom-roles-portal) uses this properties envelope. Every block needs four arrays of strings. Keep description as an empty string when omitted visually. Multiple blocks and repeated official entries survive round trips. The JSON tab supports formatting, copying and downloading. A custom role's View → Download returns the same portable shape. Built-in inspection exposes its original definition metadata. Use Clone for a built-in. CLI, PowerShell, raw REST responses and ARM deployment templates are outside this importer.

File reading happens in the browser as UTF-8. Only text goes to the loopback app. The server accepts exact case-sensitive fields, rejects duplicates and unknown metadata, and performs schema parsing before applying the draft. Parsing and formatting do not assert role validity. Review, JSON Save and final submission check current scopes, expressions and names. A downloaded copy needs a unique name before creation. Server-issued IDs and versions never come from imported JSON. Text is rendered with Razor encoding, safe JSON serialization or DOM text properties.

## Limits and identity

[Microsoft custom role guidance](https://learn.microsoft.com/en-us/azure/role-based-access-control/custom-roles) describes 512-character names, 2,048-character descriptions, 2,000 scopes, one wildcard per action string and a 5,000-role general tenant limit. The simulator uses an invariant uppercase uniqueness key, blocks built-in name collisions, leading or trailing spaces and control characters. Local defensive limits are 256 KiB per role document, 400,000 bytes per request, depth 12, 64 permission blocks and 2,048 entries. Require at least one positive action or data action. The local wildcard subset supports a single whole star segment. Unknown expressions are rejected unless present in the offline verification sources. Exclusions do not create deny assignments.

Migration `20261223000200_CustomRoles` adds CustomRoles and an index on RoleAssignments.RoleId. Each definition stores a tenant, hosting subscription, GUID, name key, normalized JSON, creation and modification UTC timestamps and version. Its hosting path is `/subscriptions/{subscriptionId}/providers/Microsoft.Authorization/roleDefinitions/{guid}`. The assignment identity remains separate. Existing assignment records keep the definition GUID and derive subscription-qualified references in their own context. The simulator resolves roles by tenant and GUID. The shared assignment column also references built-ins so it has no custom-only foreign key.

Updates compare versions and preserve definition IDs. Assignment creation checks the selected definition version inside the transaction. Definition changes check all dependent assignments including unresolved principals. The local scope reduction rule conservatively blocks any uncovered assignment. Writes and management events commit together. Activity log records Microsoft.Authorization/roleDefinitions/write and Microsoft.Authorization/roleDefinitions/delete with caller, correlation, timestamp, original context, definition ID, role name, version and block/scope counts. It excludes raw JSON and descriptions. Only successful mutations produce events.

See [18 exercises](labs/part-06-03-c-custom-roles.md), [verification](verification/part-06-03-c/VERIFICATION.md) and [limitations](verification/part-06-03-c/REMAINING-LIMITATIONS.md).
