using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261222000300_DirectoryGroups")]
public sealed class DirectoryGroups : Migration
{
    protected override void Up(MigrationBuilder builder) => builder.Sql("""
        ALTER TABLE DirectoryEvents ADD COLUMN IsGroup INTEGER NOT NULL DEFAULT 0;
        CREATE UNIQUE INDEX UX_DirectoryUserTenant ON DirectoryUsers(TenantId,Id);
        CREATE TABLE DirectoryGroups (
            Id TEXT PRIMARY KEY NOT NULL, TenantId TEXT NOT NULL REFERENCES DirectoryTenants(Id),
            Name TEXT NOT NULL, Description TEXT, Type TEXT NOT NULL CHECK(Type IN ('Security','Microsoft 365')),
            Nickname TEXT NOT NULL COLLATE NOCASE, Rule TEXT, Paused INTEGER NOT NULL,
            CreatedUtc TEXT NOT NULL, DeletedUtc TEXT, Version TEXT NOT NULL,
            UNIQUE(TenantId,Id), CHECK(Rule IS NOT NULL OR Paused=0));
        CREATE UNIQUE INDEX UX_ActiveNickname ON DirectoryGroups(TenantId,Nickname) WHERE DeletedUtc IS NULL;
        CREATE TABLE GroupLinks (
            Id TEXT PRIMARY KEY NOT NULL, TenantId TEXT NOT NULL, GroupId TEXT NOT NULL,
            UserId TEXT, ChildId TEXT, Owner INTEGER NOT NULL,
            FOREIGN KEY(TenantId,GroupId) REFERENCES DirectoryGroups(TenantId,Id) ON DELETE CASCADE,
            FOREIGN KEY(TenantId,UserId) REFERENCES DirectoryUsers(TenantId,Id) ON DELETE CASCADE,
            FOREIGN KEY(TenantId,ChildId) REFERENCES DirectoryGroups(TenantId,Id) ON DELETE CASCADE,
            CHECK((UserId IS NULL) <> (ChildId IS NULL)),
            CHECK(ChildId IS NULL OR (Owner=0 AND GroupId<>ChildId)),
            UNIQUE(GroupId,UserId,Owner), UNIQUE(GroupId,ChildId));
        CREATE INDEX IX_GroupLinks_User ON GroupLinks(TenantId,UserId);
        CREATE INDEX IX_GroupLinks_Child ON GroupLinks(TenantId,ChildId);
        """);
    protected override void Down(MigrationBuilder builder) => builder.Sql("""
        DROP TABLE GroupLinks;
        DROP TABLE DirectoryGroups;
        DROP INDEX UX_DirectoryUserTenant;
        ALTER TABLE DirectoryEvents DROP COLUMN IsGroup;
        """);
}
