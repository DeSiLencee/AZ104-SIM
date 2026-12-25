# Part 6.4B recovery report

The initial assessment records all 35 areas. The execution boundary, command mappings, scoped reads, session protection, IAM controls, practical lab and test fixtures were already present. Recovery reconciled the stale checkpoint and retained the implementation. No product or assertion changes were needed for a confirmed current failure.

## Provenance and results

The working tree consists of untracked roots. The solution and source/test inputs matched /private/tmp/as64brun byte for byte excluding generated directories and the workspace learner database. No learner database was opened by the application during recovery. The comparison script read database bytes only if a counterpart existed (none was found). The comparison establishes candidate correspondence, without immutable build-time hashes.

The observed as61verify/both restores once and builds and tests Debug and Release sequentially. verified.log completed both at 205. verified2, finalbuild, latestbuild and gatebuild show successive totals of 208, 209, 216 and 216. The last two indicate repeated verification with unchanged counts. The latest identifiable work was browser verification through expiry after the gate. No recursion or infinite browser retry was identified. The runner uses a disposable host, bounded startup and process cleanup. Historical process ownership, port conflicts, permission retries, search volume and screenshot repetition cannot be reconstructed from these logs. Previous excessive execution cause could not be conclusively determined.

Earlier search and AuthorizationFailed waits timed out. lastflow failed at enforcement.mjs:155 in identity.mjs:191 with zero matching assignment rows expected one. gateflow later passed. No stale selector or persisting application fault established. The enforcement fixture asserts 120 unique recorded steps including restart and recovery. The runner checks SQLite integrity and foreign keys before PASS. Local startup succeeded in the recovered runs. Historical thirteen-workflow coverage has no fresh individual tally. No new host, full suite or browser rerun was needed.

## Authorization review

ResourceCommands.Run validates the session inside the transaction and before commit. Require rejects invalid, denied, unresolved, empty and non-granted decisions. ExecutionBoundary guards direct service calls in HTTP requests. EnforcementTests covers revocation after review, VM-only discovery and execution, denial without linked writes, group revision checks, role scopes, type-specific writes, missing definitions and child isolation. Browser coverage includes operator setup and recovery, restricted access, direct denied requests, authorized restart, revocation and Owner directory restrictions. These checks support invariants 1–3, 6–16 and the exercised cases of 4, 5 and 17–20. No confirmed open security defect. Explicit posted identity tampering, exhaustive unmapped handlers, pre-pagination and export ordering, cross-subscription isolation, stale form races and AS-01/AS-02 require individual traceability. Browser loopback binding and disposable database checks cover the harness. Independent production binding and learner database integrity remain unverified.

Retain A.1 conditional limits for A/B VM creation, C disk changes, H custom role scope transitions and J VM cleanup. D resize, E supported NSG associations, F same-subscription peering, G unconditional assignments and I group deletion retain prior supported scope. Simulator limitations are distinct from permission denials.

## Remaining work

Isolated disposable training is reasonable. Hold 6.4C. The original 85-case mapping is missing. The 120-step fixture passed its count assertion, with original specification correspondence pending. Visual review is partially verified by existing captures only. The enforcement, visibility, security, browser, composite, traceability, verification and readiness reports listed in the brief were absent at intake. Audit these against the original acceptance list, including Activity Log, deployments, export, permission controls and practical exercises. No major missing subsystem established.

## Recovered log excerpts

Debug then Release in gatebuild. Times and paths belong to the previous execution.

```text
gatebuild
    0 Uyarı
    0 Hata
Başarılı!  - Başarısız:     0, Başarılı:   216, Atlanan:     0, Toplam:   216, Süre: 17 s - AzureScope.Tests.dll (net10.0)
    0 Uyarı
    0 Hata
Başarılı!  - Başarısız:     0, Başarılı:   216, Atlanan:     0, Toplam:   216, Süre: 15 s - AzureScope.Tests.dll (net10.0)
gateflow
PASS enforcement
lastbase
PASS unrelated group preserved, pre-IAM cleanup verified, integrity ok, no FK violations
lastidentity
PASS identity
lastexpiry
PASS expiry
lastrbac
PASS rbac
lastcustom
PASS custom
```
