using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261222000100_Directory")]
public sealed class DirectoryFoundation : Migration
{
    protected override void Up(MigrationBuilder builder) => builder.Sql("""
        CREATE TABLE DirectoryTenants (
            Id TEXT PRIMARY KEY NOT NULL REFERENCES Tenants(Id) ON DELETE RESTRICT,
            DisplayName TEXT NOT NULL, Domain TEXT NOT NULL, CreatedUtc TEXT NOT NULL, Version TEXT NOT NULL);
        CREATE TABLE DirectoryUsers (
            Id TEXT PRIMARY KEY NOT NULL, TenantId TEXT NOT NULL REFERENCES DirectoryTenants(Id) ON DELETE RESTRICT,
            Upn TEXT COLLATE NOCASE NOT NULL, DisplayName TEXT NOT NULL, Nickname TEXT NOT NULL,
            ExternalEmail TEXT, AcceptedUtc TEXT, Enabled INTEGER NOT NULL, RequireChange INTEGER NOT NULL,
            ResetUtc TEXT, CreatedUtc TEXT NOT NULL, DeletedUtc TEXT, Profile TEXT NOT NULL,
            ManagerId TEXT REFERENCES DirectoryUsers(Id) ON DELETE RESTRICT, Version TEXT NOT NULL,
            CHECK (ManagerId IS NULL OR ManagerId <> Id));
        CREATE UNIQUE INDEX IX_DirectoryUsers_TenantId_Upn ON DirectoryUsers(TenantId, Upn) WHERE DeletedUtc IS NULL;
        CREATE INDEX IX_DirectoryUsers_ManagerId ON DirectoryUsers(ManagerId);
        CREATE TABLE DirectoryEvents (
            Id TEXT PRIMARY KEY NOT NULL, TenantId TEXT NOT NULL REFERENCES DirectoryTenants(Id) ON DELETE RESTRICT,
            TargetId TEXT NOT NULL, CorrelationId TEXT NOT NULL, TimestampUtc TEXT NOT NULL, Activity TEXT NOT NULL);
        CREATE INDEX IX_DirectoryEvents_TenantId_TimestampUtc ON DirectoryEvents(TenantId, TimestampUtc);
        """);
    protected override void Down(MigrationBuilder builder) => builder.Sql("""
        DROP TABLE DirectoryEvents;
        DROP TABLE DirectoryUsers;
        DROP TABLE DirectoryTenants;
        """);
}
