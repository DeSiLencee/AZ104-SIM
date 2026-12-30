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
        var firewallChanges = new HashSet<Guid>();
        if (removed.Length != 0)
        {
            var affected = await Set<Core.Compute.StorageAccount>()
                .Where(account => account.NetworkRules.Any(rule => removed.Contains(rule.SubnetId)))
                .ToListAsync(cancellationToken);
            foreach (var account in affected)
                if (Entry(account).State != EntityState.Deleted)
                {
                    firewallChanges.Add(account.Id);
                    account.Version = Guid.NewGuid();
                }
        }
        await EnforceGovernance(firewallChanges,cancellationToken);
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    // Explicit ARM operations can use SQL or change only a service child or concurrency token.
    public async Task GuardStorageManagement(Guid id, bool deleting = false)
    {
        var account = await Set<Core.Compute.StorageAccount>().AsNoTracking().Include(a => a.Group)
            .SingleAsync(a => a.Id == id);
        var subscription = await Subscriptions.AsNoTracking().SingleAsync(s => s.Id == account.Group.SubscriptionId);
        var document = await Set<GovernanceDocument>().AsNoTracking().SingleOrDefaultAsync(d => d.Id == subscription.TenantId);
        document?.Read().Guard(new(account.Id,subscription.Id,account.GroupId,account.Name,
            account.Type,account.Location,account.Tags),subscription.TenantId,deleting);
    }

    private async Task EnforceGovernance(HashSet<Guid> firewallChanges, CancellationToken token)
    {
        var pending = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToArray();
        var changes = pending.Where(e => e.Entity is ResourceGroup or Core.Compute.ComputeResource or Core.Networking.NetworkResource)
            .ToArray();
        var assignments = pending.Select(e => e.Entity).OfType<RoleAssignment>().ToArray();
        var groupWrites = new HashSet<Guid>();
        var networkWrites = new Dictionary<Guid,bool>();
        foreach (var entry in pending)
        {
            switch (entry.Entity)
            {
                case ResourceGroup existing when entry.State == EntityState.Modified:
                    groupWrites.Add(existing.Id);
                    break;
                case GroupTag tag:
                    groupWrites.Add(tag.GroupId);
                    break;
                case Core.Compute.StorageSubnetRule rule:
                    firewallChanges.Add(rule.AccountId);
                    break;
                case Core.Networking.AddressSpace space:
                    networkWrites.TryAdd(space.ParentId,false);
                    break;
                case Core.Networking.NetworkChild child:
                    networkWrites[child.ParentId] = entry.State == EntityState.Deleted || networkWrites.GetValueOrDefault(child.ParentId);
                    break;
            }
        }
        if (changes.Length == 0 && firewallChanges.Count == 0 && networkWrites.Count == 0 &&
            groupWrites.Count == 0 && assignments.Length == 0) return;
        // Historical fixtures can write baseline entities before this additive table exists.
        if (Database.IsSqlite() && !await Database.SqlQueryRaw<int>(
                "SELECT 1 AS Value FROM sqlite_master WHERE type='table' AND name='Governance'").AnyAsync(token)) return;
        var documents = (await Set<GovernanceDocument>().AsNoTracking().ToListAsync(token))
            .ToDictionary(d => d.Id,d => d.Read());
        if (documents.Count == 0) return;
        var subscriptions = await Subscriptions.AsNoTracking().ToDictionaryAsync(x => x.Id,token);
        var groups = await ResourceGroups.AsNoTracking().ToDictionaryAsync(x => x.Id,token);
        foreach (var entry in ChangeTracker.Entries<ResourceGroup>())
            groups[entry.Entity.Id] = entry.Entity;

        foreach (var assignment in assignments)
        {
            if (!subscriptions.TryGetValue(assignment.SubscriptionId,out var subscription)) continue;
            var tenant = subscription.TenantId;
            if (!documents.TryGetValue(tenant,out var state)) continue;
            Guid? resource = assignment.ComputeId ?? assignment.NetworkId;
            if (assignment.ServiceScopeId is Guid service)
                resource = await Set<Core.Compute.StorageServiceScope>().Where(x => x.Id == service).Select(x => x.AccountId).SingleAsync(token);
            else if (assignment.CollectionId is Guid collection)
                resource = await Set<Core.Compute.StorageCollection>().Where(x => x.Id == collection).Select(x => x.AccountId).SingleAsync(token);
            var parent = assignment.GroupId;
            if (resource is Guid id && !parent.HasValue)
            {
                parent = await Set<Core.Compute.ComputeResource>().Where(x => x.Id == id).Select(x => (Guid?)x.GroupId).SingleOrDefaultAsync(token)
                    ?? await Set<Core.Networking.NetworkResource>().Where(x => x.Id == id).Select(x => (Guid?)x.GroupId).SingleOrDefaultAsync(token);
            }
            state.CheckLocks(new(resource ?? parent ?? assignment.SubscriptionId,assignment.SubscriptionId,
                parent,"","Role assignment","",[]),tenant,Entry(assignment).State == EntityState.Deleted);
        }
        // A tag-only edit might not dirty its group. Merge the pending tag delta
        // with persisted tags even when the navigation was never loaded.
        foreach (var id in groupWrites)
        {
            if (changes.Any(c => c.Entity is ResourceGroup g && g.Id == id && c.State == EntityState.Deleted)) continue;
            var group = groups[id];
            var tags = await GroupTags.AsNoTracking().Where(t => t.GroupId == id).ToDictionaryAsync(t => t.NameKey,token);
            foreach (var delta in pending.Where(e => e.Entity is GroupTag tag && tag.GroupId == id))
            {
                var tag = (GroupTag)delta.Entity;
                if (delta.State == EntityState.Deleted) tags.Remove(tag.NameKey);
                else tags[tag.NameKey] = tag;
            }
            var root = subscriptions[group.SubscriptionId].TenantId;
            documents.GetValueOrDefault(root)?.Guard(new(id,group.SubscriptionId,null,group.Name,
                "Resource group",group.Location,tags.Values.Select(t => new TagInput(t.Name,t.Value)).ToList()),root,false);
        }
        // Child deletes inherit deletion protection even when their parent is only updated.
        // Resolve untracked parents too, including accounts affected by SQLite cascades.
        var networkIds = networkWrites.Keys.ToArray();
        if (networkIds.Length > 0)
        {
            var networks = await Set<Core.Networking.NetworkResource>()
                .Where(n => networkIds.Contains(n.Id)).ToListAsync(token);
            foreach (var network in networks)
            {
                var group = groups[network.GroupId];
                var root = subscriptions[group.SubscriptionId].TenantId;
                documents.GetValueOrDefault(root)?.Guard(new(network.Id,group.SubscriptionId,group.Id,
                    network.Name,network.Type,network.Location,network.Tags),root,networkWrites[network.Id]);
            }
        }
        if (firewallChanges.Count > 0)
        {
            var accounts = await Set<Core.Compute.StorageAccount>()
                .Where(a => firewallChanges.Contains(a.Id)).ToListAsync(token);
            foreach (var account in accounts)
            {
                if (Entry(account).State == EntityState.Deleted) continue;
                var group = groups[account.GroupId];
                var root = subscriptions[group.SubscriptionId].TenantId;
                documents.GetValueOrDefault(root)?.Guard(new(account.Id,group.SubscriptionId,group.Id,
                    account.Name,account.Type,account.Location,account.Tags),root,false);
            }
        }
        foreach (var change in changes)
        {
            var deleting = change.State == EntityState.Deleted;
            void Check(Guid id, Guid parent, string name, string type, string location, List<TagInput> tags)
            {
                if (!groups.TryGetValue(parent,out var group)) return;
                var tenant = subscriptions[group.SubscriptionId].TenantId;
                var state = documents.GetValueOrDefault(tenant);
                var asset = new Asset(id,group.SubscriptionId,parent,name,type,location,tags);
                state?.Guard(asset,tenant,deleting);
                if (change.State == EntityState.Modified && change.OriginalValues["GroupId"] is Guid old && old != parent)
                {
                    var source = asset with { Group=old, Subscription=groups[old].SubscriptionId };
                    var sourceRoot = subscriptions[source.Subscription].TenantId;
                    documents.GetValueOrDefault(sourceRoot)?.Guard(source,sourceRoot,true);
                    state?.Guard(asset,tenant,true);
                }
            }
            // Data-plane updates can advance an account token without writing its ARM configuration.
            if (change.Entity is Core.Compute.StorageAccount && change.State == EntityState.Modified &&
                change.Properties.Where(p => p.IsModified).All(p => p.Metadata.Name is "Version" or "UpdatedUtc" or "ViewedUtc"))
                continue;
            switch (change.Entity)
            {
                case ResourceGroup group when groupWrites.Contains(group.Id) && !deleting:
                    break;
                case ResourceGroup group:
                    var root = subscriptions[group.SubscriptionId].TenantId;
                    documents.GetValueOrDefault(root)?.Guard(new(group.Id,group.SubscriptionId,null,group.Name,
                        "Resource group",group.Location,group.Tags.Select(t => new TagInput(t.Name,t.Value)).ToList()),root,deleting);
                    break;
                case Core.Compute.ComputeResource compute:
                    Check(compute.Id,compute.GroupId,compute.Name,compute.Type,compute.Location,compute.Tags);
                    break;
                case Core.Networking.NetworkResource network:
                    Check(network.Id,network.GroupId,network.Name,network.Type,network.Location,network.Tags);
                    break;
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<GovernanceDocument>().ToTable("Governance").Property(x => x.Version).IsConcurrencyToken();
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
