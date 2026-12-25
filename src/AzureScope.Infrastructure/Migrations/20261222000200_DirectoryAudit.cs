using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261222000200_DirectoryAudit")]
public sealed class DirectoryAudit : Migration
{
    protected override void Up(MigrationBuilder builder) =>
        builder.AddColumn<string>("ModifiedProperties", "DirectoryEvents", nullable: true);

    protected override void Down(MigrationBuilder builder) =>
        builder.Sql("ALTER TABLE DirectoryEvents DROP COLUMN ModifiedProperties");
}
