using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261229000100_StorageContinuity")]
public sealed class StorageContinuity : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TABLE StorageAttempts(
          Id TEXT PRIMARY KEY NOT NULL, RuleId TEXT NOT NULL REFERENCES StorageReplicationRules(Id) ON DELETE CASCADE,
          ObjectId TEXT NOT NULL, SourceVersion TEXT NOT NULL, DestinationEntry TEXT, Sequence INTEGER NOT NULL,
          PriorCursor INTEGER NOT NULL, Recorded TEXT NOT NULL, Result TEXT NOT NULL);
        CREATE INDEX RuleAttempts ON StorageAttempts(RuleId,Sequence);
        CREATE TABLE StorageImages(
          Id TEXT PRIMARY KEY NOT NULL, AccountId TEXT NOT NULL REFERENCES ComputeResources(Id) ON DELETE CASCADE,
          Safeguard INTEGER NOT NULL, Manifest TEXT NOT NULL, Created TEXT NOT NULL);
        CREATE UNIQUE INDEX CurrentImage ON StorageImages(AccountId) WHERE Safeguard=0;
        CREATE TABLE StoragePins(
          ImageId TEXT NOT NULL REFERENCES StorageImages(Id) ON DELETE CASCADE,
          CollectionId TEXT NOT NULL, PayloadId TEXT NOT NULL, PRIMARY KEY(ImageId,CollectionId,PayloadId),
          FOREIGN KEY(CollectionId,PayloadId) REFERENCES StoragePayloads(CollectionId,Id) ON DELETE CASCADE);
        CREATE INDEX StoragePinReferences ON StoragePins(CollectionId,PayloadId);
        CREATE TABLE StoragePromotions(
          AccountId TEXT PRIMARY KEY NOT NULL REFERENCES ComputeResources(Id) ON DELETE CASCADE,
          Revision TEXT NOT NULL, AccountVersion TEXT NOT NULL, Checkpoint TEXT NOT NULL, ConfirmedSequence INTEGER NOT NULL,
          Mode TEXT NOT NULL, Origin TEXT NOT NULL, State TEXT NOT NULL, Requested TEXT NOT NULL);
        CREATE TRIGGER ProtectPinnedContent BEFORE DELETE ON StoragePayloads
        WHEN EXISTS(SELECT 1 FROM StorageCollections WHERE Id=OLD.CollectionId)
          AND EXISTS(SELECT 1 FROM StoragePins WHERE CollectionId=OLD.CollectionId AND PayloadId=OLD.Id)
        BEGIN SELECT RAISE(ABORT,'Content retained by a regional image'); END;
        CREATE TRIGGER ResetImage AFTER DELETE ON StorageReplicas
        BEGIN DELETE FROM StorageImages WHERE AccountId=OLD.AccountId AND Safeguard=0; END;
        CREATE TRIGGER PendingPromotion BEFORE UPDATE OF Settings ON ComputeResources
        WHEN OLD.Settings<>NEW.Settings AND EXISTS(SELECT 1 FROM StoragePromotions WHERE AccountId=OLD.Id AND State='Pending')
        BEGIN SELECT RAISE(ABORT,'Resolve the pending failover first'); END;
        CREATE TRIGGER ProtectPromotion BEFORE DELETE ON ComputeResources
        WHEN EXISTS(SELECT 1 FROM StoragePromotions WHERE AccountId=OLD.Id AND State='Pending')
        BEGIN SELECT RAISE(ABORT,'Cancel the pending failover first'); END;
        CREATE TRIGGER ProtectImage BEFORE DELETE ON StorageCollections
        WHEN EXISTS(SELECT 1 FROM ComputeResources WHERE Id=OLD.AccountId) AND EXISTS(
          SELECT 1 FROM StorageImages WHERE AccountId=OLD.AccountId AND instr(Manifest,lower(OLD.Id))>0)
        BEGIN SELECT RAISE(ABORT,'Collection retained for disaster recovery'); END;
        ALTER TABLE StorageChanges ADD COLUMN Feed INTEGER NOT NULL DEFAULT 0;
        CREATE TRIGGER RecordFeed AFTER INSERT ON StorageChanges
        WHEN NEW.ViewId=NEW.CollectionId AND NEW.Operation<>'Baseline' AND EXISTS(
          SELECT 1 FROM StorageCollections c JOIN ComputeResources a ON c.AccountId=a.Id
          WHERE c.Id=NEW.CollectionId AND c.Files=0 AND json_extract(a.Settings,'$.ChangeFeed')=1)
        BEGIN UPDATE StorageChanges SET Feed=1 WHERE Sequence=NEW.Sequence; END;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP TRIGGER ProtectImage;
        DROP TRIGGER ProtectPromotion;
        DROP TRIGGER PendingPromotion;
        DROP TRIGGER ProtectPinnedContent;
        DROP TRIGGER ResetImage;
        DROP TABLE StoragePromotions;
        DROP TABLE StoragePins;
        DROP TABLE StorageAttempts;
        DROP TABLE StorageImages;
        DROP TRIGGER RecordFeed;
        ALTER TABLE StorageChanges DROP COLUMN Feed;
        """);
}
