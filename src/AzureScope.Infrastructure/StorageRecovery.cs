using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed partial class StorageObjects
{
    public async Task<StorageRestore> RecoverAt(StorageAccount account, StorageCollection collection,
        string path, DateTime utc, string caller, Guid? pending)
    {
        RequireWriter();
        var settings = account.Settings;
        if (collection.AccountId != account.Id || collection.Files || collection.HoldTag != null || collection.Expires != null ||
            settings is not { Performance: "Standard", Kind: "StorageV2", Versioning: true, ChangeFeed: true,
                Hns: false, ImmutableVersions: false } || settings.RestoreDays is not int days ||
            settings.BlobDays is not int soft || soft <= days || days is < 1 or > 360 ||
            utc.Kind != DateTimeKind.Utc || utc >= Now || utc < Now.AddDays(-days) ||
            collection.RestoreStart is not DateTime start || utc < start ||
            await db.Set<StorageReplicationRule>().AnyAsync(r => r.DestinationId == collection.Id))
            throw new InvalidDataException("Select an eligible UTC time in a new container created with restore enabled.");
        if (!await db.Set<StorageAccount>().AnyAsync(a => a.Id == account.Id && a.Version == account.Version) ||
            !await db.Set<StorageCollection>().AnyAsync(c => c.Id == collection.Id && c.AccountId == account.Id &&
                c.Version == collection.Version && c.Expires == null && c.RestoreStart == collection.RestoreStart && c.HoldTag == null))
            throw new InvalidDataException("Refresh before restoring the selected range.");
        if (await db.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS Value FROM StorageHistoryLoss WHERE CollectionId={collection.Id}
            """).SingleAsync() != 0)
            throw new InvalidDataException("Journal coverage for this collection cannot be established.");
        var key = StorageNames.Key(path,false);
        var history = db.Set<StorageChange>().Where(x => x.CollectionId == collection.Id && x.ViewId == collection.Id &&
            x.Path == path && x.Operation != "Baseline");
        var last = await history.OrderByDescending(x => x.Sequence).FirstOrDefaultAsync()
            ?? throw new InvalidDataException("No recorded history for this path.");
        var target = await history.Where(x => x.Recorded <= utc).OrderByDescending(x => x.Sequence).FirstOrDefaultAsync();
        if (target != null && await history.AnyAsync(x => x.Sequence < target.Sequence && x.Recorded > utc))
            throw new InvalidDataException("History timestamps are inconsistent for this path.");
        if (target?.Operation == "Delete") target = null;
        var current = await Entries(collection.Id,collection.Id).SingleOrDefaultAsync(x => x.PathKey == key);
        if (last.Recorded <= utc || (current == null && target == null) ||
            (current?.Tier ?? settings.Tier) is not ("Hot" or "Cool") ||
            (target?.Tier ?? settings.Tier) is not ("Hot" or "Cool") ||
            await db.Set<StorageEntry>().AnyAsync(x => x.CollectionId == collection.Id && x.PathKey == key &&
                (x.PendingTier != null || db.Set<StorageIndexTag>().Any(t => t.EntryId == x.Id) ||
                 db.Set<StorageView>().Any(v => v.CollectionId == collection.Id && v.Id == x.ViewId && v.Kind == "Blob snapshot"))))
            throw new InvalidDataException("Select a changed online blob without snapshots, tags or pending tier changes.");
        StorageEntry? revision = null;
        if (target != null)
        {
            revision = await db.Set<StorageEntry>().FirstOrDefaultAsync(x => x.CollectionId == collection.Id &&
                x.ObjectId == target.ObjectId && x.PayloadId == target.PayloadId && x.PayloadId != null &&
                x.Metadata == target.Metadata && x.ContentType == target.ContentType && x.Path == path && x.Expires == null &&
                (x.Tier ?? settings.Tier) == (target.Tier ?? settings.Tier))
                ?? throw new InvalidDataException("Required historical content is unavailable.");
        }
        var effect = target == null ? "Delete current blob" : current == null ? "Restore deleted blob" : "Replace current blob";
        if (pending == null)
        {
            var preview = new StorageRestore { CollectionId = collection.Id, Path = path, Requested = utc, Caller = caller,
                Boundary = last.Sequence, AccountVersion = account.Version, Effect = effect };
            db.Add(preview);
            return preview;
        }
        var plan = await db.Set<StorageRestore>().SingleOrDefaultAsync(r => r.Id == pending && r.CollectionId == collection.Id &&
            r.Path == path && r.Requested == utc && r.Caller == caller && r.Completed == null)
            ?? throw new InvalidDataException("Select your pending restore preview.");
        if (plan.AccountVersion != account.Version || plan.Boundary != last.Sequence || plan.Effect != effect)
            throw new InvalidDataException("The preview is stale. Preview the restore again.");
        if (revision == null) await Remove(account,collection,current!);
        else
        {
            await Copy(account,collection,revision,path,current?.Version);
            var restored = await Entries(collection.Id,collection.Id).SingleAsync(e => e.PathKey == key);
            restored.Tier = target!.Tier;
            restored.Version = Guid.NewGuid();
        }
        plan.Completed = Now;
        return plan;
    }
}
