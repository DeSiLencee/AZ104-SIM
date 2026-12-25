using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

// Mutations share the caller's SQLite writer transaction with its final authorization check.
public sealed class StorageObjects(AppDbContext db, TimeProvider clock, StorageLimits limits)
{
    public const int UploadLimit = 8 * 1024 * 1024;
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private void RequireWriter()
    {
        if (db.Database.CurrentTransaction == null) throw new InvalidOperationException("Storage transaction required.");
    }

    public IQueryable<StorageEntry> Entries(Guid collection, Guid view) =>
        db.Set<StorageEntry>().Where(e => e.CollectionId == collection && e.ViewId == view);

    public async Task<StorageCollection> Create(StorageAccount account, bool files, string name, string access, long quotaGiB, string protocol = "SMB")
    {
        RequireWriter();
        StorageNames.Collection(name);
        var standard = account.Settings is { Performance: "Standard", Kind: "StorageV2" };
        if (files ? !standard && account.Settings is not { Performance: "Premium", Kind: "FileStorage" } : account.Settings.Hns || !(standard || account.Settings.Kind == "BlockBlobStorage"))
            throw new InvalidDataException("This account profile is outside the local data service.");
        if (protocol != "SMB" && !(files && account.Settings.Kind == "FileStorage" && protocol == "NFS"))
            throw new InvalidDataException("The selected protocol is unavailable on this profile.");
        ValidateOptions(account, files, access, quotaGiB);
        if (await db.Set<StorageCollection>().AnyAsync(c => c.AccountId == account.Id && c.Files == files &&
            c.Name == name && c.Expires == null)) throw new InvalidDataException("The name is already in use.");
        var services = db.Set<StorageServiceScope>();
        var service = services.Local.SingleOrDefault(s => s.AccountId == account.Id && s.Files == files) ??
            await services.SingleOrDefaultAsync(s => s.AccountId == account.Id && s.Files == files);
        if (service == null)
        {
            service = new StorageServiceScope { AccountId = account.Id, Files = files };
            db.Add(service);
        }
        var collection = new StorageCollection { ServiceId = service.Id, AccountId = account.Id, Files = files, Name = name,
            Created = Now, Protocol = protocol, Access = access, QuotaBytes = files ? quotaGiB << 30 : 0 };
        db.Add(collection);
        // The collection id identifies its live view. Other views receive independent ids.
        db.Add(new StorageView { CollectionId = collection.Id, Id = collection.Id, Created = Now });
        return collection;
    }

    public static void ValidateOptions(StorageAccount account, bool files, string access, long quotaGiB)
    {
        if (files && account.Settings is { Performance: "Premium", Kind: "FileStorage" })
        {
            if (access != "Premium" || quotaGiB is < 100 or > 102400)
                throw new InvalidDataException("Provision 100–102400 GiB for the local premium v1 profile.");
            return;
        }
        if (files ? access is not ("Transaction optimized" or "Hot" or "Cool") || quotaGiB is < 1 or > 5120 :
            access is not ("Private" or "Blob" or "Container") || access != "Private" && !account.Settings.Anonymous)
            throw new InvalidDataException("Choose supported settings. The local SMB profile supports 1–5120 GiB.");
    }

