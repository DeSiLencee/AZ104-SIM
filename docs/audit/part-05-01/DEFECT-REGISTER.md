# Confirmed defects

## AS-01 · P1 · Parts 3–5 · Resource group deletion

Create two VNets inside one group, add reciprocal peering, retain both links and confirm group deletion. The tested graph also contained a subnet NSG, VM and companions. Expect an atomic cascade of internal dependencies or a specific actionable block. POST /resource-groups/7917a911-d510-44b3-a538-239e1f0bb7fb?handler=Delete showed a generic error. See screenshots/end/cleanup.png, finalrun, retained and exception.txt. Group remained. Removing both links in the UI allowed deletion (retry).

Pages/GroupDetail.cshtml.cs:48 → Simulation/Networks.cs:169–176 → Infrastructure/NetworkStore.cs:49. Removing a principal severed a required tracked Peering relationship before Save. RemoteId is restricted at line 40. The loop does not detach both internal links first. Exact ordering sensitivity and minimal failing graph remain unverified. Medium complexity. Order internal removals transactionally, retain external-reference checks and translate dependency errors. Test both insertion orders, both directions, external peers, rollback and a fresh-context query of every child and event after restart.

## AS-02 · P2 · Part 1 · Loopback enforcement

Program.cs:21 sets a default URL. Supply Kestrel__Endpoints__Audit__Url=http://127.0.0.1:56121 on disposable startup and inspect binding.txt. Kestrel replaces the URL. No independent endpoint restriction observed. Expect explicit loopback validation even under configuration overrides. No public binding attempted or seen. Medium complexity. Validate actual endpoint configuration before binding, with rejection tests using configuration only and IPv4/IPv6 loopback positive tests.

## Investigations
The reported VNet placeholder remains unresolved. No evidence establishes stale binaries or a defective live mapping. The two first-run smoke failures also lack a confirmed product cause. See TEST-COVERAGE-GAPS.
