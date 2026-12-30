using System.Text.Json;
using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed partial class StoragePolicies
{
    public static string? Pair(string location) => location switch
    {
        "eastus" => "westus",
        "westus" => "eastus",
        "westeurope" => "northeurope",
        "northeurope" => "westeurope",
        _ => null
    };

    public sealed record RevisionRange(long First, long Last);

    private static List<RevisionRange> Ranges(IEnumerable<long> ordered)
    {
        var ranges = new List<RevisionRange>();
        foreach (var sequence in ordered)
        {
            if (ranges.Count > 0 && ranges[^1].Last == sequence - 1)
                ranges[^1] = ranges[^1] with { Last = sequence };
            else ranges.Add(new(sequence,sequence));
        }
        return ranges;
    }

    public sealed record Evaluation(DateTime At, long Boundary, int Eligible, int Protected)
    {
        public string Review { get; init; } = "";
        public List<RevisionRange> Intervals { get; init; } = [];
        public long ReclaimableBytes { get; init; }
        public bool PendingPromotion { get; init; }
        public int Removable { get; init; }
        public int EvidenceProtected { get; init; }
        public int GeoEvidence { get; init; }
        public int RecoveryEvidence { get; init; }
        public int DeliveryEvidence { get; init; }
        public int PolicyEvidence { get; init; }
        public int Unexpired { get; init; }
        public int Recovery { get; init; }
        public int Delivery { get; init; }
        public int Live { get; init; }
        public int Historical { get; init; }
        public int Images { get; init; }
        public int Offline { get; init; }
        public int Held { get; init; }
        public int Unavailable { get; init; }
    }

    public async Task<Evaluation> Evaluate(StorageAccount account, StorageObjects objects, long? confirm = null, long? evaluatedTicks = null, int? expected = null, string? review = null)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (confirm.HasValue)
        {
            if (evaluatedTicks is not long ticks || ticks < now.AddMinutes(-15).Ticks || ticks > now.Ticks)
                throw new InvalidDataException("The preview expired. Review eligibility again.");
            now = new DateTime(ticks,DateTimeKind.Utc);
        }
        var ids = db.Set<StorageCollection>().Where(c => c.AccountId == account.Id && !c.Files).Select(c => c.Id);
        var journal = db.Set<StorageChange>().Where(x => ids.Contains(x.CollectionId));
        var boundary = await journal.MaxAsync(x => (long?)x.Sequence) ?? 0;
        var feed = journal.Where(x => x.Feed);
        var recoveryFloor = account.Settings.RestoreDays is int window ? now.AddDays(-window) : DateTime.MaxValue;
        var cutoff = account.Settings.ChangeFeedDays is int days ? now.AddDays(-days) : DateTime.MinValue;
        var eligible = feed.Where(x => x.Recorded < cutoff && x.Recorded < recoveryFloor &&
            !db.Set<StorageReplicationRule>().Any(r => r.SourceId == x.CollectionId && r.Cursor < x.Sequence &&
                x.Path.Substring(0,r.Prefix.Length) == r.Prefix));
        var count = await eligible.CountAsync();
        var expired = feed.Where(x => x.Recorded < cutoff);
        var protectedEvidence = HistoricalDependencies(account.Id,journal);
        var discard = eligible.Where(x => !protectedEvidence.Any(d => d.Sequence == x.Sequence) && x.Operation != "Replica" && x.Operation != "Baseline" &&
                !db.Set<StorageEntry>().Any(e => e.CollectionId == x.CollectionId && e.PayloadId == x.PayloadId) &&
                !db.Set<StoragePin>().Any(p => p.CollectionId == x.CollectionId && p.PayloadId == x.PayloadId) &&
                journal.Any(y => y.CollectionId == x.CollectionId && y.ViewId == x.ViewId && y.Path == x.Path &&
                    y.Sequence > x.Sequence && y.Recorded < recoveryFloor));
        var removable = await discard.OrderBy(x => x.Sequence).Select(x => x.Sequence).ToArrayAsync();
        var candidates = await eligible.OrderBy(x => x.Sequence).Select(x => new { x.Sequence,x.CollectionId,x.ViewId,x.ObjectId,x.Version,x.PayloadId }).ToArrayAsync();
        var dependencies = await EvidenceDependencies(account.Id,journal).OrderBy(d => d.Sequence).ToArrayAsync();
        var result = new Evaluation(now,boundary,count,await feed.CountAsync() - count)
        {
            PendingPromotion = await db.Set<StoragePromotion>().AnyAsync(p => p.AccountId == account.Id && p.State == "Pending"),
            Intervals = Ranges(removable),
            ReclaimableBytes = await db.Set<StoragePayload>().Where(p => ids.Contains(p.CollectionId) &&
                eligible.Any(j => j.CollectionId == p.CollectionId && j.PayloadId == p.Id) &&
                !feed.Any(j => j.CollectionId == p.CollectionId && j.PayloadId == p.Id && !eligible.Any(x => x.Sequence == j.Sequence)) &&
                !db.Set<StorageEntry>().Any(e => e.CollectionId == p.CollectionId && e.PayloadId == p.Id) &&
                !db.Set<StorageReplicaItem>().Any(i => i.CollectionId == p.CollectionId && i.PayloadId == p.Id) &&
                !db.Set<StoragePin>().Any(i => i.CollectionId == p.CollectionId && i.PayloadId == p.Id) &&
                !protectedEvidence.Any(j => j.CollectionId == p.CollectionId && j.PayloadId == p.Id)).SumAsync(p => p.Length),
            Removable = removable.Length, EvidenceProtected = dependencies.Length,
            GeoEvidence = dependencies.Count(d => d.Geographic), RecoveryEvidence = dependencies.Count(d => d.Recovery),
            DeliveryEvidence = dependencies.Count(d => d.Delivery), PolicyEvidence = dependencies.Count(d => d.Policy),
            Unexpired = await feed.CountAsync(x => x.Recorded >= cutoff),
            Recovery = await expired.CountAsync(x => x.Recorded >= recoveryFloor),
            Delivery = await expired.CountAsync(x => x.Recorded < recoveryFloor) - count,
            Live = await eligible.CountAsync(x => x.PayloadId != null && db.Set<StorageEntry>().Any(e =>
                e.CollectionId == x.CollectionId && e.ViewId == x.CollectionId && e.PayloadId == x.PayloadId)),
            Historical = await eligible.CountAsync(x => x.PayloadId != null && db.Set<StorageEntry>().Any(e =>
                e.CollectionId == x.CollectionId && e.ViewId != x.CollectionId && e.PayloadId == x.PayloadId)),
            Images = await eligible.CountAsync(x => db.Set<StoragePin>().Any(p => p.CollectionId == x.CollectionId &&
                p.PayloadId == x.PayloadId && db.Set<StorageImage>().Any(i => i.Id == p.ImageId && !i.Safeguard))),
            Offline = await eligible.CountAsync(x => db.Set<StoragePin>().Any(p => p.CollectionId == x.CollectionId &&
                p.PayloadId == x.PayloadId && db.Set<StorageImage>().Any(i => i.Id == p.ImageId && i.Safeguard))),
            Held = await eligible.CountAsync(x => db.Set<StorageCollection>().Any(c => c.Id == x.CollectionId && c.HoldTag != null)),
            Unavailable = await db.Database.SqlQuery<int>($"""
                SELECT COALESCE(SUM(h.Removed),0) AS Value FROM StorageHistoryLoss h
                JOIN StorageCollections c ON c.Id=h.CollectionId WHERE c.AccountId={account.Id} AND c.Files=0
                """).SingleAsync()
        };
        result = result with { Review = Fingerprint(JsonSerializer.Serialize(new {
            identity = await RetentionIdentity(account.Id,ids),
            account.Id,account.Version,account.Settings.ChangeFeedDays,candidates,dependencies,removable,result
        })) };
        if (confirm.HasValue)
        {
            if (result.PendingPromotion) throw new InvalidDataException("Complete or cancel the pending failover before applying retention.");
            if (db.Database.CurrentTransaction == null || db.Entry(account).State != EntityState.Unchanged || !account.Settings.ChangeFeed || boundary != confirm || review != result.Review || count != expected || count == 0 ||
                !await db.Set<StorageAccount>().AnyAsync(a => a.Id == account.Id && a.Version == account.Version))
                throw new InvalidDataException("Refresh the retention preview.");
            // Keep consistency events for restore and delivery provenance independently of feed visibility.
            var writer = db.Database.CurrentTransaction!;
            await writer.CreateSavepointAsync("FeedRetention");
            try
            {
                account.Version = Guid.NewGuid();
                foreach (var sequence in removable)
                    await db.Database.ExecuteSqlInterpolatedAsync($"""
                        INSERT INTO StorageIntervalLoss(AccountId,Sequence,CollectionId,Reason)
                        SELECT {account.Id},j.Sequence,j.CollectionId,'Retention' FROM StorageChanges j
                        JOIN StorageRecording r ON r.AccountId={account.Id}
                        WHERE j.Sequence={sequence} AND j.Sequence>r.Start
                        """);
                await discard.ExecuteDeleteAsync();
                await eligible.ExecuteUpdateAsync(s => s.SetProperty(x => x.Feed,false));
                await db.SaveChangesAsync();
                foreach (var id in await ids.ToListAsync())
                    await objects.CollectUnreferenced(id,retained: protectedEvidence);
                await writer.ReleaseSavepointAsync("FeedRetention");
            }
            catch
            {
                await writer.RollbackToSavepointAsync("FeedRetention",CancellationToken.None);
                db.ChangeTracker.Clear();
                await writer.ReleaseSavepointAsync("FeedRetention",CancellationToken.None);
                throw;
            }
        }
        return result;
    }
}

