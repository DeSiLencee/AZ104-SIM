# Focused Debug verification

One group extended EnforcementTests.VmResourceGrantControlsDiscoveryExecutionAndUnresolvedBranches using PortalHost. Reader POST with random user, TrainingOperator mode and operator caller received Forbidden and AuthorizationFailed. VM version unchanged. Existing scope assertions and Owner delete limitation passed. MSBuild socket permission denied on first launch. Single-node run passed 1/1 with dotnet test tests/AzureScope.Tests --no-restore -m:1 --filter FullyQualifiedName~VmResourceGrantControlsDiscoveryExecutionAndUnresolvedBranches -p:UseSharedCompilation=false.

Prior gatebuild 216 per configuration predates this test edit. See ../part-06-04-b/RECOVERY-REPORT.md for browser and build excerpts. No production changes or new full run.
