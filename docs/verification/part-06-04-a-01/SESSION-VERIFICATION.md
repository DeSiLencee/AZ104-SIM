# Session and concurrent authorization verification

| Case | Evidence and result |
|---|---|
| Normal idle duration and renewal | PASS. The injectable clock advanced 55 minutes and an active session renewed. The inactive session expired at one hour. |
| Absolute lifetime | PASS. Continued requests preserved activity while the absolute deadline still expired at twelve hours. No real twelve-hour wait was used. |
| Real browser idle behavior | PASS. The harness set eight seconds only under IdentityVerification. A page loaded a current preview form, waited through two intervals of 4.5 seconds while another context stayed active, then navigated to Recovery required. The production timeout remains one hour. |
| Simultaneous identity switches | PASS. Two POSTs used the same context and generation. One changed the identity, and the other was rejected with 400. The expected redirect and stale response were asserted. |
| Direct stale mutation after expiration | PASS. A previously current form token was replayed after idle expiration. Antiforgery returned 400. The existing 90-step flow separately checks 403 for valid current-token preview writes. |
| Explicit recovery and restart | PASS. Recovery required a fresh form and explicit operator action. Restart invalidated the in-memory session and the same browser recovered again. |
| Independent contexts and same-context tabs | PASS. Browser contexts kept separate modes. Two tabs shared the configured identity. Disabled and deleted selected accounts required explicit recovery, and renamed UPN remained linked to the same Object ID. |
| Concurrent permission changes | PASS. A test committed a group membership removal from a separate SQLite connection while the first decision had a read snapshot. The old preview retained a consistent view and could never execute. The next decision detected the removal. Cross-subscription custom-role write scope checks also reflected membership revocation. |
| Definition edits and preview mutation protection | PASS. The existing identity browser flow updates a custom role from context B while context A previews. Direct legacy compute and Entra POSTs receive 403 with a fresh preview token. An older operator form receives 400. |

The Web process serializes requests per session. Independent sessions can progress concurrently. Current activity is checked on the next request. A request that acquired the session before expiry can finish under the existing preview boundary. No calculation is stored as a credential. Part 6.4B must reevaluate and enforce within a mutation boundary to close the race between a historical preview and a later write.

[Browser regression](/Users/silence/Projects/AzureScope/tests/browser/expiry.mjs) · [Clock tests](/Users/silence/Projects/AzureScope/tests/AzureScope.Tests/SessionExpirationTests.cs) · [Concurrency tests](/Users/silence/Projects/AzureScope/tests/AzureScope.Tests/AuthorizationPreviewTests.cs)
