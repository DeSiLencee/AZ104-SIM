using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261223000200_CustomRoles")]
public sealed class CustomRoles : Migration
{
    protected override void Up(MigrationBuilder builder)=>builder.Sql("""
        CREATE TABLE CustomRoles(
            Id TEXT PRIMARY KEY NOT NULL,
            TenantId TEXT NOT NULL REFERENCES DirectoryTenants(Id),
            SubscriptionId TEXT NOT NULL REFERENCES Subscriptions(Id),
            NameKey TEXT NOT NULL, Json TEXT NOT NULL, Version TEXT NOT NULL,
            CreatedUtc TEXT NOT NULL, ModifiedUtc TEXT NOT NULL,
            UNIQUE(TenantId,NameKey));
        CREATE INDEX IX_RoleAssignments_RoleId ON RoleAssignments(RoleId);
        """);
    protected override void Down(MigrationBuilder builder)=>builder.Sql("DROP INDEX IX_RoleAssignments_RoleId; DROP TABLE CustomRoles;");
}
