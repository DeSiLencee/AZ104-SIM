using System.Security.Cryptography;
using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed partial class StoragePolicies
{
    public sealed record ProtectedObject(Guid Image, Guid Entry, DateTime Created, string Collection,
        string Path, string View, long Length, bool Files, bool Copied, bool Directory);

    private async Task<byte[]> CheckedPayload(ImageData data, StorageEntry entry)
    {
        if (entry.PayloadId is not Guid id || data.Checksums == null ||
            !data.Checksums.TryGetValue(id,out var hash) || entry.Length > StorageObjects.UploadLimit)
            throw new InvalidDataException("Missing checksum or unsupported payload length.");
        var bytes = await db.Set<StoragePayload>().Where(p => p.CollectionId == entry.CollectionId && p.Id == id)
            .Select(p => p.Bytes).SingleOrDefaultAsync();
        bytes ??= await db.Database.SqlQuery<byte[]>($"""
            SELECT Bytes AS Value FROM StorageVault WHERE CollectionId={entry.CollectionId} AND PayloadId={id}
            """).SingleOrDefaultAsync();
        if (bytes == null) throw new InvalidDataException("The physical payload is missing.");
        if (bytes.LongLength != entry.Length) throw new InvalidDataException("The retained payload length is invalid.");
        if (Convert.ToHexString(SHA256.HashData(bytes)) != hash)
            throw new InvalidDataException("The retained payload checksum is invalid.");
        return bytes;
    }

    private async Task<Guid> OriginalPromotion(Guid account, Guid image)
    {
        var operations = await db.Set<StorageRecoveryEvent>().Where(e => e.AccountId == account &&
            e.ImageId == image && e.Result == "Completed" && e.Action == "unplanned")
            .Select(e => e.Correlation).Take(2).ToListAsync();
        if (operations.Count != 1 || operations[0] == Guid.Empty)
            throw new InvalidDataException("A unique completed unplanned failover is required. The safeguard is retained.");
        return operations[0];
    }

    public async Task<List<ProtectedObject>> Safeguards(Guid account, List<string>? exclusions = null)
    {
        var copied = await db.Set<StorageRecoveryEvent>().Where(x => x.AccountId == account && x.EntryId != null)
            .Select(x => new { x.ImageId,x.EntryId }).ToListAsync();
        var rows = new List<ProtectedObject>();
        var images = await db.Set<StorageImage>().AsNoTracking().Where(x => x.AccountId == account &&
            x.Safeguard).OrderByDescending(x => x.Created).ToListAsync();
        foreach (var image in images)
        {
            if (image.Digest == null)
            {
                exclusions?.Add("Legacy safeguard retained. The original digest is unavailable, so the generation, paths, metadata and payload checksums cannot be authenticated.");
                continue;
            }
            ImageData data;
            try
            {
                await OriginalPromotion(account,image.Id);
                data = ReadManifest(image);
            }
            catch (InvalidDataException error)
            {
                exclusions?.Add(error.Message);
                continue;
            }
            var pins = await PinLengths(image);
            var collections = data.Collections.ToDictionary(c => c.Id);
            var views = data.Views.ToDictionary(v => (v.CollectionId,v.Id));
            foreach (var e in data.Entries.Where(e => e.PayloadId != null ||
                (collections[e.CollectionId].Files || data.Hierarchical) && e.ViewId == e.CollectionId && e.Expires == null))
            {
                if (data.IncompleteEntries.Contains(e.Id))
                {
                    exclusions?.Add("A retained entry lacks original identity or metadata evidence.");
                    continue;
                }
                if (e.PayloadId is Guid id)
                {
                    try
                    {
                        if (!pins.TryGetValue((e.CollectionId,id),out var length) || length != e.Length)
                            throw Incomplete();
                        await CheckedPayload(data,e);
                    }
                    catch (InvalidDataException)
                    {
                        exclusions?.Add("A retained entry has missing ownership or checksum evidence and cannot be copied.");
                        continue;
                    }
                }
                var c = collections[e.CollectionId];
                rows.Add(new(image.Id,e.Id,image.Created,c.Name,e.Path,views[(c.Id,e.ViewId)].Kind,e.Length,c.Files,
                    copied.Any(x => x.ImageId == image.Id && x.EntryId == e.Id),e.PayloadId == null));
            }
        }
        return rows;
    }

    public sealed record TreeReview(Guid Image, Guid Operation, Guid Entry, Guid Account, string Share,
        string Root, int Directories, int Files, long Bytes, string Token, Guid SourceGeneration,
        Guid? DestinationGeneration, long QuotaGiB, long AvailableBytes, string Parent, string Leaf, long PhysicalBytes, Guid? RetryOf, bool ShareQuota, string SourcePath);

    public sealed record TreeDestination(Guid? Collection = null, long QuotaGiB = 1, string Parent = "", string? Leaf = null);

    private sealed record TreePlan(TreeReview Review, ImageData Data, StorageEntry[] Items, StorageCollection? Target);

    private async Task<(StorageCollection? Target, long Quota, long Used, Guid? ParentRevision)> ResolveDestination(
        StorageAccount account, string name, bool files, TreeDestination destination, StorageObjects objects)
    {
        StorageCollection? target = null;
        long used = 0;
        Guid? parentRevision = null;
        long quota;
        var parent = destination.Parent;
        if (destination.Collection is Guid generation)
        {
            target = await db.Set<StorageCollection>().AsNoTracking().SingleOrDefaultAsync(c => c.AccountId == account.Id &&
                c.Id == generation && c.Files == files && (!files || c.Protocol == "SMB") && c.Expires == null)
                ?? throw new InvalidDataException("The selected destination collection is unavailable.");

            quota = files ? target.QuotaBytes : long.MaxValue;
            var live = objects.Entries(target.Id,target.Id);
            used = files ? await live.SumAsync(e => e.Length) : 0;
            if ((files || account.Settings.Hns) && parent.Length != 0)
            {
                var parentKey = StorageNames.Key(parent,files);
                parentRevision = await live.Where(e => e.PathKey == parentKey && e.PayloadId == null && e.Expires == null)
                    .Select(e => (Guid?)e.Version).SingleOrDefaultAsync();
                if (parentRevision == null)
                    throw new InvalidDataException("Select an existing destination directory.");
            }
        }
        else
        {
            StorageNames.Collection(name);
            StorageObjects.ValidateOptions(account,files,files ? "Hot" : "Private",destination.QuotaGiB);
            quota = files ? destination.QuotaGiB << 30 : long.MaxValue;
            if ((files || account.Settings.Hns) && parent.Length != 0 || await db.Set<StorageCollection>().AnyAsync(c =>
                c.AccountId == account.Id && c.Files == files && c.Name == name))
                throw new InvalidDataException("Choose an unused collection name and its root directory.");
        }
        return (target,quota,used,parentRevision);
    }

    private static string ValidateCopyPath(string path, bool files, bool hierarchical)
    {
        if (!files && hierarchical && path.Split('/').Length > 61)
            throw new InvalidDataException("Use up to 61 relative segments in the hierarchical namespace.");
        return StorageNames.Key(path,files);
    }

    private async Task<TreePlan> PlanTree(StorageAccount account, Guid imageId, Guid entryId, string name,
        StorageObjects objects, string caller, TreeDestination destination, string session)
    {
        if (db.Database.CurrentTransaction == null || db.Entry(account).State != EntityState.Unchanged ||
            account.Settings.ImmutableVersions || account.Settings.Nfs || account.Settings is not { Kind: "StorageV2", Performance: "Standard" } ||
            !await db.Set<StorageAccount>().AnyAsync(a => a.Id == account.Id && a.Version == account.Version) ||
            await db.Set<StoragePromotion>().AnyAsync(p => p.AccountId == account.Id && p.State == "Pending") ||
            await db.Set<StorageRecoveryEvent>().AnyAsync(x => x.AccountId == account.Id && x.ImageId == imageId && x.EntryId == entryId))
            throw new InvalidDataException("Refresh the account and resolve any pending promotion or previous copy.");
        var image = await db.Set<StorageImage>().AsNoTracking().SingleOrDefaultAsync(i =>
            i.AccountId == account.Id && i.Id == imageId && i.Safeguard) ?? throw Incomplete();
        var operation = await OriginalPromotion(account.Id,imageId);
        var data = ReadManifest(image);
        var root = data.Entries.SingleOrDefault(e => e.Id == entryId && e.PayloadId == null &&
            e.ViewId == e.CollectionId && e.Expires == null) ?? throw Incomplete();
        var source = data.Collections.Single(c => c.Id == root.CollectionId);
        if (data.Hierarchical != account.Settings.Hns || !source.Files && !data.Hierarchical || source.Files && source.Protocol != "SMB" || source.Expires != null || source.HoldTag != null ||
            await db.Set<StorageCollection>().AnyAsync(c => c.AccountId == account.Id && c.HoldTag != null) ||
            await db.Set<StorageVersionProtection>().AnyAsync(p => db.Set<StorageEntry>().Any(e =>
                e.CollectionId == source.Id && e.Id == p.EntryId)))
            throw new InvalidDataException("Select an active directory tree without protected content.");
        var (target,quota,used,parentRevision) = await ResolveDestination(account,name,source.Files,destination,objects);
        name = target?.Name ?? name;
        var parent = destination.Parent;
        var prefix = StorageNames.Key(root.Path,source.Files) + "/";
        var items = data.Entries.Where(e => e.CollectionId == source.Id && e.ViewId == source.Id &&
            e.Expires == null && (e.Id == root.Id || e.PathKey.StartsWith(prefix,StringComparison.Ordinal) ||
                e.Path.StartsWith(root.Path + "/",source.Files ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)))
            .OrderBy(e => e.Path.Count(ch => ch == '/')).ThenBy(e => e.PathKey,StringComparer.Ordinal).ToArray();
        if (items.Any(e => data.IncompleteEntries.Contains(e.Id))) throw Incomplete();
        await ValidatePins(image,data,items);
        var directories = new HashSet<string>(StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            var key = StorageNames.Key(item.Path,source.Files);
            var slash = key.LastIndexOf('/');
            if (item.PathKey != key || !names.Add(key) || item.Id != root.Id &&
                (slash < 0 || !directories.Contains(key[..slash])))
                throw new InvalidDataException("The retained tree has conflicting paths or missing parents.");
            if (item.PayloadId == null) directories.Add(key);
        }
        var size = items.Sum(e => e.Length);
        if (size > quota - used)
            throw new InvalidDataException("The destination share has insufficient logical capacity.");
        var physical = target?.Id == source.Id ? 0 : items.Where(e => e.PayloadId.HasValue)
            .DistinctBy(e => e.PayloadId).Sum(e => e.Length);
        if (physical > await objects.RemainingCapacity())
            throw new InvalidDataException("The simulator has insufficient physical storage.");
        var leaf = destination.Leaf ?? root.Path.Split('/').Last();
        if (leaf.Contains('/')) throw new InvalidDataException("Enter a single destination directory name.");
        var path = parent.Length == 0 ? leaf : parent + "/" + leaf;
        foreach (var item in items)
            ValidateCopyPath(path + item.Path[root.Path.Length..],source.Files,data.Hierarchical);
        var rootKey = StorageNames.Key(path,source.Files);
        if (target != null && await objects.Entries(target.Id,target.Id).AnyAsync(e =>
            e.PathKey == rootKey || e.PathKey.Substring(0,rootKey.Length + 1) == rootKey + "/"))
            throw new InvalidDataException("The destination directory conflicts with existing content.");
        var previous = await LastCopyAttempt(account.Id,imageId,entryId,caller,"Simulator directory");
        var token = Fingerprint(System.Text.Json.JsonSerializer.Serialize(new {
            account.Id,account.Version,imageId,image.Digest,entryId,operation,name,caller,session,previous,
            generation = target?.Id, revision = target?.Version, quota, used, parentRevision, path
        }));
        return new(new(imageId,operation,entryId,account.Id,name,path,directories.Count,
            items.Length - directories.Count,size,token,source.Id,target?.Id,quota >> 30,quota-used,parent,leaf,physical,previous,source.Files,root.Path),data,items,target);
    }

    public async Task<TreeReview> PreviewTree(StorageAccount account, Guid image, Guid entry, string name,
        StorageObjects objects, string caller, TreeDestination? destination = null, string session = "") =>
        (await PlanTree(account,image,entry,name,objects,caller,destination ?? new(),session)).Review;

    private async Task<(Guid Generation, Guid Operation)> AttributeCopy(Guid account, Guid image, Guid entry)
    {
        var saved = await db.Set<StorageImage>().AsNoTracking().SingleOrDefaultAsync(i =>
            i.AccountId == account && i.Id == image && i.Safeguard) ?? throw Incomplete();
        var source = ReadManifest(saved).Entries.SingleOrDefault(e => e.Id == entry) ?? throw Incomplete();
        return (source.CollectionId,await OriginalPromotion(account,image));
    }

    private async Task<Guid?> LastCopyAttempt(Guid account, Guid image, Guid entry, string caller, string action)
    {
        var failures = db.Set<StorageRecoveryEvent>().AsNoTracking().Where(e => e.AccountId == account &&
            e.ImageId == image && e.SourceEntry == entry && e.EntryId == null && e.Caller == caller && e.Action == action);
        return await failures.Where(e => !db.Set<StorageRecoveryEvent>().Any(next => next.RetryOf == e.Id))
            .OrderByDescending(e => e.Recorded).ThenByDescending(e => e.Id).Select(e => (Guid?)e.Id).FirstOrDefaultAsync();
    }

    public async Task RecordRejectedReview(StorageAccount account, Guid image, Guid entry, string caller, bool directory)
    {
        if (db.Database.CurrentTransaction == null || db.Entry(account).State != EntityState.Unchanged)
            throw Incomplete();
        (Guid Generation, Guid Operation) source;
        try { source = await AttributeCopy(account.Id,image,entry); }
        catch (InvalidDataException) { return; }
        var action = directory ? "Simulator directory" : "Simulator copy";
        var now = clock.GetUtcNow().UtcDateTime;
        db.Add(new StorageRecoveryEvent
        {
            AccountId = account.Id, ImageId = image, SourceEntry = entry, SourceGeneration = source.Generation,
            Correlation = source.Operation, Caller = caller, Action = action, Result = "Rejected · destination review",
            RetryOf = await LastCopyAttempt(account.Id,image,entry,caller,action),
            Origin = account.Location, Region = account.Location, Before = account.Settings.Redundancy,
            After = account.Settings.Redundancy, Requested = now, Recorded = now
        });
        await db.SaveChangesAsync();
    }

    // The caller owns the writer transaction and rechecks the session before committing the outcome.
    public async Task<StorageRecoveryEvent> CopyTree(StorageAccount account, Guid image, Guid entry, string name,
        StorageObjects objects, string caller, string token, TreeDestination? destination = null, string session = "")
    {
        var tx = db.Database.CurrentTransaction ?? throw Incomplete();
        var attempt = new StorageRecoveryEvent
        {
            AccountId = account.Id, ImageId = image, SourceEntry = entry, Caller = caller,
            Action = "Simulator directory", Origin = account.Location, Region = account.Location,
            Before = account.Settings.Redundancy, After = account.Settings.Redundancy,
            Requested = clock.GetUtcNow().UtcDateTime, Correlation = Guid.NewGuid()
        };
        (attempt.SourceGeneration,attempt.Correlation) = await AttributeCopy(account.Id,image,entry);
        attempt.RetryOf = await LastCopyAttempt(account.Id,image,entry,caller,"Simulator directory");
        await tx.CreateSavepointAsync("DirectoryCopy");
        var writing = false;
        try
        {
            var plan = await PlanTree(account,image,entry,name,objects,caller,destination ?? new(),session);
            attempt.Correlation = plan.Review.Operation;
            attempt.SourceGeneration = plan.Review.SourceGeneration;
            attempt.CopyPath = plan.Review.Share + "/" + plan.Review.Root;
            if (token != plan.Review.Token) throw new InvalidDataException("Refresh the directory review.");
            writing = true;
            var target = plan.Target ?? await objects.Create(account,plan.Review.ShareQuota,name,plan.Review.ShareQuota ? "Hot" : "Private",plan.Review.QuotaGiB);
            account.Version = Guid.NewGuid();
            await db.SaveChangesAsync();
            var start = plan.Items[0].Path.Length;
            var copiedPayloads = new Dictionary<Guid,Guid>();
            foreach (var item in plan.Items)
            {
                var bytes = item.PayloadId == null ? null : await CheckedPayload(plan.Data,item);
                Guid? reuse = null;
                if (item.PayloadId is Guid sourcePayload)
                {
                    if (target.Id == item.CollectionId) reuse = sourcePayload;
                    else if (copiedPayloads.TryGetValue(sourcePayload,out var previous)) reuse = previous;
                }
                var saved = await objects.PutContent(account,target,plan.Review.Root + item.Path[start..],bytes,item.ContentType,null,false,reuse);
                saved.Metadata = item.Metadata;
                await db.SaveChangesAsync();
                if (reuse == null && item.PayloadId is Guid original && saved.PayloadId is Guid payload)
                {
                    copiedPayloads[original] = payload;
                    var tracked = db.ChangeTracker.Entries<StoragePayload>().Single(p => p.Entity.CollectionId == target.Id && p.Entity.Id == payload);
                    tracked.State = EntityState.Detached;
                }
            }
            attempt.CopyTarget = target.Id;
            attempt.EntryId = entry;
            attempt.Result = "Copied";
            attempt.Recorded = clock.GetUtcNow().UtcDateTime;
            db.Add(attempt);
            await db.SaveChangesAsync();
            await tx.ReleaseSavepointAsync("DirectoryCopy");
        }
        catch (Exception error)
        {
            await tx.RollbackToSavepointAsync("DirectoryCopy",CancellationToken.None);
            db.ChangeTracker.Clear();
            if (error is not (InvalidDataException or DbUpdateException or Microsoft.Data.Sqlite.SqliteException)) throw;
            attempt.CopyTarget = null;
            attempt.EntryId = null;
            attempt.Result = writing ? "Failed · destination write" : "Rejected · review or eligibility";
            attempt.Recorded = clock.GetUtcNow().UtcDateTime;
            db.Add(attempt);
            await db.SaveChangesAsync();
            await tx.ReleaseSavepointAsync("DirectoryCopy");
        }
        return attempt;
    }

    public sealed record PayloadReview(Guid Image, Guid Entry, Guid Generation, Guid Operation, string Name,
        string Path, bool Files, long QuotaGiB, long Bytes, Guid? RetryOf, string Token, Guid? Target, string Parent, string? Leaf, long PhysicalBytes);

    public async Task<PayloadReview> PreviewPayload(StorageAccount account, Guid imageId, Guid entryId,
        string destination, StorageObjects objects, string caller, long quotaGiB, string session, TreeDestination? selection = null)
    {
        if (db.Database.CurrentTransaction == null || db.Entry(account).State != EntityState.Unchanged || account.Settings.ImmutableVersions || account.Settings.Nfs ||
            account.Settings.Kind != "StorageV2" ||
            !await db.Set<StorageAccount>().AnyAsync(a => a.Id == account.Id && a.Version == account.Version) ||
            await db.Set<StoragePromotion>().AnyAsync(p => p.AccountId == account.Id && p.State == "Pending") ||
            await db.Set<StorageRecoveryEvent>().AnyAsync(x => x.AccountId == account.Id && x.ImageId == imageId && x.EntryId == entryId))
            throw new InvalidDataException("Refresh the safeguard and resolve any pending failover or copy conflict.");
        var image = await db.Set<StorageImage>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == imageId && x.AccountId == account.Id && x.Safeguard) ?? throw Incomplete();
        var data = ReadManifest(image);
        var entry = data.Entries.SingleOrDefault(e => e.Id == entryId && e.PayloadId != null) ?? throw Incomplete();
        var source = data.Collections.Single(c => c.Id == entry.CollectionId);
        if (data.Hierarchical != account.Settings.Hns || data.IncompleteEntries.Contains(entry.Id) || StorageNames.Key(entry.Path,source.Files) != entry.PathKey) throw Incomplete();
        if (source.Files && source.Protocol != "SMB" || source.HoldTag != null || entry.Tier == "Archive" || entry.PendingTier != null ||
            await db.Set<StorageCollection>().AnyAsync(c => c.AccountId == account.Id && c.HoldTag != null) ||
            await db.Set<StorageVersionProtection>().AnyAsync(p => db.Set<StorageEntry>().Any(e =>
                e.CollectionId == source.Id && e.Id == p.EntryId)))
            throw Incomplete();
        var promotion = await OriginalPromotion(account.Id,imageId);
        await ValidatePins(image,data,[entry]);
        selection ??= new(null,quotaGiB);
        var (target,quota,used,parentRevision) = await ResolveDestination(account,destination,source.Files,selection,objects);
        destination = target?.Name ?? destination;
        if (entry.Length > quota - used)
            throw new InvalidDataException("The destination share has insufficient logical capacity.");
        var physical = target?.Id == source.Id ? 0 : entry.Length;
        if (physical > await objects.RemainingCapacity())
            throw new InvalidDataException("The simulator has insufficient physical storage.");
        var leaf = selection.Leaf ?? (source.Files || data.Hierarchical ? entry.Path.Split('/').Last() : entry.Path);
        if ((source.Files || data.Hierarchical) && selection.Leaf != null && leaf.Contains('/')) throw new InvalidDataException("Enter a single file name.");
        var path = selection.Parent.Length == 0 ? leaf : selection.Parent + "/" + leaf;
        var key = ValidateCopyPath(path,source.Files,data.Hierarchical);
        if (target != null && await objects.Entries(target.Id,target.Id).AnyAsync(e => e.PathKey == key))
            throw new InvalidDataException("The destination name conflicts with existing content.");
        var prior = await LastCopyAttempt(account.Id,imageId,entryId,caller,"Simulator copy");
        var token = Fingerprint(System.Text.Json.JsonSerializer.Serialize(new {
            account.Id,account.Version,imageId,image.Digest,entryId,promotion,destination,quota,used,parentRevision,path,generation = target?.Id,revision = target?.Version,caller,session,prior
        }));
        return new(imageId,entryId,source.Id,promotion,destination,path,source.Files,source.Files ? quota >> 30 : 0,entry.Length,prior,token,target?.Id,selection.Parent,selection.Leaf,physical);
    }

    public async Task<StorageRecoveryEvent> CopyProtected(StorageAccount account, Guid imageId, Guid entryId, string destination,
        StorageObjects objects, string caller, long quotaGiB = 1, string? confirmation = null, string session = "", TreeDestination? selection = null)
    {
        var tx = db.Database.CurrentTransaction ?? throw Incomplete();
        var attempt = new StorageRecoveryEvent
        {
            AccountId = account.Id, ImageId = imageId, SourceEntry = entryId, Caller = caller,
            Action = "Simulator copy", Origin = account.Location, Region = account.Location,
            Before = account.Settings.Redundancy, After = account.Settings.Redundancy,
            Requested = clock.GetUtcNow().UtcDateTime, Correlation = Guid.NewGuid()
        };
        (attempt.SourceGeneration,attempt.Correlation) = await AttributeCopy(account.Id,imageId,entryId);
        await tx.CreateSavepointAsync("ProtectedCopy");
        var writing = false;
        try
        {
            attempt.RetryOf = await LastCopyAttempt(account.Id,imageId,entryId,caller,attempt.Action);
            var review = await PreviewPayload(account,imageId,entryId,destination,objects,caller,quotaGiB,session,selection);
            attempt.Correlation = review.Operation;
            attempt.SourceGeneration = review.Generation;
            attempt.CopyPath = review.Name + "/" + review.Path;
            if (confirmation != null && confirmation != review.Token)
                throw new InvalidDataException("Refresh the payload review.");
            var image = await db.Set<StorageImage>().AsNoTracking().SingleAsync(i => i.AccountId == account.Id && i.Id == imageId && i.Safeguard);
            var data = ReadManifest(image);
            var entry = data.Entries.Single(e => e.Id == entryId);
            var bytes = await CheckedPayload(data,entry);
            writing = true;
            var target = review.Target is Guid id
                ? await db.Set<StorageCollection>().AsNoTracking().SingleAsync(c => c.Id == id && c.AccountId == account.Id)
                : await objects.Create(account,review.Files,review.Name,review.Files ? "Transaction optimized" : "Private",review.QuotaGiB);
            account.Version = Guid.NewGuid();
            await db.SaveChangesAsync();
            var saved = await objects.PutContent(account,target,review.Path,bytes,entry.ContentType,null,false,
                target.Id == entry.CollectionId ? entry.PayloadId : null);
            saved.Metadata = entry.Metadata;
            attempt.CopyTarget = target.Id;
            attempt.EntryId = entryId;
            attempt.Result = "Copied";
            attempt.Recorded = clock.GetUtcNow().UtcDateTime;
            db.Add(attempt);
            await db.SaveChangesAsync();
            await tx.ReleaseSavepointAsync("ProtectedCopy");
        }
        catch (Exception error)
        {
            await tx.RollbackToSavepointAsync("ProtectedCopy",CancellationToken.None);
            await tx.ReleaseSavepointAsync("ProtectedCopy",CancellationToken.None);
            if (!writing && confirmation == null) throw;
            db.ChangeTracker.Clear();
            if (confirmation == null || error is not (InvalidDataException or DbUpdateException or Microsoft.Data.Sqlite.SqliteException)) throw;
            attempt.CopyTarget = null;
            attempt.EntryId = null;
            attempt.Result = writing ? "Failed · destination write" : "Rejected · review or eligibility";
            attempt.Recorded = clock.GetUtcNow().UtcDateTime;
            db.Add(attempt);
            await db.SaveChangesAsync();
        }
        return attempt;
    }
}
