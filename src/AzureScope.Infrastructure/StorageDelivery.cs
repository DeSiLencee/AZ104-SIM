using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed partial class StoragePolicies
{
    private async Task RequireIdle(Guid account)
    {
        if (await db.Set<StoragePromotion>().AnyAsync(x => x.AccountId == account && x.State == "Pending"))
            throw new InvalidDataException("Resolve the pending failover first.");
    }

    public static string? ZoneTarget(StorageSettings settings) => settings switch
    {
        { Kind: "StorageV2", Performance: "Standard", Hns: false, Nfs: false, Redundancy: "LRS" } => "ZRS",
        { Kind: "StorageV2", Performance: "Standard", Hns: false, Nfs: false, Redundancy: "GRS" } => "GZRS",
        { Kind: "StorageV2", Performance: "Standard", Hns: false, Nfs: false, Redundancy: "ZRS" } => "LRS",
        { Kind: "StorageV2", Performance: "Standard", Hns: false, Nfs: false, Redundancy: "GZRS" } => "GRS",
        _ => null
    };

    public async Task ConvertZones(StorageAccount account, Guid? revision, string action)
    {
        await RequireIdle(account.Id);
        if (db.Database.CurrentTransaction == null || ZoneTarget(account.Settings) is not string target ||
            action is not ("request" or "finish" or "cancel") ||
            !await db.Set<StorageAccount>().AnyAsync(a => a.Id == account.Id && a.Version == account.Version))
            throw new InvalidDataException("Refresh the account and select an eligible conversion.");
        var operation = await db.Set<StorageConversion>().SingleOrDefaultAsync(x => x.AccountId == account.Id);
        if (operation?.Revision != revision || (operation?.State == "Pending") == (action == "request"))
            throw new InvalidDataException("The conversion state changed. Refresh the account.");
        var owned = db.Set<StorageCollection>().Where(c => c.AccountId == account.Id).Select(c => c.Id);
        if (action != "cancel" && target is ("ZRS" or "GZRS") &&
            (account.Location is not ("eastus" or "westeurope") ||
             await db.Set<StoragePromotion>().AnyAsync(x => x.AccountId == account.Id && x.State == "Completed") ||
             await db.Set<StorageRecoveryEvent>().AnyAsync(x => x.AccountId == account.Id && x.Result == "Completed" &&
                 (x.Action == "planned" || x.Action == "unplanned"))))
            throw new InvalidDataException("Adding zones after failover requires migration to another account.");
        if (action != "cancel" && await db.Set<StorageReplicationRule>().AnyAsync(r =>
                owned.Contains(r.SourceId) || owned.Contains(r.DestinationId)))
            throw new InvalidDataException("Remove active object replication links before this local conversion.");
        if (action != "cancel" && (await db.Set<StorageEntry>().AnyAsync(x => owned.Contains(x.CollectionId) && x.Tier == "Archive") ||
            await db.Set<StorageLifecycleRule>().AnyAsync(r => r.AccountId == account.Id && r.Action == "Archive")))
            throw new InvalidDataException("Rehydrate archived content and remove archive tier rules before converting.");
        if (action == "request")
        {
            if (operation == null)
            {
                operation = new StorageConversion { AccountId = account.Id };
                db.Add(operation);
            }
            operation.Requested = clock.GetUtcNow().UtcDateTime;
            operation.Finished = null;
            operation.AccountVersion = account.Version;
            operation.Source = account.Settings.Redundancy;
            operation.Destination = target;
            operation.State = "Pending";
            operation.Revision = Guid.NewGuid();
            return;
        }
        if (operation == null) throw new InvalidDataException("Select a pending conversion.");
        operation.State = action == "finish" ? "Completed" : "Canceled";
        operation.Finished = clock.GetUtcNow().UtcDateTime;
        operation.Revision = Guid.NewGuid();
        if (action == "finish")
        {
            if (operation.AccountVersion != account.Version || operation.Destination != target || operation.Source != account.Settings.Redundancy)
                throw new InvalidDataException("The account changed. Cancel the stale conversion first.");
            // Clear the pending guard within this same transaction before the settings update.
            await db.SaveChangesAsync();
            account.Settings = account.Settings with { Redundancy = target };
            account.Version = Guid.NewGuid();
            await db.SaveChangesAsync();
        }
    }

    public async Task Sync(StorageAccount account, Guid? checkpoint, StorageObjects objects, bool rebuild = false)
    {
        await RequireIdle(account.Id);
        if (Pair(account.Location) == null || db.Database.CurrentTransaction == null || account.Settings.Redundancy is not ("GRS" or "GZRS") ||
            account.Settings is not { Performance: "Standard", Kind: "StorageV2" } || account.Settings.Hns && account.Settings.Sftp)
            throw new InvalidDataException("Select an eligible geo-redundant account.");
        if (db.Entry(account).State != EntityState.Unchanged ||
            !await db.Set<StorageAccount>().AnyAsync(a => a.Id == account.Id && a.Version == account.Version))
            throw new InvalidDataException("Refresh the storage account.");
        if (db.ChangeTracker.HasChanges())
            throw new InvalidDataException("Finish pending changes before synchronizing the secondary.");
        var replica = await db.Set<StorageReplica>().SingleOrDefaultAsync(r => r.AccountId == account.Id);
        if (await db.Set<StorageConversion>().AnyAsync(x => x.AccountId == account.Id && x.State == "Pending"))
            throw new InvalidDataException("Complete or cancel the pending conversion first.");
        if (replica?.Revision != checkpoint || replica != null &&
            (db.Entry(replica).State != EntityState.Unchanged ||
                !await db.Set<StorageReplica>().AnyAsync(x => x.AccountId == account.Id && x.Revision == checkpoint)))
            throw new InvalidDataException("Refresh the secondary checkpoint.");
        if (account.Settings.Nfs || account.Settings.Redundancy == "GZRS" &&
            account.Location is not ("eastus" or "westeurope") &&
            !await db.Set<StorageRecoveryEvent>().AnyAsync(e => e.AccountId == account.Id && e.Result == "Completed" && e.Action == "planned"))
            throw new InvalidDataException("The current primary does not support this regional profile.");
        var interval = await Availability(account.Id,rebuild ? 0 : replica?.Cursor ?? 0);
        if (!rebuild && replica != null &&
            (replica.Cursor < interval.Start || interval.Missing > interval.RemovedGeneration || interval.Retired > 0))
            throw new InvalidDataException("A required journal interval is unavailable. Rebuild explicitly from the current primary.");
        var writer = db.Database.CurrentTransaction ?? throw new InvalidOperationException("A storage transaction is required.");
        await writer.CreateSavepointAsync("RegionalRefresh");
        try
        {
            await ReplaceRegionalImage(account,replica,objects,rebuild,interval);
            await writer.ReleaseSavepointAsync("RegionalRefresh");
        }
        catch
        {
            await writer.RollbackToSavepointAsync("RegionalRefresh",CancellationToken.None);
            db.ChangeTracker.Clear();
            await writer.ReleaseSavepointAsync("RegionalRefresh",CancellationToken.None);
            throw;
        }
    }

    private async Task ReplaceRegionalImage(StorageAccount account, StorageReplica? replica, StorageObjects objects, bool rebuild, IntervalReview interval)
    {
        var candidate = await SaveImage(account.Id,false,rebuild ? null : replica);
        await ReadImage(candidate);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DELETE FROM StorageDirty WHERE CollectionId IN (SELECT Id FROM StorageCollections WHERE AccountId={account.Id})
            """);
        if (replica == null)
        {
            replica = new StorageReplica { AccountId = account.Id };
            db.Add(replica);
        }

        await db.Set<StorageReplicaItem>().Where(x => x.AccountId == account.Id).ExecuteDeleteAsync();
        replica.Revision = Guid.NewGuid();
        replica.Synced = clock.GetUtcNow().UtcDateTime;
        var allIds = db.Set<StorageCollection>().Where(c => c.AccountId == account.Id).Select(c => c.Id);
        replica.Cursor = interval.Boundary;
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO StorageReplicaItems(AccountId,CollectionId,PayloadId,Version,Path)
            SELECT c.AccountId,e.CollectionId,e.PayloadId,e.Version,e.Path
            FROM StorageCollections c JOIN StorageEntries e ON c.Id=e.CollectionId
            WHERE c.AccountId={account.Id} AND c.Files=0 AND c.Expires IS NULL AND e.ViewId=c.Id AND e.PayloadId IS NOT NULL
            """);
        if (await db.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS Value FROM StorageRecording WHERE AccountId={account.Id}
            AND Boundary={interval.Boundary} AND Revision={interval.Revision}
            """).SingleAsync() != 1)
            throw new InvalidDataException("The primary changed during synchronization. Review the checkpoint and retry.");
        foreach (var id in await allIds.ToListAsync())
            await objects.CollectUnreferenced(id);
    }

    public StorageAttempt? LastAttempt { get; private set; }

    public async Task<int> Deliver(StorageObjects objects, StorageReplicationRule rule, StorageAccount source,
        StorageCollection from, StorageAccount destination, StorageCollection to, CancellationToken cancellation)
    {
        if (db.Database.CurrentTransaction == null || db.Entry(rule).State != EntityState.Unchanged ||
            !await db.Set<StorageCollection>().AnyAsync(c => c.Id == from.Id && c.AccountId == source.Id && c.Expires == null &&
                !c.Files && c.HoldTag == null && c.Version == from.Version,cancellation) ||
            !await db.Set<StorageCollection>().AnyAsync(c => c.Id == to.Id && c.AccountId == destination.Id && c.Expires == null &&
                !c.Files && c.HoldTag == null && c.Version == to.Version,cancellation) ||
            rule.SourceId != from.Id || rule.DestinationId != to.Id || source.Id == destination.Id ||
            from.AccountId != source.Id || to.AccountId != destination.Id || from.Files || to.Files ||
            from.Expires != null || to.Expires != null || !source.Settings.ChangeFeed || !source.Settings.Versioning ||
            !destination.Settings.Versioning || source.Settings.Hns || destination.Settings.Hns ||
            from.HoldTag != null || to.HoldTag != null || source.Settings.ImmutableVersions || destination.Settings.ImmutableVersions ||
            !await db.Set<StorageAccount>().AnyAsync(a => a.Id == source.Id && a.Version == source.Version,cancellation) ||
            !await db.Set<StorageAccount>().AnyAsync(a => a.Id == destination.Id && a.Version == destination.Version,cancellation) ||
            !await db.Set<StorageReplicationRule>().AnyAsync(r => r.Id == rule.Id && r.SourceId == from.Id &&
                r.DestinationId == to.Id && r.Cursor == rule.Cursor && r.Revision == rule.Revision && r.Prefix == rule.Prefix, cancellation))
            throw new InvalidDataException("Refresh the policy and check replication prerequisites.");

        LastAttempt = null;
        if (await db.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS Value FROM StorageHistoryLoss WHERE CollectionId={from.Id} AND ThroughSequence>{rule.Cursor}
            """).SingleAsync(cancellation) > 0)
        {
            LastAttempt = new StorageAttempt
            {
                RuleId = rule.Id, PriorCursor = rule.Cursor, Recorded = clock.GetUtcNow().UtcDateTime, Result = "Missing history"
            };
            throw new InvalidDataException("Source history is incomplete. Review retained evidence before establishing a new baseline.");
        }
        var batch = await db.Set<StorageChange>().AsNoTracking()
            .Where(x => x.CollectionId == from.Id && x.Sequence > rule.Cursor)
            .OrderBy(x => x.Sequence).Take(64).ToListAsync(cancellation);
        var applied = 0;
        foreach (var change in batch)
        {
            cancellation.ThrowIfCancellationRequested();
            if (change.ViewId == from.Id && change.Operation is not ("Properties" or "Replica") &&
                change.Path.StartsWith(rule.Prefix, StringComparison.Ordinal))
            {
                LastAttempt = new StorageAttempt
                {
                    RuleId = rule.Id, ObjectId = change.ObjectId, SourceVersion = change.Version,
                    Sequence = change.Sequence, PriorCursor = rule.Cursor, Recorded = clock.GetUtcNow().UtcDateTime,
                    Result = "Retry required"
                };
                var current = await objects.Entries(to.Id, to.Id).SingleOrDefaultAsync(e => e.Path == change.Path, cancellation);
                if (current != null && !await db.Set<StorageChange>().AnyAsync(x => x.CollectionId == to.Id &&
                    x.ViewId == to.Id && x.Path == change.Path && x.Operation == "Replica" && x.PayloadId == current.PayloadId, cancellation))
                    throw new InvalidDataException("A destination object predates this delivery. Resolve the conflict before retrying.");
                if (current?.Tier == "Archive" ||
                    await db.Set<StorageEntry>().AnyAsync(e => e.CollectionId == from.Id && e.PayloadId == change.PayloadId && e.Tier == "Archive", cancellation))
                    throw new InvalidDataException("Rehydrate archived content before retrying this batch.");
                if (change.Operation == "Delete")
                {
                    LastAttempt.DestinationEntry = current?.Id;
                    if (current != null) await objects.Remove(destination, to, current);
                }
                else
                {
                    var bytes = await db.Set<StoragePayload>().Where(p => p.CollectionId == from.Id && p.Id == change.PayloadId)
                        .Select(p => p.Bytes).SingleOrDefaultAsync(cancellation)
                        ?? throw new InvalidDataException("This source revision is unavailable. The checkpoint was preserved.");
                    var replica = await objects.Put(destination, to, change.Path, bytes, change.ContentType,
                        current?.Version, current != null);
                    LastAttempt.DestinationEntry = replica.Id;
                    replica.Metadata = change.Metadata;
                    await db.SaveChangesAsync(cancellation);
                    await db.Set<StorageChange>().Where(x => x.CollectionId == to.Id && x.ViewId == to.Id &&
                        x.Version == replica.Version).ExecuteUpdateAsync(update => update
                            .SetProperty(x => x.Metadata,change.Metadata)
                            .SetProperty(x => x.Operation,"Replica"),cancellation);
                }
                LastAttempt.Result = "Completed";
                db.Add(LastAttempt);
                applied++;
            }
            rule.Cursor = change.Sequence;
        }
        if (batch.Count == 0) return 0;
        rule.Revision = Guid.NewGuid();
        await db.SaveChangesAsync(cancellation);
        await objects.CollectUnreferenced(from.Id);
        return applied;
    }
}
