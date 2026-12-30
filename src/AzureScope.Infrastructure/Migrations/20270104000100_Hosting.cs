using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20270104000100_Hosting")]
public sealed class Hosting : Migration
{
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        ALTER TABLE ComputeResources ADD COLUMN Product TEXT;
        ALTER TABLE ComputeResources ADD COLUMN HostingJson TEXT;
        ALTER TABLE ComputeResources ADD COLUMN HostingSubnet TEXT REFERENCES Subnets(Id) ON DELETE RESTRICT;
        ALTER TABLE ComputeResources ADD COLUMN RegistryId TEXT REFERENCES ComputeResources(Id) ON DELETE RESTRICT;
        ALTER TABLE ComputeResources ADD COLUMN DestinationId TEXT REFERENCES ComputeResources(Id) ON DELETE RESTRICT;
        CREATE UNIQUE INDEX IX_Hosting_Name ON ComputeResources(Product, Name COLLATE NOCASE)
            WHERE Product IN ('container-registries','app-services');
        """);

    protected override void Down(MigrationBuilder migration) =>
        throw new NotSupportedException("Preserve hosting configuration and dependencies.");
}
