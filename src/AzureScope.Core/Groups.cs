namespace AzureScope.Core.Identity;

public sealed class DirectoryGroup
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string Type { get; init; } = "Security";
    public string Nickname { get; init; } = "";
    public string? Rule { get; set; }
    public bool Paused { get; set; }
    public DateTime CreatedUtc { get; init; }
    public DateTime? DeletedUtc { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public bool SecurityEnabled => Type == "Security";
    public bool MailEnabled => Type == "Microsoft 365";
    public bool Dynamic => Rule != null;
    public string Membership => Dynamic ? "Dynamic User" : "Assigned";
    public string Processing => !Dynamic ? "" : Paused ? "Paused" : "On";
    public List<GroupLink> Links { get; } = [];
}

public sealed class GroupLink
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid GroupId { get; init; }
    public Guid? UserId { get; init; }
    public Guid? ChildId { get; init; }
    public bool Owner { get; init; }
    public Guid Principal => UserId ?? ChildId!.Value;
}

public interface IGroupStore
{
    Task<List<DirectoryGroup>> Groups(Guid tenant);
    void Add(DirectoryGroup group);
    void Remove(DirectoryGroup group);
}

public record MembershipEdge(Guid Member,Guid Group);
public record SecurityMembership(IReadOnlySet<Guid> Groups,IReadOnlyList<MembershipEdge> Edges);

public interface IMembershipResolver
{
    Task<SecurityMembership> SecurityMembershipFor(Guid tenantId, Guid objectId, bool transitive);
    Task<PrincipalInfo> Resolve(Guid tenantId, Guid objectId);
    Task<IReadOnlySet<Guid>> SecurityGroupsFor(Guid tenantId, Guid objectId, bool transitive);
    Task<IReadOnlySet<Guid>> GroupsForUser(Guid userId, bool transitive = true);
}

public enum PrincipalState { Active, Disabled, Deleted, Missing, TenantMismatch, Ambiguous }
public enum PrincipalKind { User, SecurityGroup, Microsoft365Group }

public sealed record PrincipalInfo(Guid Id, PrincipalKind? Kind, PrincipalState State)
{
    // Type eligibility only. No assignment, sign-in or access decision.
    public bool SupportedAssignmentTarget =>
        State is PrincipalState.Active or PrincipalState.Disabled &&
        Kind is PrincipalKind.User or PrincipalKind.SecurityGroup;
}
