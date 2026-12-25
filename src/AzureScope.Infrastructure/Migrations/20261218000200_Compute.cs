using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261218000200_Compute")]
public sealed class Compute:Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)=>migrationBuilder.Sql("""
        CREATE TABLE ComputeResources (
            Id TEXT NOT NULL PRIMARY KEY, Kind TEXT NOT NULL CHECK(Kind IN ('vm','disk','nic','ip','set')),
            GroupId TEXT NOT NULL REFERENCES ResourceGroups(Id) ON DELETE RESTRICT,
            Name TEXT NOT NULL COLLATE NOCASE, Location TEXT NOT NULL, Zone INTEGER NOT NULL,
            CreatedUtc TEXT NOT NULL, UpdatedUtc TEXT NOT NULL, ViewedUtc TEXT, Version TEXT NOT NULL,
            Tags TEXT NOT NULL, ParentId TEXT REFERENCES ComputeResources(Id) ON DELETE RESTRICT,
            DeleteWithVm INTEGER NOT NULL,
            Image TEXT, Size TEXT, Username TEXT, Authentication TEXT, Power TEXT,
            GiB INTEGER, Storage TEXT, Os TEXT, Lun INTEGER, Cache TEXT,
            SubnetId TEXT REFERENCES Subnets(Id) ON DELETE RESTRICT,
            NsgId TEXT REFERENCES Networks(Id) ON DELETE RESTRICT,
            PublicId TEXT REFERENCES ComputeResources(Id) ON DELETE RESTRICT,
            PrivateIp TEXT, Static INTEGER, "Primary" INTEGER, Accelerated INTEGER,
            Address TEXT, FaultDomains INTEGER, UpdateDomains INTEGER,
            UNIQUE(GroupId,Kind,Name), UNIQUE(ParentId,Lun), UNIQUE(SubnetId,PrivateIp), UNIQUE(PublicId), UNIQUE(Address));
        CREATE UNIQUE INDEX IX_Compute_Primary ON ComputeResources(ParentId) WHERE "Primary" = 1;
        CREATE INDEX IX_Compute_Nsg ON ComputeResources(NsgId);
        """);
    protected override void Down(MigrationBuilder migrationBuilder)=>throw new NotSupportedException("Compute data must be preserved.");
}
