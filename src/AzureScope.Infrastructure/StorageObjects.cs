using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

// Mutations share the caller's SQLite writer transaction with its final authorization check.
public sealed partial class StorageObjects(AppDbContext db, TimeProvider clock, StorageLimits limits)
{
    public const int UploadLimit = 8 * 1024 * 1024;
    internal async Task<long> RemainingCapacity()
    {
        var reserved = await db.Database.SqlQueryRaw<long>("SELECT COALESCE(SUM(Length),0) AS Value FROM StorageVault").SingleAsync();
        return limits.AggregateBytes - reserved - await db.Set<StoragePayload>().SumAsync(p => p.Length);
    }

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
        if (files ? !standard && account.Settings is not { Performance: "Premium", Kind: "FileStorage" } : !(standard || account.Settings.Kind == "BlockBlobStorage"))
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
            RestoreStart = !files && account.Settings.RestoreDays.HasValue ? Now : null,
            Created = Now, Protocol = protocol, Access = access, QuotaBytes = files ? quotaGiB << 30 : 0 };
        collection.RootSquash = SquashMode(collection,null);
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

    public static string? SquashMode(StorageCollection collection, string? requested)
    {
        if (!collection.Files || collection.Protocol != "NFS")
        {
            if (requested != null) throw new InvalidDataException("Root squash applies only to NFS shares.");
            return null;
        }
        return requested switch
        {
            null => collection.RootSquash ?? "NoRootSquash",
            "NoRootSquash" or "RootSquash" or "AllSquash" => requested,
            _ => throw new InvalidDataException("Select a supported NFS root squash setting.")
        };
    }

    public async Task ChangeContainerHold(StorageAccount account, StorageCollection collection, Guid expected, string? tag)
    {
        RequireWriter();
        if (account.Id != collection.AccountId || collection.Version != expected || collection.Files ||
            collection.Expires != null || account.Settings is { ImmutableVersions: true } or { Hns: true } ||
            account.Settings.RestoreDays.HasValue || account.Settings.Kind is not ("StorageV2" or "BlockBlobStorage") ||
            await db.Set<StorageReplicationRule>().AnyAsync(x => x.SourceId == collection.Id || x.DestinationId == collection.Id))
            throw new InvalidDataException("Refresh and choose an eligible active container without replication or restore.");
        if (tag == null ? collection.HoldTag == null : collection.HoldTag != null ||
            tag.Length is < 3 or > 23 || tag.Any(ch => !char.IsAsciiLetterOrDigit(ch)))
            throw new InvalidDataException("This local profile supports one hold tag of 3–23 alphanumeric characters.");
        collection.HoldTag = tag;
        collection.Version = Guid.NewGuid();
    }

    private static void CheckHold(StorageCollection collection)
    {
        if (collection.HoldTag != null)
            throw new InvalidDataException("The container has an active legal hold.");
    }

    public async Task<StorageEntry> Put(StorageAccount account, StorageCollection collection, string path,
        byte[]? bytes, string type, Guid? replace, bool overwrite) =>
        await PutContent(account,collection,path,bytes,type,replace,overwrite,null);

    internal async Task<StorageEntry> PutContent(StorageAccount account, StorageCollection collection, string path,
        byte[]? bytes, string type, Guid? replace, bool overwrite, Guid? retainedPayload)
    {
        RequireWriter();
        if (collection.Protocol == "NFS" || collection.AccountId != account.Id || collection.Expires != null) throw new InvalidDataException("Unavailable collection.");
        var key = StorageNames.Key(path, collection.Files);
        var live = Entries(collection.Id, collection.Id);
        if ((collection.Files || account.Settings.Hns) && key.LastIndexOf('/') is var slash && slash >= 0)
        {
            var parent = key[..slash];
            if (!await live.AnyAsync(e => e.PathKey == parent && e.PayloadId == null))
                throw new InvalidDataException("The directory is unavailable.");
        }
        var current = await live.SingleOrDefaultAsync(e => e.PathKey == key);
        if (current != null) CheckHold(collection);
        if (current == null && replace.HasValue || current != null && (!overwrite || current.Version != replace ||
            current.PayloadId == null || bytes == null || current.Tier == "Archive"))
            throw new InvalidDataException("The name exists or the selected object changed. Refresh before replacing.");
        if (!collection.Files && (!account.Settings.Hns && bytes == null || account.Settings.ImmutableVersions && !account.Settings.Versioning))
            throw new InvalidDataException("This operation requires an eligible versioning configuration and a block blob.");
        if (!collection.Files && account.Settings.Hns && path.Split('/').Length > 61)
            throw new InvalidDataException("Use up to 61 relative segments in the hierarchical namespace.");
        if (bytes?.Length > UploadLimit) throw new InvalidDataException("Upload exceeds the local limit.");
        var length = bytes?.LongLength ?? 0;
        if (collection.Files && await live.SumAsync(e => e.Length) - (current?.Length ?? 0) + length > collection.QuotaBytes)
            throw new InvalidDataException("The file share quota would be exceeded.");
        var retainsOld = !collection.Files && (account.Settings.Versioning || current?.Versioned == true || account.Settings.BlobDays.HasValue);
        var reclaim = 0L;
        if (current?.PayloadId is Guid oldPayload && !retainsOld && !await db.Set<StorageEntry>()
            .AnyAsync(e => e.CollectionId == collection.Id && e.PayloadId == oldPayload && e.Id != current.Id))
        {
            if (!account.Settings.ChangeFeed && !await db.Set<StoragePin>().AnyAsync(x => x.CollectionId == collection.Id && x.PayloadId == oldPayload) &&
                !await db.Set<StorageChange>().AnyAsync(x => x.CollectionId == collection.Id && x.PayloadId == oldPayload && x.Feed) &&
                !await db.Set<StorageReplicaItem>().AnyAsync(r => r.CollectionId == collection.Id && r.PayloadId == oldPayload) &&
                !await PendingPayloadReferences(collection.Id).AnyAsync(j => j.PayloadId == oldPayload))
                reclaim = current.Length;
        }
        if (retainedPayload is Guid reference)
        {
            var retained = await db.Set<StoragePayload>().Where(p => p.CollectionId == collection.Id &&
                p.Id == reference && p.Length == length).Select(p => p.Bytes).SingleOrDefaultAsync();
            if (bytes == null || retained == null || !retained.AsSpan().SequenceEqual(bytes))
                throw new InvalidDataException("The retained destination payload is unavailable.");
        }
        if ((retainedPayload.HasValue ? 0 : length) - reclaim > await RemainingCapacity())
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
        if (retainedPayload.HasValue) current.PayloadId = retainedPayload;
        else if (bytes != null)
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

    private Task Release(Guid collection, Guid payload) => CollectUnreferenced(collection,payload);

    private IQueryable<StorageChange> PendingPayloadReferences(Guid collection)
    {
        var journal = db.Set<StorageChange>().Where(j => j.CollectionId == collection);
        var unresolved = new StoragePolicies(db,clock).UnresolvedDeliveries(journal);
        return journal.Where(j => unresolved.Any(a => a.Sequence == j.Sequence) ||
            db.Set<StorageRestore>().Any(r => r.CollectionId == collection && r.Completed == null && r.Path == j.Path));
    }

    public async Task CollectUnreferenced(Guid collection, Guid? payload = null, IQueryable<StorageChange>? retained = null)
    {
        RequireWriter();
        var candidates = db.Set<StoragePayload>().Where(p => p.CollectionId == collection);
        var pending = PendingPayloadReferences(collection);
        candidates = candidates.Where(p => !pending.Any(j => j.PayloadId == p.Id));
        if (retained != null)
            candidates = candidates.Where(p => !retained.Any(j => j.CollectionId == p.CollectionId && j.PayloadId == p.Id));
        await candidates.Where(p => (!payload.HasValue || p.Id == payload) &&
            !db.Set<StorageEntry>().Any(e => e.CollectionId == collection && e.PayloadId == p.Id) &&
            !db.Set<StoragePin>().Any(x => x.CollectionId == collection && x.PayloadId == p.Id) &&
            !db.Set<StorageReplicaItem>().Any(x => x.CollectionId == collection && x.PayloadId == p.Id) &&
            !db.Set<StorageChange>().Any(x => x.CollectionId == collection && x.PayloadId == p.Id &&
                (x.Feed || x.ViewId == collection && x.Operation != "Properties" && db.Set<StorageReplicationRule>().Any(r => r.SourceId == collection &&
                    r.Cursor < x.Sequence && x.Path.Substring(0,r.Prefix.Length) == r.Prefix)))).ExecuteDeleteAsync();
    }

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
        CheckHold(collection);
        if (entry.CollectionId != collection.Id || entry.ViewId != collection.Id || collection.AccountId != account.Id ||
            entry.Tier == "Archive" || !collection.Files && account.Settings.ImmutableVersions)
            throw new InvalidDataException("Metadata cannot be changed here.");
        if (!collection.Files && entry.PayloadId.HasValue) await Preserve(account, collection, entry);
        entry.Versioned = !collection.Files && account.Settings.Versioning;
        entry.Metadata = metadata;
        entry.Modified = Now;
        entry.Version = Guid.NewGuid();
    }

    public async Task MoveTree(StorageAccount account, StorageCollection collection, StorageEntry entry, string destination)
    {
        RequireWriter();
        if (collection.AccountId != account.Id || collection.Expires != null || entry.CollectionId != collection.Id ||
            entry.ViewId != collection.Id || (collection.Files ? collection.Protocol != "SMB" : !account.Settings.Hns))
            throw new InvalidDataException("Select a live SMB or hierarchical namespace path.");
        var key = StorageNames.Key(destination,collection.Files);
        if (!collection.Files && destination.Split('/').Length > 61)
            throw new InvalidDataException("The destination has too many directory levels.");
        var prefix = entry.PathKey + "/";
        var live = Entries(collection.Id,collection.Id);
        if (key.StartsWith(prefix,StringComparison.Ordinal) || await live.AnyAsync(x => x.PathKey == key && x.Id != entry.Id))
            throw new InvalidDataException("Choose an unused destination outside the source directory.");
        var slash = key.LastIndexOf('/');
        if (slash >= 0 && !await live.AnyAsync(x => x.PayloadId == null && x.PathKey == key.Substring(0,slash)))
            throw new InvalidDataException("Create the parent directory first.");
        var affected = await live.Where(x => x.Id == entry.Id ||
            (entry.PayloadId == null && x.PathKey.Substring(0,prefix.Length) == prefix)).ToListAsync();
        if (affected.All(x => x.Id != entry.Id || x.Version != entry.Version))
            throw new InvalidDataException("The selected path changed.");
        if (!collection.Files && affected.Any(x => x.Tier == "Archive" || x.PendingTier != null))
            throw new InvalidDataException("Finish rehydration before moving the selected hierarchy.");
        var updates = affected.Select(x =>
        {
            var path = destination + x.Path[entry.Path.Length..];
            if (!collection.Files && path.Split('/').Length > 61)
                throw new InvalidDataException("The destination has too many directory levels.");
            return (Entry: x, Path: path, Key: StorageNames.Key(path,collection.Files));
        }).ToArray();
        foreach (var update in updates)
        {
            update.Entry.Path = update.Path;
            update.Entry.PathKey = update.Key;
            update.Entry.Version = Guid.NewGuid();
            update.Entry.Modified = Now;
        }
    }

    public async Task MoveFile(StorageCollection collection, StorageEntry entry, string path)
    {
        RequireWriter();
        if (!collection.Files || entry.PayloadId == null) throw new InvalidDataException("Select a live file.");
        var account = await db.Set<StorageAccount>().SingleOrDefaultAsync(a => a.Id == collection.AccountId)
            ?? throw new InvalidDataException("Refresh the share.");
        await MoveTree(account,collection,entry,path);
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
        CheckHold(collection);
        if (collection.Id != entry.CollectionId || collection.AccountId != account.Id || entry.ViewId != collection.Id ||
            !collection.Files && account.Settings.ImmutableVersions) throw new InvalidDataException("Deletion unavailable.");
        var childPrefix = entry.PathKey + "/";
        if (entry.PayloadId == null && await Entries(collection.Id, collection.Id)
            .AnyAsync(e => e.PathKey.Substring(0,childPrefix.Length) == childPrefix)) throw new InvalidDataException("The directory must be empty.");
        if (!collection.Files && entry.PayloadId.HasValue)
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
        if (current != null) CheckHold(collection);
        if (current?.Version != replace || current != null && (current.PayloadId == null || current.Tier == "Archive"))
            throw new InvalidDataException("The destination exists or changed. Refresh before replacing.");
        if (collection.Files || account.Settings.Hns)
        {
            var slash = key.LastIndexOf('/');
            if (slash >= 0 && !await live.AnyAsync(e => e.PathKey == key.Substring(0,slash) && e.PayloadId == null))
                throw new InvalidDataException("Create the destination directory first.");
            if (!collection.Files && destination.Split('/').Length > 61)
                throw new InvalidDataException("The destination has too many directory levels.");
            if (collection.Files && await live.SumAsync(e => e.Length) - (current?.Length ?? 0) + source.Length > collection.QuotaBytes)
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
        bool legalHold, bool enabled, int days, bool lockPolicy = false)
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
        if (lockPolicy)
        {
            if (legalHold || !enabled || protection.Locked || protection.RetainUntil is not DateTime end || end <= Now)
                throw new InvalidDataException("Select an active unlocked retention period before locking.");
            protection.Locked = true;
        }
        else if (legalHold) protection.LegalHold = enabled;
        else
        {
            if (enabled && days is (< 1 or > 365)) throw new InvalidDataException("Choose 1–365 days for the local unlocked retention policy.");
            DateTime? proposed = enabled ? Now.AddDays(days) : null;
            if (protection.Locked && (proposed == null || proposed <= protection.RetainUntil))
                throw new InvalidDataException("Locked retention can only be extended.");
            protection.RetainUntil = proposed;
        }
        if (!protection.LegalHold && protection.RetainUntil == null) db.Remove(protection);
        entry.Version = Guid.NewGuid();
    }

    public async Task RetireView(StorageAccount account, StorageCollection collection, StorageView view)
    {
        RequireWriter();
        CheckHold(collection);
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
        CheckHold(collection);
        if (view.CollectionId != collection.Id || view.Id == collection.Id) throw new InvalidDataException("Select a historical view.");
        var ids = Entries(collection.Id,view.Id).Select(e => e.Id);
        if (await db.Set<StorageVersionProtection>().AnyAsync(p => ids.Contains(p.EntryId)))
            throw new InvalidDataException("Check protection and expiration before deleting history.");
        var payloads = await Entries(collection.Id, view.Id).Where(e => e.PayloadId != null)
            .Select(e => e.PayloadId!.Value).Distinct().ToListAsync();
        db.Remove(view);
        await db.SaveChangesAsync();
        foreach (var payload in payloads) await Release(collection.Id, payload);
    }
}

public sealed record StorageLimits(long AggregateBytes);
