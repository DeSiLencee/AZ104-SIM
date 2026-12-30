using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20270105000100_Governance")]
public sealed class Governance : Migration
{
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        CREATE TABLE Governance (Id TEXT PRIMARY KEY NOT NULL, Version TEXT NOT NULL, Payload TEXT NOT NULL);
        """);

    protected override void Down(MigrationBuilder migration) =>
        throw new NotSupportedException("Preserve governance and directory exercises.");
}
