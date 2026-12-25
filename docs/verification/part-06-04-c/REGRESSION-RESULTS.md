# Single final regression

AzureScope.sln has five projects, including one xUnit project. .NET SDK 10.0.404. Used dotnet build AzureScope.sln --no-restore -m:1 -p:UseSharedCompilation=false -c CONFIG followed by dotnet test AzureScope.sln --no-build -c CONFIG for each configuration. The browser runner separately built only its disposable Web copy.

Configuration|Warnings|Errors|Passed|Failed|Skipped|Total
---|---:|---:|---:|---:|---:|---:
Debug|0|0|229|0|0|229
Release|0|0|229|0|0|229

Historical 216 plus eight B.2 cases gives a projected 224. Four new cases in three groups bring that projection to 228. The observed gate has one additional case beyond that arithmetic. There was no pre-edit discovery manifest to attribute the difference. No case removed and no fifth new case claimed.

EnforcementTests adds absent mapping, mixed inventory and disabled/deleted administrator submissions. The existing three-case directory theory also checks group membership under subscription grants. In Chrome, enforcement.mjs checks the development VM is absent from the helpdesk list, submits Start after nested membership loss, and switches in a sibling tab. identity.mjs caps captures under --integration.

Focused Debug initially could not open the sandbox VSTest socket. With loopback access the review/revoke case passed, both invalidation cases correctly returned 400. Fixed their expected response at the generation-token barrier and retained recovery and zero-created-resource assertions. Both corrected cases passed. The separate mapping, inventory and three directory variants passed 5/5.

## Chrome

From the solution root with Node.js, playwright-core, installed Chrome and sqlite3, run `node tests/browser/run-regression.mjs --enforcement --integration`. The current run used a disposable copy of the browser modules with the existing local dependency. One enforcement PASS. All IDs 1 through 120 present in steps.json. Pre/post-restart integrity and foreign keys passed, final context checks passed and the runner stopped its host. Authorization is evaluated by the server for direct negative commands. Other actions use the visible portal and CLI-free simulated infrastructure.

### Historical reconciliation

[Historical candidates and evidence keys](../part-06-04-b-01/HISTORICAL-WORKFLOWS.md) and [recovery](../part-06-04-b/RECOVERY-REPORT.md). Fifteen candidates, original thirteen identifiers missing. Individual historical passes exist for custom, enforcement, expiry, identity and rbac. Only enforcement received a current consolidated pass. Its setup runs identity.mjs in enforcement mode. The standalone identity and expiry suites remain historical. The other ten candidates have aggregate evidence only.

Area|Candidate modules|Current integration coverage
---|---|---
Shell and resource groups|portal-smoke, service-navigation, shell-controls, guardrails|Operator inventory, subscription navigation, group creation, dark theme and discovery. No full standalone replay
Directory|entra, groups|Users, disable, nested group loss and restoration through separate Entra navigation
Management|compute, networking, mixed|VM lifecycle, NSG, linked denial. Mixed cleanup has service coverage only
IAM|iam, rbac, custom|Scoped assignment, effective access, role edit and inheritance
Sessions|identity, expiry, enforcement|Two profiles, shared tabs, invalidation, stale form, restart. Timeouts tested separately at clock level

Shared filtering and identity changes invalidate reliance on pre-enforcement operator-only workflows for simulated permissions. Missing original provenance remains an evidence gap. No old fixture failure is counted as a current product failure.
