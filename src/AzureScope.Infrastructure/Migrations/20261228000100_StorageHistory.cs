using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261228000100_StorageHistory")]
public sealed class StorageHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        ALTER TABLE StorageVersionProtection ADD COLUMN Locked INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE StorageLifecycleRules ADD COLUMN CreationAge INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE StorageReplicationRules ADD COLUMN Cursor INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE StorageReplicationRules ADD COLUMN Revision TEXT NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
        CREATE TABLE StorageConversions (
          AccountId TEXT PRIMARY KEY NOT NULL REFERENCES ComputeResources(Id) ON DELETE CASCADE,
          Revision TEXT NOT NULL, AccountVersion TEXT NOT NULL, Source TEXT NOT NULL, Destination TEXT NOT NULL,
          State TEXT NOT NULL, Requested TEXT NOT NULL, Finished TEXT);
        CREATE TRIGGER PendingStorageConversion BEFORE UPDATE OF Settings ON ComputeResources
        WHEN NEW.Kind='account' AND OLD.Settings<>NEW.Settings AND
          EXISTS(SELECT 1 FROM StorageConversions WHERE AccountId=NEW.Id AND State='Pending')
        BEGIN SELECT RAISE(ABORT,'Resolve the pending conversion first'); END;
        CREATE TABLE StorageReplicas (
          AccountId TEXT PRIMARY KEY NOT NULL REFERENCES ComputeResources(Id) ON DELETE CASCADE,
          Revision TEXT NOT NULL, Synced TEXT NOT NULL, Cursor INTEGER NOT NULL);
        CREATE TABLE StorageReplicaItems (
          AccountId TEXT NOT NULL REFERENCES StorageReplicas(AccountId) ON DELETE CASCADE,
          CollectionId TEXT NOT NULL, PayloadId TEXT NOT NULL, Version TEXT NOT NULL, Path TEXT NOT NULL,
          PRIMARY KEY(AccountId,CollectionId,Path),
          FOREIGN KEY(CollectionId,PayloadId) REFERENCES StoragePayloads(CollectionId,Id) ON DELETE CASCADE);
        CREATE TRIGGER StorageGeoReset AFTER UPDATE OF Settings ON ComputeResources
        WHEN OLD.Kind='account' AND json_extract(OLD.Settings,'$.Redundancy') IS NOT json_extract(NEW.Settings,'$.Redundancy')
        BEGIN DELETE FROM StorageReplicas WHERE AccountId=OLD.Id; END;
        ALTER TABLE StorageCollections ADD COLUMN RestoreStart TEXT;
        ALTER TABLE StorageCollections ADD COLUMN HoldTag TEXT;
        ALTER TABLE StorageCollections ADD COLUMN RootSquash TEXT;
        UPDATE StorageCollections SET RootSquash='NoRootSquash' WHERE Files=1 AND Protocol='NFS';
        CREATE TRIGGER StorageHoldRemove BEFORE DELETE ON StorageCollections
        WHEN OLD.HoldTag IS NOT NULL
        BEGIN SELECT RAISE(ABORT,'Clear the container legal hold first'); END;
        CREATE TRIGGER StorageHoldExpire BEFORE UPDATE OF Expires ON StorageCollections
        WHEN OLD.HoldTag IS NOT NULL AND NEW.Expires IS NOT NULL
        BEGIN SELECT RAISE(ABORT,'Clear the container legal hold first'); END;
        CREATE TRIGGER StorageHoldModify BEFORE UPDATE OF PayloadId,Path,Metadata,ContentType,Expires ON StorageEntries
        WHEN EXISTS(SELECT 1 FROM StorageCollections WHERE Id=OLD.CollectionId AND HoldTag IS NOT NULL)
          AND (NEW.PayloadId IS NOT OLD.PayloadId OR NEW.Path<>OLD.Path OR NEW.Metadata<>OLD.Metadata
               OR NEW.ContentType<>OLD.ContentType OR NEW.Expires IS NOT OLD.Expires)
        BEGIN SELECT RAISE(ABORT,'Container legal hold prevents mutation'); END;
        CREATE TRIGGER StorageHoldDelete BEFORE DELETE ON StorageEntries
        WHEN EXISTS(SELECT 1 FROM StorageCollections WHERE Id=OLD.CollectionId AND HoldTag IS NOT NULL)
        BEGIN SELECT RAISE(ABORT,'Container legal hold prevents deletion'); END;
        CREATE TRIGGER StorageHoldSettings BEFORE UPDATE OF Settings ON ComputeResources
        WHEN NEW.Kind='account' AND json_extract(NEW.Settings,'$.ImmutableVersions')=1
          AND EXISTS(SELECT 1 FROM StorageCollections WHERE AccountId=NEW.Id AND HoldTag IS NOT NULL)
        BEGIN SELECT RAISE(ABORT,'Container legal hold conflicts with version-level immutability'); END;
        CREATE TRIGGER StorageRestoreWindow AFTER UPDATE OF Settings ON ComputeResources
        WHEN NEW.Kind='account' AND json_extract(OLD.Settings,'$.RestoreDays') IS NOT json_extract(NEW.Settings,'$.RestoreDays')
        BEGIN UPDATE StorageCollections SET RestoreStart=NULL WHERE AccountId=NEW.Id; END;
        CREATE TABLE StorageRestores (
          Id TEXT NOT NULL PRIMARY KEY, CollectionId TEXT NOT NULL REFERENCES StorageCollections(Id) ON DELETE CASCADE,
          Path TEXT NOT NULL, Requested TEXT NOT NULL, Boundary INTEGER NOT NULL, AccountVersion TEXT NOT NULL,
          Caller TEXT NOT NULL, Effect TEXT NOT NULL, Completed TEXT);
        CREATE INDEX IX_StorageRestores_CollectionId ON StorageRestores(CollectionId);
        CREATE TABLE StorageChanges (
          Sequence INTEGER PRIMARY KEY AUTOINCREMENT,
          CollectionId TEXT NOT NULL REFERENCES StorageCollections(Id) ON DELETE CASCADE,
          ObjectId TEXT NOT NULL, ViewId TEXT NOT NULL, Version TEXT NOT NULL, PayloadId TEXT,
          Path TEXT NOT NULL, Metadata TEXT NOT NULL, ContentType TEXT NOT NULL, Tier TEXT,
          Recorded TEXT NOT NULL, Operation TEXT NOT NULL);
        CREATE INDEX IX_StorageChanges_CollectionId_Sequence ON StorageChanges(CollectionId,Sequence);
        CREATE INDEX IX_StorageChanges_Payload ON StorageChanges(CollectionId,PayloadId);
        CREATE TRIGGER StorageHistoryRelease BEFORE DELETE ON StoragePayloads
        BEGIN
          UPDATE StorageChanges SET PayloadId=NULL WHERE CollectionId=OLD.CollectionId AND PayloadId=OLD.Id;
        END;
        CREATE TRIGGER StorageRetentionGuard BEFORE UPDATE ON StorageVersionProtection
        WHEN OLD.Locked AND (NOT NEW.Locked OR NEW.RetainUntil IS NULL OR NEW.RetainUntil < OLD.RetainUntil)
        BEGIN SELECT RAISE(ABORT,'Locked retention cannot be shortened'); END;
        CREATE TRIGGER StorageHistoryINSERT AFTER INSERT ON StorageEntries
        WHEN 1 AND EXISTS(SELECT 1 FROM StorageCollections WHERE Id=NEW.CollectionId)
        BEGIN
          INSERT INTO StorageChanges(CollectionId,ObjectId,ViewId,Version,PayloadId,Path,Metadata,ContentType,Tier,Recorded,Operation)
          VALUES(NEW.CollectionId,NEW.ObjectId,NEW.ViewId,NEW.Version,NEW.PayloadId,NEW.Path,NEW.Metadata,
                 NEW.ContentType,NEW.Tier,strftime('%Y-%m-%d %H:%M:%f','now'),CASE WHEN NEW.ViewId=NEW.CollectionId THEN 'Put' ELSE 'Capture' END);
        END;
        CREATE TRIGGER StorageHistoryUPDATE AFTER UPDATE ON StorageEntries
        WHEN NEW.Version<>OLD.Version AND EXISTS(SELECT 1 FROM StorageCollections WHERE Id=NEW.CollectionId)
        BEGIN
          INSERT INTO StorageChanges(CollectionId,ObjectId,ViewId,Version,PayloadId,Path,Metadata,ContentType,Tier,Recorded,Operation)
          VALUES(NEW.CollectionId,NEW.ObjectId,NEW.ViewId,NEW.Version,NEW.PayloadId,NEW.Path,NEW.Metadata,
                 NEW.ContentType,NEW.Tier,strftime('%Y-%m-%d %H:%M:%f','now'),CASE WHEN NEW.PayloadId IS NOT OLD.PayloadId OR NEW.Path<>OLD.Path THEN 'Put'
                  WHEN NEW.Metadata<>OLD.Metadata THEN 'Metadata' ELSE 'Properties' END);
        END;
        CREATE TRIGGER StorageHistoryDELETE AFTER DELETE ON StorageEntries
        WHEN 1 AND EXISTS(SELECT 1 FROM StorageCollections WHERE Id=OLD.CollectionId)
        BEGIN
          INSERT INTO StorageChanges(CollectionId,ObjectId,ViewId,Version,PayloadId,Path,Metadata,ContentType,Tier,Recorded,Operation)
          VALUES(OLD.CollectionId,OLD.ObjectId,OLD.ViewId,OLD.Version,OLD.PayloadId,OLD.Path,OLD.Metadata,
                 OLD.ContentType,OLD.Tier,strftime('%Y-%m-%d %H:%M:%f','now'),'Delete');
        END;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP TRIGGER StorageHistoryINSERT;
        DROP TRIGGER StorageHistoryUPDATE;
        DROP TRIGGER StorageHistoryDELETE;
        DROP TRIGGER StorageHistoryRelease;
        DROP TRIGGER StorageRetentionGuard;
        DROP TRIGGER StorageGeoReset;
        DROP TABLE StorageReplicaItems;
        DROP TRIGGER PendingStorageConversion;
        DROP TABLE StorageConversions;
        DROP TABLE StorageReplicas;
        DROP TRIGGER StorageRestoreWindow;
        DROP TABLE StorageRestores;
        DROP TRIGGER StorageHoldSettings;
        DROP TRIGGER StorageHoldModify;
        DROP TRIGGER StorageHoldDelete;
        DROP TRIGGER StorageHoldExpire;
        DROP TRIGGER StorageHoldRemove;
        ALTER TABLE StorageCollections DROP COLUMN RootSquash;
        ALTER TABLE StorageCollections DROP COLUMN HoldTag;
        ALTER TABLE StorageCollections DROP COLUMN RestoreStart;
        DROP TABLE StorageChanges;
        ALTER TABLE StorageLifecycleRules DROP COLUMN CreationAge;
        ALTER TABLE StorageReplicationRules DROP COLUMN Revision;
        ALTER TABLE StorageReplicationRules DROP COLUMN Cursor;
        ALTER TABLE StorageVersionProtection DROP COLUMN Locked;
        """);
}
