using System.Security.Cryptography;
using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed partial class StoragePolicies
{
    public sealed record ProtectedObject(Guid Image, Guid Entry, DateTime Created, string Collection,
        string Path, string View, long Length, bool Files, bool Copied);

    private async Task<byte[]> CheckedPayload(ImageData data, StorageEntry entry)
    {
        if (entry.PayloadId is not Guid id || data.Checksums == null ||
            !data.Checksums.TryGetValue(id,out var hash) || entry.Length > StorageObjects.UploadLimit)
            throw Incomplete();
        var bytes = await db.Set<StoragePayload>().Where(p => p.CollectionId == entry.CollectionId && p.Id == id)
            .Select(p => p.Bytes).SingleOrDefaultAsync();
        bytes ??= await db.Database.SqlQuery<byte[]>($"""
            SELECT Bytes AS Value FROM StorageVault WHERE CollectionId={entry.CollectionId} AND PayloadId={id}
            """).SingleOrDefaultAsync();
        if (bytes == null || bytes.LongLength != entry.Length || Convert.ToHexString(SHA256.HashData(bytes)) != hash)
            throw Incomplete();
        return bytes;
    }

    public async Task<List<ProtectedObject>> Safeguards(Guid account)
    {
        var copied = await db.Set<StorageRecoveryEvent>().Where(x => x.AccountId == account && x.EntryId != null)
            .Select(x => new { x.ImageId,x.EntryId }).ToListAsync();
        var rows = new List<ProtectedObject>();
        var images = await db.Set<StorageImage>().AsNoTracking().Where(x => x.AccountId == account &&
            x.Safeguard && x.Digest != null).OrderByDescending(x => x.Created).ToListAsync();
        foreach (var image in images)
        {
            var data = await ReadImage(image);
            var collections = data.Collections.ToDictionary(c => c.Id);
            var views = data.Views.ToDictionary(v => (v.CollectionId,v.Id));
            foreach (var e in data.Entries.Where(e => e.PayloadId != null))
            {
                var c = collections[e.CollectionId];
                rows.Add(new(image.Id,e.Id,image.Created,c.Name,e.Path,views[(c.Id,e.ViewId)].Kind,e.Length,c.Files,
                    copied.Any(x => x.ImageId == image.Id && x.EntryId == e.Id)));
            }
        }
        return rows;
    }

    // Called only by the simulation operator handler after current session and endpoint checks.
    public async Task CopyProtected(StorageAccount account, Guid imageId, Guid entryId, string destination,
        StorageObjects objects, string caller)
    {
        if (db.Database.CurrentTransaction == null || account.Settings.ImmutableVersions || account.Settings.Hns ||
            account.Settings.Kind != "StorageV2" ||
            !await db.Set<StorageAccount>().AnyAsync(a => a.Id == account.Id && a.Version == account.Version) ||
            await db.Set<StoragePromotion>().AnyAsync(p => p.AccountId == account.Id && p.State == "Pending") ||
            await db.Set<StorageRecoveryEvent>().AnyAsync(x => x.ImageId == imageId && x.EntryId == entryId))
            throw new InvalidDataException("Refresh the safeguard and resolve any pending failover or copy conflict.");
        var image = await db.Set<StorageImage>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == imageId && x.AccountId == account.Id && x.Safeguard) ?? throw Incomplete();
        var data = await ReadImage(image);
        var entry = data.Entries.SingleOrDefault(e => e.Id == entryId && e.PayloadId != null) ?? throw Incomplete();
        var source = data.Collections.Single(c => c.Id == entry.CollectionId);
        if (source.HoldTag != null || entry.Tier == "Archive" || entry.PendingTier != null ||
            await db.Set<StorageCollection>().AnyAsync(c => c.AccountId == account.Id && c.HoldTag != null) ||
            await db.Set<StorageVersionProtection>().AnyAsync(p => db.Set<StorageEntry>().Any(e =>
                e.CollectionId == source.Id && e.Id == p.EntryId)))
            throw Incomplete();
        var bytes = await CheckedPayload(data,entry);
        if (await db.Set<StorageCollection>().AnyAsync(c => c.AccountId == account.Id &&
            c.Files == source.Files && c.Name == destination))
            throw new InvalidDataException("Select a new collection name, including names in retention.");
        var tx = db.Database.CurrentTransaction ?? throw Incomplete();
        await tx.CreateSavepointAsync("ProtectedCopy");
        try
        {
            var target = await objects.Create(account,source.Files,destination,source.Files ? "Transaction optimized" : "Private",1);
            var now = clock.GetUtcNow().UtcDateTime;
            account.Version = Guid.NewGuid();
            await db.SaveChangesAsync();
            var path = source.Files ? entry.Path.Split('/').Last() : entry.Path;
            await objects.Put(account,target,path,bytes,entry.ContentType,null,false);
            db.Add(new StorageRecoveryEvent
            {
                AccountId = account.Id, Correlation = imageId, ImageId = imageId, EntryId = entryId,
                Caller = caller, Action = "Simulator copy", Result = "Copied", Origin = account.Location,
                Region = account.Location, Before = account.Settings.Redundancy, After = account.Settings.Redundancy,
                Requested = now, Recorded = clock.GetUtcNow().UtcDateTime
            });
            await db.SaveChangesAsync();
            await tx.ReleaseSavepointAsync("ProtectedCopy");
        }
        catch
        {
            await tx.RollbackToSavepointAsync("ProtectedCopy",CancellationToken.None);
            db.ChangeTracker.Clear();
            throw;
        }
    }
}
