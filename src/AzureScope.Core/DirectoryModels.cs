namespace AzureScope.Core.Identity;

public sealed class TenantProfile
{
    public Guid Id { get; init; }
    public string DisplayName { get; set; } = "AzureScope Training";
    public string Domain { get; init; } = "azurescopelab.onmicrosoft.com";
    public DateTime CreatedUtc { get; init; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

// Profile fields are replaced together. Object identity and lifecycle are never form-bound.
public sealed class UserProfile
{
    public string? GivenName { get; set; }
    public string? Surname { get; set; }
    public string? JobTitle { get; set; }
    public string? Department { get; set; }
    public string? CompanyName { get; set; }
    public string? EmployeeId { get; set; }
    public string? EmployeeType { get; set; }
    public string? OfficeLocation { get; set; }
    public string? Email { get; set; }
    public string? MobilePhone { get; set; }
    public string? BusinessPhone { get; set; }
    public string? StreetAddress { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; }
    public string? UsageLocation { get; set; }
    public string? PreferredLanguage { get; set; }
}

public sealed class DirectoryUser
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public required string Upn { get; set; }
    public required string DisplayName { get; set; }
    public required string Nickname { get; set; }
    public string? ExternalEmail { get; init; }
    public DateTime? AcceptedUtc { get; set; }
    public bool Enabled { get; set; }
    public bool RequireChange { get; set; }
    public DateTime? ResetUtc { get; set; }
    public DateTime CreatedUtc { get; init; }
    public DateTime? DeletedUtc { get; set; }
    public Guid? ManagerId { get; set; }
    public UserProfile Profile { get; set; } = new();
    public Guid Version { get; set; } = Guid.NewGuid();
    public bool Guest => ExternalEmail != null;
    public string UserType => Guest ? "Guest" : "Member";
    public string ExternalState => !Guest ? "" : AcceptedUtc == null ? "Pending acceptance" : "Accepted";
    public string Status => DeletedUtc != null ? "Deleted" : Enabled ? "Enabled" : "Disabled";
    public DateTime? ExpiresUtc => DeletedUtc?.AddDays(30);
}

public sealed class DirectoryEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid TargetId { get; init; }
    public Guid CorrelationId { get; init; }
    public DateTime TimestampUtc { get; init; }
    public required string Activity { get; init; }
    public string? ModifiedProperties { get; init; }
    // This log only contains committed actions by the single local training actor.
    public bool IsGroup { get; init; }
    public string Result => "Success";
    public string InitiatedBy => "Training administrator";
    public string TargetType => IsGroup ? "Group" : TargetId == TenantId ? "Tenant" : "User";
    public string Category => IsGroup ? "GroupManagement" : TargetId == TenantId ? "DirectoryManagement" : "UserManagement";
}

public sealed class DirectoryError(string message, string? field = null) : Exception(message)
{
    public string? Field { get; } = field;
}
public interface IDirectoryStore
{
    Task<TenantProfile> Tenant();
    Task<List<DirectoryUser>> Users(Guid tenant);
    Task<List<DirectoryEvent>> Events(Guid tenant, Guid? target);
    void Add(DirectoryUser user);
    void Remove(DirectoryUser user);
    Task Commit(TenantProfile tenant, IReadOnlyList<DirectoryEvent> events);
}
