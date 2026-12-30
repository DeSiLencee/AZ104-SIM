## Package 4 · Identity and governance

**IDENTITY AND GOVERNANCE EXAM ESSENTIALS FINAL IMPLEMENTED — AWAITING OWNER VERIFICATION**

Package 4 Final · Owner baseline in /Users/silence/AzureScope-Governance-UI8amw. Restore succeeded for five projects. Debug built in 9.97 s and Release in 7.45 s with zero warnings or errors. Historical Debug passed 13/13 and full Debug passed 489/489 in 47 s. Full Release awaits owner confirmation. Four new facts give 489 + 4 = 493 expected per configuration. Static review only for this revision. Runtime, upgrade, browser and visual acceptance remain open.

Static coverage · Identity and Governance 14 READY, 1 GUIDED, 0 PARTIAL, 0 MISSING of 15. Overall 62 READY, 3 GUIDED, 0 PARTIAL, 17 MISSING of 82. Covered = 62 + 3 = 65/82 (79.3%). Licensing remains guided. Policy and locks now cover the supported management targets and dependent operations in labs 4 and 5.

Proposed P5 only after the owner gate. Cover the 12 missing monitoring and maintenance skills with offline incident investigation, metrics, logs, alerts, vault selection, restore and recovery exercises. Preserve Connection Monitor. Keep ARM/Bicep in P6.

[Exercises, changes, limitations and owner verification](AZ104-IDENTITY-GOVERNANCE-LABS.md) · [Coverage](AZ104-COVERAGE-MATRIX.md)

## Historical record · superseded

## Compute Exam Essentials 3B · Owner checks pending

**COMPUTE EXAM ESSENTIALS B IMPLEMENTED — AWAITING OWNER VERIFICATION**

The owner verified Compute A HF3 at 474/474 in Debug and Release, 13/13 historical in both, zero skips, warnings or errors and successful restore for all five projects. Automated regression acceptance covers 3A. Manual navigation, visual approval and learner database upgrade remain open. 3B has static review only. Expect 485 cases per configuration after five new service rows and five new facts.

The 3A rows sum to 43 READY, 2 GUIDED, 2 PARTIAL and 35 MISSING. The arithmetic is 7 + 15 + 7 + 13 + 1 = 43 READY. Including the single Monitoring and maintenance row for Connection Monitor yields 47 covered at any depth. Compute had seven READY and seventeen MISSING, split into five deployment and twelve hosting rows. After 3B the 12 hosting rows move once, giving 19 READY and 5 MISSING in Compute and 55 READY, 2 GUIDED, 2 PARTIAL and 23 MISSING overall. That is 59 with some coverage out of 82. Guided substeps within a usable exercise receive no additional row.

[Six labs, source manifest, references and owner commands](AZ104-COMPUTE-LABS-B.md) · [Official skill mapping](AZ104-COVERAGE-MATRIX.md)

3B delivers Compute 13–24 at the representative offline practice depth. Keep 6–12 closed pending a reproducible integration issue. Compute 1–5 remain in deployment P6. Read ARM or Bicep, edit ARM, edit Bicep, simulate deployment and inspect its result, then export ARM or convert to Bicep. Stop at the 3B owner gate.

Proposed 4A boundary after acceptance · Identity and Governance. Start in Entra with synthetic license availability, eligible SSPR groups, existing users, guest lifecycle and memberships. Continue in Azure Portal with management-group inheritance, role interpretation, supported subscription changes, resource tags, policy deny versus audit and locks. Keep budget, cost and Advisor exercises in the ensuing governance increment. Monitoring and template work remain separate.

## Earlier record · superseded by the 3B handoff

## Compute Exam Essentials 3A · Awaiting owner verification

