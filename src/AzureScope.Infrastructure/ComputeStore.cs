using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AzureScope.Infrastructure;

public sealed class ComputeStore(AppDbContext db) : IComputeStore
{
    internal static void Configure(ModelBuilder model)
    {
        var c = model.Entity<ComputeResource>().ToTable("ComputeResources");
        c.HasDiscriminator<string>("Kind").HasValue<VirtualMachine>("vm").HasValue<ManagedDisk>("disk")
          .HasValue<Nic>("nic").HasValue<PublicIp>("ip").HasValue<AvailabilitySet>("set").HasValue<StorageAccount>("account");
        var accounts = model.Entity<StorageAccount>();
        var rules = model.Entity<StorageSubnetRule>().ToTable("StorageSubnetRules");
        rules.HasKey(x => new { x.AccountId, x.SubnetId });
        rules.HasIndex(x => x.SubnetId);
        rules.HasOne<StorageAccount>().WithMany(x => x.NetworkRules).HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Cascade);
        rules.HasOne<AzureScope.Core.Networking.Subnet>().WithMany().HasForeignKey(x => x.SubnetId).OnDelete(DeleteBehavior.Cascade);
        accounts.Navigation(x => x.NetworkRules).AutoInclude();
        accounts.HasIndex(x => x.Name).IsUnique().HasFilter("Kind = 'account'");
        accounts.Property(x => x.Settings).HasConversion(
            value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
            value => JsonSerializer.Deserialize<StorageSettings>(value, (JsonSerializerOptions?)null)!);
        c.Property(r => r.Name).UseCollation("NOCASE");
        c.HasIndex("GroupId", "Kind", "Name").IsUnique();
        c.Property(r => r.Version).IsConcurrencyToken();
        c.HasOne(r => r.Group).WithMany().HasForeignKey(r => r.GroupId).OnDelete(DeleteBehavior.Restrict);
        c.HasOne<ComputeResource>().WithMany().HasForeignKey(r => r.ParentId).OnDelete(DeleteBehavior.Restrict);
        c.Property(x => x.Tags).HasConversion(x => JsonSerializer.Serialize(x, (JsonSerializerOptions?)null),
            x => JsonSerializer.Deserialize<List<TagInput>>(x, (JsonSerializerOptions?)null)!,
            new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<TagInput>>(
                (x, y) => x!.SequenceEqual(y!), x => x.Count, x => x.ToList()));
        var nic = model.Entity<Nic>();
        nic.HasOne<Subnet>().WithMany().HasForeignKey(x => x.SubnetId).OnDelete(DeleteBehavior.Restrict);
        nic.HasOne<NetworkResource>().WithMany().HasForeignKey(x => x.NsgId).OnDelete(DeleteBehavior.Restrict);
        nic.HasOne<PublicIp>().WithMany().HasForeignKey(x => x.PublicId).OnDelete(DeleteBehavior.Restrict);
        nic.HasIndex(x => new { x.SubnetId, x.PrivateIp }).IsUnique();
        nic.HasIndex(x => x.PublicId).IsUnique();
        nic.HasIndex(x => x.ParentId).HasFilter("\"Primary\" = 1").IsUnique();
        model.Entity<ManagedDisk>().HasIndex(x => new { x.ParentId, x.Lun }).IsUnique();
        model.Entity<PublicIp>().HasIndex(x => x.Address).IsUnique();
    }
    public Task<List<ComputeResource>> Load() => db.Set<ComputeResource>().Include(x => x.Group).OrderBy(x => x.Name).ToListAsync();
    public void Add(ComputeResource resource) => db.Add(resource);
    public void Delete(ComputeResource resource) => db.Remove(resource);
    public void Deploy(ArmDeployment deployment) => db.Deployments.Add(deployment);
    public Task View(Guid id) => db.Set<ComputeResource>().Where(x => x.Id == id).ExecuteUpdateAsync(q => q.SetProperty(x => x.ViewedUtc, DateTime.UtcNow));
}
