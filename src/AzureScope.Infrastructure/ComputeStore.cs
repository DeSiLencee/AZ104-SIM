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
        c.Property(r => r.ResourceFamily).HasColumnName("Kind");
        c.HasDiscriminator<string>("ResourceKind").HasValue<VirtualMachine>("vm").HasValue<ManagedDisk>("disk")
          .HasValue<Nic>("nic").HasValue<PublicIp>("ip").HasValue<AvailabilitySet>("set").HasValue<StorageAccount>("account")
          .HasValue<VmScaleSet>("scale").HasValue<DiskSnapshot>("snapshot").HasValue<Hosting>("hosting");
        var hosting = model.Entity<Hosting>();
        hosting.Property(x => x.Configuration).HasColumnName("HostingJson").HasConversion(
            value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
            value => JsonSerializer.Deserialize<HostingState>(value, (JsonSerializerOptions?)null)!);
        hosting.HasOne<Subnet>().WithMany().HasForeignKey(x => x.HostingSubnet).OnDelete(DeleteBehavior.Restrict);
        hosting.HasOne<ComputeResource>().WithMany().HasForeignKey(x => x.RegistryId).OnDelete(DeleteBehavior.Restrict);
        hosting.HasOne<ComputeResource>().WithMany().HasForeignKey(x => x.DestinationId).OnDelete(DeleteBehavior.Restrict);
        var sets = model.Entity<VmScaleSet>();
        sets.Property(x => x.Profile).HasConversion(
            value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
            value => JsonSerializer.Deserialize<ScaleProfile>(value, (JsonSerializerOptions?)null)!);
        sets.HasOne<Subnet>().WithMany().HasForeignKey(x => x.ModelSubnetId).OnDelete(DeleteBehavior.Restrict);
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
        c.HasIndex(r => new { r.GroupId,r.ResourceFamily,r.Name }).IsUnique();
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
    public async Task<Dictionary<Guid,string>> Balancers() =>
        (await NetworkPracticeStore.Read(db)).Where(r => r.Kind is "PublicFront" or "InternalFront")
            .ToDictionary(r => r.Id,r => r.Name + " · " + r.Kind);

    public async Task<bool> MatchesBalancer(Guid id,Guid network) =>
        (await NetworkPracticeStore.Read(db)).Any(row => row.Id == id && row.NetworkId == network &&
            row.Kind is "PublicFront" or "InternalFront");

    public async Task<bool> HasPracticeLinks(Guid[] assets) =>
        await db.Set<RoleAssignment>().AnyAsync(r => assets.Contains(r.ComputeId ?? Guid.Empty)) ||
        (await NetworkPracticeStore.Read(db)).Any(r => r.Asset is Guid id && assets.Contains(id));

    public async Task<bool> HasMoveDependencies(Guid[] assets,Guid[] networks,Guid[] subnets) =>
        await db.Set<RoleAssignment>().AnyAsync(a => assets.Contains(a.ComputeId ?? Guid.Empty) ||
            networks.Contains(a.NetworkId ?? Guid.Empty)) ||
        await db.Set<StorageSubnetRule>().AnyAsync(r => subnets.Contains(r.SubnetId)) ||
        await db.Set<Hosting>().AnyAsync(h => subnets.Contains(h.HostingSubnet ?? Guid.Empty)) ||
        (await NetworkPracticeStore.Read(db)).Any(r => networks.Contains(r.NetworkId) ||
            networks.Contains(r.PolicyId ?? Guid.Empty) || assets.Contains(r.Asset ?? Guid.Empty) ||
            subnets.Contains(r.SubnetId ?? Guid.Empty));

    public async Task<bool> HasPublicRecords(Guid subscription, string domain, string target, string token)
    {
        var rows = await NetworkPracticeStore.Read(db);
        var networks = await db.Set<NetworkResource>().Where(x => x.Group.SubscriptionId == subscription)
            .Select(x => x.Id).ToListAsync();
        var label = domain.Split('.')[0];
        foreach (var zone in rows.Where(x => x.Kind == "PublicZone" && x.Name == "example.test" && networks.Contains(x.NetworkId)))
        {
            var records = rows.Where(x => x.Owner == zone.Id && x.Kind == "Record");
            bool Matches(string key, string expected) => records.Any(x => x.Name == key &&
                JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(x.Settings)?["Value"].GetString() == expected);
            if (Matches(label + "/CNAME", target.ToLowerInvariant()) && Matches("asuid." + label + "/TXT", token))
                return true;
        }
        return false;
    }

    public Task<List<ComputeResource>> Load() => db.Set<ComputeResource>().Include(x => x.Group).OrderBy(x => x.Name).ToListAsync();
    public void Add(ComputeResource resource) => db.Add(resource);
    public void Delete(ComputeResource resource) => db.Remove(resource);
    public void Deploy(ArmDeployment deployment) => db.Deployments.Add(deployment);
    public Task View(Guid id) => db.Set<ComputeResource>().Where(x => x.Id == id).ExecuteUpdateAsync(q => q.SetProperty(x => x.ViewedUtc, DateTime.UtcNow));
}
