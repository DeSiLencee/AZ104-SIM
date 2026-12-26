using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed class LifecycleCandidate
{
    public StorageCollection Collection { get; init; } = null!;
    public StorageEntry Entry { get; init; } = null!;
}

public sealed partial class StoragePolicies(AppDbContext db, TimeProvider clock)
{
    public static void ValidateRule(StorageSettings settings, StorageLifecycleRule rule)
    {
        if (rule.TagKey != null) StorageIndexTag.Validate(rule.TagKey,rule.TagValue ?? "");
        if (settings is not { Performance: "Standard", Kind: "StorageV2", Hns: false } ||
            rule.Name.Length is < 1 or > 256 || rule.Name.Any(c => !char.IsAsciiLetterOrDigit(c)) ||
            rule.Prefix.Length > 1024 || rule.Prefix.Any(char.IsControl) || rule.Days is < 0 or > 36500 ||
            rule.Scope is not ("Current" or "Version" or "Blob snapshot") || rule.Scope != "Current" && rule.TagKey != null ||
            rule.Action is not ("Cool" or "Cold" or "Archive" or "Delete") ||
            rule.Action == "Archive" && (settings.ImmutableVersions || settings.Redundancy is not ("LRS" or "GRS")))
            throw new InvalidDataException("Use an alphanumeric rule name and an eligible current block blob action.");
    }

    public IQueryable<LifecycleCandidate> Candidates(StorageAccount account, StorageLifecycleRule rule, int advanceDays)
    {
        ValidateRule(account.Settings, rule);
        if (advanceDays is < 0 or > 36500) throw new InvalidDataException("Choose a local preview offset of 0–36500 days.");
        var now = clock.GetUtcNow().UtcDateTime;
        var cutoff = now.AddDays(advanceDays - rule.Days);
        var source = from c in db.Set<StorageCollection>() join e in db.Set<StorageEntry>() on c.Id equals e.CollectionId
            join view in db.Set<StorageView>() on new { e.CollectionId, Id = e.ViewId } equals new { view.CollectionId, view.Id }
            where rule.AccountId == account.Id && rule.Enabled && !account.Settings.ImmutableVersions && c.AccountId == account.Id &&
                !c.Files && c.Expires == null && (rule.Action != "Delete" || c.HoldTag == null) && e.PayloadId != null && e.Expires == null && e.PendingTier == null &&
                !db.Set<StorageVersionProtection>().Any(p => p.EntryId == e.Id && (p.LegalHold || p.RetainUntil > now)) &&
                (rule.Scope == "Current" ? view.Id == c.Id && (rule.CreationAge ? e.Created : e.Modified) < cutoff : view.Kind == rule.Scope && view.Created < cutoff) &&
                (rule.TagKey == null || db.Set<StorageIndexTag>().Any(t => t.EntryId == e.Id && t.Key == rule.TagKey && t.Value == rule.TagValue)) &&
                (c.Name + "/" + e.Path).Substring(0, rule.Prefix.Length) == rule.Prefix &&
                !db.Set<StorageReplicationRule>().Any(r => r.DestinationId == c.Id)
            select new LifecycleCandidate { Collection = c, Entry = e };
        if (rule.Action == "Delete" && rule.Scope != "Current") return source;
        if (rule.Action == "Delete")
            return source.Where(item => !db.Set<StorageEntry>().Any(e => e.CollectionId == item.Collection.Id &&
                e.PathKey == item.Entry.PathKey && e.ViewId != item.Collection.Id));
        return source.Where(item => (item.Entry.Tier ?? account.Settings.Tier) != rule.Action &&
            (item.Entry.Tier ?? account.Settings.Tier) != "Archive" &&
            (rule.Action != "Archive" || !db.Set<StorageReplicationRule>().Any(r => r.SourceId == item.Collection.Id)) &&
            (rule.Action != "Cool" || (item.Entry.Tier ?? account.Settings.Tier) == "Hot"));
    }

    // Resolve overlap before limiting the preview and again under the execution transaction.
    public async Task<IQueryable<LifecycleCandidate>> Winning(StorageAccount account, StorageLifecycleRule selected, int advance)
    {
        static int Order(string action) => action switch { "Delete" => 0, "Archive" => 1, "Cold" => 2, _ => 3 };
        var matches = Candidates(account,selected,advance);
        var others = await db.Set<StorageLifecycleRule>().AsNoTracking().Where(r => r.AccountId == account.Id &&
            r.Enabled && r.Scope == selected.Scope && r.Id != selected.Id).ToListAsync();
        foreach (var other in others.Where(r => Order(r.Action) < Order(selected.Action)))
        {
            var preferred = Candidates(account,other,advance).Select(x => x.Entry.Id);
            matches = matches.Where(x => !preferred.Contains(x.Entry.Id));
        }
        return matches;
    }

