using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20270102000100_NetworkPractice")]
public sealed class NetworkPractice : Migration
{
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        CREATE TABLE NetworkPractice(
            Id TEXT PRIMARY KEY NOT NULL,
            NetworkId TEXT NOT NULL REFERENCES Networks(Id) ON DELETE RESTRICT,
            Kind TEXT NOT NULL,
            Name TEXT NOT NULL COLLATE NOCASE,
            Owner TEXT REFERENCES NetworkPractice(Id) ON DELETE RESTRICT,
            SubnetId TEXT REFERENCES Subnets(Id) ON DELETE RESTRICT,
            Asset TEXT REFERENCES ComputeResources(Id) ON DELETE RESTRICT,
            PolicyId TEXT REFERENCES Networks(Id) ON DELETE RESTRICT,
            SourceGroup TEXT REFERENCES NetworkPractice(Id) ON DELETE RESTRICT,
            TargetGroup TEXT REFERENCES NetworkPractice(Id) ON DELETE RESTRICT,
            Settings TEXT NOT NULL,
            UNIQUE(NetworkId,Kind,Owner,Name)
        );
        CREATE UNIQUE INDEX PracticeAssociation ON NetworkPractice(SubnetId) WHERE Kind='Association';
        CREATE UNIQUE INDEX PracticePublic ON NetworkPractice(Asset) WHERE Kind='Bastion';
        CREATE UNIQUE INDEX PracticeHost ON NetworkPractice(NetworkId) WHERE Kind='Bastion';
        CREATE UNIQUE INDEX PracticeMembership ON NetworkPractice(Owner,Asset) WHERE Kind='Member';
        CREATE UNIQUE INDEX PracticeResource ON NetworkPractice(NetworkId,Kind,Name) WHERE Owner IS NULL;
        CREATE TRIGGER ReserveHostIp BEFORE UPDATE OF PublicId ON ComputeResources
        WHEN EXISTS(SELECT 1 FROM NetworkPractice WHERE Kind='Bastion' AND Asset=NEW.PublicId)
        BEGIN SELECT RAISE(ABORT,'Detach the Bastion public IP first'); END;
        CREATE TRIGGER ReserveNewHostIp BEFORE INSERT ON ComputeResources
        WHEN EXISTS(SELECT 1 FROM NetworkPractice WHERE Kind='Bastion' AND Asset=NEW.PublicId)
        BEGIN SELECT RAISE(ABORT,'Detach the Bastion public IP first'); END;
        CREATE TRIGGER KeepHostCapacity BEFORE UPDATE OF Prefix,Name ON Subnets
        WHEN EXISTS(SELECT 1 FROM NetworkPractice WHERE Kind='Bastion' AND SubnetId=OLD.Id)
          AND (NEW.Prefix<>OLD.Prefix OR NEW.Name<>OLD.Name)
        BEGIN SELECT RAISE(ABORT,'Remove the dedicated Bastion first'); END;
        """);

    protected override void Down(MigrationBuilder migration) => migration.Sql("DROP TRIGGER KeepHostCapacity; DROP TRIGGER ReserveNewHostIp; DROP TRIGGER ReserveHostIp; DROP TABLE NetworkPractice");
}
