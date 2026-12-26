using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261230000100_StorageRecovery")]
public sealed class StorageRecovery : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        ALTER TABLE StorageImages ADD COLUMN Digest TEXT;
        ALTER TABLE StoragePromotions ADD COLUMN Review TEXT;
        CREATE TABLE StorageRecoveryEvents(
          Id TEXT PRIMARY KEY NOT NULL, AccountId TEXT NOT NULL REFERENCES ComputeResources(Id) ON DELETE CASCADE,
          Correlation TEXT NOT NULL, ImageId TEXT, EntryId TEXT, Caller TEXT NOT NULL, Action TEXT NOT NULL,
          Result TEXT NOT NULL, Origin TEXT NOT NULL, Region TEXT NOT NULL, Before TEXT NOT NULL, After TEXT NOT NULL,
          Requested TEXT NOT NULL, Recorded TEXT NOT NULL, Synced TEXT, UNIQUE(ImageId,EntryId));
        CREATE TABLE StorageDirty(
          CollectionId TEXT PRIMARY KEY NOT NULL REFERENCES StorageCollections(Id) ON DELETE CASCADE);
        CREATE TABLE StorageHistoryLoss(
          CollectionId TEXT PRIMARY KEY NOT NULL REFERENCES StorageCollections(Id) ON DELETE CASCADE,
          ThroughSequence INTEGER NOT NULL, Removed INTEGER NOT NULL);
        CREATE TRIGGER HistoryLoss AFTER DELETE ON StorageChanges
        WHEN EXISTS(SELECT 1 FROM StorageCollections WHERE Id=OLD.CollectionId)
        BEGIN
          INSERT INTO StorageHistoryLoss VALUES(OLD.CollectionId,OLD.Sequence,1)
          ON CONFLICT(CollectionId) DO UPDATE SET ThroughSequence=MAX(ThroughSequence,OLD.Sequence),Removed=Removed+1;
        END;
        CREATE TRIGGER DirtyStorageCollectionsINSERT AFTER INSERT ON StorageCollections
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=NEW.Id;
        END;
        CREATE TRIGGER DirtyStorageCollectionsUPDATE AFTER UPDATE ON StorageCollections
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=NEW.Id;
        END;
        CREATE TRIGGER DirtyStorageViewsINSERT AFTER INSERT ON StorageViews
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=NEW.CollectionId;
        END;
        CREATE TRIGGER DirtyStorageViewsUPDATE AFTER UPDATE ON StorageViews
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=NEW.CollectionId;
        END;
        CREATE TRIGGER DirtyStorageViewsDELETE AFTER DELETE ON StorageViews
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=OLD.CollectionId;
        END;
        CREATE TRIGGER DirtyStorageEntriesINSERT AFTER INSERT ON StorageEntries
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=NEW.CollectionId;
        END;
        CREATE TRIGGER DirtyStorageEntriesUPDATE AFTER UPDATE ON StorageEntries
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=NEW.CollectionId;
        END;
        CREATE TRIGGER DirtyStorageEntriesDELETE AFTER DELETE ON StorageEntries
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=OLD.CollectionId;
        END;
        CREATE TRIGGER DirtyStorageIndexTagsINSERT AFTER INSERT ON StorageIndexTags
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=(SELECT CollectionId FROM StorageEntries WHERE Id=NEW.EntryId);
        END;
        CREATE TRIGGER DirtyStorageIndexTagsUPDATE AFTER UPDATE ON StorageIndexTags
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=(SELECT CollectionId FROM StorageEntries WHERE Id=NEW.EntryId);
        END;
        CREATE TRIGGER DirtyStorageIndexTagsDELETE AFTER DELETE ON StorageIndexTags
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=(SELECT CollectionId FROM StorageEntries WHERE Id=OLD.EntryId);
        END;
        CREATE TRIGGER DirtyStorageChangesINSERT AFTER INSERT ON StorageChanges
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=NEW.CollectionId;
        END;
        CREATE TRIGGER DirtyStorageChangesUPDATE AFTER UPDATE ON StorageChanges
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=NEW.CollectionId;
        END;
        CREATE TRIGGER DirtyStorageChangesDELETE AFTER DELETE ON StorageChanges
        BEGIN
          INSERT OR IGNORE INTO StorageDirty SELECT Id FROM StorageCollections WHERE Id=OLD.CollectionId;
        END;
        CREATE TRIGGER RetainOfflineSafeguards BEFORE DELETE ON ComputeResources
        WHEN EXISTS(SELECT 1 FROM StorageImages WHERE AccountId=OLD.Id AND Safeguard=1)
        BEGIN SELECT RAISE(ABORT,'Offline recovery images still belong to this account'); END;
        CREATE TABLE StorageVault(
          CollectionId TEXT NOT NULL, PayloadId TEXT NOT NULL, Bytes BLOB NOT NULL,
          Length INTEGER NOT NULL CHECK(Length=length(Bytes)), PRIMARY KEY(CollectionId,PayloadId));
        CREATE TABLE StorageVaultPins(
          ImageId TEXT NOT NULL REFERENCES StorageImages(Id) ON DELETE CASCADE,
          CollectionId TEXT NOT NULL, PayloadId TEXT NOT NULL, PRIMARY KEY(ImageId,CollectionId,PayloadId),
          FOREIGN KEY(CollectionId,PayloadId) REFERENCES StorageVault(CollectionId,PayloadId));
        CREATE INDEX VaultOwners ON StorageVaultPins(CollectionId,PayloadId);
        CREATE TRIGGER ReleaseVault AFTER DELETE ON StorageVaultPins
        BEGIN
          DELETE FROM StorageVault WHERE CollectionId=OLD.CollectionId AND PayloadId=OLD.PayloadId
            AND NOT EXISTS(SELECT 1 FROM StorageVaultPins WHERE CollectionId=OLD.CollectionId AND PayloadId=OLD.PayloadId);
        END;
        DROP TRIGGER ProtectImage;
        CREATE TRIGGER PreserveImage BEFORE DELETE ON StorageCollections
        WHEN EXISTS(SELECT 1 FROM ComputeResources WHERE Id=OLD.AccountId)
        BEGIN
          INSERT INTO StorageVault(CollectionId,PayloadId,Bytes,Length)
          SELECT p.CollectionId,p.Id,p.Bytes,p.Length FROM StoragePayloads p WHERE p.CollectionId=OLD.Id
            AND EXISTS(SELECT 1 FROM StoragePins s WHERE s.CollectionId=p.CollectionId AND s.PayloadId=p.Id);
          INSERT INTO StorageVaultPins SELECT ImageId,CollectionId,PayloadId FROM StoragePins WHERE CollectionId=OLD.Id;
        END;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TEMP TABLE RequireEmptyVault(Count INTEGER CHECK(Count=0));
        INSERT INTO RequireEmptyVault SELECT COUNT(*) FROM StorageVault;
        DROP TABLE RequireEmptyVault;
        DROP TRIGGER HistoryLoss;
        DROP TABLE StorageHistoryLoss;
        DROP TRIGGER DirtyStorageCollectionsINSERT;
        DROP TRIGGER DirtyStorageCollectionsUPDATE;
        DROP TRIGGER DirtyStorageViewsINSERT;
        DROP TRIGGER DirtyStorageViewsUPDATE;
        DROP TRIGGER DirtyStorageViewsDELETE;
        DROP TRIGGER DirtyStorageEntriesINSERT;
        DROP TRIGGER DirtyStorageEntriesUPDATE;
        DROP TRIGGER DirtyStorageEntriesDELETE;
        DROP TRIGGER DirtyStorageIndexTagsINSERT;
        DROP TRIGGER DirtyStorageIndexTagsUPDATE;
        DROP TRIGGER DirtyStorageIndexTagsDELETE;
        DROP TRIGGER DirtyStorageChangesINSERT;
        DROP TRIGGER DirtyStorageChangesUPDATE;
        DROP TRIGGER DirtyStorageChangesDELETE;
        DROP TABLE StorageDirty;
        DROP TRIGGER PreserveImage;
        DROP TRIGGER RetainOfflineSafeguards;
        DROP TRIGGER ReleaseVault;
        DROP TABLE StorageVaultPins;
        DROP TABLE StorageVault;
        DROP TABLE StorageRecoveryEvents;
        ALTER TABLE StoragePromotions DROP COLUMN Review;
        ALTER TABLE StorageImages DROP COLUMN Digest;
        CREATE TRIGGER ProtectImage BEFORE DELETE ON StorageCollections
        WHEN EXISTS(SELECT 1 FROM ComputeResources WHERE Id=OLD.AccountId) AND EXISTS(
          SELECT 1 FROM StorageImages WHERE AccountId=OLD.AccountId AND instr(Manifest,lower(OLD.Id))>0)
        BEGIN SELECT RAISE(ABORT,'Collection retained for disaster recovery'); END;
        """);
}
