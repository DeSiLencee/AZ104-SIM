using Microsoft.EntityFrameworkCore;
using AzureScope.Core.Management;

namespace AzureScope.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<TrainingTenant> Tenants => Set<TrainingTenant>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<ResourceGroup> ResourceGroups => Set<ResourceGroup>();
    public DbSet<GroupTag> GroupTags => Set<GroupTag>();
    public DbSet<ManagementEvent> ManagementEvents => Set<ManagementEvent>();
    public DbSet<RecentGroup> RecentGroups => Set<RecentGroup>();
    public DbSet<GroupDependency> GroupDependencies => Set<GroupDependency>();
    public DbSet<ArmDeployment> Deployments => Set<ArmDeployment>();
    public DbSet<DeploymentOperation> DeploymentOperations => Set<DeploymentOperation>();

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        foreach (var change in ChangeTracker.Entries<Core.Compute.StorageAccount>().Where(e => e.State == EntityState.Modified))
        {
            var current = change.Entity.Settings;
            var old = change.Property(a => a.Settings).OriginalValue;
            if (old.Redundancy != current.Redundancy && current.Redundancy is ("ZRS" or "GZRS") &&
                change.Entity.Location == "westus")
                throw new Core.Networking.NetworkError("The West US recovery profile requires local or geo-redundant storage without zones.");
            if (old.Redundancy == "LRS" && current.Redundancy == "GRS" &&
                await (from c in Set<Core.Compute.StorageCollection>() join e in Set<Core.Compute.StorageEntry>()
                    on c.Id equals e.CollectionId where c.AccountId == change.Entity.Id && e.Tier == "Archive" select e.Id).AnyAsync(cancellationToken))
                throw new Core.Networking.NetworkError("Rehydrate archived blobs before enabling geo-replication.");
            if (old.Versioning && !current.Versioning || old.ChangeFeed && !current.ChangeFeed)
            {
                var owned = Set<Core.Compute.StorageCollection>().Where(c => c.AccountId == change.Entity.Id).Select(c => c.Id);
                if (await Set<Core.Compute.StorageReplicationRule>().AnyAsync(r =>
                    owned.Contains(r.SourceId) && (!current.Versioning || !current.ChangeFeed) ||
                    owned.Contains(r.DestinationId) && !current.Versioning, cancellationToken))
                    throw new Core.Networking.NetworkError("Remove the object replication policy before disabling its prerequisites.");
            }
        }
        // Include surviving account concurrency tokens in the same save as FK cleanup.
        var removed = ChangeTracker.Entries<Core.Networking.Subnet>()
            .Where(entry => entry.State == EntityState.Deleted).Select(entry => entry.Entity.Id).ToArray();
        // A database cascade can delete children that were never materialized.
        var parents = ChangeTracker.Entries<Core.Networking.NetworkResource>()
            .Where(entry => entry.State == EntityState.Deleted && entry.Entity.IsVnet)
            .Select(entry => entry.Entity.Id).ToArray();
        if (parents.Length != 0)
        {
            var descendants = await Set<Core.Networking.Subnet>().Where(child => parents.Contains(child.ParentId))
                .Select(child => child.Id).ToListAsync(cancellationToken);
            removed = removed.Union(descendants).ToArray();
        }
        if (removed.Length != 0)
        {
            var affected = await Set<Core.Compute.StorageAccount>()
                .Where(account => account.NetworkRules.Any(rule => removed.Contains(rule.SubnetId)))
                .ToListAsync(cancellationToken);
            foreach (var account in affected)
                if (Entry(account).State != EntityState.Deleted)
                    account.Version = Guid.NewGuid();
        }
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        NetworkStore.Configure(model);
        StorageDataMapping.Configure(model);
        ComputeStore.Configure(model);
        DirectoryStore.Configure(model);
        GroupStore.Configure(model);
        AssignmentStore.Configure(model);
        model.Entity<TrainingTenant>().HasIndex(t => t.Name).IsUnique();
        model.Entity<Subscription>().HasIndex(s => s.TrainingKey).IsUnique();
        model.Entity<Subscription>().HasOne<TrainingTenant>().WithMany().HasForeignKey(s => s.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<ResourceGroup>().HasOne<Subscription>().WithMany().HasForeignKey(g => g.SubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<ResourceGroup>().HasIndex(g => new { g.SubscriptionId, g.NameKey }).IsUnique();
        model.Entity<ResourceGroup>().Property(g => g.Version).IsConcurrencyToken();
        model.Entity<ResourceGroup>().HasMany(g => g.Tags).WithOne().HasForeignKey(t => t.GroupId);
        model.Entity<GroupTag>().HasKey(t => new { t.GroupId, t.NameKey });
        model.Entity<RecentGroup>().HasKey(r => r.GroupId);
        model.Entity<RecentGroup>().HasOne(r => r.Group).WithOne().HasForeignKey<RecentGroup>(r => r.GroupId);
        model.Entity<GroupDependency>().HasKey(d => new { d.GroupId, d.ResourceId });
        model.Entity<GroupDependency>().HasOne<ResourceGroup>().WithMany().HasForeignKey(d => d.GroupId)
            .OnDelete(DeleteBehavior.Restrict);
        model.Entity<ManagementEvent>().HasIndex(e => new { e.SubscriptionId, e.GroupName, e.TimestampUtc });
        model.Entity<ManagementEvent>().HasIndex(e => e.TimestampUtc);
        model.Entity<ArmDeployment>().HasIndex(d => d.ScopeId);
        model.Entity<ArmDeployment>().HasMany(d => d.Operations).WithOne().HasForeignKey(d => d.DeploymentId);
    }
}

public static class DatabasePathResolver
{
    public static string Resolve(string contentRootPath)
    {
        var directory = new DirectoryInfo(contentRootPath);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "AzureScope.sln")))
                return Path.Combine(directory.FullName, "data", "azurescope.db");
            directory = directory.Parent;
        }

        return Path.GetFullPath(Path.Combine(contentRootPath, "data", "azurescope.db"));
    }
}

public static class DatabaseInitializer
{
    public static void Initialize(AppDbContext db)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(db.Database.GetDbConnection().DataSource)!);
        db.Database.Migrate();
        new ManagementStore(db).EnsureTrainingSubscription(secondary: false).GetAwaiter().GetResult();
        DirectoryStore.Initialize(db);
    }
}