    public async Task<StorageReplicationRule> Connect(StorageAccount source, StorageCollection from,
        StorageAccount destination, StorageCollection to, string prefix, bool includeExisting = false, DateTime? since = null)
    {
        if (db.Database.CurrentTransaction == null) throw new InvalidOperationException("Storage transaction required.");
        static bool Eligible(StorageAccount a) => !a.Settings.Hns && a.Settings.Versioning &&
            !a.Settings.ImmutableVersions && (a.Settings.Kind == "BlockBlobStorage" || a.Settings is { Kind: "StorageV2", Performance: "Standard" });
        if (source.Id == destination.Id || !Eligible(source) || !Eligible(destination) || !source.Settings.ChangeFeed ||
            from.AccountId != source.Id || to.AccountId != destination.Id || from.Files || to.Files ||
            from.Expires != null || to.Expires != null || from.HoldTag != null || to.HoldTag != null || prefix.Length > 1024 || prefix.Any(char.IsControl))
            throw new InvalidDataException("Replication requires distinct eligible accounts, active containers, source change feed and versioning on both accounts.");
        var links = from r in db.Set<StorageReplicationRule>()
            join s in db.Set<StorageCollection>() on r.SourceId equals s.Id
            join d in db.Set<StorageCollection>() on r.DestinationId equals d.Id
            select new { Source = s.AccountId, Destination = d.AccountId, r.SourceId, r.DestinationId };
        if (await links.AnyAsync(r => r.Source == destination.Id || r.Destination == source.Id ||
            r.SourceId == from.Id || r.DestinationId == to.Id))
            throw new InvalidDataException("The local profile supports one rule per container and independent source and destination accounts.");
        var boundary = await db.Set<StorageChange>().Where(e => e.CollectionId == from.Id)
            .MaxAsync(e => (long?)e.Sequence) ?? 0;
        var removed = await db.Database.SqlQuery<long>($"""
            SELECT COALESCE(MAX(ThroughSequence),0) AS Value FROM StorageHistoryLoss WHERE CollectionId={from.Id}
            """).SingleAsync();
        boundary = Math.Max(boundary,removed);
        var rule = new StorageReplicationRule { Cursor = boundary, SourceId = from.Id, DestinationId = to.Id, Prefix = prefix, Created = clock.GetUtcNow().UtcDateTime };
        if (since.HasValue && (!includeExisting || since.Value > clock.GetUtcNow().UtcDateTime))
            throw new InvalidDataException("Select existing versions and a minimum time in the past.");
        if (includeExisting)
        {
            // Existing versions are materialized evidence, including versions from pre-journal upgrades.
            var versions = db.Set<StorageView>().Where(v => v.CollectionId == from.Id && v.Kind == "Version").Select(v => v.Id);
            var seed = await db.Set<StorageEntry>().AsNoTracking().Where(e => e.CollectionId == from.Id &&
                (e.ViewId == from.Id || versions.Contains(e.ViewId)) && e.Expires == null)
                .OrderBy(e => e.Path).ThenBy(e => e.ViewId == from.Id).ThenBy(e => e.Modified).ThenBy(e => e.Id).ToListAsync();
            foreach (var group in seed.GroupBy(e => e.Path))
            {
                if (!group.Key.StartsWith(prefix,StringComparison.Ordinal)) continue;
                if (group.Where(x => x.ViewId != from.Id && (!since.HasValue || x.Modified >= since.Value)).GroupBy(x => x.Modified).Any(x => x.Count() > 1))
                    throw new InvalidDataException("Retained versions have an ambiguous order. Narrow the baseline to a verifiable interval.");
                foreach (var e in group)
                {
                    if (since.HasValue && e.Modified < since.Value) continue;
                    if (e.PayloadId == null || !await db.Set<StoragePayload>().AnyAsync(x => x.CollectionId == from.Id && x.Id == e.PayloadId))
                        throw new InvalidDataException("A historical source payload is missing. Narrow the baseline.");
                    db.Add(new StorageChange
                    {
                        CollectionId = from.Id, ViewId = from.Id, ObjectId = e.ObjectId, Version = e.Version,
                        Path = e.Path, PayloadId = e.PayloadId, ContentType = e.ContentType, Metadata = e.Metadata,
                        Tier = e.Tier, Operation = "Baseline", Recorded = rule.Created
                    });
                }
                if (group.All(e => e.ViewId != from.Id) && group.Any(e => !since.HasValue || e.Modified >= since.Value))
                    db.Add(new StorageChange
                    {
                        CollectionId = from.Id, ViewId = from.Id, Path = group.Key,
                        ObjectId = group.Last().ObjectId, Version = group.Last().Version,
                        Operation = "Delete", Recorded = rule.Created
                    });
            }
        }
        db.Add(rule);
        return rule;
    }
}