    public async Task<StorageEntry> Put(StorageAccount account, StorageCollection collection, string path,
        byte[]? bytes, string type, Guid? replace, bool overwrite)
    {
        RequireWriter();
        if (collection.Protocol == "NFS" || collection.AccountId != account.Id || collection.Expires != null) throw new InvalidDataException("Unavailable collection.");
        var key = StorageNames.Key(path, collection.Files);
        var live = Entries(collection.Id, collection.Id);
        if (collection.Files && key.LastIndexOf('/') is var slash && slash >= 0)
        {
            var parent = key[..slash];
            if (!await live.AnyAsync(e => e.PathKey == parent && e.PayloadId == null))
                throw new InvalidDataException("The directory is unavailable.");
        }
        var current = await live.SingleOrDefaultAsync(e => e.PathKey == key);
        if (current == null && replace.HasValue || current != null && (!overwrite || current.Version != replace ||
            current.PayloadId == null || bytes == null || current.Tier == "Archive"))
            throw new InvalidDataException("The name exists or the selected object changed. Refresh before replacing.");
        if (!collection.Files && (bytes == null || account.Settings.ImmutableVersions && !account.Settings.Versioning))
            throw new InvalidDataException("This operation requires an eligible versioning configuration and a block blob.");
        if (bytes?.Length > UploadLimit) throw new InvalidDataException("Upload exceeds the local limit.");
        var length = bytes?.LongLength ?? 0;
        if (collection.Files && await live.SumAsync(e => e.Length) - (current?.Length ?? 0) + length > collection.QuotaBytes)
            throw new InvalidDataException("The file share quota would be exceeded.");
        var retainsOld = !collection.Files && (account.Settings.Versioning || current?.Versioned == true || account.Settings.BlobDays.HasValue);
        var reclaim = 0L;
        if (current?.PayloadId is Guid oldPayload && !retainsOld && !await db.Set<StorageEntry>()
            .AnyAsync(e => e.CollectionId == collection.Id && e.PayloadId == oldPayload && e.Id != current.Id))
            reclaim = current.Length;
        if (await db.Set<StoragePayload>().SumAsync(p => p.Length) - reclaim + length > limits.AggregateBytes)
            throw new InvalidDataException("The local aggregate content limit would be exceeded.");
        if (current != null && !collection.Files)
            await Preserve(account, collection, current);
        if (current != null && !collection.Files)
            await db.Set<StorageIndexTag>().Where(t => t.EntryId == current.Id).ExecuteDeleteAsync();
        var old = current?.PayloadId;
        if (current == null)
        {
            current = new StorageEntry { CollectionId = collection.Id, ViewId = collection.Id, Path = path, PathKey = key, Created = Now };
            db.Add(current);
        }
        if (bytes != null)
        {
            var payload = new StoragePayload { CollectionId = collection.Id, Bytes = bytes, Length = length };
            db.Add(payload);
            current.PayloadId = payload.Id;
        }
        current.Versioned = !collection.Files && account.Settings.Versioning;
        current.Length = length;
        current.Modified = Now;
        current.Version = Guid.NewGuid();
        current.Metadata = "{}";
        current.ContentType = type.Length is > 0 and <= 128 && !type.Any(char.IsControl) ? type : "application/octet-stream";
        await db.SaveChangesAsync();
        if (old.HasValue) await Release(collection.Id, old.Value);
        return current;
    }

    private async Task Release(Guid collection, Guid payload) =>
        await db.Set<StoragePayload>().Where(p => p.CollectionId == collection && p.Id == payload &&
            !db.Set<StorageEntry>().Any(e => e.CollectionId == collection && e.PayloadId == p.Id)).ExecuteDeleteAsync();

    public async Task<byte[]> Download(StorageEntry entry, CancellationToken cancellation)
    {
        if (entry.PayloadId == null || entry.Tier == "Archive" || entry.Expires != null)
            throw new InvalidDataException("Content is unavailable for download.");
        var bytes = await db.Set<StoragePayload>().Where(p => p.CollectionId == entry.CollectionId && p.Id == entry.PayloadId)
            .Select(p => p.Bytes).SingleOrDefaultAsync(cancellation);
        if (bytes == null || bytes.LongLength != entry.Length) throw new InvalidDataException("Stored content is unavailable.");
        return bytes;
    }

    public async Task Metadata(StorageAccount account, StorageCollection collection, StorageEntry entry, string metadata)
    {
        RequireWriter();
        if (entry.CollectionId != collection.Id || entry.ViewId != collection.Id || collection.AccountId != account.Id ||
            entry.Tier == "Archive" || !collection.Files && account.Settings.ImmutableVersions)
            throw new InvalidDataException("Metadata cannot be changed here.");
        if (!collection.Files) await Preserve(account, collection, entry);
        entry.Versioned = !collection.Files && account.Settings.Versioning;
        entry.Metadata = metadata;
        entry.Modified = Now;
        entry.Version = Guid.NewGuid();
    }

    public async Task MoveFile(StorageCollection collection, StorageEntry entry, string path)
    {
        RequireWriter();
        if (!collection.Files || entry.CollectionId != collection.Id || entry.ViewId != collection.Id || entry.PayloadId == null)
            throw new InvalidDataException("Select a live file.");
        var key = StorageNames.Key(path,true);
        var current = Entries(collection.Id, collection.Id);
        if (await current.AnyAsync(e => e.PathKey == key && e.Id != entry.Id))
            throw new InvalidDataException("The destination name is already in use.");
        var slash = key.LastIndexOf('/');
        if (slash >= 0 && !await current.AnyAsync(e => e.PayloadId == null && e.PathKey == key.Substring(0,slash)))
            throw new InvalidDataException("The destination directory is unavailable.");
        entry.Path = path;
        entry.PathKey = key;
        entry.Version = Guid.NewGuid();
        entry.Modified = Now;
    }

