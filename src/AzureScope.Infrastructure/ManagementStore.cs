using AzureScope.Core.Management;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed class ManagementStore(AppDbContext db) : IManagementStore
{
    public async Task<IReadOnlyList<Subscription>> Subscriptions() =>
        await db.Subscriptions.AsNoTracking().OrderBy(s => s.TrainingKey).ToListAsync();

    public Task<Subscription?> Subscription(Guid id) =>
        db.Subscriptions.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id);

    public async Task EnsureTrainingSubscription(bool secondary)
    {
        var now = DateTime.UtcNow;
        var tenant = new TrainingTenant();
        var key = secondary ? "secondary" : "primary";
        var name = secondary ? "AzureScope Secondary Lab Subscription" : "AzureScope Lab Subscription";
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Tenants (Id, Name) VALUES ({tenant.Id}, {tenant.Name})
            ON CONFLICT(Name) DO NOTHING
            """);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Subscriptions (Id, TenantId, Name, TrainingKey, State, CreatedUtc)
            SELECT {Guid.NewGuid()}, Id, {name}, {key}, {(int)SubscriptionState.Enabled}, {now}
            FROM Tenants WHERE Name = {tenant.Name}
            ON CONFLICT(TrainingKey) DO NOTHING
            """);
        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<ResourceGroup>> Groups(IReadOnlyList<Guid>? subscriptions = null)
    {
        var query = db.ResourceGroups.AsNoTracking().Include(g => g.Tags).AsQueryable();
        if (subscriptions is { Count: > 0 })
            query = query.Where(g => subscriptions.Contains(g.SubscriptionId));
        return await query.OrderBy(g => g.NameKey).ToListAsync();
    }

    public Task<ResourceGroup?> Group(Guid id) =>
        db.ResourceGroups.Include(g => g.Tags).SingleOrDefaultAsync(g => g.Id == id);

    public Task<bool> GroupNameExists(Guid subscription, string key) =>
        db.ResourceGroups.AnyAsync(g => g.SubscriptionId == subscription && g.NameKey == key);

    public async Task<bool> HasDependencies(Guid group) =>
        await db.GroupDependencies.AnyAsync(d => d.GroupId == group) ||
        await db.Set<AzureScope.Core.Networking.NetworkResource>().AnyAsync(r => r.GroupId == group) ||
        await db.Set<AzureScope.Core.Compute.ComputeResource>().AnyAsync(r => r.GroupId == group);

    public void Add(ResourceGroup group) => db.ResourceGroups.Add(group);
    public void Delete(ResourceGroup group) => db.ResourceGroups.Remove(group);
    public void AddEvent(ManagementEvent entry) => db.ManagementEvents.Add(entry);

    public async Task<WriteResult> Save()
    {
        try
        {
            await db.SaveChangesAsync();
            return WriteResult.Saved;
        }
        catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: 1811 } sqlite &&
            sqlite.Message.Contains("Storage policy prerequisites changed",StringComparison.Ordinal))
        {
            db.ChangeTracker.Clear();
            throw new AzureScope.Core.Networking.NetworkError("Storage policy prerequisites changed. Refresh the account and its dependencies.");
        }
        catch (Core.Networking.NetworkError)
        {
            db.ChangeTracker.Clear();
            throw;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return WriteResult.Conflict;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 or 787 } ||
            exception.InnerException is SqliteException { SqliteExtendedErrorCode: 1811 } constraint &&
            constraint.Message.Contains("FOREIGN KEY constraint failed", StringComparison.Ordinal))
        {
            db.ChangeTracker.Clear();
            return ((SqliteException)exception.InnerException).SqliteExtendedErrorCode == 2067
                ? WriteResult.Duplicate : WriteResult.Dependency;
        }
    }

    public async Task<IReadOnlyList<ManagementEvent>> Events(Guid? subscription, string? group, DateTime? since,
        string? operation, string? status)
    {
        var query = db.ManagementEvents.AsNoTracking();
        if (subscription is Guid id) query = query.Where(e => e.SubscriptionId == id);
        if (group is not null) query = query.Where(e => e.GroupName == group);
        if (since is DateTime date) query = query.Where(e => e.TimestampUtc >= date);
        if (!string.IsNullOrEmpty(operation)) query = query.Where(e => e.Operation == operation);
        if (!string.IsNullOrEmpty(status)) query = query.Where(e => e.Status == status);
        return await query.OrderByDescending(e => e.TimestampUtc).Take(200).ToListAsync();
    }

    public async Task RecordView(Guid group)
    {
        var now = DateTime.UtcNow;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO RecentGroups (GroupId, ViewedUtc)
            SELECT Id, {now} FROM ResourceGroups WHERE Id = {group}
            ON CONFLICT(GroupId) DO UPDATE SET ViewedUtc = excluded.ViewedUtc
            """);
    }

    public async Task<IReadOnlyList<RecentGroup>> Recent() =>
        await db.RecentGroups.AsNoTracking().Include(r => r.Group)
            .OrderByDescending(r => r.ViewedUtc).ToListAsync();
}
