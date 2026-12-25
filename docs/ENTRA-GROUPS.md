# Entra groups in AzureScope

Open Azure Home → Microsoft Entra ID → Open Microsoft Entra admin center → Entra ID → Groups → All groups. The group pages use the dedicated Entra layout. Header search on group pages and the local list search target groups. Manage view remembers columns. Download groups exports all filtered rows with quoted fields and formula-prefix protection. The header checkbox selects one page. The directory starts empty.

## Supported combinations

| Type | Assigned | Dynamic User | Local representation |
|---|---|---|---|
| Security | Member and Guest users, eligible security groups | Matching users | Security enabled, no mail |
| Microsoft 365 | Member and Guest users only | Matching users | Mail enabled, security disabled, fictional address only |

New group accepts a name up to 256 characters and optional description up to 1024. Display names can repeat locally. Use Object ID for disambiguation. Microsoft 365 aliases are case-insensitively unique among active groups. The training subset allows up to 64 ASCII letters, digits, underscore, plus and hyphen, with single internal dots. Security groups receive an opaque internal nickname. No Exchange, Teams, SharePoint, mail delivery, device objects, synchronization or role assignment exists.

Owners are local directory users selected independently of members. Membership and ownership neither imply each other nor grant Azure permissions. New group can select initial relationships. Manage them in Members and Owners. Groups → Group memberships and a user's Groups page list direct and transitive paths with commands for eligible direct assigned links. A dynamic security group may be a child of an assigned security group. Only security groups may nest. Iterative traversal uses a visited set and cycle checks include retained deleted groups to prevent a cycle appearing on restoration. IMembershipResolver.GroupsForUser returns directory IDs without evaluating service-specific access.

Properties supports renaming and editing the description. Group type and alias are fixed. In Properties, change Membership type between Assigned and Dynamic User for either supported type. Review the impact, Save and Confirm. Cancel leaves the stored group unchanged. The operation requires the displayed directory revision, validates the rule and saves the mode, relationships and audit event together.

- Assigned → Dynamic User replaces every manual member link, including nested groups and retained deleted links. Matching users qualify immediately. Existing parent memberships and owners are unchanged.
- Dynamic User → Assigned removes the rule and retains the current visible matching users as direct links. A paused group uses its visible frozen set. Later profile changes no longer affect that set. This is the simulator's explicit interpretation of stopping rule processing. Microsoft does not specify every paused or deleted-link edge case.
- The group GUID stays stable. Reversing conversion does not restore earlier explicit links. Record the list before switching. No real license checks or cloud processing occurs.
 Dynamic Device, role assignment, mail-enabled security, distribution groups and application owners are unsupported.

## Rule language

In New group choose Dynamic User → Add dynamic query. In an existing group use Dynamic membership rules. Create up to five visual rows, choose And or Or between predicates and choose Apply expressions. The editor is authoritative. An existing text expression is preserved until explicitly replaced. Use Validate Rules (Preview) → Add users → Select → Validate to test the editor against selected profiles. Save revalidates independently. Discard leaves the saved rule unchanged.

```text
rule       = orExpr
orExpr     = andExpr { "-or" andExpr }
andExpr    = unary { "-and" unary }
unary      = "-not" unary | "(" rule ")" | comparison
comparison = "user." property operator literal
           | "user." stringProperty ("-in" | "-notIn") list
list       = "[" double-quoted-string { "," double-quoted-string } "]"
operator   = "-eq" | "-ne" | "-startsWith" | "-endsWith" | "-contains" | "-notContains"
literal    = double-quoted-string | true | false | null
```

Use the exact property spelling below. Operators and Boolean values ignore case. Use whitespace to separate tokens. Strings may be empty and cannot contain double quotes, backslashes or line breaks. No escapes, wildcards, scripts, arbitrary expressions or regular expression operators. The tokenizer and parser limit input to 3072 characters, 256 tokens and 20 nested parentheses or negations. Comparisons bind first, then negation, conjunction and disjunction. Non-Boolean values use ordinal case-insensitive comparison. For an absent string, positive substring matches are false and -notContains is true. Only the listed nullable comparisons accept the bare lowercase null token with -eq or -ne.

| Property | Source | Literal |
|---|---|---|
| department, jobTitle, companyName, country | Corresponding user profile fields, country is the address field | String or null |
| usageLocation | Stored two-letter region code | String |
| userType | Member or Guest | String or null |
| displayName, userPrincipalName | Current display name and UPN | String |
| city, state, postalCode, givenName, surname | Corresponding profile fields | String or null |
| mail | Profile email, including invited guest address | String or null |
| employeeId | Profile employee identifier | String |
| mailNickname | Directory nickname, also accepts documented mailNickName spelling | String |
| accountEnabled | Enabled flag | Boolean, equality or inequality only |

For any string property, -in tests equality against a nonempty list of double-quoted strings, and -notIn negates that result. A missing value never matches a string list. In the builder select -in or -notIn and enter the entire list, for example `["IT","Finance"]`. The editor preserves saved list syntax, negations and complex expressions as text. It only reconstructs simple scalar rows automatically. Lists count toward the same token budget. Unquoted null and an empty quoted string differ. Normal form binding can store a blank field as null.

Examples include `(user.department -eq "IT") -and (user.accountEnabled -eq true)` and `(user.userType -eq "Guest") -or (user.jobTitle -ne null)`. A quoted "null" is ordinary text. Unsupported operators, properties, unbalanced groups and incompatible literal types fail validation.

## Processing, storage and recovery

Running rules evaluate current nondeleted profiles synchronously when reading membership. Refresh after creating, renaming, editing, disabling, deleting or restoring users. Account disable alone leaves assigned links intact. Dynamic results depend on the predicate. Pause freezes current user IDs. Resume clears that snapshot and reads the latest rule and profiles. Rule edits during pause still require valid syntax. Real processing is asynchronous and licensing may apply. No timing, scheduler or real entitlement is simulated.

Migration 20261222000300_DirectoryGroups adds DirectoryGroups and GroupLinks, an index on DirectoryUsers and the IsGroup event discriminator. The group record has its own version. All writes also check a tenant revision, so another directory write may require refreshing a form. Composite tenant foreign keys and unique link indexes protect both endpoints. EF saves group changes and successful GroupManagement events atomically. The group Audit logs link filters on Object ID. Field names and correlation IDs are stored without member lists or rule text. Dynamic recalculation is derived data and emits no invented operation.

Soft deletion hides both supported types for up to 30 days of recovery. Cloud security recovery models the public-cloud preview. Existing assigned links and owners are retained but hidden while either endpoint is deleted. Owner retention is a local policy. Restoration preserves IDs, checks active nickname conflicts and elapsed UTC time, and running dynamic rules recalculate. Expired records await explicit Delete permanently. Purging a user or group cascades its links. Event history remains. These behaviors model a small local training directory. No actual access decision follows from membership.

See [official references](verification/part-06-02/REFERENCES.md), [ten exercises](labs/part-06-02-entra-groups.md) and [verification](verification/part-06-02/VERIFICATION.md).

See [resolver contracts](verification/part-06-02-01/RBAC-READINESS.md) and [follow-up verification](verification/part-06-02-01/VERIFICATION.md).
