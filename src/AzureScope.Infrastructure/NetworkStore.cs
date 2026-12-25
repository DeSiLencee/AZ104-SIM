using AzureScope.Core.Networking;
using AzureScope.Core.Management;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AzureScope.Infrastructure;

public sealed class NetworkStore(AppDbContext db) : INetworkStore
{
    internal static void Configure(ModelBuilder builder)
    {
        var r = builder.Entity<NetworkResource>();
        r.ToTable("Networks");
        r.Property(x => x.Version).IsConcurrencyToken();
        r.Property(x => x.Name).UseCollation("NOCASE");
        r.HasIndex(x => new { x.GroupId, x.IsVnet, x.Name }).IsUnique();
        r.HasOne(x => x.Group).WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
        r.Property(x => x.Tags).HasConversion(
            x => JsonSerializer.Serialize(x, (JsonSerializerOptions?)null),
            x => JsonSerializer.Deserialize<List<TagInput>>(x, (JsonSerializerOptions?)null)!,
            new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<TagInput>>(
                (x, y) => x!.SequenceEqual(y!), x => x.Count, x => x.ToList()));
        r.HasMany(x => x.Spaces).WithOne().HasForeignKey(x => x.ParentId);
        builder.Entity<AddressSpace>().Property(x => x.Id).ValueGeneratedNever();
        builder.Entity<AddressSpace>().ToTable("NetworkSpaces").HasIndex(x => new { x.ParentId, x.Prefix }).IsUnique();
        r.HasMany(x => x.Subnets).WithOne().HasForeignKey(x => x.ParentId);
        r.HasMany(x => x.Links).WithOne().HasForeignKey(x => x.ParentId);
        r.HasMany(x => x.Rules).WithOne().HasForeignKey(x => x.ParentId);
        void Child<T>(string table) where T : NetworkChild
        {
            var c = builder.Entity<T>().ToTable(table);
            c.Property(x => x.Id).ValueGeneratedNever();
            c.Property(x => x.Name).UseCollation("NOCASE");
            c.HasIndex(x => new { x.ParentId, x.Name }).IsUnique();
        }
        Child<Subnet>("Subnets");
        Child<Peering>("Peerings");
        Child<SecurityRule>("SecurityRules");
        builder.Entity<Subnet>().HasOne<NetworkResource>().WithMany().HasForeignKey(x => x.NsgId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Peering>().HasOne<NetworkResource>().WithMany().HasForeignKey(x => x.RemoteId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Peering>().HasIndex(x => new { x.ParentId, x.RemoteId }).IsUnique();
        builder.Entity<SecurityRule>().HasIndex(x => new { x.ParentId, x.Direction, x.Priority }).IsUnique();
    }
    public Task<List<NetworkResource>> Load() => db.Set<NetworkResource>().Include(x => x.Group).Include(x => x.Spaces)
        .Include(x => x.Subnets).Include(x => x.Rules).Include(x => x.Links).AsSplitQuery().OrderBy(x => x.Name).ToListAsync();
    public Task<bool> HasOtherDependencies(Guid group) => db.GroupDependencies.AnyAsync(d => d.GroupId == group);
    public void Reset() => db.ChangeTracker.Clear();
    public void Add(NetworkResource resource) => db.Add(resource);
    public void RemoveGroupChildren(IReadOnlyList<NetworkResource> networks)
    {
        // Both the remote VNet and the subnet NSG are restricted principals.
        // Stage every internal edge before either principal, in the same SaveChanges.
        db.RemoveRange(networks.SelectMany(n => n.Links));
        db.RemoveRange(networks.SelectMany(n => n.Subnets));
    }
    public void Remove(NetworkResource resource) => db.Remove(resource);
    public Task View(Guid id) => db.Set<NetworkResource>().Where(x => x.Id == id).ExecuteUpdateAsync(q => q.SetProperty(x => x.ViewedUtc, DateTime.UtcNow));
    public Task<List<ArmDeployment>> History(string scope) => db.Deployments.Include(d => d.Operations)
        .Where(d => d.ScopeId == scope).OrderByDescending(d => d.TimestampUtc).ToListAsync();
    public void Deploy(NetworkResource resource, Guid correlation)
    {
        var name = $"{resource.Provider}-{correlation:N}";
        var deployment = new ArmDeployment
        {
            Id = $"{resource.Group.ArmId}/providers/Microsoft.Resources/deployments/{name}",
            ScopeId = resource.Group.ArmId,
            Name = name,
            CorrelationId = correlation,
            TimestampUtc = DateTime.UtcNow,
            ProvisioningState = "Succeeded"
        };
        deployment.Operations.Add(new() { DeploymentId = deployment.Id, TargetId = resource.ArmId });
        db.Deployments.Add(deployment);
    }
}