    private async Task Preserve(StorageAccount account, StorageCollection collection, StorageEntry current)
    {
        if (account.Settings.Versioning || current.Versioned)
            await Capture(collection, current, "Version");
        else if (account.Settings.BlobDays is int days)
            await Capture(collection, current, "Deleted snapshot", Now.AddDays(days));
    }

    public async Task Capture(StorageCollection collection, StorageEntry? entry, string kind, DateTime? expires = null)
    {
        RequireWriter();
        var view = new StorageView { CollectionId = collection.Id, Kind = kind, Created = kind == "Version" && entry != null ? entry.Modified : Now };
        db.Add(view);
        if (entry == null)
        {
            if (!collection.Files) throw new InvalidDataException("Choose a blob to snapshot.");
            await db.SaveChangesAsync();
            // Keep large directory trees bounded without opening a second read snapshot.
            var live = Entries(collection.Id,collection.Id).AsNoTracking().OrderBy(e => e.PathKey);
            for (var offset = 0; ; offset += 128)
            {
                var batch = await live.Skip(offset).Take(128).ToListAsync();
                var copies = batch.Select(e => e.CopyTo(view.Id)).ToArray();
                db.AddRange(copies);
                await db.SaveChangesAsync();
                foreach (var copy in copies) db.Entry(copy).State = EntityState.Detached;
                if (batch.Count < 128) break;
            }
            return;
        }
        if (entry.CollectionId != collection.Id || entry.ViewId != collection.Id)
            throw new InvalidDataException("Select current content.");
        var historical = entry.CopyTo(view.Id);
        historical.Expires = expires;
        db.Add(historical);
        foreach (var tag in await db.Set<StorageIndexTag>().AsNoTracking().Where(t => t.EntryId == entry.Id).ToListAsync())
            db.Add(new StorageIndexTag { EntryId = historical.Id, Key = tag.Key, Value = tag.Value });
    }

    public async Task Remove(StorageAccount account, StorageCollection collection, StorageEntry entry)
    {
        RequireWriter();
        if (collection.Id != entry.CollectionId || collection.AccountId != account.Id || entry.ViewId != collection.Id ||
            !collection.Files && account.Settings.ImmutableVersions) throw new InvalidDataException("Deletion unavailable.");
        if (entry.PayloadId == null && await Entries(collection.Id, collection.Id)
            .AnyAsync(e => e.PathKey.StartsWith(entry.PathKey + "/"))) throw new InvalidDataException("The directory must be empty.");
        if (!collection.Files)
        {
            if (await (from history in db.Set<StorageEntry>() join view in db.Set<StorageView>()
                on new { history.CollectionId, Id = history.ViewId } equals new { view.CollectionId, view.Id }
                where history.CollectionId == collection.Id && history.PathKey == entry.PathKey && view.Kind == "Blob snapshot"
                select history.Id).AnyAsync()) throw new InvalidDataException("Delete the blob snapshots first.");
            await Preserve(account, collection, entry);
        }
        db.Remove(entry);
        await db.SaveChangesAsync();
        if (entry.PayloadId is Guid payload) await Release(collection.Id, payload);
    }

    public Task Restore(StorageAccount account, StorageCollection collection, StorageEntry history, Guid? replace = null)
    {
        if (history.ViewId == collection.Id || history.Expires <= Now || history.Expires.HasValue && replace.HasValue)
            throw new InvalidDataException("Select an eligible historical object.");
        return Copy(account, collection, history, history.Path, replace);
    }

