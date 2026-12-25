# Targeted findings • 2026-12-23

| Severity | Finding | Disposition and evidence |
|---|---|---|
| P0 | No confirmed data loss or exposed security boundary | Forced audit failure rolled back link and group changes. Wrong-tenant lookups fail closed. |
| P1 | Owners returned retained relationships for deleted groups | Fixed. Owners resolves the current active group and filters absent users. PrincipalClassificationIsIndependentOfMembershipAndOwnership. |
| P1 | A supplied foreign or stale group object could drive traversal using its own rule and links | Fixed. Canonical tenant-scoped root lookup. Retained deleted paths are internal to cycle checks. This was a service-level risk. No cross-tenant HTTP read was demonstrated. |
| P2 | Membership conversion unavailable on eligible groups | Completed both directions under Properties with impact message, confirmation, revision check and transactional event. |
| P2 | Missing supported scalar fields, list predicates and tenant-aware eligibility queries | Completed. Mapping, bounds, list rejection and principal tests cover these additions. |
| P3 | Add command occupied a separate row on member and owner pages. Processing buttons lacked context. | Consolidated desktop command placement, clarified Pause processing and Resume processing, and added the preview label to recovery. |
| P4 | Cloud processing latency, exact role eligibility outside the supported model, advanced builder round-tripping and ownership edge cases | Documented in [remaining limitations](REMAINING-LIMITATIONS.md). |

No confirmed unresolved P0, P1 or P2 defect in the reviewed scope. Exact native presentation remains partially verified.
