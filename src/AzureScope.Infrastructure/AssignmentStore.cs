using AzureScope.Core.Management;
using AzureScope.Core.Identity;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed class AssignmentStore(AppDbContext db) : IAssignmentStore
{
    internal static void Configure(ModelBuilder model)
    {
        var custom=model.Entity<CustomRole>().ToTable("CustomRoles");
        custom.HasOne<TenantProfile>().WithMany().HasForeignKey(x=>x.TenantId).OnDelete(DeleteBehavior.Restrict);
        custom.HasOne<Subscription>().WithMany().HasForeignKey(x=>x.SubscriptionId).OnDelete(DeleteBehavior.Restrict);
        custom.Property(x=>x.Version).IsConcurrencyToken();
        custom.HasIndex(x=>new{x.TenantId,x.NameKey}).IsUnique();
        var assignment=model.Entity<RoleAssignment>().ToTable("RoleAssignments");
        assignment.Property(x=>x.Scope).UseCollation("NOCASE");
        assignment.Property(x=>x.Version).IsConcurrencyToken();
        assignment.HasIndex(x=>new{x.TenantId,x.Scope,x.RoleId,x.PrincipalId}).IsUnique();
        assignment.HasOne<AzureScope.Core.Compute.StorageServiceScope>().WithMany().HasForeignKey(x => x.ServiceScopeId).OnDelete(DeleteBehavior.Cascade);
        assignment.HasOne<AzureScope.Core.Compute.StorageCollection>().WithMany().HasForeignKey(x => x.CollectionId).OnDelete(DeleteBehavior.Cascade);
        assignment.HasOne<Subscription>().WithMany().HasForeignKey(x=>x.SubscriptionId).OnDelete(DeleteBehavior.Cascade);
        assignment.HasOne<ResourceGroup>().WithMany().HasForeignKey(x=>x.GroupId).OnDelete(DeleteBehavior.Cascade);
        assignment.HasOne<AzureScope.Core.Compute.ComputeResource>().WithMany().HasForeignKey(x=>x.ComputeId).OnDelete(DeleteBehavior.Cascade);
        assignment.HasOne<AzureScope.Core.Networking.NetworkResource>().WithMany().HasForeignKey(x=>x.NetworkId).OnDelete(DeleteBehavior.Cascade);
        assignment.HasOne<TenantProfile>().WithMany().HasForeignKey(x=>x.TenantId);
    }
    public async Task<T> InReadSnapshot<T>(Func<Task<T>> read)
    {
        if (db.Database.CurrentTransaction != null) return await read();

        var connection = (Microsoft.Data.Sqlite.SqliteConnection)db.Database.GetDbConnection();
        var previous = db.ChangeTracker.QueryTrackingBehavior;
        await db.Database.OpenConnectionAsync();
        try
        {
            await using var transaction = connection.BeginTransaction(deferred: true);
            await using var enlisted = await db.Database.UseTransactionAsync(transaction);
            db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
            return await read();
        }
        finally
        {
            db.ChangeTracker.QueryTrackingBehavior = previous;
            await db.Database.CloseConnectionAsync();
        }
    }

    public Task<List<AzureScope.Core.Compute.StorageServiceScope>> StorageServices(Guid? id = null) =>
        db.Set<AzureScope.Core.Compute.StorageServiceScope>().AsNoTracking().Where(s => id == null || s.Id == id).ToListAsync();

    public Task<List<AzureScope.Core.Compute.StorageCollection>> StorageCollections(Guid? id = null) =>
        db.Set<AzureScope.Core.Compute.StorageCollection>().AsNoTracking().Where(c => c.Expires == null && (id == null || c.Id == id)).ToListAsync();

    public async Task<GovernanceState> Governance(Guid tenant) =>
        (await db.Set<GovernanceDocument>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == tenant))?.Read() ?? new();

    public Task<List<RoleAssignment>> ForTenant(Guid tenant) => db.Set<RoleAssignment>()
        .AsNoTracking().Where(row => row.TenantId == tenant).ToListAsync();
    public Task<List<RoleAssignment>> Direct(AssignmentScope scope) => db.Set<RoleAssignment>()
        .Where(x=>x.TenantId==scope.Subscription.TenantId && x.SubscriptionId==scope.Subscription.Id &&
            x.Scope==scope.ArmId && (x.CollectionId??x.ServiceScopeId??x.ComputeId??x.NetworkId??x.GroupId??x.SubscriptionId)==scope.Id).ToListAsync();
    public Task<List<CustomRole>> Definitions(Guid tenant)=>db.Set<CustomRole>().AsNoTracking()
        .Where(x=>x.TenantId==tenant).OrderBy(x=>x.NameKey).ToListAsync();

    public Task<List<string>> DefinitionDependencies(Guid tenant, Guid role) => db.Set<RoleAssignment>()
        .Where(row => row.TenantId == tenant && row.RoleId == role).Select(row => row.Scope).ToListAsync();

    public async Task SaveDefinition(CustomRole role,Guid? previous,bool delete,string[] scopes,ManagementEvent activity)
    {
        await using var tx=db.Database.CurrentTransaction == null ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            var dependencies=await db.Set<RoleAssignment>().Where(x=>x.RoleId==role.Id).Select(x=>x.Scope).ToListAsync();
            if(dependencies.Any(s=>delete || !CustomRole.Covers(scopes,s)))
                throw new IamError("There are existing role assignments referencing this role. Remove affected assignments first.");
            if(previous==null)db.Add(role);
            else
            {
                db.Entry(role).State=delete?EntityState.Deleted:EntityState.Modified;
                db.Entry(role).Property(x=>x.Version).OriginalValue=previous.Value;
            }
            db.Add(activity);
            await db.SaveChangesAsync();
            if (tx != null) await tx.CommitAsync();
            db.Entry(role).State=EntityState.Detached;
        }
        catch(DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new IamError("Role conflict. Refresh and check the name and version.");
        }
    }

    public async Task Commit(IReadOnlyList<RoleAssignment> rows,IReadOnlyList<ManagementEvent> events,bool remove,Guid directoryRevision,Guid? roleVersion=null)
    {
        // A directory deletion concurrent with selection must not create a new orphan.
        await using var tx=db.Database.CurrentTransaction == null ? await db.Database.BeginTransactionAsync() : null;
        try
        {
            var tenantId=rows[0].TenantId;
            if (!remove && !await db.Set<TenantProfile>().AsNoTracking().AnyAsync(t=>t.Id==tenantId && t.Version==directoryRevision))
                throw new IamError("Directory changed. Review the members again.");
            if(!remove && roleVersion!=null && !await db.Set<CustomRole>().AnyAsync(r=>r.Id==rows[0].RoleId &&
                r.TenantId==tenantId && r.Version==roleVersion))
                throw new IamError("Role changed. Review the assignment again.");
            if(remove) db.RemoveRange(rows); else db.AddRange(rows);
            db.AddRange(events);
            await db.SaveChangesAsync();
            if (tx != null) await tx.CommitAsync();
        }
        catch(DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw new IamError("Assignment conflict. Refresh the resource and check for duplicates or deleted records.");
        }
    }
}