The owner verified Networking Final Completion HF1 in \`/Users/silence/AzureScope-NetworkingFinal-HF1-PL4fpU\`. Restore succeeded for all five projects. Debug and Release built without errors or warnings and passed 463/463 each with zero skips. The focused authorization pair passed 2/2. Networking is complete at the planned implementation and automated regression level with 13 READY objectives.

Compute A static review · 43 READY, 35 MISSING, 2 PARTIAL, 2 GUIDED across 82 skills. Owner regression baseline 463. Expected 474 per configuration. Browser, visual comparison and existing database upgrade acceptance are pending. [Seven labs, limits and verification commands](AZ104-COMPUTE-LABS-A.md) · [Coverage matrix](AZ104-COVERAGE-MATRIX.md).

3A covers Compute 6–12. Follow the labs in sequence and record the saved resource graph after recovery, scaling and movement. Guided regional relocation is a planning exercise. The simulator implements group and subscription moves. The operator verification gate includes navigation and a disposable upgrade before acceptance.

Proposed 3B boundary · Compute 13–24. Registry creation and access, Container Instances, Container Apps revisions and sizing, then App Service plan, scale, deployment, TLS, DNS, backup, networking and slot swap. ARM and Bicep stay with package 6. Stop here pending acceptance and explicit direction.

## Previous planning context

# Active AZ-104 training plan

Use the [objective matrix](AZ104-COVERAGE-MATRIX.md) and [deferred backlog](AZ104-DEFERRED-BACKLOG.md). Microsoft Learn's April 17, 2026 outline drives coverage. Owner verified Storage Exam Essentials at 449/449 Debug and Release. Browser acceptance is pending. [Networking 2A](AZ104-NETWORKING-LABS-A.md) has five new cases awaiting owner verification. The expected total is 454.

## Delivery order and labs

1. Storage Exam Essentials. Verify the access and transfer lab below. Existing containers and recovery allow immediate practice diagnosing denied reads.
2. Networking Essentials. Verify the five Package 2A labs. Then 2B covers private endpoints, remaining service endpoints, public and private DNS, load balancers and Connection Monitor.
3. Compute Essentials. Reuse VM lifecycle, disks and placement. Check host encryption and movement dependencies, scale a VM set, deploy registry images to both container services, then configure an App Service plan, scaling, TLS, custom DNS, backup, networking and slot swap.
4. Identity and Governance. License a guest scenario, scope SSPR to eligible members, test inherited roles across management groups and subscriptions, enforce policy and locks, tag resources and respond to budget and Advisor findings.
5. Monitoring and Maintenance. Diagnose an incident with metrics, diagnostics, workspace queries, Insights and Connection Monitor. Route and suppress alerts. Select both vault types by workload, apply policy, restore a point, inspect backup reports and rehearse Site Recovery failover.
6. Deployment and Integrated Labs. Read and edit ARM and Bicep, simulate deployment, export and convert. Compare local CLI and PowerShell command choices and expected output. Deploy a private web workload, diagnose denial and restore data. Finish normal portal acceptance across domains.

## P1 bounded implementation

- Storage account → Access keys. Use two fictional slots, switch a simulated client, rotate each in sequence and show the old reference failing. Respect Shared Key settings and management permissions.
- Container → Access policy and SAS. Create, change and revoke a stored policy. Evaluate scoped read/write, time, protocol and network restrictions with a local request. Contrast service, account and user delegation SAS eligibility and policy support.
- Azure Files. Select a modeled directory source, assign share access and diagnose a denied directory using supplied permission evidence.
- Encryption. Reuse infrastructure encryption and Microsoft-managed settings. Guide a customer-managed key selection and identify missing identity or key access.
- Storage Explorer and AzCopy. Select a source and destination, correct a denied transfer, choose copy or sync and compare expected contents using local examples.
- Exercise existing firewall, subnet, replication, lifecycle, version, snapshot and soft-delete paths with allowed and denied requests, one copied blob, one tier transition and restored blob, container and share. Repair only demonstrated learning gaps. P2 owns private endpoint creation.

## Acceptance

L1 requires functional configuration, relationships and authorization. L2 saves administrative choices and produces deterministic outcomes. L3 provides interactive examples, learner input and checked expected results. Label local limitations. Use English portal navigation and the existing simulator notice. Follow AGENTS.md reference and visual checks. Require normal navigation, meaningful choices, observable results, permission and dependency reasoning, and an independently repeatable scenario. Cover validation, allowed and denied actions and persistence after reopen with focused regressions. Track owner execution and rendered acceptance separately from static readiness. Count completed workflows by domain.
