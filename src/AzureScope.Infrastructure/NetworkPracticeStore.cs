using System.Text.Json;
using AzureScope.Core.Networking;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed class PracticeRow
{
    public Guid Id { get; set; }
    public Guid NetworkId { get; set; }
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid? Owner { get; set; }
    public Guid? SubnetId { get; set; }
    public Guid? Asset { get; set; }
    public Guid? PolicyId { get; set; }
    public Guid? SourceGroup { get; set; }
    public Guid? TargetGroup { get; set; }
    public string Settings { get; set; } = "";
    public T Read<T>() where T:class => JsonSerializer.Deserialize<T>(Settings) ?? throw new NetworkError("Refresh the configuration.");
}

public static class NetworkPracticeStore
{
    public static Task<List<PracticeRow>> Read(AppDbContext db) =>
        db.Database.SqlQueryRaw<PracticeRow>("SELECT * FROM NetworkPractice ORDER BY Kind,Name").ToListAsync();

    public static async Task Save(AppDbContext db,PracticeRow row,bool remove)
    {
        if (db.Database.CurrentTransaction == null) throw new NetworkError("A writer transaction is required.");
        // This simulator extension writes through SQL rather than EF change tracking.
        var networkIds = new HashSet<Guid> { row.NetworkId };
        if (row.PolicyId is Guid policy) networkIds.Add(policy);
        if (row.Owner is Guid owner)
        {
            var container = (await Read(db)).SingleOrDefault(r => r.Id == owner);
            if (container != null) networkIds.Add(container.NetworkId);
        }
        var parents = await db.Set<AzureScope.Core.Networking.NetworkResource>().AsNoTracking()
            .Include(x => x.Group).Where(x => networkIds.Contains(x.Id)).ToListAsync();
        foreach (var parent in parents)
        {
            var sub = await db.Subscriptions.AsNoTracking().SingleAsync(s => s.Id == parent.Group.SubscriptionId);
            var document = await db.Set<AzureScope.Core.Management.GovernanceDocument>()
                .AsNoTracking().SingleOrDefaultAsync(d => d.Id == sub.TenantId);
            document?.Read().Guard(new(parent.Id,sub.Id,parent.GroupId,parent.Name,
                parent.Type,parent.Location,parent.Tags),sub.TenantId,remove);
        }
        // A disassociation updates the linked resource. It does not delete it.
        if (row.Asset is Guid asset && row.Kind is "Member" or "PublicFront" or "Bastion" or "Endpoint" or "Backend")
        {
            var linked = await db.Set<AzureScope.Core.Compute.ComputeResource>().AsNoTracking()
                .Include(x => x.Group).SingleOrDefaultAsync(x => x.Id == asset);
            if (linked != null)
            {
                var sub = await db.Subscriptions.AsNoTracking().SingleAsync(s => s.Id == linked.Group.SubscriptionId);
                var document = await db.Set<AzureScope.Core.Management.GovernanceDocument>()
                    .AsNoTracking().SingleOrDefaultAsync(d => d.Id == sub.TenantId);
                document?.Read().Guard(new(linked.Id,sub.Id,linked.GroupId,linked.Name,
                    linked.Type,linked.Location,linked.Tags),sub.TenantId,false);
            }
        }
        if (remove)
        {
            if (await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM NetworkPractice WHERE Id={row.Id} AND NetworkId={row.NetworkId}") != 1)
                throw new NetworkError("Refresh the resource.");
            return;
        }
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO NetworkPractice(Id,NetworkId,Kind,Name,Owner,SubnetId,Asset,PolicyId,SourceGroup,TargetGroup,Settings)
            VALUES({row.Id},{row.NetworkId},{row.Kind},{row.Name},{row.Owner},{row.SubnetId},{row.Asset},{row.PolicyId},{row.SourceGroup},{row.TargetGroup},{row.Settings})
            ON CONFLICT(Id) DO UPDATE SET Name=excluded.Name,Settings=excluded.Settings,
                SourceGroup=excluded.SourceGroup,TargetGroup=excluded.TargetGroup
            WHERE NetworkPractice.NetworkId=excluded.NetworkId AND NetworkPractice.Kind=excluded.Kind
            """);
    }
}
