using AzureScope.Core.Identity;
using AzureScope.Core.Management;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AzureScope.Infrastructure;

public sealed class DirectoryStore(AppDbContext db) : IDirectoryStore
{
    internal static void Configure(ModelBuilder model)
    {
        var tenant = model.Entity<TenantProfile>().ToTable("DirectoryTenants");
        tenant.HasOne<TrainingTenant>().WithOne().HasForeignKey<TenantProfile>(t => t.Id).OnDelete(DeleteBehavior.Restrict);
        tenant.Property(t => t.Version).IsConcurrencyToken();
        var user = model.Entity<DirectoryUser>().ToTable("DirectoryUsers");
        user.HasOne<TenantProfile>().WithMany().HasForeignKey(u => u.TenantId).OnDelete(DeleteBehavior.Restrict);
        user.HasOne<DirectoryUser>().WithMany().HasForeignKey(u => u.ManagerId).OnDelete(DeleteBehavior.Restrict);
        user.Property(u => u.Upn).UseCollation("NOCASE");
        user.HasIndex(u => new { u.TenantId, u.Upn }).IsUnique().HasFilter("DeletedUtc IS NULL");
        user.Property(u => u.Version).IsConcurrencyToken();
        user.Property(u => u.Profile).HasConversion(
            p => JsonSerializer.Serialize(p, JsonSerializerOptions.Default),
            s => JsonSerializer.Deserialize<UserProfile>(s, JsonSerializerOptions.Default)!);
        var log = model.Entity<DirectoryEvent>().ToTable("DirectoryEvents");
        log.HasOne<TenantProfile>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Restrict);
        log.HasIndex(e => new { e.TenantId, e.TimestampUtc });
    }

    internal static void Initialize(AppDbContext db)
    {
        var profile = new TenantProfile();
        db.Database.ExecuteSqlInterpolated($"""
            INSERT INTO DirectoryTenants(Id, DisplayName, Domain, CreatedUtc, Version)
            SELECT TenantId,{profile.DisplayName},{profile.Domain},CreatedUtc,{profile.Version}
            FROM Subscriptions WHERE TrainingKey='primary' ON CONFLICT(Id) DO NOTHING
            """);
    }
    public Task<TenantProfile> Tenant() => db.Set<TenantProfile>().SingleAsync(t =>
        db.Subscriptions.Any(s => s.TrainingKey == "primary" && s.TenantId == t.Id));
    public Task<List<DirectoryUser>> Users(Guid tenant) => db.Set<DirectoryUser>().Where(u => u.TenantId == tenant).ToListAsync();
    public Task<List<DirectoryEvent>> Events(Guid tenant, Guid? target) => db.Set<DirectoryEvent>().AsNoTracking()
        .Where(e => e.TenantId == tenant && (target == null || e.TargetId == target))
        .OrderByDescending(e => e.TimestampUtc).ToListAsync();
    public void Add(DirectoryUser user) => db.Add(user);
    public void Remove(DirectoryUser user) => db.Remove(user);
    public async Task Commit(TenantProfile tenant, IReadOnlyList<DirectoryEvent> events)
    {
        // Serialize competing relationship changes as well as writes to individual users.
        tenant.Version = Guid.NewGuid();
        db.AddRange(events);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new DirectoryError("The directory changed or the operation conflicts with another user. Refresh and try again.");
        }
    }
}
