using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261225000100_StorageAccounts")]
public sealed class StorageAccounts:Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)=>migrationBuilder.Sql("""
        -- SQLite requires a rebuild to extend the discriminator constraint.
        -- Preserve direct grants before the old table's cascading delete.
        CREATE TEMP TABLE AccountGrants AS SELECT * FROM RoleAssignments WHERE ComputeId IS NOT NULL;
        CREATE TABLE AssetsNext (
            Id TEXT NOT NULL PRIMARY KEY, Kind TEXT NOT NULL CHECK(Kind IN ('vm','disk','nic','ip','set','account')),
            GroupId TEXT NOT NULL REFERENCES ResourceGroups(Id) ON DELETE RESTRICT,
            Name TEXT NOT NULL COLLATE NOCASE, Location TEXT NOT NULL, Zone INTEGER NOT NULL,
            CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL, ViewedUtc TEXT, Version TEXT NOT NULL,
            Tags TEXT NOT NULL, ParentId TEXT REFERENCES AssetsNext(Id) ON DELETE RESTRICT,
            DeleteWithVm INTEGER NOT NULL,
            Image TEXT, Size TEXT, Username TEXT, Authentication TEXT, Power TEXT,
            GiB INTEGER, Storage TEXT, Os TEXT, Lun INTEGER, Cache TEXT,
            SubnetId TEXT REFERENCES Subnets(Id) ON DELETE RESTRICT,
            NsgId TEXT REFERENCES Networks(Id) ON DELETE RESTRICT,
            PublicId TEXT REFERENCES AssetsNext(Id) ON DELETE RESTRICT,
            PrivateIp TEXT, Static INTEGER, "Primary" INTEGER, Accelerated INTEGER,
            Address TEXT, FaultDomains INTEGER, UpdateDomains INTEGER,
            UNIQUE(GroupId,Kind,Name), UNIQUE(ParentId,Lun), UNIQUE(SubnetId,PrivateIp), UNIQUE(PublicId), UNIQUE(Address));
        INSERT INTO AssetsNext SELECT * FROM ComputeResources;
        ALTER TABLE AssetsNext ADD COLUMN Settings TEXT
            CHECK(Kind <> 'account' OR (Settings IS NOT NULL AND json_valid(Settings)
                AND length(Name) BETWEEN 3 AND 24 AND Name NOT GLOB '*[^a-z0-9]*'
                AND ParentId IS NULL AND PublicId IS NULL AND SubnetId IS NULL AND NsgId IS NULL));
        UPDATE ComputeResources SET ParentId = NULL, PublicId = NULL;
        DROP TABLE ComputeResources;
        ALTER TABLE AssetsNext RENAME TO ComputeResources;
        INSERT INTO RoleAssignments SELECT * FROM AccountGrants WHERE Id NOT IN (SELECT Id FROM RoleAssignments);
        DROP TABLE AccountGrants;
        CREATE UNIQUE INDEX IX_Storage_Name ON ComputeResources(Name) WHERE Kind = 'account';
        CREATE UNIQUE INDEX IX_Compute_Primary ON ComputeResources(ParentId) WHERE "Primary" = 1;
        CREATE INDEX IX_Compute_Nsg ON ComputeResources(NsgId);
        """);
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        -- The CHECK fails atomically if a learner has created any storage accounts.
        CREATE TEMP TABLE RequireEmptyStorage (Count INTEGER CHECK(Count = 0));
        INSERT INTO RequireEmptyStorage SELECT COUNT(*) FROM ComputeResources WHERE Kind = 'account';
        DROP TABLE RequireEmptyStorage;
        DROP INDEX IX_Storage_Name;
        ALTER TABLE ComputeResources DROP COLUMN Settings;
        """);
}
