using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AzureScope.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20270102000200_EndpointReservations")]
public sealed class EndpointReservations : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        foreach (var operation in new[] { "INSERT", "UPDATE" })
            migration.Sql($"""
                CREATE TRIGGER ReserveEndpoint{operation} BEFORE {operation} ON ComputeResources
                WHEN EXISTS(SELECT 1 FROM NetworkPractice WHERE Kind IN ('Endpoint','InternalFront')
                    AND SubnetId=NEW.SubnetId AND json_extract(Settings,'$.Ip')=NEW.PrivateIp)
                BEGIN SELECT RAISE(ABORT,'Private endpoint address in use'); END;
                """);
        foreach (var operation in new[] { "INSERT", "UPDATE" })
            migration.Sql($"""
                CREATE TRIGGER ReserveFrontend{operation} BEFORE {operation} ON ComputeResources
                WHEN EXISTS(SELECT 1 FROM NetworkPractice WHERE Kind='PublicFront' AND Asset=NEW.PublicId)
                BEGIN SELECT RAISE(ABORT,'Detach the frontend first'); END;
                """);
    }

    protected override void Down(MigrationBuilder migration) =>
        migration.Sql("DROP TRIGGER ReserveFrontendINSERT; DROP TRIGGER ReserveFrontendUPDATE; DROP TRIGGER ReserveEndpointINSERT; DROP TRIGGER ReserveEndpointUPDATE;");
}
