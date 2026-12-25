using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

public sealed class LifecycleCandidate
{
    public StorageCollection Collection { get; init; } = null!;
    public StorageEntry Entry { get; init; } = null!;
}

public sealed class StoragePolicies(AppDbContext db, TimeProvider clock)
{
    public static void ValidateRule(StorageSettings settings, StorageLifecycleRule rule)
    {
        if (rule.TagKey != null) StorageIndexTag.Validate(rule.TagKey,rule.TagValue ?? "");
        if (settings is not { Performance: "Standard", Kind: "StorageV2", Hns: false } ||
            rule.Name.Length is < 1 or > 256 || rule.Name.Any(c => !char.IsAsciiLetterOrDigit(c)) ||
            rule.Prefix.Length > 1024 || rule.Prefix.Any(char.IsControl) || rule.Days is < 0 or > 36500 ||
            rule.Scope is not ("Current" or "Version" or "Blob snapshot") || rule.Scope != "Current" && rule.TagKey != null ||
            rule.Action is not ("Cool" or "Cold" or "Archive" or "Delete") ||
            rule.Action == "Archive" && settings.Redundancy is not ("LRS" or "GRS"))
            throw new InvalidDataException("Use an alphanumeric rule name and an eligible current block blob action.");
    }

    public IQueryable<LifecycleCandidate> Candidates(StorageAccount account, StorageLifecycleRule rule, int advanceDays)
    {
        ValidateRule(account.Settings, rule);
        if (advanceDays is < 0 or > 36500) throw new InvalidDataException("Choose a local preview offset of 0–36500 days.");
        var cutoff = clock.GetUtcNow().UtcDateTime.AddDays(advanceDays - rule.Days);
        var source = from c in db.Set<StorageCollection>() join e in db.Set<StorageEntry>() on c.Id equals e.CollectionId
            join view in db.Set<StorageView>() on new { e.CollectionId, Id = e.ViewId } equals new { view.CollectionId, view.Id }
            where rule.AccountId == account.Id && rule.Enabled && !account.Settings.ImmutableVersions && c.AccountId == account.Id &&
                !c.Files && c.Expires == null && e.PayloadId != null && e.Expires == null &&
                (rule.Scope == "Current" ? view.Id == c.Id && e.Modified < cutoff : view.Kind == rule.Scope && view.Created < cutoff) &&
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
            (rule.Action != "Cool" || (item.Entry.Tier ?? account.Settings.Tier) == "Hot"));
    }

    public async Task<StorageReplicationRule> Connect(StorageAccount source, StorageCollection from,
        StorageAccount destination, StorageCollection to, string prefix)
    {
        if (db.Database.CurrentTransaction == null) throw new InvalidOperationException("Storage transaction required.");
        static bool Eligible(StorageAccount a) => !a.Settings.Hns && a.Settings.Versioning &&
            !a.Settings.ImmutableVersions && (a.Settings.Kind == "BlockBlobStorage" || a.Settings is { Kind: "StorageV2", Performance: "Standard" });
        if (source.Id == destination.Id || !Eligible(source) || !Eligible(destination) || !source.Settings.ChangeFeed ||
            from.AccountId != source.Id || to.AccountId != destination.Id || from.Files || to.Files ||
            from.Expires != null || to.Expires != null || prefix.Length > 1024 || prefix.Any(char.IsControl))
            throw new InvalidDataException("Replication requires distinct eligible accounts, active containers, source change feed and versioning on both accounts.");
        var links = from r in db.Set<StorageReplicationRule>()
            join s in db.Set<StorageCollection>() on r.SourceId equals s.Id
            join d in db.Set<StorageCollection>() on r.DestinationId equals d.Id
            select new { Source = s.AccountId, Destination = d.AccountId, r.SourceId, r.DestinationId };
        if (await links.AnyAsync(r => r.Source == destination.Id || r.Destination == source.Id ||
            r.SourceId == from.Id || r.DestinationId == to.Id))
            throw new InvalidDataException("The local profile supports one rule per container and independent source and destination accounts.");
        var rule = new StorageReplicationRule { SourceId = from.Id, DestinationId = to.Id, Prefix = prefix, Created = clock.GetUtcNow().UtcDateTime };
        db.Add(rule);
        return rule;
    }
}
