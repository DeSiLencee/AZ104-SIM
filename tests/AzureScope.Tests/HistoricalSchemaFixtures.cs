using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Networking;
using Microsoft.EntityFrameworkCore;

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
