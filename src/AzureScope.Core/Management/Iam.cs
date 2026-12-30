namespace AzureScope.Core.Management;

public sealed record AssignmentScope(Guid Id, Subscription Subscription, ResourceGroup? Group,
    string Name, string Type, string ArmId, string Route, string Kind)
{
    public Guid? ServiceScopeId { get; init; }
    public Guid? StorageAccountId { get; init; }
    public string IamUrl => StorageAccountId.HasValue ? Route + "&iam=true" : Route + (Kind is "Subscription" or "Group" ? "?section=iam" : "?tab=Access%20control%20%28IAM%29");
    public string AssignmentsUrl => Kind=="ManagementGroup" ? Route : IamUrl+"&view=assignments";
    public bool Matches(string armId) => ArmId.Equals(armId,StringComparison.OrdinalIgnoreCase);
}

public sealed class RoleAssignment
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid SubscriptionId { get; init; }
    public Guid? GroupId { get; init; }
    public Guid? NetworkId { get; init; }
    public Guid? ServiceScopeId { get; init; }
    public Guid? CollectionId { get; init; }
    public Guid? ComputeId { get; init; }
    public required string Scope { get; init; }
    public required string ScopeType { get; init; }
    public Guid RoleId { get; init; }
    public Guid PrincipalId { get; init; }
    public required string PrincipalType { get; init; }
    public string? Description { get; init; }
    public DateTime CreatedUtc { get; init; }
    public Guid Version { get; init; } = Guid.NewGuid();
    public string ResourceId => $"{Scope}/providers/Microsoft.Authorization/roleAssignments/{Id}";
    public string DefinitionId => $"/subscriptions/{SubscriptionId}/providers/Microsoft.Authorization/roleDefinitions/{RoleId}";
    public string Actor => "Azure Lab Administrator";
}

public interface IAssignmentStore
{
    Task<T> InReadSnapshot<T>(Func<Task<T>> read);
    Task<List<AzureScope.Core.Compute.StorageServiceScope>> StorageServices(Guid? id = null);
    Task<List<AzureScope.Core.Compute.StorageCollection>> StorageCollections(Guid? id = null);
    Task<GovernanceState> Governance(Guid tenant) => Task.FromResult(new GovernanceState());
    Task<List<RoleAssignment>> ForTenant(Guid tenant);
    Task<List<RoleAssignment>> Direct(AssignmentScope scope);
    Task<List<CustomRole>> Definitions(Guid tenant);
    Task<List<string>> DefinitionDependencies(Guid tenant, Guid role);
    Task SaveDefinition(CustomRole role,Guid? previous,bool delete,string[] scopes,ManagementEvent activity);
    Task Commit(IReadOnlyList<RoleAssignment> rows, IReadOnlyList<ManagementEvent> events, bool remove, Guid directoryRevision,Guid? roleVersion=null);
}
public sealed class IamError(string message) : Exception(message);
