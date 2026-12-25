using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Networking;
using AzureScope.Simulation.Management;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace AzureScope.Tests;

public class NetworkTests : IDisposable
{
    readonly DirectoryInfo root = Directory.CreateTempSubdirectory("scope-net-");
    AppDbContext Open() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(
        $"Data Source={root.FullName}/test.db;Foreign Keys=True;Pooling=False").Options);
    public void Dispose() => root.Delete(true);

    [Theory]
    [InlineData("10.0.1.9/24", "10.0.1.0/24", "10.0.1.255", 256L)]
    [InlineData("255.255.255.255/0", "0.0.0.0/0", "255.255.255.255", 4294967296L)]
    [InlineData("1.2.3.4/32", "1.2.3.4/32", "1.2.3.4", 1L)]
    public void NumericRanges(string value, string canonical, string last, long count)
    {
        var range = new Cidr(value);
        Assert.Equal(canonical, range.ToString());
        Assert.Equal(last, Cidr.Format(range.Last));
        Assert.Equal((ulong)count, range.Count);
    }
    [Fact]
    public void Reservations()
    {
        var r = new Cidr("10.0.1.0/24");
        Assert.Equal(251UL, r.Usable);
        foreach (var offset in new uint[] { 0, 1, 2, 3, 255 }) Assert.False(r.Available(r.First + offset));
        Assert.True(r.Available(r.First + 4));
        Assert.True(r.Contains(new("10.0.1.8/29")));
        Assert.False(r.Overlaps(new("10.0.2.0/24")));
        Assert.Equal(3UL, Cidr.Network("10.0.0.0/29").Usable);
    }
    [Theory]
    [InlineData("10.0.0.0/33")]
    [InlineData("10.1/24")]
    [InlineData("::/64")]
    [InlineData("10.0.0.0/30")]
    [InlineData("10.0.0.2/24")]
    [InlineData("127.0.0.0/8")]
    [InlineData("224.0.0.0/4")]
    [InlineData("169.254.0.0/16")]
    [InlineData("168.63.129.0/24")]
    [InlineData("255.255.255.0/24")]
    [InlineData("10.256.0.0/16")]
    [InlineData("010.0.0.0/16")]
    public void InvalidNetworks(string input) => Assert.Throws<NetworkError>(() => Cidr.Network(input));
    [Theory]
    [InlineData("_bad")]
    [InlineData("bad.")]
    [InlineData("!")]
    [InlineData("a")]
    public void InvalidNames(string input) => Assert.Throws<NetworkError>(() => NetworkResource.Validate(input, true));
    [Theory]
    [InlineData(99, "*", "TCP")]
    [InlineData(4097, "80", "TCP")]
    [InlineData(100, "90-80", "TCP")]
    [InlineData(100, "-1", "UDP")]
    [InlineData(100, "80,90", "UDP")]
    [InlineData(100, "65536", "TCP")]
    [InlineData(100, "22", "ICMP")]
    [InlineData(100, "*", "Other")]
    public void InvalidRules(int priority, string ports, string protocol) => Assert.Throws<NetworkError>(() =>
        Policy.Validate(new() { Name = "test", Priority = priority, DestinationPorts = ports, Protocol = protocol }));

    static async Task<Creation> Setup(AppDbContext db)
    {
        DatabaseInitializer.Initialize(db);
        var mgmt = new ManagementStore(db);
        var sub = (await mgmt.Subscriptions()).Single();
        var group = await new ResourceGroups(mgmt).Create(new(sub.Id, "lab", "eastus", []));
        return new(true, sub.Id, group.GroupId!.Value, "lab-vnet", "eastus", "10.0.0.0/16,10.4.0.0/16",
            [new("web", "10.0.1.0/24"), new("db", "10.0.2.0/24")], [new("env", "lab")]);
    }
    static Networks Service(AppDbContext db) => new(new NetworkStore(db), new ManagementStore(db));

    [Fact]
    public async Task PreviousSchemaUpgradeAndIntegrity()
    {
        await using (var db = Open())
        {
            // The legacy migration uses a twelve-digit ID, which EF cannot target by its full ID.
            var legacy = new AzureScope.Infrastructure.Migrations.ResourceManagement();
            foreach (var sql in legacy.UpOperations.Cast<Microsoft.EntityFrameworkCore.Migrations.Operations.SqlOperation>())
                await db.Database.ExecuteSqlRawAsync(sql.Sql);
            var history = db.GetService<IHistoryRepository>();
            await db.Database.ExecuteSqlRawAsync(history.GetCreateScript());
            await db.Database.ExecuteSqlRawAsync(history.GetInsertScript(new("202612170001_ResourceManagement", "10.0.0")));
            var store = new ManagementStore(db);
            await store.EnsureTrainingSubscription(false);
            var sub = (await store.Subscriptions()).Single();
            Assert.True((await new ResourceGroups(store).Create(new(sub.Id, "old", "eastus", [new("existing", "yes")]))).Success);
        }
        await using var updated = Open();
        DatabaseInitializer.Initialize(updated);
        Assert.Equal("yes", (await updated.GroupTags.SingleAsync()).Value);
        Assert.Empty(await new NetworkStore(updated).Load());
        Assert.Equal("ok", (await updated.Database.SqlQueryRaw<string>("PRAGMA integrity_check").ToListAsync()).Single());
        Assert.Empty(await updated.Database.SqlQueryRaw<string>("SELECT \"table\" FROM pragma_foreign_key_check").ToListAsync());
    }
    [Fact]
    public async Task AtomicCreationAndRollback()
    {
        await using var db = Open();
        var seed = await Setup(db);
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER fail_event BEFORE INSERT ON ManagementEvents BEGIN SELECT RAISE(ABORT, 'reject'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(() => Service(db).Create(seed));
        db.ChangeTracker.Clear();
        Assert.Empty(await new NetworkStore(db).Load());
        Assert.Empty(await db.Deployments.ToListAsync());
    }
    [Fact]
    public async Task ScopedIdentityPersistenceAndDependencies()
    {
        await using var db = Open();
        var input = await Setup(db);
        var service = Service(db);
        var n = await service.Create(input);
        Assert.Equal(n.Group.ArmId + "/providers/Microsoft.Network/virtualNetworks/lab-vnet/subnets/web", n.Subnets[0].ArmId(n));
        Assert.Equal(n.ArmId, ArmResourceId.Parse(n.Subnets[0].ArmId(n))!.Parent);
        Assert.True(await new ManagementStore(db).HasDependencies(n.GroupId));
        Assert.False((await new ResourceGroups(new ManagementStore(db)).Delete(n.GroupId, n.Group.Version, n.Group.Name)).Success);
        await Assert.ThrowsAsync<NetworkError>(() => service.Create(input with { Name = "LAB-VNET" }));
        await Assert.ThrowsAsync<NetworkError>(() => service.Create(input with { Subscription = Guid.NewGuid() }));
        await Assert.ThrowsAsync<NetworkError>(() => service.Create(input with { Name = "xx", Spaces = "10.0.0.0/16,10.0.1.0/24" }));
        await using var reopened = Open();
        var resource = Assert.Single(await new NetworkStore(reopened).Load());
        Assert.Equal(2, resource.Spaces.Count);
        Assert.Equal(2, resource.Subnets.Count);
        Assert.Equal("lab", resource.Tags.Single().Value);
        Assert.Equal(n.ArmId, (await reopened.DeploymentOperations.SingleAsync()).TargetId);
        Assert.Contains(await reopened.ManagementEvents.ToListAsync(), e => e.ResourceId == n.ArmId && e.Status == "Succeeded");
    }
    [Theory]
    [InlineData("10.0.1.0/25")]
    [InlineData("10.1.1.0/24")]
    [InlineData("10.0.9.0/31")]
    public async Task SubnetGuards(string cidr)
    {
        await using var db = Open();
        var request = await Setup(db);
        var service = Service(db);
        var n = await service.Create(request);
        await Assert.ThrowsAsync<NetworkError>(() => service.Change(n.Id, "Subnet", new() { Version = n.Version, Name = "data", Prefix = cidr }));
        Assert.Equal(2, (await new NetworkStore(db).Load()).Single().Subnets.Count);
    }
    [Fact]
    public async Task PolicyAndAssociation()
    {
        await using var db = Open();
        var request = await Setup(db);
        var service = Service(db);
        var v = await service.Create(request);
        var sg = await service.Create(request with { Vnet = false, Name = "filter" });
        Assert.Equal(6, sg.Rules.Count);
        Assert.All(sg.Rules, r => Assert.True(r.Default));
        Assert.Equal([65000, 65001, 65500], sg.Rules.Where(r => r.Direction == "Inbound").Select(r => r.Priority).Order());
        var a = v.Subnets[0]; var b = v.Subnets[1];
        await service.Change(sg.Id, "Associate", new() { Version = sg.Version, Child = b.Id });
        async Task Add(string name, int priority, string action, string direction = "Inbound") =>
            await service.Change(sg.Id, "Rule", new()
            {
                Version = sg.Version,
                Rule = new()
                {
                    Name = name,
                    Priority = priority,
                    Direction = direction,
                    Action = action,
                    Source = "10.0.1.0/24",
                    Destination = "10.0.2.4",
                    Protocol = "TCP",
                    DestinationPorts = "1433-1434"
                }
            });
        await Add("DenyDb", 200, "Deny");
        await Add("AllowDb", 300, "Allow");
        await Add("DenyReverse", 200, "Deny", "Outbound");
        Flow f = new(a.Id, "10.0.1.5", b.Id, "10.0.2.4", "TCP", 50100, 1433);
        List<NetworkResource> all = [v, sg];
        Assert.Equal("DenyDb", Policy.Evaluate(all, f).Inbound!.Rule);
        Assert.Equal(Outcome.Denied, Policy.Evaluate(all, f).Outcome);
        Assert.Equal(Outcome.Allowed, Policy.Evaluate(all, f with { Protocol = "UDP" }).Outcome);
        Assert.Equal(Outcome.Allowed, Policy.Evaluate(all, f with { Destination = "10.0.2.8" }).Outcome);
        await Add("First", 100, "Allow");
        var result = Policy.Evaluate(all, f);
        Assert.Equal(Outcome.Allowed, result.Outcome);
        await service.Change(sg.Id, "Rule", new() { Version = sg.Version, Rule = new() { Name = "block", Priority = 101, Direction = "Outbound", Action = "Deny" } });
        Assert.Equal(Outcome.Denied, Policy.Evaluate(all, f.Reverse()).Outcome);
        Assert.Equal(Outcome.Allowed, Policy.Evaluate(all, f.Reverse(), result.Established).Outcome);
        Assert.Equal(Outcome.Indeterminate, Policy.Evaluate(all, f, result.Established).Outcome);
        Assert.Throws<NetworkError>(() => Policy.Evaluate(all, f with { Source = "10.0.1.3" }));
        await Assert.ThrowsAsync<NetworkError>(() => Add("dup", 100, "Allow"));
        var fresh = (await new NetworkStore(db).Load()).Single(n => !n.IsVnet);
        await Assert.ThrowsAsync<NetworkError>(() => service.Change(sg.Id, "DeleteRule", new() { Version = fresh.Version, Child = fresh.Rules.First(r => r.Default).Id }));
        db.ChangeTracker.Clear();
        fresh = (await new NetworkStore(db).Load()).Single(n => !n.IsVnet);
        await Assert.ThrowsAsync<NetworkError>(() => service.Change(sg.Id, "Delete", new() { Version = fresh.Version, Confirm = sg.Name }));
        Assert.Contains(await db.ManagementEvents.ToListAsync(), e => e.Status == "Failed");
    }
    [Fact]
    public async Task SelfPeeringRejected()
    {
        await using var db = Open();
        var seed = await Setup(db);
        var service = Service(db);
        var a = await service.Create(seed);
        await Assert.ThrowsAsync<NetworkError>(() => service.Change(a.Id, "Peer",
            new() { Version = a.Version, Target = a.Id, Name = "self", RemoteName = "back" }));
        Assert.Empty(await db.Set<Peering>().ToListAsync());
    }

    [Fact]
    public async Task PeeringLifecycle()
    {
        await using var db = Open();
        var request = await Setup(db);
        var service = Service(db);
        var a = await service.Create(request);
        Task<NetworkResource> Make(int index) => service.Create(request with { Name = "vn" + index, Location = "westus2", Spaces = $"10.{index}.0.0/16", Subnets = [new("sub", $"10.{index}.0.0/24")] });
        var b = await Make(1); var c = await Make(2); var overlap = await Make(0);
        Task Peer(NetworkResource from, NetworkResource to) => service.Change(from.Id, "Peer", new() { Version = from.Version, Target = to.Id, Name = to.Name, RemoteName = from.Name, Access = true, RemoteAccess = true });
        await Peer(a, b); await Peer(b, c);
        var flow = new Flow(a.Subnets[0].Id, "10.0.1.4", b.Subnets[0].Id, "10.1.0.5", "TCP", 1234, 80);
        var all = await new NetworkStore(db).Load();
        Assert.Equal(Outcome.Allowed, Policy.Evaluate(all, flow).Outcome);
        Assert.Equal(Outcome.Unreachable, Policy.Evaluate(all, flow with { DestinationSubnet = c.Subnets[0].Id, Destination = "10.2.0.4" }).Outcome);
        var link = a.Links.Single();
        await service.Change(a.Id, "DeletePeer", new() { Version = a.Version, Child = link.Id, Confirm = link.Name });
        Assert.Equal("Disconnected", b.Links.Single(l => l.RemoteId == a.Id).State);
        Assert.Equal(Outcome.Unreachable, Policy.Evaluate(all, flow).Outcome);
        await Assert.ThrowsAsync<NetworkError>(() => Peer(a, overlap));
        var saved = await new NetworkStore(db).Load();
        await Assert.ThrowsAsync<NetworkError>(() => Peer(saved.Single(x => x.Id == b.Id), c));
    }

    [Fact]
    public async Task CascadeRequiresExactVersionsAndDeletesInternalDependencies()
    {
        await using var db = Open();
        var seed = await Setup(db);
        var service = Service(db);
        var v = await service.Create(seed);
        var sg = await service.Create(seed with { Vnet = false, Name = "sg" });
        var snapshot = new[] { v.Version, sg.Version };
        await service.Change(sg.Id, "Associate", new() { Version = sg.Version, Child = v.Subnets[0].Id });
        var group = v.Group;
        Assert.False((await service.DeleteGroup(group.Id, group.Version, group.Name, snapshot)).Success);
        Assert.True((await service.DeleteGroup(group.Id, group.Version, group.Name, [v.Version, sg.Version])).Success);
        db.ChangeTracker.Clear();
        Assert.Empty(await db.ResourceGroups.ToListAsync());
        Assert.Empty(await db.Set<SecurityRule>().ToListAsync());
        Assert.Empty(await db.Set<Subnet>().ToListAsync());
        Assert.Empty(await new NetworkStore(db).Load());
        Assert.Empty(await db.Database.SqlQueryRaw<string>("SELECT \"table\" FROM pragma_foreign_key_check").ToListAsync());
    }

    [Fact]
    public async Task CrossGroupDependencyBlocksCascade()
    {
        await using var db = Open();
        var seed = await Setup(db);
        var service = Service(db);
        var second = await new ResourceGroups(new ManagementStore(db)).Create(new(seed.Subscription, "security", "eastus", []));
        var v = await service.Create(seed);
        var sg = await service.Create(seed with { Group = second.GroupId!.Value, Vnet = false });
        await service.Change(sg.Id, "Associate", new() { Version = sg.Version, Child = v.Subnets[0].Id });
        Assert.False((await service.DeleteGroup(sg.Group.Id, sg.Group.Version, sg.Group.Name, [sg.Version])).Success);
        Assert.Equal(2, (await new NetworkStore(db).Load()).Count);
    }

    [Fact]
    public async Task EditsAreVersionedAndChildChangesPersist()
    {
        await using var db = Open();
        var seed = await Setup(db);
        var service = Service(db);
        var v = await service.Create(seed);
        var initial = v.Version;
        await service.Change(v.Id, "Subnet", new() { Version = initial, Name = "extra", Prefix = "10.4.0.0/24" });
        var sub = v.Subnets.Single(s => s.Name == "extra");
        await service.Change(v.Id, "Subnet", new() { Version = v.Version, Child = sub.Id, Prefix = "10.4.0.0/25" });
        Assert.Equal("10.4.0.0/25", sub.Prefix);
        await service.Change(v.Id, "DeleteSubnet", new() { Version = v.Version, Child = sub.Id, Confirm = sub.Name });
        await service.Change(v.Id, "Spaces", new() { Version = v.Version, Prefix = "10.0.0.0/16" });
        await service.Change(v.Id, "Tags", new() { Version = v.Version, Tags = [new("env", "changed")] });
        await Assert.ThrowsAsync<NetworkError>(() => service.Change(v.Id, "Tags", new() { Version = initial }));
        var saved = Assert.Single(await new NetworkStore(db).Load());
        Assert.Equal("changed", saved.Tags.Single().Value);
        Assert.Single(saved.Spaces);
        Assert.Equal(2, saved.Subnets.Count);
        await Assert.ThrowsAsync<NetworkError>(() => service.Change(saved.Id, "Spaces", new() { Version = saved.Version, Prefix = "10.2.0.0/16" }));
    }

    [Fact]
    public async Task SameSubnetAndUnknownTagMembership()
    {
        await using var db = Open();
        var seed = await Setup(db);
        var service = Service(db);
        var v = await service.Create(seed with { Spaces = "8.0.0.0/16", Subnets = [new("one", "8.0.0.0/24")] });
        var sg = await service.Create(seed with { Vnet = false });
        var subnet = v.Subnets.Single();
        await service.Change(sg.Id, "Associate", new() { Version = sg.Version, Child = subnet.Id });
        var flow = new Flow(subnet.Id, "8.0.0.4", subnet.Id, "8.0.0.10", "TCP", 12000, 80);
        Assert.Equal(Outcome.Allowed, Policy.Evaluate([v, sg], flow).Outcome);
        await service.Change(sg.Id, "Rule", new() { Version = sg.Version, Rule = new() { Name = "external", Source = "Internet", Action = "Deny" } });
        Assert.Equal(Outcome.Indeterminate, Policy.Evaluate([v, sg], flow).Outcome);
        Assert.Throws<NetworkError>(() => Policy.Validate(new() { Name = "future", Source = "Storage" }));
    }

    [Fact]
    public async Task AssociationRegionAndDefaultImmutability()
    {
        await using var db = Open();
        var seed = await Setup(db);
        var service = Service(db);
        var v = await service.Create(seed);
        var sg = await service.Create(seed with { Vnet = false, Location = "westus2" });
        var version = sg.Version;
        await Assert.ThrowsAsync<NetworkError>(() => service.Change(sg.Id, "Associate", new() { Version = version, Child = v.Subnets[0].Id }));
        await Assert.ThrowsAsync<NetworkError>(() => service.Change(sg.Id, "Rule", new() { Version = version, Child = sg.Rules[0].Id, Rule = new() { Name = "replacement" } }));
        var all = await new NetworkStore(db).Load();
        Assert.All(all.Single(n => n.IsVnet).Subnets, s => Assert.Null(s.NsgId));
        Assert.Equal(6, all.Single(n => !n.IsVnet).Rules.Count);
    }
}
