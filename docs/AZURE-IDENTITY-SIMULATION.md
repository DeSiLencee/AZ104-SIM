# AzureScope training identities

**Current behavior in Part 6.4B.** Simulated users execute verified commands under scoped RBAC checks. Earlier phase descriptions below document the historical preview implementation. See [execution and consistency](AZURE-AUTHORIZATION-ENFORCEMENT.md), [discovery](AZURE-RESOURCE-VISIBILITY.md) and the [current operation inventory](verification/part-06-04-b/ENFORCEMENT-MATRIX.md).

Open the account control at the upper right of [AzureScope](http://localhost:5100/) or the account menu in Entra. Choose **Switch simulated identity**, search by display name, UPN or Object ID, select an eligible user and confirm **Switch identity**. Search shows 15 users per page. Disabled users and pending invitations show their state without a selection link. Deleted identities are excluded. The server rechecks every selection.

| Mode | Behavior |
|---|---|
| Training Operator | Set up the directory, resources, groups and roles, and run the existing lab workflows. The operator has no Entra Object ID or Azure role assignments. |
| Permission preview | Inspect the selected user’s role entitlement. Resource, Azure IAM and Entra writes require Training Operator mode. Read visibility remains the existing simulator view. |
| Recovery required | Account or session is unavailable. Open the account menu and explicitly choose **Return to Training Operator**. Local resources and other browser sessions are unaffected. |

## View my access

Open an existing resource → **Access control (IAM)** → **Check access** → **View my access**. The panel selects the active user by server-side Object ID. Role rows retain direct, inherited and group sources. **AzureScope training only** expands nested membership evidence, operation results, matched permission strings and exclusions. **Analyze an operation and its dependencies** opens a read-only requirements preview. Check access can still inspect another supported principal for teaching. It follows current preview visibility rules.

## Session and account rules

A first visit in a fresh browser context starts in Training Operator mode. A host-only, HttpOnly, SameSite Strict cookie holds a random opaque ticket. The local HTTP endpoint uses an HTTP cookie. The directory identity and mode live in a bounded process-memory store with a one-hour idle limit and twelve-hour absolute limit. The cookie lasts longer than server state, so expiration, eviction and process restart present recovery to a returning browser. Invalid cookie values also lead to recovery. Clearing all site cookies starts a new context. No user ID, role or mode is accepted from browser storage as authority.

Tabs in one context share the session. A fresh request observes the current state. An already rendered tab can become stale. Switching, recovery and detected invalidation rotate an antiforgery generation bound to the session. Earlier forms cannot be submitted after the context changes, even if the session later returns to Training Operator. Reload to obtain a current form. Requests within one session are serialized across selection and mutation handlers. Independent contexts do not share a selected identity.

Member selection requires an existing enabled user of the training tenant. Guest selection also requires local invitation acceptance. Group IDs, missing, foreign, deleted and disabled accounts are rejected on the server. A selected user’s display name and UPN are refreshed from the original Object ID. Observed disable or deletion stays invalidated through a later restore. Recover explicitly and reselect the restored original account. A new account with the same name has a different Object ID. Entitlements always come from the current assignments and directory graph.

Razor Pages antiforgery protects POSTs. The global page filter blocks unsafe handlers for preview and invalidated sessions except the dedicated account page. That page validates selection and recovery commands itself. GET recording of recent groups, networks and compute resources is restricted to the operator. Completed mode changes, invalidations and selection rejections write local application log messages with mode or reason codes. No simulated sign-in records or Azure Activity Log entries are created for these actions. Individual diagnostic checks do not create logs.

AzureScope runs on loopback. This training recovery action is available to the person controlling the local simulator. The behavior models local eligibility immediately rather than Microsoft authentication, cached access tokens or revocation delays.

See [authorization architecture](AZURE-AUTHORIZATION-ARCHITECTURE.md), [verification](verification/part-06-04-a/VERIFICATION.md) and [practice labs](labs/part-06-04-a-identity-and-authorization.md).

## Expiration tests

Part 6.4A.1 checks last activity and the absolute deadline against the injected clock. The normal one-hour idle limit and twelve-hour absolute window are unchanged. Automated tests advance the clock through the production deadlines. The isolated browser runner supports an eight-second idle setting through a dedicated IdentityVerification environment. The short setting is confined to that environment. See [session verification](verification/part-06-04-a-01/SESSION-VERIFICATION.md).
