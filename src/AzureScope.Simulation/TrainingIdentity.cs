using AzureScope.Core.Identity;

namespace AzureScope.Simulation.Identity;

public enum IdentityMode { TrainingOperator, Preview, RecoveryRequired }
public enum AccountState { Eligible, Missing, Disabled, Deleted, InvitationPending, SessionUnavailable }
public sealed record TrainingIdentity(IdentityMode Mode, Guid TenantId, string Directory,
    DirectoryUser? User, AccountState State)
{
    public string Name => User?.DisplayName ?? (Mode == IdentityMode.TrainingOperator ? "Training Operator" : "Session unavailable");
    public string Label => Mode switch
    {
        IdentityMode.Preview => "Simulated user",
        IdentityMode.TrainingOperator => "Training Operator",
        _ => "Recovery required"
    };
    public string Initial => string.Concat(Name.EnumerateRunes().Take(1)).ToUpperInvariant();
}
public interface ICurrentIdentityContext
{
    TrainingIdentity Current { get; }
}
public interface ITrainingIdentityService
{
    Task<TrainingIdentity> Resolve(IdentityMode mode, Guid? userId);
    Task<IReadOnlyList<DirectoryUser>> Users(Guid tenant);
}

public sealed class TrainingIdentityService(IDirectoryStore directory) : ITrainingIdentityService
{
    public static AccountState Eligibility(DirectoryUser? user) => user switch
    {
        null => AccountState.Missing,
        { DeletedUtc: not null } => AccountState.Deleted,
        { Enabled: false } => AccountState.Disabled,
        { Guest: true, AcceptedUtc: null } => AccountState.InvitationPending,
        _ => AccountState.Eligible
    };

    public async Task<IReadOnlyList<DirectoryUser>> Users(Guid tenant)
    {
        if ((await directory.Tenant()).Id != tenant) return [];
        return await directory.Users(tenant);
    }

    public async Task<TrainingIdentity> Resolve(IdentityMode mode, Guid? userId)
    {
        var tenant = await directory.Tenant();
        var user = userId is Guid id ? (await directory.Users(tenant.Id)).SingleOrDefault(u => u.Id == id) : null;
        var state = userId == null ? AccountState.SessionUnavailable : Eligibility(user);
        if (mode == IdentityMode.Preview && state != AccountState.Eligible) mode = IdentityMode.RecoveryRequired;
        return new(mode, tenant.Id, tenant.DisplayName, user, state);
    }
}
