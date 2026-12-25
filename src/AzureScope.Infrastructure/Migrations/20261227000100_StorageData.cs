using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261227000100_StorageData")]
public sealed class StorageData : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TABLE StorageServiceScopes (
          Id TEXT NOT NULL PRIMARY KEY, AccountId TEXT NOT NULL REFERENCES ComputeResources(Id) ON DELETE CASCADE,
          Files INTEGER NOT NULL, UNIQUE(AccountId,Files), UNIQUE(Id,AccountId,Files));
        CREATE TABLE StorageCollections (
          Id TEXT PRIMARY KEY NOT NULL, AccountId TEXT NOT NULL REFERENCES ComputeResources(Id) ON DELETE CASCADE,
          Protocol TEXT NOT NULL, Metadata TEXT NOT NULL, Files INTEGER NOT NULL, Name TEXT NOT NULL, Access TEXT NOT NULL, QuotaBytes INTEGER NOT NULL CHECK(QuotaBytes>=0),
          Version TEXT NOT NULL, Created TEXT NOT NULL, Expires TEXT, ServiceId TEXT NOT NULL,
          FOREIGN KEY(ServiceId,AccountId,Files) REFERENCES StorageServiceScopes(Id,AccountId,Files) ON DELETE CASCADE);
        CREATE UNIQUE INDEX IX_StorageCollections_Active ON StorageCollections(AccountId,Files,Name) WHERE Expires IS NULL;
        CREATE INDEX IX_StorageCollections_Account ON StorageCollections(AccountId);
        ALTER TABLE RoleAssignments ADD COLUMN ServiceScopeId TEXT REFERENCES StorageServiceScopes(Id) ON DELETE CASCADE;
        ALTER TABLE RoleAssignments ADD COLUMN CollectionId TEXT REFERENCES StorageCollections(Id) ON DELETE CASCADE;
        CREATE INDEX IX_RoleAssignments_CollectionId ON RoleAssignments(CollectionId);
        CREATE TABLE StoragePayloads (
          CollectionId TEXT NOT NULL REFERENCES StorageCollections(Id) ON DELETE CASCADE, Id TEXT NOT NULL,
          Bytes BLOB NOT NULL, Length INTEGER NOT NULL CHECK(Length=length(Bytes)), PRIMARY KEY(CollectionId,Id));
        CREATE TABLE StorageLifecycleRules (
          Id TEXT PRIMARY KEY NOT NULL, AccountId TEXT NOT NULL REFERENCES ComputeResources(Id) ON DELETE CASCADE,
          Version TEXT NOT NULL, Name TEXT NOT NULL, Prefix TEXT NOT NULL, Action TEXT NOT NULL,
          Scope TEXT NOT NULL, TagKey TEXT, TagValue TEXT, Days INTEGER NOT NULL, Enabled INTEGER NOT NULL, UNIQUE(AccountId,Name));
        CREATE TABLE StorageReplicationRules (
          Id TEXT PRIMARY KEY NOT NULL, SourceId TEXT NOT NULL REFERENCES StorageCollections(Id) ON DELETE CASCADE,
          DestinationId TEXT NOT NULL UNIQUE REFERENCES StorageCollections(Id) ON DELETE CASCADE,
          Prefix TEXT NOT NULL, Created TEXT NOT NULL);
        CREATE TABLE StorageViews (
          CollectionId TEXT NOT NULL REFERENCES StorageCollections(Id) ON DELETE CASCADE, Id TEXT NOT NULL,
          Kind TEXT NOT NULL, Created TEXT NOT NULL, PRIMARY KEY(CollectionId,Id));
        CREATE TABLE StorageEntries (
          Id TEXT PRIMARY KEY NOT NULL, ObjectId TEXT NOT NULL, CollectionId TEXT NOT NULL, ViewId TEXT NOT NULL,
          Metadata TEXT NOT NULL, PayloadId TEXT, Path TEXT NOT NULL, PathKey TEXT NOT NULL, ContentType TEXT NOT NULL, Length INTEGER NOT NULL,
          Tier TEXT, PendingTier TEXT, Versioned INTEGER NOT NULL, Created TEXT NOT NULL, Modified TEXT NOT NULL, Expires TEXT, Version TEXT NOT NULL,
          FOREIGN KEY(CollectionId,ViewId) REFERENCES StorageViews(CollectionId,Id) ON DELETE CASCADE,
          FOREIGN KEY(CollectionId,PayloadId) REFERENCES StoragePayloads(CollectionId,Id),
          UNIQUE(CollectionId,ViewId,PathKey));
        CREATE TABLE StorageVersionProtection (
          EntryId TEXT PRIMARY KEY NOT NULL REFERENCES StorageEntries(Id) ON DELETE RESTRICT, LegalHold INTEGER NOT NULL, RetainUntil TEXT);
        CREATE TABLE StorageIndexTags (
          EntryId TEXT NOT NULL REFERENCES StorageEntries(Id) ON DELETE CASCADE,
          Key TEXT NOT NULL, Value TEXT NOT NULL, PRIMARY KEY(EntryId,Key));
        CREATE INDEX IX_StorageEntries_Payload ON StorageEntries(CollectionId,PayloadId);
        CREATE TRIGGER StoragePolicyPrerequisites BEFORE UPDATE OF Settings ON ComputeResources
        WHEN NEW.Kind='account' AND (
          EXISTS (SELECT 1 FROM StorageReplicationRules r JOIN StorageCollections c ON c.Id=r.SourceId
                  WHERE c.AccountId=NEW.Id AND (coalesce(json_extract(NEW.Settings,'$.Versioning'),0)=0
                                               OR coalesce(json_extract(NEW.Settings,'$.ChangeFeed'),0)=0))
          OR EXISTS (SELECT 1 FROM StorageReplicationRules r JOIN StorageCollections c ON c.Id=r.DestinationId
                     WHERE c.AccountId=NEW.Id AND coalesce(json_extract(NEW.Settings,'$.Versioning'),0)=0)
          OR (json_extract(OLD.Settings,'$.Redundancy')='LRS' AND json_extract(NEW.Settings,'$.Redundancy')='GRS'
              AND EXISTS (SELECT 1 FROM StorageEntries e JOIN StorageCollections c ON c.Id=e.CollectionId
                          WHERE c.AccountId=NEW.Id AND e.Tier='Archive')))
        BEGIN SELECT RAISE(ABORT,'Storage policy prerequisites changed'); END;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP TRIGGER StoragePolicyPrerequisites;
        DELETE FROM RoleAssignments WHERE CollectionId IS NOT NULL OR ServiceScopeId IS NOT NULL;
        ALTER TABLE RoleAssignments DROP COLUMN ServiceScopeId;
        DROP INDEX IX_RoleAssignments_CollectionId;
        ALTER TABLE RoleAssignments DROP COLUMN CollectionId;
        DROP TABLE StorageReplicationRules;
        DROP TABLE StorageLifecycleRules;
        DROP TABLE StorageVersionProtection;
        DROP TABLE StorageIndexTags;
        DROP TABLE StorageEntries;
        DROP TABLE StorageViews;
        DROP TABLE StoragePayloads;
        DROP TABLE StorageCollections;
        DROP TABLE StorageServiceScopes;
        """);
}
