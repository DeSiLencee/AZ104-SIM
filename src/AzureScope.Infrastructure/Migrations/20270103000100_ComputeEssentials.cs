using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20270103000100_ComputeEssentials")]
public sealed class ComputeEssentials : Migration
{
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        ALTER TABLE ComputeResources ADD COLUMN ResourceKind TEXT;
        UPDATE ComputeResources SET ResourceKind=Kind;
        ALTER TABLE ComputeResources ADD COLUMN EncryptionAtHost INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE ComputeResources ADD COLUMN SourceArmId TEXT;
        ALTER TABLE ComputeResources ADD COLUMN CapacityGiB INTEGER;
        ALTER TABLE ComputeResources ADD COLUMN OperatingSystem TEXT;
        ALTER TABLE ComputeResources ADD COLUMN ModelSubnetId TEXT REFERENCES Subnets(Id) ON DELETE RESTRICT;
        ALTER TABLE ComputeResources ADD COLUMN BalancerId TEXT REFERENCES NetworkPractice(Id) ON DELETE RESTRICT;
        ALTER TABLE ComputeResources ADD COLUMN Profile TEXT;
        CREATE INDEX IX_Compute_ModelSubnet ON ComputeResources(ModelSubnetId);
        CREATE INDEX IX_Compute_Balancer ON ComputeResources(BalancerId);
        """);

    protected override void Down(MigrationBuilder migration) =>
        throw new NotSupportedException("Preserve scale sets, snapshots and host encryption settings.");
}
