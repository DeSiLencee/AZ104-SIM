using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Networking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Xunit;

namespace AzureScope.Tests;

// Networking through StorageAccounts. Keep the column lists independent of the current entity graph.
internal static class HistoricalSchemaFixtures
{
    internal static async Task<NetworkResource> CreateNetwork(AppDbContext db, Guid groupId,
        string name, string subnetName, string prefix, string? nsgName = null)
    {
        var group = await new ManagementStore(db).Group(groupId) ?? throw new InvalidOperationException();
        var net = new NetworkResource { Group = group, GroupId = groupId, Name = name, IsVnet = true, Location = "eastus" };
        var subnet = new Subnet { ParentId = net.Id, Name = subnetName, Prefix = prefix };
        net.Subnets.Add(subnet);
        const string space = "10.0.0.0/16";
        await using var transaction = await db.Database.BeginTransactionAsync();

        async Task Insert(NetworkResource resource)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO Networks (Id, GroupId, IsVnet, Name, Location, Tags, CreatedUtc, UpdatedUtc, Version)
                VALUES ({resource.Id}, {groupId}, {resource.IsVnet}, {resource.Name}, {resource.Location}, '[]',
                        {resource.CreatedUtc}, {resource.UpdatedUtc}, {resource.Version})
                """);
            var correlation = Guid.NewGuid();
            new NetworkStore(db).Deploy(resource, correlation);
            void Record(string target, string segment, string detail) => db.ManagementEvents.Add(new()
            {
                SubscriptionId = group.SubscriptionId, GroupName = group.Name, CorrelationId = correlation,
                ResourceId = target, Operation = $"Microsoft.Network/{resource.Provider}{segment}/write",
                Status = "Succeeded", Detail = detail
            });
            Record(resource.ArmId, "", "Create");
            if (resource.IsVnet) Record(subnet.ArmId(resource), "/subnets", "Create subnet");
        }

        await Insert(net);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO NetworkSpaces (Id, ParentId, Prefix) VALUES ({Guid.NewGuid()}, {net.Id}, {space});
            INSERT INTO Subnets (Id, ParentId, Name, CreatedUtc, UpdatedUtc, Prefix)
            VALUES ({subnet.Id}, {net.Id}, {subnet.Name}, {subnet.CreatedUtc}, {subnet.UpdatedUtc}, {prefix})
            """);
        if (nsgName != null)
        {
            var nsg = new NetworkResource { Group = group, GroupId = groupId, Name = nsgName, Location = "eastus" };
            await Insert(nsg);
            foreach (var rule in Policy.Defaults())
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO SecurityRules (Id, ParentId, Name, CreatedUtc, UpdatedUtc, "Default", Direction,
                        Priority, Source, Destination, SourcePorts, DestinationPorts, Protocol, Action)
                    VALUES ({rule.Id}, {nsg.Id}, {rule.Name}, {rule.CreatedUtc}, {rule.UpdatedUtc}, 1, {rule.Direction},
                        {rule.Priority}, {rule.Source}, {rule.Destination}, {rule.SourcePorts}, {rule.DestinationPorts},
                        {rule.Protocol}, {rule.Action})
                    """);
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return net;
    }
}

public sealed partial class GroupTests
{
    const string HistoricalFile = "historical.db";

    // Current services need the current model to generate linked, authenticated
    // seed data. Only the separate historical file undergoes the upgrade.
    async Task PrepareHistoricalDatabase(string target)
    {
        await using var historical = Open(HistoricalFile);
        await historical.Database.MigrateAsync(target);
        Assert.Equal(target, (await historical.Database.GetAppliedMigrationsAsync()).Last());
    }

    async Task SeedHistoricalDatabase()
    {
        await using var historical = Open(HistoricalFile);
        var database = historical.Database;
        await database.OpenConnectionAsync();
        var seedPath = db.Database.GetDbConnection().DataSource;
        await database.ExecuteSqlInterpolatedAsync($"ATTACH DATABASE {seedPath} AS seed");
        await using (var transaction = await database.BeginTransactionAsync())
        {
            await database.ExecuteSqlRawAsync("PRAGMA defer_foreign_keys = ON");
            // Insert entries before collections so the history trigger does not
            // generate a second journal alongside the original StorageChanges.
            var tables = await database.SqlQueryRaw<string>("""
                SELECT name AS Value FROM main.sqlite_master
                WHERE type = 'table' AND name NOT GLOB 'sqlite_*'
                  AND name NOT IN ('__EFMigrationsHistory', '__EFMigrationsLock')
                ORDER BY name = 'StorageCollections', name
                """).ToListAsync();
            var sql = historical.GetService<ISqlGenerationHelper>();
            foreach (var table in tables)
            {
                // Require every historical column. Newer fields such as ResourceKind
                // and Digest must be introduced by their own forward migrations.
                var columns = await database.SqlQuery<string>($"""
                    SELECT name AS Value FROM pragma_table_info({table}, 'main') ORDER BY cid
                    """).ToListAsync();
                Assert.NotEmpty(columns);
                var names = string.Join(", ", columns.Select(name => sql.DelimitIdentifier(name)));
                var values = string.Join(", ", columns.Select(name => "s." + sql.DelimitIdentifier(name)));
                var identifier = sql.DelimitIdentifier(table);
                var insert = $"INSERT INTO main.{identifier} ({names}) SELECT {values} FROM seed.{identifier} AS s";
                await database.ExecuteSqlRawAsync(insert);
            }
            Assert.Empty(await database.SqlQueryRaw<string>(
                """SELECT "table" AS Value FROM pragma_foreign_key_check""").ToListAsync());
            await transaction.CommitAsync();
        }

        // Reopens and services bound to the original context must see the same upgrade.
        db.ChangeTracker.Clear();
        db.Database.SetConnectionString(database.GetConnectionString());
        databaseFile = HistoricalFile;
    }
}
