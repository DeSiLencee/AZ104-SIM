using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed partial class StoragePolicies
{
    public sealed class RecordingBoundary
    {
        public long Revision { get; set; }
        public long Start { get; set; }
        public long Boundary { get; set; }
    }

    public sealed record IntervalReview(string State, long Start, long Boundary, int Recorded,
        int Retired, int Missing, int Protected, int RemovedGeneration, long Revision);

    // The journal sequence orders committed events across accounts. Only this account's rows
    // carry meaning here. Both endpoints are cursors and the lower endpoint is exclusive.
    public async Task<IntervalReview> Availability(Guid account, long after, long? through = null)
    {
        await using var snapshot = db.Database.CurrentTransaction == null ? await db.Database.BeginTransactionAsync() : null;
        var recording = await db.Database.SqlQuery<RecordingBoundary>($"""
            SELECT Start,Boundary,Revision FROM StorageRecording WHERE AccountId={account}
            """).SingleOrDefaultAsync() ?? throw new InvalidDataException("The recording boundary is unavailable.");
        var end = through ?? recording.Boundary;
        if (after < 0 || end < after || end > recording.Boundary)
            throw new InvalidDataException("Select an interval within the committed journal boundary.");
        var ids = db.Set<StorageCollection>().Where(c => c.AccountId == account).Select(c => c.Id);
        var available = db.Set<StorageChange>().Where(j => ids.Contains(j.CollectionId) &&
            j.Sequence > Math.Max(after,recording.Start) && j.Sequence <= end);
        var present = await available.CountAsync();
        var retained = await HistoricalDependencies(account,available).CountAsync();
        var removed = await db.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS Value FROM StorageIntervalLoss WHERE AccountId={account} AND
            Sequence>{after} AND Sequence<={end} AND Reason='Retention'
            """).SingleAsync();
        var missing = await db.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS Value FROM StorageIntervalLoss WHERE AccountId={account} AND
            Sequence>{after} AND Sequence<={end} AND Reason<>'Retention'
            """).SingleAsync();
        var ended = await db.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS Value FROM StorageIntervalLoss WHERE AccountId={account} AND
            Sequence>{after} AND Sequence<={end} AND Reason='Generation removed'
            """).SingleAsync();
        var state = after == end && after == recording.Start ? "Complete with no events" :
            after < recording.Start ? end <= recording.Start ? "Before recording" : "Partially available" :
            (removed + missing > 0 && present > 0 || removed > 0 && missing > 0) ? "Partially available" :
            missing > 0 ? "Missing required evidence" : removed > 0 ? "Removed by retention" :
            present == 0 ? "Complete with no events" : "Complete";
        return new(state,recording.Start,recording.Boundary,present,removed,missing,retained,ended,recording.Revision);
    }

    private sealed class Dependency
    {
        public long Sequence { get; init; }
        public bool Geographic { get; init; }
        public bool Recovery { get; init; }
        public bool Delivery { get; init; }
        public bool Policy { get; init; }
    }

    internal IQueryable<StorageChange> UnresolvedDeliveries(IQueryable<StorageChange> journal) =>
        journal.Where(j => db.Set<StorageReplicationRule>().Any(r => r.SourceId == j.CollectionId &&
            db.Set<StorageAttempt>().Any(a => a.RuleId == r.Id && a.Sequence == j.Sequence &&
                a.Result != "Completed" && (a.ObjectId != j.ObjectId || a.SourceVersion != j.Version ||
                r.Cursor < j.Sequence || !db.Set<StorageAttempt>().Any(done => done.RuleId == a.RuleId &&
                    done.Sequence == a.Sequence && done.ObjectId == a.ObjectId && done.SourceVersion == a.SourceVersion &&
                    done.Recorded >= a.Recorded && done.Result == "Completed")))));

    private IQueryable<Dependency> EvidenceDependencies(Guid account, IQueryable<StorageChange> journal)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var unresolved = UnresolvedDeliveries(journal);
        return journal.Select(j => new Dependency
        {
            Sequence = j.Sequence,
            Geographic = db.Set<StorageReplica>().Any(r => r.AccountId == account && r.Cursor < j.Sequence),
            Recovery = db.Set<StoragePromotion>().Any(p => p.AccountId == account && p.State == "Pending") ||
                db.Set<StorageRestore>().Any(r => r.CollectionId == j.CollectionId && r.Completed == null && r.Path == j.Path),
            Delivery = db.Set<StorageReplicationRule>().Any(r => r.SourceId == j.CollectionId &&
                j.Path.Substring(0,r.Prefix.Length) == r.Prefix && r.Cursor < j.Sequence) ||
                unresolved.Any(a => a.Sequence == j.Sequence),
            Policy = db.Set<StorageCollection>().Any(c => c.Id == j.CollectionId && c.HoldTag != null) ||
                db.Set<StorageVersionProtection>().Any(p => (p.LegalHold || p.RetainUntil == null || p.RetainUntil > now) && db.Set<StorageEntry>().Any(e =>
                    e.Id == p.EntryId && e.CollectionId == j.CollectionId && e.ObjectId == j.ObjectId))
        }).Where(d => d.Geographic || d.Recovery || d.Delivery || d.Policy);
    }

    private async Task<string> RetentionIdentity(Guid account, IQueryable<Guid> ids)
    {
        var currentTime = clock.GetUtcNow().UtcDateTime;
        var entries = db.Set<StorageEntry>().Where(e => ids.Contains(e.CollectionId));
        var rules = db.Set<StorageReplicationRule>().Where(r => ids.Contains(r.SourceId));
        var images = db.Set<StorageImage>().Where(i => i.AccountId == account);
        var state = new
        {
            Collections = await db.Set<StorageCollection>().Where(c => ids.Contains(c.Id)).OrderBy(c => c.Id)
                .Select(c => new { c.Id,c.Version,c.HoldTag,c.Expires }).ToArrayAsync(),
            Entries = await entries.OrderBy(e => e.Id).Select(e => new {
                e.CollectionId,e.Id,e.ObjectId,e.Version,e.ViewId,e.PayloadId,e.Expires }).ToArrayAsync(),
            Protection = await db.Set<StorageVersionProtection>().AsNoTracking()
                .Where(p => entries.Any(e => e.Id == p.EntryId)).OrderBy(p => p.EntryId)
                .Select(p => new { p.EntryId,p.Locked,p.LegalHold,p.RetainUntil, Active = p.RetainUntil > currentTime }).ToArrayAsync(),
            Rules = await rules.AsNoTracking().OrderBy(r => r.Id).ToArrayAsync(),
            Attempts = await db.Set<StorageAttempt>().AsNoTracking().Where(a => rules.Any(r => r.Id == a.RuleId))
                .OrderBy(a => a.Id).ToArrayAsync(),
            Images = await images.OrderBy(i => i.Id).Select(i => new { i.Id,i.Digest,i.Safeguard }).ToArrayAsync(),
            Pins = await db.Set<StoragePin>().AsNoTracking().Where(p => images.Any(i => i.Id == p.ImageId))
                .OrderBy(p => p.ImageId).ThenBy(p => p.CollectionId).ThenBy(p => p.PayloadId).ToArrayAsync(),
            Replica = await db.Set<StorageReplica>().AsNoTracking().SingleOrDefaultAsync(r => r.AccountId == account),
            Secondary = await db.Set<StorageReplicaItem>().AsNoTracking().Where(i => i.AccountId == account)
                .OrderBy(i => i.CollectionId).ThenBy(i => i.Path).ThenBy(i => i.PayloadId).ToArrayAsync(),
            Operations = await db.Set<StorageRecoveryEvent>().Where(e => e.AccountId == account && e.ImageId != null)
                .OrderBy(e => e.Id).Select(e => new { e.Id,e.ImageId,e.Correlation,e.SourceGeneration,e.SourceEntry,e.CopyTarget,e.RetryOf,e.Result }).ToArrayAsync(),
            Promotion = await db.Set<StoragePromotion>().AsNoTracking().SingleOrDefaultAsync(r => r.AccountId == account),
            Restores = await db.Set<StorageRestore>().AsNoTracking().Where(r => ids.Contains(r.CollectionId) && r.Completed == null)
                .OrderBy(r => r.Id).ToArrayAsync()
        };
        return Fingerprint(System.Text.Json.JsonSerializer.Serialize(state));
    }

    private IQueryable<StorageChange> HistoricalDependencies(Guid account, IQueryable<StorageChange> journal)
    {
        var protectedRevisions = EvidenceDependencies(account,journal).Select(d => d.Sequence);
        return journal.Where(j => protectedRevisions.Contains(j.Sequence));
    }
}
