using AzureScope.Core.Compute;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Infrastructure;

internal static class StorageDataMapping
{
    internal static void Configure(ModelBuilder model)
    {
        var attempt = model.Entity<StorageAttempt>().ToTable("StorageAttempts");
        attempt.HasOne<StorageReplicationRule>().WithMany().HasForeignKey(x => x.RuleId);
        attempt.HasIndex(x => new { x.RuleId,x.Sequence });
        var recovery = model.Entity<StorageRecoveryEvent>().ToTable("StorageRecoveryEvents");
        recovery.HasOne<StorageAccount>().WithMany().HasForeignKey(x => x.AccountId);
        recovery.HasIndex(x => new { x.ImageId,x.EntryId }).IsUnique();
        var image = model.Entity<StorageImage>().ToTable("StorageImages");
        image.HasOne<StorageAccount>().WithMany().HasForeignKey(x => x.AccountId);
        image.HasIndex(x => x.AccountId).IsUnique().HasFilter("Safeguard=0");
        var pin = model.Entity<StoragePin>().ToTable("StoragePins");
        pin.HasKey(x => new { x.ImageId, x.CollectionId, x.PayloadId });
        pin.HasOne<StorageImage>().WithMany().HasForeignKey(x => x.ImageId);
        pin.HasOne<StoragePayload>().WithMany().HasForeignKey(x => new { x.CollectionId, x.PayloadId });
        var promotion = model.Entity<StoragePromotion>().ToTable("StoragePromotions");
        promotion.HasKey(x => x.AccountId);
        promotion.Property(x => x.Revision).IsConcurrencyToken();
        promotion.HasOne<StorageAccount>().WithOne().HasForeignKey<StoragePromotion>(x => x.AccountId);
        var conversion = model.Entity<StorageConversion>().ToTable("StorageConversions");
        conversion.HasKey(x => x.AccountId);
        conversion.Property(x => x.Revision).IsConcurrencyToken();
        conversion.HasOne<StorageAccount>().WithOne().HasForeignKey<StorageConversion>(x => x.AccountId);
        var restore = model.Entity<StorageRestore>().ToTable("StorageRestores");
        restore.HasOne<StorageCollection>().WithMany().HasForeignKey(x => x.CollectionId);
        restore.Property(x => x.Completed).IsConcurrencyToken();
        var replica = model.Entity<StorageReplica>().ToTable("StorageReplicas");
        replica.HasKey(r => r.AccountId);
        replica.Property(r => r.Revision).IsConcurrencyToken();
        replica.HasOne<StorageAccount>().WithOne().HasForeignKey<StorageReplica>(r => r.AccountId);
        var item = model.Entity<StorageReplicaItem>().ToTable("StorageReplicaItems");
        item.HasKey(x => new { x.AccountId, x.CollectionId, x.Path });
        item.HasOne<StorageReplica>().WithMany().HasForeignKey(x => x.AccountId);
        item.HasOne<StoragePayload>().WithMany().HasForeignKey(x => new { x.CollectionId, x.PayloadId });
        var change = model.Entity<StorageChange>().ToTable("StorageChanges");
        change.HasKey(x => x.Sequence);
        change.HasOne<StorageCollection>().WithMany().HasForeignKey(x => x.CollectionId);
        change.HasIndex(x => new { x.CollectionId, x.Sequence });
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
        replication.Property(r => r.Cursor).IsConcurrencyToken();
        replication.Property(r => r.Revision).IsConcurrencyToken();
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
