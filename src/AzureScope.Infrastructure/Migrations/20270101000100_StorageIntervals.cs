using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20270101000100_StorageIntervals")]
public sealed class StorageIntervals : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        ALTER TABLE StorageRecoveryEvents ADD COLUMN SourceGeneration TEXT;
        CREATE TABLE StorageRecording(
          AccountId TEXT PRIMARY KEY NOT NULL REFERENCES ComputeResources(Id) ON DELETE CASCADE,
          Start INTEGER NOT NULL, Boundary INTEGER NOT NULL CHECK(Boundary>=Start), Revision INTEGER NOT NULL DEFAULT 0);
        INSERT INTO StorageRecording(AccountId,Start,Boundary) SELECT Id,s,s FROM ComputeResources
          CROSS JOIN (SELECT COALESCE((SELECT seq FROM sqlite_sequence WHERE name='StorageChanges'),0) AS s)
          WHERE Kind='account';
        CREATE TRIGGER BeginStorageRecording AFTER INSERT ON ComputeResources WHEN NEW.Kind='account'
        BEGIN
          INSERT INTO StorageRecording(AccountId,Start,Boundary) SELECT NEW.Id,s,s FROM
            (SELECT COALESCE((SELECT seq FROM sqlite_sequence WHERE name='StorageChanges'),0) AS s);
        END;
        CREATE TRIGGER MarkStorageMutation BEFORE INSERT ON StorageDirty
        BEGIN
          UPDATE StorageRecording SET Revision=Revision+1
            WHERE AccountId=(SELECT AccountId FROM StorageCollections WHERE Id=NEW.CollectionId);
        END;
        CREATE TRIGGER AdvanceStorageRecording AFTER INSERT ON StorageChanges
        BEGIN
          UPDATE StorageRecording SET Boundary=MAX(Boundary,NEW.Sequence)
            WHERE AccountId=(SELECT AccountId FROM StorageCollections WHERE Id=NEW.CollectionId);
        END;
        CREATE TABLE StorageIntervalLoss(
          AccountId TEXT NOT NULL REFERENCES StorageRecording(AccountId) ON DELETE CASCADE,
          Sequence INTEGER NOT NULL, CollectionId TEXT NOT NULL, Reason TEXT NOT NULL,
          PRIMARY KEY(AccountId,Sequence));
        CREATE TRIGGER MissingStorageRevision BEFORE DELETE ON StorageChanges
        BEGIN
          INSERT OR IGNORE INTO StorageIntervalLoss
            SELECT r.AccountId,OLD.Sequence,c.Id,'Missing' FROM StorageCollections c
            JOIN StorageRecording r ON r.AccountId=c.AccountId
            WHERE c.Id=OLD.CollectionId AND OLD.Sequence>r.Start;
        END;
        CREATE TRIGGER EndStorageGeneration BEFORE DELETE ON StorageCollections
        BEGIN
          UPDATE StorageRecording SET Revision=Revision+1 WHERE AccountId=OLD.AccountId;
          INSERT OR IGNORE INTO StorageIntervalLoss
            SELECT r.AccountId,j.Sequence,OLD.Id,'Generation removed' FROM StorageChanges j
            JOIN StorageRecording r ON r.AccountId=OLD.AccountId
            WHERE j.CollectionId=OLD.Id AND j.Sequence>r.Start;
        END;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP TRIGGER EndStorageGeneration;
        DROP TRIGGER MissingStorageRevision;
        DROP TRIGGER AdvanceStorageRecording;
        DROP TRIGGER MarkStorageMutation;
        DROP TRIGGER BeginStorageRecording;
        DROP TABLE StorageIntervalLoss;
        DROP TABLE StorageRecording;
        ALTER TABLE StorageRecoveryEvents DROP COLUMN SourceGeneration;
        """);
}
