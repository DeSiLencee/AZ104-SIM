using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261226000100_StorageNetworks")]
public sealed class StorageNetworks : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        ALTER TABLE Subnets ADD COLUMN StorageEndpoint TEXT
            CHECK(StorageEndpoint IN ('Microsoft.Storage','Microsoft.Storage.Global'));
        CREATE TABLE StorageSubnetRules (
            AccountId TEXT NOT NULL REFERENCES ComputeResources(Id) ON DELETE CASCADE,
            SubnetId TEXT NOT NULL REFERENCES Subnets(Id) ON DELETE CASCADE,
            PRIMARY KEY(AccountId, SubnetId));
        CREATE INDEX IX_StorageSubnetRules_SubnetId ON StorageSubnetRules(SubnetId);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP TABLE StorageSubnetRules;
        ALTER TABLE Subnets DROP COLUMN StorageEndpoint;
        """);
}
