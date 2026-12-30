using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261231000100_StorageCopies")]
public sealed class StorageCopies : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        ALTER TABLE StorageRecoveryEvents ADD COLUMN SourceEntry TEXT;
        ALTER TABLE StorageRecoveryEvents ADD COLUMN CopyTarget TEXT;
        ALTER TABLE StorageRecoveryEvents ADD COLUMN CopyPath TEXT;
        ALTER TABLE StorageRecoveryEvents ADD COLUMN RetryOf TEXT;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            CREATE TEMP TABLE CopyGuard (Count INTEGER CHECK(Count=0));
            INSERT INTO CopyGuard SELECT COUNT(*) FROM StorageRecoveryEvents WHERE SourceEntry IS NOT NULL;
            DROP TABLE CopyGuard;
            ALTER TABLE StorageRecoveryEvents DROP COLUMN RetryOf;
            ALTER TABLE StorageRecoveryEvents DROP COLUMN CopyPath;
            ALTER TABLE StorageRecoveryEvents DROP COLUMN CopyTarget;
            ALTER TABLE StorageRecoveryEvents DROP COLUMN SourceEntry;
            """);
}