    public async Task Copy(StorageAccount account, StorageCollection collection, StorageEntry source, string destination, Guid? replace)
    {
        RequireWriter();
        if (collection.AccountId != account.Id || collection.Expires != null || source.CollectionId != collection.Id ||
            source.PayloadId == null || source.Tier == "Archive" || !collection.Files && account.Settings.ImmutableVersions ||
            !await db.Set<StoragePayload>().AnyAsync(p => p.CollectionId == collection.Id && p.Id == source.PayloadId && p.Length == source.Length))
            throw new InvalidDataException("Stored content is unavailable for this operation.");
        var key = StorageNames.Key(destination,collection.Files);
        var live = Entries(collection.Id,collection.Id);
        var current = await live.SingleOrDefaultAsync(e => e.PathKey == key);
        if (current?.Version != replace || current != null && (current.PayloadId == null || current.Tier == "Archive"))
            throw new InvalidDataException("The destination exists or changed. Refresh before replacing.");
        if (collection.Files)
        {
            var slash = key.LastIndexOf('/');
            if (slash >= 0 && !await live.AnyAsync(e => e.PathKey == key.Substring(0,slash) && e.PayloadId == null))
                throw new InvalidDataException("Create the destination directory first.");
            if (await live.SumAsync(e => e.Length) - (current?.Length ?? 0) + source.Length > collection.QuotaBytes)
                throw new InvalidDataException("The file share quota would be exceeded.");
        }
        var previous = current?.PayloadId;
        if (current == null)
        {
            current = source.CopyTo(collection.Id);
            current.ObjectId = Guid.NewGuid();
            current.Path = destination;
            current.PathKey = key;
            current.Created = Now;
            db.Add(current);
        }
        else if (!collection.Files) await Preserve(account,collection,current);
        current.Tier = source.Tier;
        current.ContentType = source.ContentType;
        current.Metadata = source.Metadata;
        current.Length = source.Length;
        current.PayloadId = source.PayloadId;
        current.Versioned = !collection.Files && account.Settings.Versioning;
        current.Modified = Now;
        current.Version = Guid.NewGuid();
        await db.SaveChangesAsync();
        if (previous.HasValue) await Release(collection.Id,previous.Value);
    }

    public async Task ProtectVersion(StorageAccount account, StorageCollection collection, StorageEntry entry,
        bool legalHold, bool enabled, int days)
    {
        RequireWriter();
        if (!account.Settings.ImmutableVersions || !account.Settings.Versioning || collection.AccountId != account.Id ||
            entry.CollectionId != collection.Id || entry.Expires != null ||
            !await db.Set<StorageView>().AnyAsync(v => v.CollectionId == collection.Id && v.Id == entry.ViewId && v.Kind == "Version"))
            throw new InvalidDataException("Select a previous version on an account with version-level immutability support.");
        var protection = await db.Set<StorageVersionProtection>().SingleOrDefaultAsync(p => p.EntryId == entry.Id);
        if (protection == null)
        {
            if (!enabled) throw new InvalidDataException("No version protection is set.");
            protection = new StorageVersionProtection { EntryId = entry.Id };
            db.Add(protection);
        }
        if (legalHold) protection.LegalHold = enabled;
        else
        {
            if (enabled && days is < 1 or > 365) throw new InvalidDataException("Choose 1–365 days for the local unlocked retention policy.");
            protection.RetainUntil = enabled ? Now.AddDays(days) : null;
        }
        if (!protection.LegalHold && protection.RetainUntil == null) db.Remove(protection);
        entry.Version = Guid.NewGuid();
    }

    public async Task RetireView(StorageAccount account, StorageCollection collection, StorageView view)
    {
        RequireWriter();
        if (collection.AccountId != account.Id || view.CollectionId != collection.Id || view.Id == collection.Id)
            throw new InvalidDataException("Select eligible history.");
        var ids = Entries(collection.Id,view.Id).Select(e => e.Id);
        var protections = await db.Set<StorageVersionProtection>().Where(p => ids.Contains(p.EntryId)).ToListAsync();
        if (protections.Any(p => p.LegalHold || p.RetainUntil > Now))
            throw new InvalidDataException("Remove the version protection before deleting this history.");
        db.RemoveRange(protections);
        if (protections.Count > 0) await db.SaveChangesAsync();
        var records = Entries(collection.Id,view.Id);
        if (view.Kind.StartsWith("Deleted",StringComparison.Ordinal))
        {
            if (await records.AnyAsync(e => e.Expires == null || e.Expires > Now))
                throw new InvalidDataException("Retention has not expired.");
        }
        else if (!collection.Files && account.Settings.BlobDays is int days)
        {
            await records.ExecuteUpdateAsync(update => update.SetProperty(e => e.Expires,Now.AddDays(days)));
            view.Kind = "Deleted " + view.Kind.ToLowerInvariant();
            return;
        }
        await DeleteView(collection,view);
    }

    public async Task DeleteView(StorageCollection collection, StorageView view)
    {
        RequireWriter();
        if (view.CollectionId != collection.Id || view.Id == collection.Id) throw new InvalidDataException("Select a historical view.");
        var payloads = await Entries(collection.Id, view.Id).Where(e => e.PayloadId != null)
            .Select(e => e.PayloadId!.Value).Distinct().ToListAsync();
        db.Remove(view);
        await db.SaveChangesAsync();
        foreach (var payload in payloads) await Release(collection.Id, payload);
    }
}

public sealed record StorageLimits(long AggregateBytes);
