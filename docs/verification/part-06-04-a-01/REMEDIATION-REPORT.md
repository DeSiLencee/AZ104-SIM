# Part 6.4A.1 remediation · 2026-12-24

## Corrections

- Composite evaluation previously assembled evidence using several independent reads. It now uses one deferred SQLite transaction with EF no-tracking for the actor, scopes, role and membership evidence. A concurrent removal committed during evaluation leaves a consistent preview snapshot. The next request sees the removal.
- Identity idle expiry previously depended on the memory cache’s time source. The session store now checks last activity and absolute expiration using the injected clock. The normal one-hour idle and twelve-hour absolute settings are retained. A separate browser environment exercises eight-second idle expiry.
- Proposed VM dependency validation previously accepted inconsistent regional or typed inputs. The planner now checks the actual subnet, NSG, IP, disk and availability set relationship before producing requirements. Managed disk name validation matches the disk model. An explicit template request is distinct from local deployment history. Provider-managed OS disks and inline rules are not represented as independent writes without evidence.
- VM deletion now validates linked public IP records even when retained, rejects a shared IP selected for deletion, and preserves separate related-resource delete requirements for explicitly removed objects.
- Custom role management still checks the original and proposed assignable scopes and dependent role assignments. Tests cover permissions split across two subscriptions, an independent group grant, revocation, and dependency rejection.

## Verification

| Check | Result |
|---|---|
| Debug and Release builds | PASS · zero warnings and errors |
| Debug and Release tests | PASS · 205/205 in each, including all 200 prior tests |
| Previous browser workflows | PASS · mixed, Entra 43 steps, groups 36 steps plus integrity, guardrails, service navigation, portal smoke, shell controls, networking, compute, IAM 46 steps, RBAC 60 steps, custom roles 80 steps, identity 90 steps |
| New browser session verification | PASS · simultaneous identity switches, eight-second idle expiry, stale POST rejection, independent active session, explicit recovery and restart |
| SQLite and upgrades | PASS · SQLite integrity and foreign-key checks across isolated databases, prior upgrades and transaction regressions retained |
| Operation catalog | 94 before and 94 after. Separate 2,402-entry validation index retained. |
| Dependencies and requests | No known vulnerable packages reported. Browser guards reported no unexpected off-origin requests, HTTP responses or JavaScript errors. AS-01 and AS-02 remained covered. |
| Learner data | Three database byte counts and mtimes stayed 364544/1798045623, 131072/1797603582 and 4096/1797495163. No migration required. |
| Temporary processes | Verification hosts stopped; both verification ports checked. |

The earlier application inventory was checked against current routes and direct handlers. The global preview boundary covers unsafe Razor handlers, including modified forms, batch actions and custom-role JSON requests. Account switching and recovery are the validated exception. No new bypass was reproduced. Existing GET-based resource viewing history remains operator-only. [Route inventory](../../AZURE-RBAC-APPLICATION-OPERATION-MAP.md)

## Visual verification

**Partially verified.** Prior official account and Check access references and existing IAM captures were reused. Additional browser captures cover a long account name and UPN at 1366 × 768, 1920 × 1080 and 2560 × 1440, both themes and expired account recovery. The panel fits the viewport. Header text truncates while the full UPN wraps in the menu. The picker row was activated from the keyboard. Broader keyboard combinations, every dark IAM state and owner visual approval remain unverified. [New account captures](visual-review/), [prior IAM visuals](../part-06-04-a/visual-review/)

## Conditional readiness

D, E, F, G and I retain their verified scope boundaries. A, B, C, H and J retain unresolved branches even where local scope and grant evaluation passed. Existing-NIC VM creation and explicit ARM submission have no application mutation path. The existing preview write gate remains in place. Part 6.4B can proceed for independently verified operations and visibility work once its mutation-time rechecks are implemented. Keep the unresolved deployment, linked disk/availability-set, custom-role scope-transition and provider-managed delete branches blocked. [Composite acceptance matrix](COMPOSITE-AUTHORIZATION-MATRIX.md), [session verification](SESSION-VERIFICATION.md), [enforcement readiness](PART-06-04-B-READINESS.md)
