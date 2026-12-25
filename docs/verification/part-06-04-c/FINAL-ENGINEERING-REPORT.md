# Part 6.4C engineering decision

**Conditionally accepted for disposable manual practice and Storage design.** No confirmed product defect, P0 or P1 emerged in exercised paths. Five batches changed tests and evidence only. The production authorization boundary, learner configuration, migrations and portal were preserved. A test expectation changed from 403 to 400 after observing earlier generation rejection. No application fix was needed.

Area|Verified|Partial|Unverified
---|---:|---:|---:
[Authorization](AUTHORIZATION-85-FINAL.md) before|26|34|25
Authorization after|41|26|18
[Browser wording](BROWSER-120-FINAL.md) before|71|29|20
Browser wording after|112|8|0

Each configuration built cleanly and passed 229 cases. The consolidated browser run passed, with all 120 recorded checkpoints and a successful restart. The [regression report](REGRESSION-RESULTS.md) reconciles historical workflows and test totals. [Security and integrity](SECURITY-AND-INTEGRITY.md) distinguishes inspection from assertions. [Remaining limitations](REMAINING-LIMITATIONS.md) retains partial composite operations, P2 gaps and P3 visual review. [Launch the isolated lab](MANUAL-LAB-READINESS.md) or review [Storage prerequisites](PART-07-READINESS.md). No shared infrastructure remediation identified before design work. Full Part 6 sign-off remains conditional on the matrix evidence and visual review.

## Current browser paths

Journey|Records and observations
---|---
Operator|01–09 portal header → Entra users and groups → subscription and resource groups → network and VM creation → inventory. 15, 40, 70 and 88 recover
Reader|16–30 VM commands, server rejection, reload and version, IAM download and Activity log
Resource Reader|31–40 sibling URL and discovery restrictions, resource-specific inventory
VM Helpdesk|41–70 derived grant in IAM, Start and Restart, Resize and Delete failures, custom edit in independent profile, Stop, membership removal, hidden VM, direct denial and restoration
Network Contributor|79–88 NSG creation and rule reload, compute denial, subnet association and linked denial
Privileged administrator|89–100 temporary Reader access in other profile, removal and concealment, out-of-scope submission, Owner directory boundary
Session and recovery|101–120 disable, recovery, second tab selection, stale form and controlled restart. Final VM and rule visible. Exact persisted permission details remain partial

## Visual review

**Partially verified** against [previous captures](../part-06-04-b/screenshots/) and [project reference notes](../part-06-04-b/REFERENCES.md). Reviewed [12 current captures](visual-review/) including the VM assignments pane beside its earlier 1920 capture. No product UI change. No new live Microsoft screen comparison.

- At 1366 × 768 the blue header, identity, left navigation, compact service table and VM controls fit. Readable recovery status appears in the account area. The inventory extends below the fold. The VM Essentials fields remain within the blade.
- At 1920 × 1080 the assignment flyout occupies roughly the right 45 percent and the assignment source is visible. The dark empty view keeps legible filters and signed-in identity. At 2560 × 1440 the role assignments table spans the available blade with aligned column headings and substantial free space below.
- At all three widths the resize and linked denial responses identify the missing operation and give recovery links. These are compact standalone white pages. Response captures use the actual HTTP body via a temporary browser route. Dark denial presentation remains unverified.
- Browser overflow checks ran at three sizes on the workflow checkpoints. **Unverified** for long UPN wrapping, high zoom, all disabled-state contrasts, separate subscription and group blades, role editor, picker, role assignment wizard and Entra visual comparisons in this capture set. Existing captures supply historical context only. Owner review remains open. No source-level visual correction justified.