public sealed partial class StoragePolicies
{
    public sealed record ImageData(StorageCollection[] Collections, StorageView[] Views,
        StorageEntry[] Entries, StorageIndexTag[] Tags, Dictionary<Guid,string>? Checksums = null, bool Hierarchical = false)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public HashSet<Guid> IncompleteEntries { get; } = [];
    }

    private async Task<ImageData> CaptureImage(Guid account, Guid[]? changed = null)
    {
        var owned = db.Set<StorageCollection>().AsNoTracking().Where(c => c.AccountId == account);
        if (changed != null) owned = owned.Where(c => changed.Contains(c.Id));
        var collections = await owned.ToArrayAsync();
        var ids = collections.Select(c => c.Id).ToArray();
        var entries = db.Set<StorageEntry>().AsNoTracking().Where(e => ids.Contains(e.CollectionId));
        var views = db.Set<StorageView>().AsNoTracking().Where(v => ids.Contains(v.CollectionId));
        if (await db.Set<StorageVersionProtection>().AnyAsync(p => entries.Any(e => e.Id == p.EntryId)) ||
            collections.Any(c => c.HoldTag != null || c.Files && c.Protocol != "SMB") ||
            await db.Set<StorageCollection>().AnyAsync(c => ids.Contains(c.Id) &&
                !views.Any(v => v.CollectionId == c.Id && v.Id == c.Id)) ||
            await entries.AnyAsync(e => e.Tier == "Archive" || e.PendingTier != null ||
                e.PayloadId != null && !db.Set<StoragePayload>().Any(p => p.CollectionId == e.CollectionId &&
                    p.Id == e.PayloadId && p.Length == e.Length)))
            throw new InvalidDataException("Resolve holds, protected versions, unsupported protocols, offline tiers or missing content before synchronization.");
        return new(collections.OrderBy(c => c.Id).ToArray(),
            await views.OrderBy(v => v.CollectionId).ThenBy(v => v.Id).ToArrayAsync(),
            await entries.OrderBy(e => e.Id).ToArrayAsync(),
            await db.Set<StorageIndexTag>().AsNoTracking().Where(t => entries.Any(e => e.Id == t.EntryId)).OrderBy(t => t.EntryId).ThenBy(t => t.Key).ToArrayAsync());
    }

    private async Task<StorageImage> SaveImage(Guid account, bool safeguard, StorageReplica? previous = null)
    {
        var data = previous == null ? await CaptureImage(account) : await ApplyRegionalChanges(previous);
        var hashes = new Dictionary<Guid,string>();
        var owned = db.Set<StorageCollection>().Where(c => c.AccountId == account).Select(c => c.Id);
        var entries = db.Set<StorageEntry>();
        var payloads = db.Set<StoragePayload>().AsNoTracking().Where(p => owned.Contains(p.CollectionId) &&
            entries.Any(e => e.CollectionId == p.CollectionId && e.PayloadId == p.Id));
        await foreach (var payload in payloads.AsAsyncEnumerable())
            hashes.Add(payload.Id,Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(payload.Bytes)));
        var hierarchical = await db.Set<StorageAccount>().Where(a => a.Id == account).Select(a => a.Settings).SingleAsync();
        data = data with { Checksums = hashes, Hierarchical = hierarchical.Hns };
        if (!safeguard)
            await db.Set<StorageImage>().Where(x => x.AccountId == account && !x.Safeguard).ExecuteDeleteAsync();
        var image = new StorageImage
        {
            AccountId = account, Safeguard = safeguard, Created = clock.GetUtcNow().UtcDateTime,
            Manifest = JsonSerializer.Serialize(data)
        };
        image.Digest = Fingerprint(image.Manifest);
        db.Add(image);
        foreach (var entry in data.Entries.Where(e => e.PayloadId.HasValue).DistinctBy(e => (e.CollectionId,e.PayloadId)))
            db.Add(new StoragePin { ImageId = image.Id, CollectionId = entry.CollectionId, PayloadId = entry.PayloadId!.Value });
        await db.SaveChangesAsync();
        return image;
    }

    public async Task Failover(StorageAccount account, Guid? checkpoint, Guid? revision, string action, StorageObjects objects, string caller = "Training Operator")
    {
        var tx = db.Database.CurrentTransaction ?? throw new InvalidOperationException("A storage writer is required.");
        await tx.CreateSavepointAsync("AccountPromotion");
        try
        {
            await ApplyFailover(account,checkpoint,revision,action,objects,caller);
            await tx.ReleaseSavepointAsync("AccountPromotion");
        }
        catch
        {
            await tx.RollbackToSavepointAsync("AccountPromotion",CancellationToken.None);
            if (action == "complete" && db.ChangeTracker.Entries<StoragePromotion>()
                .Any(x => x.Entity.AccountId == account.Id && x.Entity.State == "Completed" && x.Entity.Revision != revision))
                db.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task ApplyFailover(StorageAccount account, Guid? checkpoint, Guid? revision, string action,
        StorageObjects objects, string caller)
    {
        // The location, settings and version must participate in this writer's final SaveChanges.
        if (action == "complete" && db.Entry(account).State == EntityState.Detached)
            throw new InvalidDataException("Reload the storage account in the failover transaction.");
        if (db.Database.CurrentTransaction == null ||
            !await db.Set<StorageAccount>().AnyAsync(a => a.Id == account.Id && a.Version == account.Version))
            throw new InvalidDataException("Refresh the storage account.");
        var op = await db.Set<StoragePromotion>().SingleOrDefaultAsync(x => x.AccountId == account.Id);
        var correlation = op?.Revision ?? Guid.NewGuid();
        var before = account.Settings.Redundancy;
        void Record(StoragePromotion request, DateTime? synced, Guid? safety = null)
        {
            db.Add(new StorageRecoveryEvent
            {
                AccountId = account.Id, Correlation = action is "planned" or "unplanned" ? request.Revision : correlation,
                Caller = caller, Action = request.Mode, Origin = request.Origin, Region = account.Location,
                Before = before, After = account.Settings.Redundancy, Requested = request.Requested,
                Recorded = clock.GetUtcNow().UtcDateTime, Result = request.State, Synced = synced, ImageId = safety
            });
        }
        if (op?.Revision != revision || action is not ("planned" or "unplanned" or "complete" or "abandon"))
            throw new InvalidDataException("Refresh the failover request.");
        if (action == "abandon" && op?.State == "Pending")
        {
            op.State = "Canceled";
            Record(op,await db.Set<StorageReplica>().Where(x => x.AccountId == account.Id)
                .Select(x => (DateTime?)x.Synced).SingleOrDefaultAsync());
            op.Revision = Guid.NewGuid();
            return;
        }
        var replica = await db.Set<StorageReplica>().SingleOrDefaultAsync(x => x.AccountId == account.Id);
        if (replica == null || replica.Revision != checkpoint ||
            !await db.Set<StorageImage>().AnyAsync(x => x.AccountId == account.Id && !x.Safeguard && x.Digest != null))
            throw new InvalidDataException("Synchronize a complete regional checkpoint first.");
        var ids = db.Set<StorageCollection>().Where(c => c.AccountId == account.Id).Select(c => c.Id);
        var settings = account.Settings;
        if (Pair(account.Location) is not string next || settings is not
            { Performance: "Standard", Kind: "StorageV2", Nfs: false, Redundancy: "GRS" or "GZRS" } ||
            settings.Hns && (settings.Sftp || action == "planned" || action == "complete" && op?.Mode == "planned") ||
            settings.ImmutableVersions || settings.RestoreDays.HasValue ||
            await db.Set<StorageConversion>().AnyAsync(x => x.AccountId == account.Id && x.State == "Pending") ||
            await db.Set<StorageCollection>().AnyAsync(c => c.AccountId == account.Id && c.HoldTag != null) ||
            await db.Set<StorageEntry>().AnyAsync(e => ids.Contains(e.CollectionId) &&
                (e.Tier == "Archive" || e.PendingTier != null)) ||
            await db.Set<StorageLifecycleRule>().AnyAsync(x => x.AccountId == account.Id && x.Action == "Archive") ||
            await db.Set<StorageReplicationRule>().AnyAsync(r => ids.Contains(r.SourceId) || ids.Contains(r.DestinationId)) ||
            await db.Set<StorageVersionProtection>().AnyAsync(p => db.Set<StorageEntry>().Any(e => e.Id == p.EntryId && ids.Contains(e.CollectionId))))
            throw new InvalidDataException("Resolve conversions, holds, version protection, restore and replication policies before failover.");
        if ((action == "planned" || action == "complete" && op?.Mode == "planned") && settings.ChangeFeed)
            throw new InvalidDataException("Planned failover is unavailable with change feed enabled.");
        RecoveryPlan? plan = null;
        if (action == "unplanned" || action == "complete" && op?.Mode == "unplanned")
            plan = await PrepareRecovery(account,replica);
        var limit = await db.Set<StorageChange>().Where(x => ids.Contains(x.CollectionId))
            .MaxAsync(x => (long?)x.Sequence) ?? 0;
        if (action is "planned" or "unplanned")
        {
            if (op?.State == "Pending") throw new InvalidDataException("Resolve the pending failover first.");
            if (op == null)
            {
                op = new StoragePromotion { AccountId = account.Id };
                db.Add(op);
            }
            op.Mode = action;
            op.Origin = account.Location;
            op.State = "Pending";
            op.Requested = clock.GetUtcNow().UtcDateTime;
            op.AccountVersion = account.Version;
            op.Revision = Guid.NewGuid();
            op.Checkpoint = replica.Revision;
            op.ConfirmedSequence = limit;
            op.Review = plan?.Review;
            Record(op,replica.Synced);
            return;
        }
        if (action != "complete" || op?.State != "Pending" || op.AccountVersion != account.Version ||
            op.Origin != account.Location || op.Checkpoint != replica.Revision)
            throw new InvalidDataException("Cancel the stale request and refresh.");
        if (op.Mode == "unplanned" && (limit != op.ConfirmedSequence || plan == null || plan.Review != op.Review))
            throw new InvalidDataException("Primary content changed after confirmation. Cancel the request and review data loss again.");
        Guid? safeguard = null;
        op.State = "Completed";
        op.Revision = Guid.NewGuid();
        await db.SaveChangesAsync();
        if (op.Mode == "planned")
        {
            await Sync(account,checkpoint,objects,true);
        }
        else
        {
            safeguard = await PromoteImage(account,replica,plan ?? throw new InvalidDataException("Review the recovery plan again."));
            await db.Set<StorageReplica>().Where(x => x.AccountId == account.Id).ExecuteDeleteAsync();
            db.Entry(replica).State = EntityState.Detached;
            account.Settings = settings with { Redundancy = "LRS", ReadAccess = false };
        }
        account.Location = next;
        Record(op,replica.Synced,safeguard);
        account.Version = Guid.NewGuid();
        await db.SaveChangesAsync();
    }
}
