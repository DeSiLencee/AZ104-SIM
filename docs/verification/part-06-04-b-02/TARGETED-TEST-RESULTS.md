# Focused Debug results

Three filtered dotnet test selections using the test project, --no-restore, -m:1 and shared compilation disabled. Builds included. Logs under /private/tmp/as642-*.log are transient. No complete regression, Release or browser run. The 216 per configuration in ../part-06-04-b/RECOVERY-REPORT.md predates the test edits.

|Log|Selection|Passed|Failed / skipped|
|---|---|---:|---|
|main|EnforcementTests and BindingTests|27|0 / 0|
|integrity|Subscription write, AvailabilityAndGroupDeletion, CascadeRequiresExactVersionsAndDeletesInternalDependencies, CrossGroupDependencyBlocksCascade and default localhost startup|5|0 / 0|
|boundary|Extended dynamic group, IdentitySessionTests and CollectionQueriesStayBoundedAcrossMixedScopeAssignments|4|0 / 0|

36 case executions. The second selection included the new subscription write case also selected by the first. The last selection exercised the group case after adding unmapped handler assertions. Count 34 distinct case identities. Three new methods contributed eight distinct cases (three directory roles, four inventory levels and one subscription write). Two extended methods contributed two existing cases. The four forged actions are assertions within one case.

## Evidence keys

tests/AzureScope.Tests/EnforcementTests.cs

- Directory — AzureRolesCannotDeleteDirectoryUsers
- Inventory — ReaderInventoryFollowsScope
- Write — SubscriptionContributorCannotCreateAcrossSubscriptions
- Review — NetworkCreationReviewDoesNotSurviveRevocationAndFailureIsAudited
- VM — VmResourceGrantControlsDiscoveryExecutionAndUnresolvedBranches
- Peer — LinkedPeeringRequiresBothNetworksAndPreservesVersionsOnDenial
- Group — DynamicGroupCanDeleteWithUnreadChildrenAndStaleContentsAreRejected
- Role — DefinitionManagementValidatesCallerScopesAndImmutableIds
- Type — CreateUpdateDeleteChecksTheActualResourceType
- Missing — MissingRoleDefinitionIsIndeterminateAndCannotExecute
- Rule — ChildRuleGrantCannotDeleteParentOrWriteAnUnrelatedSubnet

VM submits the actual lab Owner ID for start, restart, stop and delete. Each must return 403 with the authorization code, stable power/version, unchanged deployment count and attached disk IDs. Group submits a current deletion marker to an unregistered handler and checks refusal and child survival before exercising the original stale, revoked and allowed paths. The fallback in Web/Identity/IdentitySession.cs rejects unlisted handlers. This probe covers handler dispatch only.

Session uses IdentitySessionTests switching and ticket rejection. Scale uses VisibilityScaleTests collection query bounds. Integrity uses ComputeTests and NetworkTests for mixed cleanup, dependency refusal and SQLite foreign keys, plus FoundationTests.cs for startup and BindingTests for wildcard, external and loopback configurations. Unsafe addresses were configuration inputs only. HTTP cases use the disposable portal fixture. Added subscriptions use test database rows. No learner database operation or Azure call was requested by the tests.
