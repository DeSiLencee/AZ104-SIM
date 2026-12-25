using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261223000100_RoleAssignments")]
public sealed class RoleAssignments : Migration
{
    protected override void Up(MigrationBuilder builder) => builder.Sql("""
        CREATE TABLE RoleAssignments (
          Id TEXT PRIMARY KEY NOT NULL, TenantId TEXT NOT NULL REFERENCES DirectoryTenants(Id),
          SubscriptionId TEXT NOT NULL REFERENCES Subscriptions(Id) ON DELETE CASCADE,
          GroupId TEXT REFERENCES ResourceGroups(Id) ON DELETE CASCADE,
          NetworkId TEXT REFERENCES Networks(Id) ON DELETE CASCADE,
          ComputeId TEXT REFERENCES ComputeResources(Id) ON DELETE CASCADE,
          Scope TEXT NOT NULL COLLATE NOCASE, ScopeType TEXT NOT NULL,
          RoleId TEXT NOT NULL, PrincipalId TEXT NOT NULL, PrincipalType TEXT NOT NULL,
          Description TEXT, CreatedUtc TEXT NOT NULL, Version TEXT NOT NULL,
          CHECK (NetworkId IS NULL OR ComputeId IS NULL),
          CHECK (GroupId IS NOT NULL OR (NetworkId IS NULL AND ComputeId IS NULL)),
          UNIQUE(TenantId,Scope,RoleId,PrincipalId));
        """);
    protected override void Down(MigrationBuilder builder) => builder.Sql("DROP TABLE RoleAssignments");
}
