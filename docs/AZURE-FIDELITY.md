# Azure fidelity verification process

Every future module must record:

1. Official Microsoft documentation reference.
2. Reference Azure Portal screen or screenshot.
3. Exact navigation path.
4. Supported configuration options.
5. Documented Azure behavior.
6. Automated verification tests.
7. Known simulation limitations.
8. Verification date.
9. Unverified UI differences.

Part 1 has no Azure resource UI to verify. External references were not required for this foundation phase; no verification results are claimed.

Part 2 records documented Azure navigation patterns, simulator differences and unverified details in the [screen verification matrix](verification/part-02/VERIFICATION.md). Official documentation is a navigation reference, not a claim of visual parity or an authorization to reproduce Microsoft icons as UI assets.

Part 3 documents [resource-group and subscription screens](verification/part-03/VERIFICATION.md). AzureScope preserves the training workflow rather than claiming authenticated portal or pixel parity.

Part 3.1 formalizes the [Microsoft Administration Portal Fidelity Standard](MICROSOFT-PORTAL-DESIGN-STANDARD.md). See the [screen-by-screen discrepancy register](verification/part-03-01/UI-DISCREPANCIES.md) for documented matches, partial verification and unverified differences.

Part 4 uses the Azure Portal and public [networking references](verification/part-04/REFERENCE-SOURCES.md). The [screen comparison](verification/part-04/UI-COMPARISON.md) records unverified details. The [traffic tool and limitations](NETWORKING-SIMULATION-LIMITATIONS.md) distinguish modeled subnet policy from Azure data-plane behavior.

## Part 5

[Official compute references](verification/part-05/REFERENCE-SOURCES.md) and [visual evidence](verification/part-05/UI-COMPARISON.md) document the Azure Portal workflows. Offline placement and effective-rule approximations are described in [compute scope](COMPUTE-SIMULATION-LIMITATIONS.md).
