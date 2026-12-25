using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

internal static class StorageDataMapping
{
    internal static void Configure(ModelBuilder model)
    {
        var protection = model.Entity<StorageVersionProtection>().ToTable("StorageVersionProtection");
        protection.HasKey(p => p.EntryId);
        protection.HasOne<StorageEntry>().WithOne().HasForeignKey<StorageVersionProtection>(p => p.EntryId).OnDelete(DeleteBehavior.Restrict);
        var tag = model.Entity<StorageIndexTag>().ToTable("StorageIndexTags");
        tag.HasKey(t => new { t.EntryId,t.Key });
        tag.HasOne<StorageEntry>().WithMany().HasForeignKey(t => t.EntryId);
        var rule = model.Entity<StorageLifecycleRule>().ToTable("StorageLifecycleRules");
        rule.HasOne<StorageAccount>().WithMany().HasForeignKey(r => r.AccountId);
        rule.HasIndex(r => new { r.AccountId, r.Name }).IsUnique();
        rule.Property(r => r.Version).IsConcurrencyToken();
        var replication = model.Entity<StorageReplicationRule>().ToTable("StorageReplicationRules");
        replication.HasOne<StorageCollection>().WithMany().HasForeignKey(r => r.SourceId);
        replication.HasOne<StorageCollection>().WithMany().HasForeignKey(r => r.DestinationId);
        replication.HasIndex(r => r.DestinationId).IsUnique();
        var service = model.Entity<StorageServiceScope>().ToTable("StorageServiceScopes");
        service.HasOne<StorageAccount>().WithMany().HasForeignKey(s => s.AccountId);
        service.HasIndex(s => new { s.AccountId,s.Files }).IsUnique();
        service.HasAlternateKey(s => new { s.Id,s.AccountId,s.Files });
        var collection = model.Entity<StorageCollection>().ToTable("StorageCollections");
        collection.HasOne<StorageAccount>().WithMany().HasForeignKey(c => c.AccountId);
        collection.HasOne<StorageServiceScope>().WithMany().HasForeignKey(c => new { c.ServiceId,c.AccountId,c.Files })
            .HasPrincipalKey(s => new { s.Id,s.AccountId,s.Files });
        collection.HasIndex(c => new { c.AccountId, c.Files, c.Name }).IsUnique().HasFilter("Expires IS NULL");
        collection.Property(c => c.Version).IsConcurrencyToken();
        var payload = model.Entity<StoragePayload>().ToTable("StoragePayloads");
        payload.HasKey(p => new { p.CollectionId, p.Id });
        payload.HasOne<StorageCollection>().WithMany().HasForeignKey(p => p.CollectionId);
        var view = model.Entity<StorageView>().ToTable("StorageViews");
        view.HasKey(v => new { v.CollectionId, v.Id });
        view.HasOne<StorageCollection>().WithMany().HasForeignKey(v => v.CollectionId);
        var entry = model.Entity<StorageEntry>().ToTable("StorageEntries");
        entry.HasOne<StorageView>().WithMany().HasForeignKey(e => new { e.CollectionId, e.ViewId });
        entry.HasOne<StoragePayload>().WithMany().HasForeignKey(e => new { e.CollectionId, e.PayloadId })
            .OnDelete(DeleteBehavior.NoAction);
        entry.HasIndex(e => new { e.CollectionId, e.ViewId, e.PathKey }).IsUnique();
        entry.Property(e => e.Version).IsConcurrencyToken();
    }
}
