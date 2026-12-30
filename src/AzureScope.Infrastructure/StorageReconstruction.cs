using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed partial class StoragePolicies
{
    private sealed record RecoveryPlan(ImageData Saved, Guid[] Displaced, Guid[] Missing, string Review);

    private static string Fingerprint(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    public static bool ValidImage(StorageImage image) =>
        image.Digest != null && image.Digest == Fingerprint(image.Manifest);

    private static InvalidDataException Incomplete() =>
        new("The regional image is incomplete or incompatible. Review the primary before synchronizing again.");

    private static ImageData ReadManifest(StorageImage image)
    {
        if (!ValidImage(image)) throw Incomplete();
        ImageData data;
        try
        {
            using var json = JsonDocument.Parse(image.Manifest);
            var root = json.RootElement;
            static JsonElement[] Rows(JsonElement root, string name)
            {
                if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(name,out var rows) ||
                    rows.ValueKind != JsonValueKind.Array) throw Incomplete();
                return rows.EnumerateArray().ToArray();
            }
            static bool Has(JsonElement row, params string[] fields) => row.ValueKind == JsonValueKind.Object &&
                fields.All(f => row.TryGetProperty(f,out _));
            if (Rows(root,"Collections").Any(c => !Has(c,"Id","AccountId","ServiceId","Files","Name","Created",
                    "Version","Protocol","Access","QuotaBytes","Metadata","Expires","HoldTag")) ||
                Rows(root,"Views").Any(v => !Has(v,"Id","CollectionId","Kind","Created")))
                throw Incomplete();
            var raw = Rows(root,"Entries");
            if (raw.Any(e => !Has(e,"Id","CollectionId","ViewId","Path","PathKey","PayloadId","Expires")))
                throw Incomplete();
            data = root.Deserialize<ImageData>() ?? throw Incomplete();
            if (data.Entries == null || data.Entries.Length != raw.Length || data.Entries.Any(e => e is null)) throw Incomplete();
            for (var index = 0; index < raw.Length; index++)
                if (!Has(raw[index],"ObjectId","Version","Created","Modified","Metadata","ContentType","Length","Tier","PendingTier","Versioned"))
                    data.IncompleteEntries.Add(data.Entries[index].Id);
        }
        catch (JsonException) { throw Incomplete(); }
        if (data is not { Collections: not null, Views: not null, Entries: not null, Tags: not null })
            throw Incomplete();
        if (data.Collections.Any(c => c is null) || data.Views.Any(v => v is null) ||
            data.Entries.Any(e => e is null) || data.Tags.Any(t => t is null)) throw Incomplete();
        var collections = data.Collections.Select(c => c.Id).ToHashSet();
        var views = data.Views.Select(v => (v.CollectionId,v.Id)).ToHashSet();
        var entries = data.Entries.Select(e => e.Id).ToHashSet();
        if (collections.Count != data.Collections.Length || views.Count != data.Views.Length ||
            entries.Count != data.Entries.Length ||
            data.Collections.Any(c => c.Id == Guid.Empty || c.ServiceId == Guid.Empty || c.AccountId != image.AccountId || !views.Contains((c.Id,c.Id))) ||
            data.Views.Any(v => !collections.Contains(v.CollectionId)) ||
            data.Entries.Any(e => e.Id == Guid.Empty || string.IsNullOrEmpty(e.Path) || e.PathKey == null || !views.Contains((e.CollectionId,e.ViewId)) || e.Length < 0 ||
                e.PayloadId == null && e.Length != 0 || e.PendingTier != null || e.Tier == "Archive") ||
            data.Tags.Any(t => !entries.Contains(t.EntryId)))
            throw Incomplete();

        var byId = data.Collections.ToDictionary(c => c.Id);
        var paths = data.Entries.ToLookup(e => (e.CollectionId,e.ViewId,e.PathKey));
        foreach (var e in data.Entries)
        {
            var files = byId[e.CollectionId].Files;
            try
            {
                var key = ValidateCopyPath(e.Path,files,data.Hierarchical);
                if (key != e.PathKey || paths[(e.CollectionId,e.ViewId,key)].Count() != 1 ||
                    e.PayloadId == Guid.Empty || e.ObjectId == Guid.Empty || e.Version == Guid.Empty ||
                    string.IsNullOrWhiteSpace(e.Metadata) || string.IsNullOrEmpty(e.ContentType) ||
                    !files && !data.Hierarchical && e.PayloadId == null)
                    data.IncompleteEntries.Add(e.Id);
                StorageNames.ParseMetadata(e.Metadata);
                if ((files || data.Hierarchical) && key.LastIndexOf('/') is var slash && slash >= 0 &&
                    !paths[(e.CollectionId,e.ViewId,key[..slash])].Any(parent => parent.PayloadId == null))
                    data.IncompleteEntries.Add(e.Id);
            }
            catch (InvalidDataException) { data.IncompleteEntries.Add(e.Id); }
        }
        return data;
    }

    private async Task<ImageData> ReadImage(StorageImage image)
    {
        var data = ReadManifest(image);
        if (data.IncompleteEntries.Count != 0) throw Incomplete();
        await ValidatePins(image,data,data.Entries);
        return data;
    }

    private async Task<Dictionary<(Guid,Guid),long>> PinLengths(StorageImage image)
    {
        // Validate ownership and size before streaming checksum checks. A detached generation must have its own image pin.
        var references = await db.Database.SqlQuery<GuidPayload>($"""
            SELECT p.CollectionId,p.PayloadId,COALESCE(b.Length,-1) AS Length FROM StoragePins p
            LEFT JOIN StoragePayloads b ON b.CollectionId=p.CollectionId AND b.Id=p.PayloadId
            JOIN StorageCollections c ON c.Id=p.CollectionId
            WHERE p.ImageId={image.Id} AND c.AccountId={image.AccountId}
            UNION ALL
            SELECT p.CollectionId,p.PayloadId,COALESCE(b.Length,-1) AS Length FROM StorageVaultPins p
            LEFT JOIN StorageVault b ON b.CollectionId=p.CollectionId AND b.PayloadId=p.PayloadId
            WHERE p.ImageId={image.Id} AND NOT EXISTS(SELECT 1 FROM StorageCollections c WHERE c.Id=p.CollectionId)
            """).ToListAsync();
        return references.ToDictionary(p => (p.CollectionId,p.PayloadId),p => p.Length);
    }

    private async Task ValidatePins(StorageImage image, ImageData data, IEnumerable<StorageEntry> selected)
    {
        var lengths = await PinLengths(image);
        foreach (var entry in selected)
        {
            if (entry.PayloadId is not Guid id) continue;
            if (!lengths.TryGetValue((entry.CollectionId,id),out var size))
                throw new InvalidDataException("The image lacks the required payload reference.");
            if (size < 0) throw new InvalidDataException("The physical payload is missing.");
            if (size != entry.Length) throw new InvalidDataException("The retained payload length is invalid.");
        }
        foreach (var entry in selected.Where(e => e.PayloadId.HasValue).DistinctBy(e => (e.CollectionId,e.PayloadId)))
            await CheckedPayload(data,entry);
    }

    public sealed class GuidPayload
    {
        public Guid CollectionId { get; set; }
        public Guid PayloadId { get; set; }
        public long Length { get; set; }
    }

    private async Task<ImageData> ApplyRegionalChanges(StorageReplica replica)
    {
        var account = replica.AccountId;
        var prior = await db.Set<StorageImage>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.AccountId == account && !x.Safeguard);
        if (prior?.Digest == null)
            throw new InvalidDataException("The checkpoint lacks authenticated interval evidence. Rebuild explicitly from the current primary.");
        var old = await ReadImage(prior);
        var active = await db.Set<StorageCollection>().Where(c => c.AccountId == account).Select(c => c.Id).ToListAsync();
        var dirty = await db.Database.SqlQuery<Guid>($"""
            SELECT d.CollectionId AS Value FROM StorageDirty d JOIN StorageCollections c ON c.Id=d.CollectionId
            WHERE c.AccountId={account}
            """).ToListAsync();
        var changes = await db.Set<StorageChange>().Where(x => active.Contains(x.CollectionId) && x.Sequence > replica.Cursor)
            .Select(x => x.CollectionId).Distinct().ToListAsync();
        var known = old.Collections.Select(c => c.Id).ToHashSet();
        var refresh = dirty.Concat(changes).Concat(active.Where(id => !known.Contains(id))).ToHashSet();
        var keep = active.Where(id => !refresh.Contains(id)).ToHashSet();
        var delta = await CaptureImage(account,refresh.ToArray());
        var retained = old.Entries.Where(e => keep.Contains(e.CollectionId)).ToArray();
        var ids = retained.Select(e => e.Id).ToHashSet();
        return new(old.Collections.Where(c => keep.Contains(c.Id)).Concat(delta.Collections).OrderBy(c => c.Id).ToArray(),
            old.Views.Where(v => keep.Contains(v.CollectionId)).Concat(delta.Views).OrderBy(v => v.CollectionId).ThenBy(v => v.Id).ToArray(),
            retained.Concat(delta.Entries).OrderBy(e => e.Id).ToArray(),
            old.Tags.Where(t => ids.Contains(t.EntryId)).Concat(delta.Tags).OrderBy(t => t.EntryId).ThenBy(t => t.Key).ToArray());
    }

    private async Task<RecoveryPlan> PrepareRecovery(StorageAccount account, StorageReplica replica)
    {
        var image = await db.Set<StorageImage>().AsNoTracking()
            .SingleAsync(x => x.AccountId == account.Id && !x.Safeguard);
        var saved = await ReadImage(image);
        if (saved.Hierarchical != account.Settings.Hns) throw Incomplete();
        var primary = await CaptureImage(account.Id);
        var current = primary.Collections.ToDictionary(c => c.Id);
        var historical = saved.Collections.Select(c => c.Id).ToHashSet();
        var services = await db.Set<StorageServiceScope>().Where(s => s.AccountId == account.Id).ToListAsync();
        var missing = historical.Except(current.Keys).ToArray();
        if (await db.Set<StorageCollection>().AnyAsync(c => missing.Contains(c.Id)) ||
            saved.Collections.Where(c => !c.Expires.HasValue).GroupBy(c => (c.Files,c.Name)).Any(g => g.Count() > 1))
            throw Incomplete();
        var usage = saved.Entries.Where(e => e.CollectionId == e.ViewId).ToLookup(e => e.CollectionId);
        foreach (var c in saved.Collections)
        {
            if (c.Expires <= clock.GetUtcNow().UtcDateTime)
                throw new InvalidDataException("The checkpoint includes expired retention state. Purge eligible expired collections and rebuild.");
            if (c.HoldTag != null ||
                !services.Any(s => s.Files == c.Files && s.Id == c.ServiceId) ||
                c.Files && (c.Protocol != "SMB" || usage[c.Id].Sum(e => e.Length) > c.QuotaBytes))
                throw Incomplete();
            StorageObjects.ValidateOptions(account,c.Files,c.Access,c.QuotaBytes >> 30);
            if (current.TryGetValue(c.Id,out var live) &&
                (live.ServiceId != c.ServiceId || live.Files != c.Files || live.Name != c.Name ||
                 live.Created != c.Created || live.Protocol != c.Protocol || live.QuotaBytes != c.QuotaBytes ||
                 live.Access != c.Access || live.RootSquash != c.RootSquash))
                throw new InvalidDataException("Resolve changed collection configuration before promotion.");
        }
        // A restored identifier must never collide with content outside the account.
        var entries = saved.Entries.Select(e => e.Id).ToArray();
        var scope = primary.Collections.Select(c => c.Id).ToArray();
        if (await db.Set<StorageEntry>().AnyAsync(e => entries.Contains(e.Id) && !scope.Contains(e.CollectionId)))
            throw Incomplete();
        var direct = await db.Set<RoleAssignment>().AsNoTracking().Where(a => a.CollectionId.HasValue &&
            scope.Contains(a.CollectionId.Value)).OrderBy(a => a.Id).Select(a => new { a.Id,a.RoleId,a.PrincipalId,a.CollectionId }).ToArrayAsync();
        var interval = await Availability(account.Id,replica.Cursor);
        // Promotion restores an authenticated image. Bind evidence loss to the review even if
        // primary content is unchanged. Pending promotion itself changes dependency counts.
        var review = Fingerprint(JsonSerializer.Serialize(new {
            image.Id,image.Digest,replica.Cursor,primary,direct,interval.Start,interval.Boundary,
            interval.State,interval.Recorded,interval.Retired,interval.Missing
        }));
        return new(saved,current.Keys.Except(historical).ToArray(),missing,review);
    }

    private async Task<Guid> PromoteImage(StorageAccount account, StorageReplica replica, RecoveryPlan plan)
    {
        var data = plan.Saved;
        var safeguard = await SaveImage(account.Id,true);
        // Delete through SQLite so PreserveImage runs before any tracked child cascade.
        foreach (var tracked in db.ChangeTracker.Entries().Where(x =>
            x.Entity is StorageCollection or StoragePayload or StorageView or StorageEntry or StorageIndexTag
                or StoragePin or StorageReplicaItem or StorageChange or RoleAssignment).ToArray())
            tracked.State = EntityState.Detached;
        var displaced = plan.Displaced;
        if (await db.Set<StorageCollection>().Where(c => c.AccountId == account.Id && displaced.Contains(c.Id))
            .ExecuteDeleteAsync() != displaced.Length)
            throw new InvalidDataException("The primary generations changed during promotion.");
        var live = await db.Set<StorageCollection>().Where(c => c.AccountId == account.Id).ToDictionaryAsync(c => c.Id);
        // Release unique live names before reviving a previously deleted generation.
        foreach (var c in data.Collections.Where(c => c.Expires.HasValue && live.ContainsKey(c.Id)))
            live[c.Id].Expires = c.Expires;
        await db.SaveChangesAsync();
        foreach (var saved in data.Collections)
        {
            if (!live.TryGetValue(saved.Id,out var target))
            {
                target = saved;
                db.Add(target);
            }
            else
            {
                if (target.Expires.HasValue || saved.Expires.HasValue)
                    await db.Set<RoleAssignment>().Where(a => a.CollectionId == saved.Id).ExecuteDeleteAsync();
                target.Metadata = saved.Metadata;
                target.Expires = saved.Expires;
            }
            target.RestoreStart = null;
            target.Version = Guid.NewGuid();
        }
        await db.SaveChangesAsync();
        foreach (var id in plan.Missing)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO StoragePayloads(CollectionId,Id,Bytes,Length)
                SELECT CollectionId,PayloadId,Bytes,Length FROM StorageVault WHERE CollectionId={id}
                """);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO StoragePins(ImageId,CollectionId,PayloadId)
                SELECT ImageId,CollectionId,PayloadId FROM StorageVaultPins WHERE CollectionId={id}
                """);
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM StorageVaultPins WHERE CollectionId={id}");
        }
        var ids = data.Collections.Select(c => c.Id).ToArray();
        await db.Set<StorageView>().Where(v => ids.Contains(v.CollectionId)).ExecuteDeleteAsync();
        foreach (var entry in data.Entries)
            entry.Version = Guid.NewGuid();
        db.AddRange(data.Views);
        db.AddRange(data.Entries);
        db.AddRange(data.Tags);
        await db.SaveChangesAsync();
        await db.Set<StorageChange>().Where(x => ids.Contains(x.CollectionId) && x.Sequence > replica.Cursor)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Feed,false).SetProperty(x => x.Operation,"Properties"));
        // Verify the durable evidence while rollback is still possible and before dropping the replica.
        await ReadImage(safeguard);
        var restored = await CaptureImage(account.Id);
        if (restored.Collections.Length != data.Collections.Length || restored.Views.Length != data.Views.Length ||
            restored.Entries.Length != data.Entries.Length || restored.Tags.Length != data.Tags.Length)
            throw Incomplete();
        return safeguard.Id;
    }
}
