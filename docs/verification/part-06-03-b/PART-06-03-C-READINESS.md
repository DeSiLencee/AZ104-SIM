# Part 6.3C readiness

Ready for design review. The evaluator already consumes raw permission collections independently of role names. This release resolves Origin.Role through the read-only BuiltIn catalog. A future definition provider should accept tenant, assignment scope and role GUID, enforce assignable scopes, preserve permission blocks and handle unresolved versions. Both the creation path and the details pane will need the same provider. Do not edit the embedded snapshot to represent learner roles.

| Future caller | Existing contract and remaining work |
|---|---|
| Simulated operator | Supply the selected directory Object ID to IamService.Check. Authenticate and check account status separately. The current operator has no such ID. |
| Enforcement | Map each requested action and every dependency to a verified operation and target. Re-evaluate against consistent current state before mutation. Reject invalid or indeterminate dependencies. |
| Storage | Permissions.Inspect handles DataActions. Add trusted account and child ARM models and verify target mapping first. Never model indirect key use as a direct blob grant. |
| Monitoring and governance | Extend the local operation snapshot using provider classifications. Add explicit mappings for extension resources. Validate action and data action planes independently. |

No new schema or subsequent-phase implementation is included.
