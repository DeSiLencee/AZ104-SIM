using System.Text.Json;
using AzureScope.Core.Compute;
using AzureScope.Web.Pages;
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

    [Fact]
    public void NetworkPracticeAsgPriorityAndInterfaceDeny()
    {
        var subnetPolicy = new NetworkResource { Name="subnet-nsg" };
        var interfacePolicy = new NetworkResource { Name="nic-nsg" };
        var source = new Subnet { Prefix="10.0.1.0/24" };
        var target = new Subnet { Prefix="10.0.2.0/24",NsgId=subnetPolicy.Id };
        var vnet = new NetworkResource { IsVnet=true };
        vnet.Subnets.AddRange([source,target]);
        var packet = new Flow(source.Id,"10.0.1.4",target.Id,"10.0.2.4","TCP",50000,443);
        subnetPolicy.Rules.Add(new SecurityRule { Name="deny",Priority=120,Action="Deny" });
        subnetPolicy.Rules.Add(new SecurityRule { Name="web",Priority=110,Source="asg:web",Destination="asg:app",DestinationPorts="443" });
        interfacePolicy.Rules.Add(new SecurityRule { Name="nic-block",Priority=300,Action="Deny" });
        List<NetworkResource> all = [vnet,subnetPolicy,interfacePolicy];
        bool Member(string selector,bool from) => selector == (from ? "asg:web" : "asg:app");
        var match = Policy.Inspect(all,packet,subnetPolicy.Id,"Inbound",Member);
        Assert.Equal("web",match.Rule);
        Assert.Equal(110,match.Priority);
        Assert.Equal(Outcome.Allowed,match.Result);
        Assert.Equal(Outcome.Denied,Policy.Inspect(all,packet,subnetPolicy.Id,"Inbound",(_,_) => false).Result);
        Assert.Equal(Outcome.Denied,Policy.Inspect(all,packet,interfacePolicy.Id,"Inbound",Member).Result);
        Assert.Equal("nic-block",Policy.Evaluate(all,packet,destinationNic:interfacePolicy.Id).Layers![3].Rule);
    }

    [Fact]
    public void NetworkPracticeLongestPrefixThenUserWins()
    {
        var network = new NetworkResource { IsVnet=true };
        network.Spaces.Add(new AddressSpace { Prefix="10.0.0.0/16" });
        var routes = NetworkExam.Routes(network,[network],[
            NetworkExam.User("sink","10.0.0.0/16","None",null),
            NetworkExam.User("filter","10.0.2.0/24","Virtual appliance","10.0.1.5")]).ToList();
        Assert.Equal("10.0.1.5",NetworkExam.Select(routes,"10.0.2.8").Address);
        Assert.Equal("sink",NetworkExam.Select(routes,"10.0.3.8").Name);
        Assert.Equal("Internet",NetworkExam.Select(routes,"8.8.8.8").Hop);
        Assert.Throws<NetworkError>(() => NetworkExam.User("bad","10.0.0.3/24","None",null));
    }

    [Fact]
    public void NetworkPracticeDedicatedBastionRequiresReservedCapacity()
    {
        var subnet = new Subnet { Name="AzureBastionSubnet",Prefix="10.0.0.0/26" };
        NetworkExam.Bastion("Standard",subnet,true);
        Assert.Throws<NetworkError>(() => NetworkExam.Bastion("Basic",subnet,false));
        subnet.Prefix="10.0.0.0/27";
        Assert.Throws<NetworkError>(() => NetworkExam.Bastion("Premium",subnet,true));
    }

    [Fact]
    public async Task NetworkPracticeZoneRequiresRemovingLinksBeforeDeletion()
    {
        await using var db = Open();
        var network = await Service(db).Create(await Setup(db));
        var zone = new PracticeRow { Id=Guid.NewGuid(), NetworkId=network.Id, Kind="PrivateZone", Name="example.test" };
        var link = new PracticeRow { Id=Guid.NewGuid(), NetworkId=network.Id, Owner=zone.Id, Kind="Link", Name="client" };
        await using (var writer = await db.Database.BeginTransactionAsync())
        {
            await NetworkPracticeStore.Save(db,zone,false);
            await NetworkPracticeStore.Save(db,link,false);
            await writer.CommitAsync();
        }
        await using var fresh = Open();
        Assert.Contains(await NetworkPracticeStore.Read(fresh),r => r.Owner == zone.Id);
        await using var transaction = await fresh.Database.BeginTransactionAsync();
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => NetworkPracticeStore.Save(fresh,zone,true));
        await NetworkPracticeStore.Save(fresh,link,true);
        await NetworkPracticeStore.Save(fresh,zone,true);
        await transaction.CommitAsync();
    }

    [Fact]
    public async Task NetworkPracticeAssociationSurvivesReopenAndRestrictsDeletion()
    {
        await using var db = Open();
        var request = await Setup(db);
        var network = await Service(db).Create(request);
        var table = new PracticeRow { Id=Guid.NewGuid(),NetworkId=network.Id,Kind="Table",Name="edge" };
        var link = new PracticeRow { Id=Guid.NewGuid(),NetworkId=network.Id,Kind="Association",Owner=table.Id,
            SubnetId=network.Subnets[0].Id,Name=network.Subnets[0].Name };
        await using (var writer = await db.Database.BeginTransactionAsync())
        {
            await NetworkPracticeStore.Save(db,table,false);
            await NetworkPracticeStore.Save(db,link,false);
            await writer.CommitAsync();
        }
        await using var fresh = Open();
        var rows = await NetworkPracticeStore.Read(fresh);
        Assert.Equal(table.Id,rows.Single(r => r.SubnetId == link.SubnetId).Owner);
        await using var tx = await fresh.Database.BeginTransactionAsync();
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => NetworkPracticeStore.Save(fresh,table,true));
        await NetworkPracticeStore.Save(fresh,link,true);
        await NetworkPracticeStore.Save(fresh,table,true);
        await tx.CommitAsync();
        Assert.Empty(await NetworkPracticeStore.Read(fresh));
    }

    private static (NetworkWatcherModel Page,NetworkResource Net,Nic Client) Practice()
    {
        var page = new NetworkWatcherModel(null!,null!);
        var net = new NetworkResource { IsVnet = true };
        net.Spaces.Add(new AddressSpace { Prefix = "10.1.0.0/16" });
        var subnet = new Subnet { Prefix = "10.1.0.0/24" };
        net.Subnets.Add(subnet);
        page.All.Add(net);
        var vm = new VirtualMachine();
        var client = new Nic { ParentId = vm.Id, SubnetId = subnet.Id, PrivateIp = "10.1.0.4" };
        page.Assets.AddRange([vm,client]);
        return (page,net,client);
    }

    [Fact]
    public async Task NetworkPracticeZoneGroupProtectsOwnersAndLeavesManualRecords()
    {
        await using var db = Open();
        var network = await Service(db).Create(await Setup(db));
        var page = new NetworkWatcherModel(db,null!);
        var zone = new PracticeRow { Id = Guid.NewGuid(), NetworkId = network.Id, Kind = "PrivateZone", Name = "privatelink.blob.core.windows.net" };
        var endpoint = new PracticeRow { Id = Guid.NewGuid(), NetworkId = network.Id, Kind = "Endpoint", Name = "pe",
            Settings = JsonSerializer.Serialize(new NetworkWatcherModel.Endpoint("blob","10.1.0.7","Pending")) };
        var manual = new PracticeRow { Id = Guid.NewGuid(), NetworkId = network.Id, Kind = "Record", Owner = zone.Id,
            Name = "manual/A", Settings = JsonSerializer.Serialize(new ZoneRecord("A","10.1.0.8",60)) };
        page.Rows.AddRange([zone,endpoint,manual]);
        Assert.Throws<NetworkError>(() => page.CreateManagedRecord(endpoint,zone,"manual"));
        var record = page.CreateManagedRecord(endpoint,zone,"demo");
        Assert.Equal("10.1.0.7",record.Read<ZoneRecord>().Value);
        await using var writer = await db.Database.BeginTransactionAsync();
        foreach (var row in new[] { zone,endpoint,manual,record }) await NetworkPracticeStore.Save(db,row,false);
        await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => NetworkPracticeStore.Save(db,endpoint,true));
        await NetworkPracticeStore.Save(db,record,true);
        await NetworkPracticeStore.Save(db,endpoint,true);
        Assert.Contains(await NetworkPracticeStore.Read(db),r => r.Id == manual.Id);
    }

    [Fact]
    public void NetworkPracticePublicAliasAndLinkedPrivateOverride()
    {
        var (page,net,client) = Practice();
        var zone = new PracticeRow { Id = Guid.NewGuid(), Kind = "PublicZone", Name = "lab.test" };
        var shadow = new PracticeRow { Id = Guid.NewGuid(), Kind = "PrivateZone", Name = zone.Name };
        page.Rows.AddRange([zone,shadow]);
        void Add(PracticeRow parent,string name,string type,string value) => page.Rows.Add(new PracticeRow {
            Kind = "Record", Owner = parent.Id, Name = name + "/" + type,
            Settings = JsonSerializer.Serialize(new ZoneRecord(type,value,60))
        });
        Add(zone,"alias","CNAME","web.lab.test");
        Add(zone,"web","AAAA","2001:db8::1");
        Add(zone,"web","A","192.0.2.4");
        Add(shadow,"web","A","10.1.0.7");
        page.Troubleshoot(client,"alias.lab.test",null,"AAAA");
        Assert.Contains("2001:db8::1",string.Join(" ",page.Output));
        page.Troubleshoot(client,"web.lab.test",null);
        Assert.Contains("192.0.2.4",string.Join(" ",page.Output));
        page.Rows.Add(new PracticeRow { Kind = "Link", NetworkId = net.Id, Owner = shadow.Id });
        page.Output.Clear();
        page.Troubleshoot(client,"web.lab.test",null);
        Assert.Contains("10.1.0.7",string.Join(" ",page.Output));
        page.Troubleshoot(client,"alias.lab.test",null);
        Assert.Contains("NXDOMAIN",string.Join(" ",page.Output));
    }

    [Fact]
    public void NetworkPracticeMonitorRechecksApprovalAndEndpointPolicy()
    {
        var (page,net,client) = Practice();
        var account = new StorageAccount { Name = "demo" };
        account.Settings.PublicAccess = "Disabled";
        page.Assets.Add(account);
        var zone = new PracticeRow { Id = Guid.NewGuid(), Kind = "PrivateZone", Name = "privatelink.file.core.windows.net", NetworkId = net.Id };
        var destination = new Subnet { Prefix = "10.1.1.0/24" };
        net.Subnets.Add(destination);
        var endpoint = new PracticeRow { Id = Guid.NewGuid(), Kind = "Endpoint", NetworkId = net.Id, SubnetId = destination.Id,
            Asset = account.Id, Settings = JsonSerializer.Serialize(new NetworkWatcherModel.Endpoint("file","10.1.1.5","Pending")) };
        var table = Guid.NewGuid();
        var monitor = new PracticeRow { NetworkId = net.Id, Asset = client.Id,
            Settings = JsonSerializer.Serialize(new NetworkWatcherModel.Check("demo.file.core.windows.net",445,"")) };
        page.Rows.AddRange([zone,endpoint,page.CreateManagedRecord(endpoint,zone,"demo"),
            new PracticeRow { Kind = "Link", NetworkId = net.Id, Owner = zone.Id },
            new PracticeRow { Kind = "Association", SubnetId = client.SubnetId, Owner = table },
            new PracticeRow { Kind = "Route", Owner = table, Settings = JsonSerializer.Serialize(NetworkExam.User("drop","10.1.1.5/32","None",null)) }]);
        string Run()
        {
            page.Output.Clear();
            page.RunMonitor(monitor);
            return monitor.Read<NetworkWatcherModel.Check>().Result;
        }
        var link = page.Of("Link").Single();
        page.Rows.Remove(link);
        Assert.Contains("Denied",Run());
        page.Rows.Add(link);
        Assert.Contains("Pending",Run());
        endpoint.Settings = JsonSerializer.Serialize(endpoint.Read<NetworkWatcherModel.Endpoint>() with { Status = "Approved" });
        Assert.Contains("TCP 445",Run());
        page.Rows.Add(new PracticeRow { Kind = "EndpointPolicies", SubnetId = destination.Id, Settings = "Enabled" });
        Assert.Contains("None",Run());
        var security = new NetworkResource();
        security.Rules.Add(new SecurityRule { Name = "deny-file", DestinationPorts = "445", Action = "Deny" });
        page.All.Add(security);
        destination.NsgId = security.Id;
        page.Of("EndpointPolicies").Single().Settings = "NetworkSecurityGroupEnabled";
        Assert.Contains("Denied",Run());
        page.Of("EndpointPolicies").Single().Settings = "Disabled";
        Assert.Contains("TCP 445",Run());
    }

    [Fact]
    public void NetworkPracticeProbeAndClientUseDifferentPortsAndSources()
    {
        var (page,net,client) = Practice();
        var vm = new VirtualMachine();
        var nsg = new NetworkResource();
        nsg.Rules.AddRange(Policy.Defaults());
        var backend = new Nic { SubnetId = client.SubnetId, ParentId = vm.Id, PrivateIp = "10.1.0.6", NsgId = nsg.Id };
        page.Assets.AddRange([vm,backend]);
        page.All.Add(nsg);
        var front = new PracticeRow { Id = Guid.NewGuid(), Kind = "InternalFront", NetworkId = net.Id, SubnetId = client.SubnetId,
            Settings = JsonSerializer.Serialize(new NetworkWatcherModel.Front("10.1.0.9",80,80,8080,"None")) };
        var member = new PracticeRow { Kind = "Backend", Owner = front.Id, Asset = backend.Id, Name = "Healthy/" + backend.Id };
        page.Rows.AddRange([front,member]);
        string Run()
        {
            page.Output.Clear();
            page.Troubleshoot(client,"10.1.0.9",80);
            return string.Join(" ",page.Output);
        }
        var deny = new SecurityRule { Name = "deny-probe", Source = "AzureLoadBalancer", DestinationPorts = "8080", Action = "Deny" };
        nsg.Rules.Add(deny);
        Assert.Contains("probe blocked",Run());
        Assert.DoesNotContain("10.1.0.4 → 10.1.0.6:80",Run());
        nsg.Rules.Remove(deny);
        Assert.Contains("10.1.0.4 → 10.1.0.6:80",Run());
        var clientDeny = new SecurityRule { Name = "deny-client", Source = client.PrivateIp, DestinationPorts = "80", Action = "Deny" };
        nsg.Rules.Add(clientDeny);
        var result = Run();
        Assert.Contains(backend.PrivateIp + ":8080",result);
        Assert.Contains(backend.PrivateIp + ":80 · Denied",result);
        nsg.Rules.Remove(clientDeny);
        member.Name = "Unhealthy/" + backend.Id;
        Assert.Contains("unhealthy",Run());
        member.Name = "Healthy/" + backend.Id;
        vm.Power = "Stopped";
        Assert.Contains("stopped",Run());
    }
}
