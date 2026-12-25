using AzureScope.Core.Identity;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed class GroupStore(AppDbContext db) : IGroupStore
{
    internal static void Configure(ModelBuilder model)
    {
        var group = model.Entity<DirectoryGroup>().ToTable("DirectoryGroups");
        group.Property(g => g.Version).IsConcurrencyToken();
        group.HasOne<TenantProfile>().WithMany().HasForeignKey(g=>g.TenantId);
        group.Property(g=>g.Nickname).UseCollation("NOCASE");
        group.HasIndex(g=>new {g.TenantId,g.Nickname}).IsUnique().HasFilter("DeletedUtc IS NULL");
        var link = model.Entity<GroupLink>().ToTable("GroupLinks");
        link.Property(l=>l.Id).ValueGeneratedNever();
        group.HasMany(g=>g.Links).WithOne().HasForeignKey(l=>new {l.TenantId,l.GroupId})
            .HasPrincipalKey(g=>new {g.TenantId,g.Id}).OnDelete(DeleteBehavior.Cascade);
        link.HasOne<DirectoryUser>().WithMany().HasForeignKey(l=>new {l.TenantId,l.UserId})
            .HasPrincipalKey(u=>new {u.TenantId,u.Id}).OnDelete(DeleteBehavior.Cascade);
        link.HasOne<DirectoryGroup>().WithMany().HasForeignKey(l=>new {l.TenantId,l.ChildId})
            .HasPrincipalKey(g=>new {g.TenantId,g.Id}).OnDelete(DeleteBehavior.Cascade);
    }
    public Task<List<DirectoryGroup>> Groups(Guid tenant) =>
        db.Set<DirectoryGroup>().Include(g=>g.Links).Where(g=>g.TenantId==tenant).ToListAsync();
    public void Add(DirectoryGroup group) => db.Add(group);
    public void Remove(DirectoryGroup group) => db.Remove(group);
}
