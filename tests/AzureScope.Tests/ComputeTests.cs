using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using AzureScope.Simulation.Networking;
using AzureScope.Simulation.Management;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace AzureScope.Tests;

public class ComputeTests : IDisposable
{
    readonly DirectoryInfo root = Directory.CreateTempSubdirectory("scope-compute-");
    AppDbContext Open() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(
        $"Data Source={root.FullName}/test.db;Foreign Keys=True;Pooling=False").Options);
    public void Dispose() => root.Delete(true);
    static Networks Network(AppDbContext db) => new(new NetworkStore(db), new ManagementStore(db), new ComputeStore(db));
    static ComputeService Service(AppDbContext db) => new(new ComputeStore(db), new NetworkStore(db), new ManagementStore(db));
    async Task<ComputeInput> Setup(AppDbContext db)
    {
        DatabaseInitializer.Initialize(db);
        var m = new ManagementStore(db);
        var sub = (await m.Subscriptions()).Single();
        var group = (await new ResourceGroups(m).Create(new(sub.Id, "lab", "eastus", []))).GroupId!.Value;
        var v = await Network(db).Create(new(true, sub.Id, group, "vnet", "eastus", "10.0.0.0/16", [new("web", "10.0.1.0/24"), new("db", "10.0.2.0/24")], []));
        return new() { Subscription = sub.Id, Group = group, Name = "lab-vm", Subnet = v.Subnets[0].Id, DeleteOs = true };
    }
    static Task Act(AppDbContext db, ComputeResource r, string op, ComputeInput? p = null)
    {
        p ??= new(); p.Version = r.Version; p.Confirm = r.Name;
        return Service(db).Apply(r.Id, op, p);
    }
    [Fact]
    public async Task InlineNetworkIsAtomic()
    {
        await using var db = Open(); var p = await Setup(db);
        p.CreateVnet = true; p.NetworkName = "inline"; p.Data = "New"; p.DiskName = "retained"; p.Security = "Basic"; p.NewPublic = true;
        p.Size = "invalid";
        await Assert.ThrowsAsync<NetworkError>(() => Service(db).Create("virtual-machines", p));
        Assert.Single(await new NetworkStore(db).Load());
        p.Size = "Standard_B2s_v2";
        var vm = await Service(db).Create("virtual-machines", p);
        var vnet = (await new NetworkStore(db).Load()).Single(v => v.Name == "inline");
        Assert.Equal(vnet.Subnets.Single().Id, (await new ComputeStore(db).Load()).OfType<Nic>().Single().SubnetId);
        await Act(db, vm, "Stop");
        await Act(db, vm, "Delete");
        Assert.NotEmpty(await db.Set<ManagedDisk>().Where(x => x.Os == null).ToListAsync());
    }
    [Fact]
    public async Task PreviousSchemaMigratesWithExistingTopology()
    {
        await using var db = Open();
        var history = db.GetService<IHistoryRepository>();
        await db.Database.ExecuteSqlRawAsync(history.GetCreateScript());
        foreach (var m in new Migration[] { new AzureScope.Infrastructure.Migrations.ResourceManagement(), new AzureScope.Infrastructure.Migrations.Networking() })
        {
            foreach (var sql in m.UpOperations.Cast<Microsoft.EntityFrameworkCore.Migrations.Operations.SqlOperation>())
                await db.Database.ExecuteSqlRawAsync(sql.Sql);
            await db.Database.ExecuteSqlRawAsync(history.GetInsertScript(new(m.GetType().GetCustomAttributes(typeof(MigrationAttribute), false).Cast<MigrationAttribute>().Single().Id, "10.0.0")));
        }
        var store = new ManagementStore(db);
        await store.EnsureTrainingSubscription(false);
        var sub = (await store.Subscriptions()).Single();
        var group = (await new ResourceGroups(store).Create(new(sub.Id, "previous", "eastus", []))).GroupId!.Value;
        var old = await HistoricalSchemaFixtures.CreateNetwork(db, group, "existing", "a", "10.0.0.0/24");
        await db.Database.MigrateAsync("20261218000200_Compute");
        Assert.Equal(old.Subnets[0].Id, await db.Set<Subnet>().Select(s => s.Id).SingleAsync());
        await using var upgraded = Open();
        DatabaseInitializer.Initialize(upgraded);
        var network = (await new NetworkStore(upgraded).Load()).Single();
        Assert.Equal(old.Id, network.Id);
        Assert.Equal(old.Version, network.Version);
        Assert.Equal(group, network.GroupId);
        Assert.Equal(sub.Id, network.Group.SubscriptionId);
        Assert.Equal("10.0.0.0/16", Assert.Single(network.Spaces).Prefix);
        var subnet = Assert.Single(network.Subnets);
        Assert.Equal(old.Subnets[0].Id, subnet.Id);
        Assert.Equal("a", subnet.Name);
        Assert.Equal("10.0.0.0/24", subnet.Prefix);
        Assert.Null(subnet.StorageEndpoint);
        Assert.Empty(await new ComputeStore(upgraded).Load());
        Assert.Equal("ok", (await upgraded.Database.SqlQueryRaw<string>("PRAGMA integrity_check").ToListAsync()).Single());
        Assert.Empty(await upgraded.Database.SqlQueryRaw<string>("SELECT \"table\" FROM pragma_foreign_key_check").ToListAsync());
    }
    [Theory]
    [InlineData("size")]
    [InlineData("image")]
    [InlineData("name")]
    [InlineData("auth")]
    [InlineData("region")]
    [InlineData("zone")]
    [InlineData("security")]
    [InlineData("disk")]
    [InlineData("acceleration")]
    [InlineData("capacity")]
    public async Task InvalidConfigurationsLeaveNothing(string reason)
    {
        await using var db = Open();
        var p = await Setup(db); p.NewPublic = true;
        switch (reason)
        {
            case "size": p.Size = "unknown"; break;
            case "image": p.Image = "arm64"; break;
            case "name": p.Name = "too-long-for-windows"; break;
            case "auth": p.Authentication = "SSH public key"; break;
            case "region": p.Location = "westeurope"; break;
            case "zone": p.Zone = 1; p.Availability = "Set"; break;
            case "security": p.Port = 22; break;
            case "disk": p.GiB = 32; break;
            case "acceleration": p.Accelerated = false; p.Size = "Standard_D2s_v5"; break;
            case "capacity": p.Static = true; p.Address = "10.0.1.3"; break;
        }
        await Assert.ThrowsAsync<NetworkError>(() => Service(db).Create("virtual-machines", p));
        Assert.Empty(await new ComputeStore(db).Load());
        Assert.Single(await db.Deployments.ToListAsync());
        Assert.Contains(await db.ManagementEvents.ToListAsync(), x => x.Status == "Failed");
    }
    [Fact]
    public async Task DeploymentAndCredentials()
    {
        await using var db = Open(); var p = await Setup(db);
        p.NewPublic = true; p.Security = "Basic"; p.Port = 22; p.Image = ComputeCatalog.Images[3].Urn; p.Authentication = "SSH public key";
        await Service(db).Create("virtual-machines", p, true);
        Assert.Empty(await new ComputeStore(db).Load());
        var vm = await Service(db).Create("virtual-machines", p);
        Assert.Equal(vm.Group.ArmId + "/providers/Microsoft.Compute/virtualMachines/lab-vm", vm.ArmId);
        await using var read = Open();
        var items = await new ComputeStore(read).Load();
        Assert.Equal(4, items.Count);
        Assert.Equal("10.0.1.4", items.OfType<Nic>().Single().PrivateIp);
        Assert.Equal("192.0.2.1", items.OfType<PublicIp>().Single().Address);
        Assert.Equal("22", (await new NetworkStore(read).Load()).Single(x => !x.IsVnet).Rules.Single(x => !x.Default).DestinationPorts);
        Assert.Equal(5, (await read.Deployments.Include(x => x.Operations).SingleAsync(x => x.Name.StartsWith("compute-"))).Operations.Count);
        Assert.DoesNotContain(typeof(ComputeInput).GetProperties(), x => x.Name.Contains("Password") || x.Name.Contains("Key"));
        Assert.DoesNotContain(await read.ManagementEvents.ToListAsync(), x => x.Detail.Contains(p.Username));
        Assert.DoesNotContain(await read.DeploymentOperations.ToListAsync(), x => x.TargetId.Contains(p.Username));
    }
    [Fact]
    public async Task RollbackOnFailedDeployment()
    {
        await using var db = Open(); var p = await Setup(db); p.Security = "Basic"; p.NewPublic = true;
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_deploy BEFORE INSERT ON Deployments BEGIN SELECT RAISE(ABORT,'failure'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(() => Service(db).Create("virtual-machines", p));
        db.ChangeTracker.Clear();
        Assert.Empty(await new ComputeStore(db).Load()); Assert.Single(await new NetworkStore(db).Load());
    }
    [Fact]
    public async Task LifecycleRetentionAndResize()
    {
        await using var db = Open(); var p = await Setup(db); p.NewPublic = true;
        var vm = (VirtualMachine)await Service(db).Create("virtual-machines", p);
        await Act(db, vm, "Restart"); await Act(db, vm, "Shutdown"); Assert.Equal("Stopped", vm.Power);
        await Act(db, vm, "Start"); await Act(db, vm, "Stop"); Assert.Equal(ComputeService.Free, vm.Power);
        await Act(db, vm, "Resize", new() { Size = "Standard_D8s_v5" });
        Assert.Equal("Standard_D8s_v5", vm.Size);
        var list = await new ComputeStore(db).Load();
        Assert.NotNull(list.OfType<Nic>().Single().PublicId);
        await Act(db, vm, "Delete");
        var retained = await new ComputeStore(db).Load();
        Assert.Equal(2, retained.Count);
        Assert.Null(retained.OfType<Nic>().Single().ParentId);
        Assert.Equal("192.0.2.1", retained.OfType<PublicIp>().Single().Address);
    }
    [Theory]
    [InlineData("Start")]
    [InlineData("Resize")]
    [InlineData("AttachNic")]
    public async Task RunningStateGuards(string action)
    {
        await using var db = Open(); var p = await Setup(db);
        var vm = await Service(db).Create("virtual-machines", p);
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, vm, action));
    }
    [Fact]
    public async Task DiskLifecycle()
    {
        await using var db = Open(); var p = await Setup(db); var vm = await Service(db).Create("virtual-machines", p);
        p.Name = "data"; var d = (ManagedDisk)await Service(db).Create("disks", p);
        await Act(db, vm, "AttachDisk", new() { Data = "Existing", Target = d.Id, Lun = 3 });
        Assert.Equal(3, d.Lun);
        await Act(db, vm, "Stop"); await Act(db, d, "Expand", new() { GiB = 256 }); Assert.Equal(256, d.GiB);
        await Act(db, vm, "DetachDisk", new() { Target = d.Id }); Assert.Null(d.ParentId); Assert.Null(d.Lun);
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, d, "Expand", new() { GiB = 100 }));
    }
    [Theory]
    [InlineData("limit")]
    [InlineData("duplicate")]
    [InlineData("os")]
    [InlineData("attached")]
    public async Task DiskGuards(string scenario)
    {
        await using var db = Open(); var p = await Setup(db);
        var vm = await Service(db).Create("virtual-machines", p);
        for (int i = 0; i < 4; i++) await Act(db, vm, "AttachDisk", new() { Data = "New", DiskName = "disk" + i, Lun = i });
        var os = (await new ComputeStore(db).Load()).OfType<ManagedDisk>().Single(x => x.Os != null);
        await Assert.ThrowsAsync<NetworkError>(() => scenario switch
        {
            "os" => Act(db, vm, "DetachDisk", new() { Target = os.Id }),
            "attached" => Act(db, os, "Delete"),
            _ => Act(db, vm, "AttachDisk", new() { Data = "New", DiskName = "extra", Lun = scenario == "limit" ? 4 : 3 })
        });
    }
    [Fact]
    public void SmallSubnetAndPoolExhaustion()
    {
        var s = new Subnet { Prefix = "10.0.0.0/29" };
        var used = new List<Nic>();
        for (int i = 4; i <= 6; i++) used.Add(new() { SubnetId = s.Id, PrivateIp = Allocation.Private(s, used, null) });
        Assert.Throws<NetworkError>(() => Allocation.Private(s, used, null));
        Assert.Throws<NetworkError>(() => Allocation.Private(s, used, "10.0.0.4"));
        Assert.Throws<NetworkError>(() => Allocation.Private(s, used, "10.0.0.7"));
        Assert.Equal("10.0.0.4", Allocation.Private(new Subnet { Prefix = s.Prefix }, used, null));
        Assert.Throws<NetworkError>(() => Allocation.Public(new[] { "192.0.2.", "198.51.100.", "203.0.113." }.SelectMany(prefix => Enumerable.Range(1, 254).Select(i => new PublicIp { Address = prefix + i }))));
    }
    [Fact]
    public async Task NicAndPublicIp()
    {
        await using var db = Open(); var p = await Setup(db); var vm = await Service(db).Create("virtual-machines", p);
        p.Name = "secondary"; var n = (Nic)await Service(db).Create("network-interfaces", p);
        Assert.Equal("10.0.1.5", n.PrivateIp);
        await Act(db, n, "Ip", new() { Static = true, Address = "10.0.1.9", Subnet = n.SubnetId });
        Assert.Equal("10.0.1.9", n.PrivateIp);
        await Act(db, n, "Ip", new() { Static = false, Subnet = n.SubnetId });
        Assert.Equal("10.0.1.9", n.PrivateIp);
        await Act(db, vm, "Stop"); await Act(db, vm, "AttachNic", new() { Target = n.Id }); Assert.Equal(vm.Id, n.ParentId);
        await Act(db, vm, "DetachNic", new() { Target = n.Id }); Assert.Null(n.ParentId);
        var ip = await Service(db).Create("public-ip-addresses", p);
        await Act(db, ip, "Associate", new() { Target = n.Id }); Assert.Equal(ip.Id, n.PublicId);
        await Act(db, ip, "Disassociate"); Assert.Null(n.PublicId); await Act(db, ip, "Delete");
        var primary = (await new ComputeStore(db).Load()).OfType<Nic>().Single(x => x.Primary);
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, vm, "DetachNic", new() { Target = primary.Id }));
    }
    [Fact]
    public async Task ConcurrentAddressCollision()
    {
        await using var db = Open(); var p = await Setup(db); p.Static = true; p.Address = "10.0.1.10";
        async Task<bool> Attempt(string name)
        {
            await using var other = Open();
            try { await Service(other).Create("network-interfaces", new() { Subscription = p.Subscription, Group = p.Group, Name = name, Subnet = p.Subnet, Static = true, Address = p.Address }); return true; }
            catch (NetworkError) { return false; }
        }
        var results = await Task.WhenAll(Task.Run(() => Attempt("one")), Task.Run(() => Attempt("two")));
        Assert.Single(results, x => x); Assert.Single(await new ComputeStore(db).Load());
    }
    [Fact]
    public async Task AvailabilityAndGroupDeletion()
    {
        await using var db = Open(); var p = await Setup(db);
        var set = await Service(db).Create("availability-sets", p);
        p.Availability = "Set"; p.Set = set.Id; p.DeleteNic = true; p.NewPublic = true;
        var vm = await Service(db).Create("virtual-machines", p);
        Assert.Equal(set.Id, vm.ParentId);
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, set, "Delete"));
        var all = await new ComputeStore(db).Load();
        var net = await new NetworkStore(db).Load();
        var group = net.Single().Group;
        var result = await Network(db).DeleteGroup(group.Id, group.Version, group.Name, all.Select(x => x.Version).Concat(net.Select(x => x.Version)).ToArray());
        Assert.True(result.Success, result.Error);
        Assert.Empty(await new ComputeStore(db).Load());
        Assert.Empty(await db.Database.SqlQueryRaw<string>("SELECT \"table\" FROM pragma_foreign_key_check").ToListAsync());
    }
    [Theory]
    [InlineData("subnet")]
    [InlineData("nsg")]
    [InlineData("vnet")]
    [InlineData("ip")]
    public async Task DependencyProtection(string scenario)
    {
        await using var db = Open(); var p = await Setup(db); p.NewPublic = true; p.Security = "Basic";
        await Service(db).Create("virtual-machines", p);
        var all = await new NetworkStore(db).Load();
        var n = all.Single(x => x.IsVnet == (scenario != "nsg"));
        if (scenario == "ip") await Assert.ThrowsAsync<NetworkError>(() => Act(db, db.Set<PublicIp>().Single(), "Delete"));
        else await Assert.ThrowsAsync<NetworkError>(() => Network(db).Change(n.Id, scenario == "subnet" ? "DeleteSubnet" : "Delete", new() { Version = n.Version, Child = p.Subnet, Confirm = scenario == "subnet" ? "web" : n.Name }));
    }
    [Fact]
    public async Task EffectivePolicyAndState()
    {
        await using var db = Open(); var p = await Setup(db); p.Security = "Basic"; p.Port = 80;
        var source = await Service(db).Create("virtual-machines", p);
        p.Name = "other"; p.Zone = 1; p.Availability = "Zone";
        var destination = await Service(db).Create("virtual-machines", p);
        var assets = await new ComputeStore(db).Load();
        var nets = await new NetworkStore(db).Load();
        var a = assets.OfType<Nic>().Single(x => x.ParentId == source.Id);
        var b = assets.OfType<Nic>().Single(x => x.ParentId == destination.Id);
        var v = nets.Single(n => n.IsVnet);
        Result Evaluate() => VmTraffic.Evaluate(assets, nets, a.Id, b.Id, "TCP", 50000, 80);
        var initial = Evaluate();
        Assert.Equal(Outcome.Allowed, initial.Outcome);
        Assert.Equal(Outcome.Allowed, Policy.Evaluate(nets, initial.Established!.Reverse(), initial.Established).Outcome);
        var sg = await Network(db).Create(new(false, p.Subscription, p.Group, "deny", "eastus", "", [], []));
        nets.Add(sg);
        await Network(db).Change(sg.Id, "Rule", new() { Version = sg.Version, Rule = new() { Priority = 400, Action = "Deny", Name = "denyall" } });
        await Network(db).Change(sg.Id, "Associate", new() { Version = sg.Version, Child = b.SubnetId });
        var result = Evaluate();
        Assert.Equal(Outcome.Denied, result.Outcome);
        Assert.Equal("denyall", result.Layers![2].Rule);
        Assert.Equal("Allow-TCP-80", result.Layers[3].Rule);
        await Act(db, destination, "Stop");
        Assert.Equal(Outcome.Unreachable, Evaluate().Outcome);
    }
    [Fact]
    public async Task DeleteWithVmRemovesGeneratedCompanionsOnly()
    {
        await using var db = Open(); var p = await Setup(db);
        p.NewPublic = true; p.DeleteNic = true; p.DeleteOs = false;
        p.Data = "New"; p.DiskName = "scratch"; p.DeleteData = true;
        var vm = await Service(db).Create("virtual-machines", p);
        await Act(db, vm, "Delete");
        var disk = Assert.IsType<ManagedDisk>(Assert.Single(await new ComputeStore(db).Load()));
        Assert.Null(disk.ParentId); Assert.Equal("Windows", disk.Os);
    }
    [Fact]
    public async Task NicLimitAndIncompatibleResize()
    {
        await using var db = Open(); var p = await Setup(db);
        p.Size = "Standard_D8s_v5";
        var vm = await Service(db).Create("virtual-machines", p);
        await Act(db, vm, "Stop");
        for (int i = 0; i < 3; i++)
        {
            p.Name = "nic" + i;
            var n = await Service(db).Create("network-interfaces", p);
            await Act(db, vm, "AttachNic", new() { Target = n.Id });
        }
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, vm, "Resize", new() { Size = "Standard_B2s_v2" }));
        Assert.Equal("Standard_D8s_v5", (await db.Set<VirtualMachine>().SingleAsync()).Size);
        p.Name = "too-many";
        var extra = await Service(db).Create("network-interfaces", p);
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, vm, "AttachNic", new() { Target = extra.Id }));
    }
    [Fact]
    public async Task ZoneIncompatibility()
    {
        await using var db = Open(); var p = await Setup(db);
        p.Zone = 1;
        var ip = await Service(db).Create("public-ip-addresses", p);
        p.Public = ip.Id; p.Zone = 2; p.Availability = "Zone";
        await Assert.ThrowsAsync<NetworkError>(() => Service(db).Create("virtual-machines", p));
        Assert.Single(await new ComputeStore(db).Load());
    }

    [Fact]
    public async Task VmPeeringDoesNotCreateTransit()
    {
        await using var db = Open();
        var p = await Setup(db);
        var net = Network(db);
        var a = (await new NetworkStore(db).Load()).Single();
        async Task<NetworkResource> Add(int i) => await net.Create(new(true, p.Subscription, p.Group, "net" + i, "eastus", $"10.{i}.0.0/16", [new("default", $"10.{i}.1.0/24")], []));
        var b = await Add(1);
        var c = await Add(2);
        foreach (var v in new[] { a, b, c })
        {
            p.Name = "vm-" + v.Name; p.Subnet = v.Subnets[0].Id;
            await Service(db).Create("virtual-machines", p);
        }
        foreach (var (from, to) in new[] { (a, b), (b, c) })
            await net.Change(from.Id, "Peer", new() { Version = from.Version, Target = to.Id, Name = to.Name, RemoteName = from.Name, Access = true, RemoteAccess = true });
        var assets = await new ComputeStore(db).Load();
        Guid Endpoint(NetworkResource v) => assets.OfType<Nic>().Single(n => n.SubnetId == v.Subnets[0].Id).Id;
        Result Route(NetworkResource dest) => VmTraffic.Evaluate(assets, [a, b, c], Endpoint(a), Endpoint(dest), "TCP", 51000, 443);
        Assert.Equal(Outcome.Allowed, Route(b).Outcome);
        Assert.Equal(Outcome.Unreachable, Route(c).Outcome);
    }

    [Theory]
    [InlineData(0, false, false, false)]
    [InlineData(1, false, false, false)]
    [InlineData(2, false, false, false)]
    [InlineData(3, true, false, false)]
    [InlineData(2, true, true, false)]
    [InlineData(2, true, false, true)]
    public async Task ConfirmedGraphDeletion(int count, bool compute, bool external, bool fail)
    {
        await using var db = Open();
        var p = await Setup(db);
        var service = Network(db);
        var groups = new ResourceGroups(new ManagementStore(db));
        var keep = (await groups.Create(new(p.Subscription, "keep", "eastus", []))).GroupId!.Value;
        var first = (await new NetworkStore(db).Load()).Single();
        var group = first.Group;
        if (count == 0)
        {
            var empty = await db.ResourceGroups.SingleAsync(g => g.Id == keep);
            Assert.True((await groups.Delete(keep, empty.Version, empty.Name)).Success);
            Assert.Single(await db.ResourceGroups.ToListAsync());
            return;
        }
        if (compute)
        {
            p.NewPublic = true;
            p.Data = "New";
            p.DiskName = "scratch";
            await Service(db).Create("virtual-machines", p);
        }
        for (int i = 1; i < count; i++)
        {
            var other = await service.Create(new(true, p.Subscription, external ? keep : p.Group,
                "peer" + i, "westus2", $"10.{i}.0.0/16", [new("sub", $"10.{i}.1.0/24")], []));
            await service.Change(first.Id, "Peer", new() { Version = first.Version, Target = other.Id,
                Name = other.Name, RemoteName = first.Name, Access = true, RemoteAccess = true });
        }
        var versions = (await new NetworkStore(db).Load()).Where(n => n.GroupId == p.Group)
            .Select(n => n.Version).Concat((await new ComputeStore(db).Load()).Select(c => c.Version)).ToArray();
        if (fail)
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER refuse BEFORE DELETE ON ResourceGroups BEGIN SELECT RAISE(ABORT,'FOREIGN KEY constraint failed'); END");
        db.ChangeTracker.Clear();
        var result = await service.DeleteGroup(group.Id, group.Version, group.Name, versions);
        Assert.Equal(!external && !fail, result.Success);
        await using var verify = Open();
        Assert.True(await verify.ResourceGroups.AnyAsync(g => g.Id == keep));
        Assert.Equal(!result.Success, await verify.ResourceGroups.AnyAsync(g => g.Id == group.Id));
        Assert.Equal(result.Success ? 0 : count, (await new NetworkStore(verify).Load()).Count);
        Assert.Equal(result.Success ? 0 : 2 * (count - 1), await verify.Set<Peering>().CountAsync());
        Assert.Equal(!result.Success && compute, (await new ComputeStore(verify).Load()).Any());
        Assert.Equal(result.Success, await verify.ManagementEvents.AnyAsync(e =>
            e.Operation == ResourceGroups.DeleteOperation && e.Status == "Succeeded"));
        Assert.Empty(await verify.Database.SqlQueryRaw<string>("SELECT [table] FROM pragma_foreign_key_check").ToListAsync());
        Assert.Empty(await verify.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task DuplicateLunBeforeDiskLimitAndShrinkRejected()
    {
        await using var db = Open();
        var p = await Setup(db);
        var vm = await Service(db).Create("virtual-machines", p);
        await Act(db, vm, "AttachDisk", new() { Data = "New", DiskName = "first", Lun = 1 });
        var duplicate = await Assert.ThrowsAsync<NetworkError>(() => Act(db, vm, "AttachDisk",
            new() { Data = "New", DiskName = "second", Lun = 1 }));
        Assert.Contains("unused LUN", duplicate.Message);
        vm = await db.Set<VirtualMachine>().SingleAsync();
        var disk = Assert.Single((await new ComputeStore(db).Load()).OfType<ManagedDisk>(), d => d.Lun == 1);
        await Act(db, vm, "DetachDisk", new() { Target = disk.Id });
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, disk, "Expand", new() { GiB = disk.GiB - 1 }));
        await using var read = Open();
        Assert.Equal(disk.GiB, (await read.Set<ManagedDisk>().SingleAsync(d => d.Id == disk.Id)).GiB);
    }

    [Fact]
    public async Task AddressesRetainedAndPrimaryProtected()
    {
        await using var db = Open();
        var p = await Setup(db);
        p.NewPublic = true;
        var vm = await Service(db).Create("virtual-machines", p);
        var primary = await db.Set<Nic>().SingleAsync();
        var address = primary.PrivateIp;
        var ip = await db.Set<PublicIp>().SingleAsync();
        var second = (PublicIp)await Service(db).Create("public-ip-addresses", p);
        Assert.NotEqual(ip.Address, second.Address);
        await Act(db, vm, "Stop");
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, vm, "DetachNic", new() { Target = primary.Id }));
        await using var read = Open();
        var saved = await read.Set<Nic>().SingleAsync();
        Assert.Equal(address, saved.PrivateIp);
        Assert.Equal(vm.Id, saved.ParentId);
        Assert.Equal(ip.Id, saved.PublicId);
        Assert.Equal(ip.Address, (await read.Set<PublicIp>().SingleAsync(x => x.Id == ip.Id)).Address);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(4, 5)]
    [InlineData(2, 0)]
    [InlineData(2, 21)]
    public async Task InvalidDomainsDoNotPersist(int faults, int updates)
    {
        await using var db = Open();
        var p = await Setup(db);
        p.Faults = faults;
        p.Updates = updates;
        await Assert.ThrowsAsync<NetworkError>(() => Service(db).Create("availability-sets", p));
        Assert.Empty(await new ComputeStore(db).Load());
    }

    [Fact]
    public async Task DomainAndPlacementGuards()
    {
        await using var db = Open();
        var p = await Setup(db);
        p.Faults = 3;
        p.Updates = 20;
        var set = await Service(db).Create("availability-sets", p);
        p.Set = set.Id;
        p.Availability = "Set";
        p.Zone = 1;
        await Assert.ThrowsAsync<NetworkError>(() => Service(db).Create("virtual-machines", p));
        p.Zone = 0;
        await Service(db).Create("virtual-machines", p);
        db.ChangeTracker.Clear();
        var saved = await db.Set<AvailabilitySet>().SingleAsync();
        Assert.Equal(20, saved.UpdateDomains);
        Assert.Equal(3, saved.FaultDomains);
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, saved, "Delete"));
        Assert.Single(await db.Set<AvailabilitySet>().ToListAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32768)]
    public async Task DiskSizeBoundaries(int size)
    {
        await using var db = Open();
        var p = await Setup(db);
        p.GiB = size;
        await Assert.ThrowsAsync<NetworkError>(() => Service(db).Create("disks", p));
        Assert.Empty(await new ComputeStore(db).Load());
    }

    [Fact]
    public async Task ForeignZoneDiskAndAttachedNicProtected()
    {
        await using var db = Open();
        var p = await Setup(db);
        p.Availability = "Zone";
        p.Zone = 1;
        var vm = await Service(db).Create("virtual-machines", p);
        p.Name = "other-zone";
        p.Zone = 2;
        var disk = await Service(db).Create("disks", p);
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, vm, "AttachDisk",
            new() { Target = disk.Id, Data = "Existing" }));
        var nic = await db.Set<Nic>().SingleAsync();
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, nic, "Delete"));
        Assert.Null((await db.Set<ManagedDisk>().SingleAsync(x => x.Id == disk.Id)).ParentId);
        Assert.Equal(vm.Id, (await db.Set<Nic>().SingleAsync()).ParentId);
    }

    [Theory]
    [InlineData("Outbound", 1)]
    [InlineData("Inbound", 2)]
    public async Task CrossSubnetLayerOrder(string direction, int denied)
    {
        await using var db = Open();
        var p = await Setup(db);
        p.Port = 80;
        p.Security = "Basic";
        var source = await Service(db).Create("virtual-machines", p);
        var v = (await new NetworkStore(db).Load()).Single(n => n.IsVnet);
        p.Subnet = v.Subnets.Single(s => s.Name == "db").Id;
        p.Name = "target";
        var destination = await Service(db).Create("virtual-machines", p);
        var assets = await new ComputeStore(db).Load();
        var a = assets.OfType<Nic>().Single(n => n.ParentId == source.Id);
        var b = assets.OfType<Nic>().Single(n => n.ParentId == destination.Id);
        var net = Network(db);
        var filter = await net.Create(new(false, p.Subscription, p.Group, "filter", "eastus", "", [], []));
        foreach (var subnet in v.Subnets)
            await net.Change(filter.Id, "Associate", new() { Version = filter.Version, Child = subnet.Id });
        await net.Change(filter.Id, "Rule", new() { Version = filter.Version, Rule = new()
            { Name = "block", Direction = direction, Action = "Deny", Priority = 200 } });
        var result = VmTraffic.Evaluate(assets, await new NetworkStore(db).Load(), a.Id, b.Id, "TCP", 50000, 80);
        Assert.Equal(Outcome.Denied, result.Outcome);
        Assert.Equal(new[] { source.Name + "-nsg", "filter", "filter", destination.Name + "-nsg" },
            result.Layers!.Select(layer => layer.Nsg));
        Assert.Equal("block", result.Layers![denied].Rule);
        Assert.Equal(Outcome.Allowed, result.Layers[0].Result);
        Assert.Equal(Outcome.Allowed, result.Layers[3].Result);
    }

    [Theory]
    [InlineData("subscription")]
    [InlineData("region")]
    [InlineData("zone")]
    public async Task PlacementRejectsIncompatibleScope(string boundary)
    {
        await using var db = Open();
        var p = await Setup(db);
        var store = new ManagementStore(db);
        await store.EnsureTrainingSubscription(true);
        var secondary = (await store.Subscriptions()).Single(s => s.Id != p.Subscription);
        var other = await new ResourceGroups(store).Create(new(secondary.Id, "second", "eastus", []));
        var set = await Service(db).Create("availability-sets", new() {
            Name = "scope-set", Group = boundary == "subscription" ? other.GroupId!.Value : p.Group,
            Subscription = boundary == "subscription" ? secondary.Id : p.Subscription,
            Location = boundary == "region" ? "westeurope" : "eastus"
        });
        p.Availability = boundary == "zone" ? "Zone" : "Set";
        if (boundary == "zone") p.Zone = 4;
        else p.Set = set.Id;
        await Assert.ThrowsAsync<NetworkError>(() => Service(db).Create("virtual-machines", p));
        await Assert.ThrowsAsync<NetworkError>(() => Network(db).Create(
            new(true, secondary.Id, p.Group, "scope", "eastus", "10.2.0.0/16", [new("default","10.2.0.0/24")], [])));
        await using var read = Open();
        Assert.IsType<AvailabilitySet>(Assert.Single(await new ComputeStore(read).Load()));
        Assert.Single(await new NetworkStore(read).Load());
    }

    [Fact]
    public async Task ComputeEssentialsReuseNicAndRetainDependencies()
    {
        await using var db = Open();
        var input = await Setup(db);
        input.Name = "spare";
        var adapter = Assert.IsType<Nic>(await Service(db).Create("network-interfaces",input));
        input.Name = "linuxlab";
        input.Image = ComputeCatalog.Images.First(i => i.Os == "Linux").Urn;
        input.Authentication = "SSH public key";
        input.PrimaryNic = adapter.Id;
        input.DeleteNic = true;
        var vm = await Service(db).Create("virtual-machines",input);
        adapter = Assert.Single((await new ComputeStore(db).Load()).OfType<Nic>());
        Assert.Equal(vm.Id,adapter.ParentId);
        Assert.True(adapter.Primary);
        await Act(db,vm,"Delete",new() { RetainDependencies = true });
        await using var reopened = Open();
        var kept = await new ComputeStore(reopened).Load();
        var spare = Assert.Single(kept.OfType<Nic>());
        Assert.False(spare.Primary);
        Assert.Equal(adapter.PrivateIp,spare.PrivateIp);
        Assert.Null(spare.ParentId);
        Assert.Null(Assert.Single(kept.OfType<ManagedDisk>()).ParentId);
    }

    [Fact]
    public async Task ComputeEssentialsOfflineOsRecoveryRetainsOriginal()
    {
        await using var db = Open();
        var input = await Setup(db);
        var vm = await Service(db).Create("virtual-machines",input);
        var original = (await new ComputeStore(db).Load()).OfType<ManagedDisk>().Single(d => d.ParentId == vm.Id);
        input.Name = "offline";
        input.Target = original.Id;
        await Assert.ThrowsAsync<NetworkError>(() => Service(db).Create("snapshots",input));
        await Act(db,(await new ComputeStore(db).Load()).Single(x => x.Id == vm.Id),"Stop");
        var snapshot = Assert.IsType<DiskSnapshot>(await Service(db).Create("snapshots",input));
        input.Name = "replacement";
        input.SnapshotId = snapshot.Id;
        var disk = Assert.IsType<ManagedDisk>(await Service(db).Create("disks",input));
        await Act(db,(await new ComputeStore(db).Load()).Single(x => x.Id == vm.Id),"SwapOs",new() { ReplacementDisk = disk.Id, DeleteOs = true });
        await Act(db,snapshot,"Delete");
        await using var reopened = Open();
        var saved = (await new ComputeStore(reopened).Load()).OfType<ManagedDisk>().ToList();
        Assert.Null(saved.Single(d => d.Id == original.Id).ParentId);
        Assert.False(saved.Single(d => d.Id == original.Id).DeleteWithVm);
        Assert.Equal(disk.Id,Assert.Single(saved,d => d.ParentId == vm.Id).Id);
        Assert.Equal(original.GiB,disk.GiB);
    }

    [Fact]
    public async Task ComputeEssentialsHostEncryptionRequiresEligibleDeallocatedVm()
    {
        await using var db = Open();
        var input = await Setup(db);
        input.Size = ComputeCatalog.Sizes.First(s => ComputeService.HostEligible(s.Name)).Name;
        var vm = Assert.IsType<VirtualMachine>(await Service(db).Create("virtual-machines",input));
        await Assert.ThrowsAsync<NetworkError>(() => Act(db,vm,"HostEncryption",new() { EncryptionAtHost = true }));
        vm = Assert.Single((await new ComputeStore(db).Load()).OfType<VirtualMachine>());
        await Act(db,vm,"Stop");
        var fresh = (await new ComputeStore(db).Load()).OfType<VirtualMachine>().Single();
        await Act(db,fresh,"HostEncryption",new() { EncryptionAtHost = true });
        await Assert.ThrowsAsync<NetworkError>(() => Act(db,fresh,"Resize",new() { Size = ComputeCatalog.Sizes[0].Name }));
        await using var reopened = Open();
        var saved = Assert.Single((await new ComputeStore(reopened).Load()).OfType<VirtualMachine>());
        Assert.True(saved.EncryptionAtHost);
        Assert.Equal(ComputeService.Free,saved.Power);
    }

    [Fact]
    public async Task ComputeEssentialsScaleOutEvaluateAndReleaseOwnedAddresses()
    {
        await using var db = Open();
        var input = await Setup(db);
        input.Name = "webset";
        input.Capacity = 1;
        var set = Assert.IsType<VmScaleSet>(await Service(db).Create("scale-sets",input));
        var first = Assert.Single((await new ComputeStore(db).Load()).OfType<VirtualMachine>());
        await Act(db,first,"Stop");
        var larger = ComputeCatalog.Sizes.First(s => ComputeService.HostEligible(s.Name)).Name;
        await Act(db,first,"Resize",new() { Size = larger });
        await Act(db,first,"Start");
        await Act(db,set,"Scale",new() { Capacity = 2 });
        await Act(db,set,"Rules",new() { Automatic = true, Maximum = 3 });
        await Act(db,set,"Evaluate",new() { CpuSample = 91 });
        var nics = (await new ComputeStore(db).Load()).OfType<Nic>().ToList();
        Assert.Equal(3,nics.Select(n => n.PrivateIp).Distinct().Count());
        await Act(db,set,"Evaluate",new() { CpuSample = 91 });
        Assert.Contains("3 → 3",set.Profile.LastEvaluation);
        await Act(db,set,"Evaluate",new() { CpuSample = 12 });
        await using var reopened = Open();
        var graph = await new ComputeStore(reopened).Load();
        var model = Assert.Single(graph.OfType<VmScaleSet>());
        Assert.True(model.Profile.Automatic);
        Assert.Contains(graph.OfType<VirtualMachine>(),v => v.Id == first.Id && v.Size == larger);
        Assert.Contains(graph.OfType<VirtualMachine>(),v => v.Size == model.Profile.Size);
        var guests = graph.OfType<VirtualMachine>().Select(v => v.Id).ToHashSet();
        Assert.Equal(2,guests.Count);
        Assert.All(graph.OfType<Nic>(),n => Assert.Contains(n.ParentId!.Value,guests));
        Assert.All(graph.OfType<ManagedDisk>(),d => Assert.Contains(d.ParentId!.Value,guests));
        await Act(reopened,model,"Delete");
        Assert.Empty(await new ComputeStore(reopened).Load());
    }

    [Fact]
    public async Task ComputeEssentialsScaleSetRejectsInvalidRulesAndIndividualDeletion()
    {
        await using var db = Open();
        var input = await Setup(db);
        input.Name = "fleet";
        input.Orchestration = "Uniform";
        var set = Assert.IsType<VmScaleSet>(await Service(db).Create("scale-sets",input));
        var guest = (await new ComputeStore(db).Load()).OfType<VirtualMachine>().First();
        await Act(db,guest,"Stop");
        await Assert.ThrowsAsync<NetworkError>(() => Act(db,guest,"Resize",new() { Size = ComputeCatalog.Sizes[1].Name }));
        var latest = (await new ComputeStore(db).Load()).Single(c => c.Id == guest.Id);
        await Assert.ThrowsAsync<NetworkError>(() => Act(db,latest,"Delete"));
        await Assert.ThrowsAsync<NetworkError>(() => Act(db,set,"Rules",new() { Minimum = 4, Maximum = 3 }));
        await using var reopened = Open();
        var graph = await new ComputeStore(reopened).Load();
        Assert.Equal(2,graph.Count(c => c.ParentId == set.Id));
        Assert.Equal("Uniform",Assert.Single(graph.OfType<VmScaleSet>()).Profile.Mode);
    }

    [Fact]
    public async Task ComputeEssentialsScaleSetBalancerMustStayUntilUnlinked()
    {
        await using var db = Open();
        var input = await Setup(db);
        var network = (await new NetworkStore(db).Load()).Single();
        var pool = new PracticeRow { Id = Guid.NewGuid(), Name = "internal", Kind = "InternalFront", NetworkId = network.Id,
            SubnetId = input.Subnet, Settings = """{"Ip":"10.0.1.220","FrontPort":80,"BackendPort":80,"ProbePort":80,"Persistence":"None"}""" };
        await using (var writer = await db.Database.BeginTransactionAsync())
        {
            await NetworkPracticeStore.Save(db,pool,false);
            await writer.CommitAsync();
        }
        input.Name = "poolset";
        input.BalancerId = pool.Id;
        var set = await Service(db).Create("scale-sets",input);
        await using (var blocked = await db.Database.BeginTransactionAsync())
            await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => NetworkPracticeStore.Save(db,pool,true));
        await Act(db,set,"Pool");
        await using var allowed = await db.Database.BeginTransactionAsync();
        await NetworkPracticeStore.Save(db,pool,true);
        await allowed.CommitAsync();
    }

    [Fact]
    public async Task ComputeEssentialsGroupMoveRequiresAcknowledgedDependencies()
    {
        await using var db = Open();
        var input = await Setup(db);
        var vm = await Service(db).Create("virtual-machines",input);
        var target = (await new ResourceGroups(new ManagementStore(db)).Create(new(input.Subscription,"target","eastus",[]))).GroupId!.Value;
        await Act(db,vm,"Stop");
        await Assert.ThrowsAsync<NetworkError>(() => Act(db,vm,"Move",new() { DestinationGroup = target }));
        var saved = (await new ComputeStore(db).Load()).Single(a => a.Id == vm.Id);
        Assert.Equal(input.Group,saved.GroupId);
        await Act(db,saved,"Move",new() { DestinationGroup = target, IncludeDependencies = true });
        await using var reopened = Open();
        var moved = await new ComputeStore(reopened).Load();
        Assert.All(moved,r => Assert.Equal(target,r.GroupId));
        Assert.Equal(input.Subnet,Assert.Single(moved.OfType<Nic>()).SubnetId);
        Assert.Equal(input.Group,Assert.Single(await new NetworkStore(reopened).Load()).GroupId);
    }

    [Fact]
    public async Task ComputeEssentialsSubscriptionMoveTransfersDedicatedNetwork()
    {
        await using var db = Open();
        var input = await Setup(db);
        var vm = await Service(db).Create("virtual-machines",input);
        var store = new ManagementStore(db);
        await store.EnsureTrainingSubscription(true);
        var secondary = (await store.Subscriptions()).Single(s => s.Id != input.Subscription);
        var target = (await new ResourceGroups(store).Create(new(secondary.Id,"cross","eastus",[]))).GroupId!.Value;
        await Act(db,vm,"Stop");
        await Act(db,vm,"Move",new() { DestinationGroup = target, IncludeDependencies = true });
        await using var reopened = Open();
        var network = Assert.Single(await new NetworkStore(reopened).Load());
        Assert.Equal(target,network.GroupId);
        var graph = await new ComputeStore(reopened).Load();
        Assert.All(graph,a => Assert.Equal(secondary.Id,a.Group.SubscriptionId));
        Assert.Equal(input.Subnet,Assert.Single(graph.OfType<Nic>()).SubnetId);
    }

    [Fact]
    public async Task HostingRegistryRoleAndWorkloadDependencySurviveReopen()
    {
        await using var db = Open();
        var input = await Setup(db);
        input.Name = "labregistry";
        var registry = Assert.IsType<Hosting>(await Service(db).Create("container-registries", input));
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, registry, "HostingPush", input));
        registry = (await new ComputeStore(db).Load()).OfType<Hosting>().Single(x => x.Id == registry.Id);
        input.Hosting.Access = "AcrPush";
        await Act(db, registry, "HostingAccess", input);
        await Act(db, registry, "HostingPush", input);
        input.Hosting.Access = "AcrPull";
        await Act(db, registry, "HostingAccess", input);
        await Act(db, registry, "HostingPull", input);
        input.Name = "labgroup";
        input.Hosting.Registry = registry.Id;
        input.Hosting.Access = "Public";
        var group = await Service(db).Create("container-instances", input);
        await Act(db, group, "HostingStop");
        await using var reopened = Open();
        var assets = await new ComputeStore(reopened).Load();
        var saved = assets.OfType<Hosting>().Single(x => x.Id == group.Id);
        Assert.Equal("Stopped", saved.Configuration.Status);
        Assert.Equal<Guid?>(registry.Id, saved.RegistryId);
        await Assert.ThrowsAsync<NetworkError>(() => Act(reopened, assets.Single(x => x.Id == registry.Id), "Delete"));
    }

    [Fact]
    public async Task HostingRevisionSplitAndBoundedHttpScaling()
    {
        await using var db = Open();
        var input = await Setup(db);
        input.Name = "revisionlab";
        input.Hosting.Environment = "practice";
        var app = Assert.IsType<Hosting>(await Service(db).Create("container-apps", input));
        input.Hosting.Image = "sample:v2";
        await Act(db, app, "HostingRevision", input);
        input.Hosting.Multiple = true;
        input.Hosting.Traffic = 20;
        await Act(db, app, "HostingTraffic", input);
        input.Hosting.Threshold = 10;
        input.Hosting.Maximum = 3;
        input.Hosting.Demand = 75;
        await Act(db, app, "HostingHttp", input);
        Assert.Equal(2, app.Configuration.Revisions.Count);
        Assert.Equal(20, app.Configuration.Traffic);
        Assert.Equal(3, app.Configuration.Capacity);
        input.Hosting.Minimum = 4;
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, app, "HostingHttp", input));
    }

    [Fact]
    public async Task HostingPlanControlsSlotsAndSwapPreservesStickyValues()
    {
        await using var db = Open();
        var input = await Setup(db);
        input.Name = "planlab";
        var plan = await Service(db).Create("app-service-plans", input);
        input.Name = "weblab";
        input.Hosting.Plan = plan.Id;
        var app = Assert.IsType<Hosting>(await Service(db).Create("app-services", input));
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, app, "HostingSlot"));
        var savedResources = await new ComputeStore(db).Load();
        plan = savedResources.Single(x => x.Id == plan.Id);
        app = savedResources.OfType<Hosting>().Single(x => x.Id == app.Id);
        input.Hosting.Tier = "Standard";
        await Act(db, plan, "HostingTier", input);
        await Act(db, app, "HostingSlot");
        input.Hosting.Slot = true;
        input.Hosting.Image = "sample:v2";
        await Act(db, app, "HostingDeploy", input);
        await Act(db, app, "HostingSwap");
        Assert.Equal("sample:v2", app.Configuration.Production.Artifact);
        Assert.Equal("Production", app.Configuration.ProductionSticky);
        Assert.Equal("Initial", app.Configuration.Staging?.Artifact);
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, plan, "Delete"));
    }

    [Fact]
    public async Task HostingRestoreRevertsProductionAndProtectsStorage()
    {
        await using var db = Open();
        var input = await Setup(db);
        input.Name = "hostingstore";
        var storage = await Service(db).Create("storage-accounts", input);
        input.Name = "restorelab";
        input.Hosting.NewPlan = "backupplan";
        input.Hosting.Tier = "Standard";
        var site = Assert.IsType<Hosting>(await Service(db).Create("app-services", input));
        input.Hosting.Destination = storage.Id;
        input.Hosting.Daily = true;
        await Act(db, site, "HostingBackup", input);
        input.Hosting.Setting = "Test";
        await Act(db, site, "HostingSettings", input);
        Assert.Equal("Test", site.Configuration.Production.Setting);
        await Act(db, site, "HostingRestore", input);
        Assert.Equal("Demo", site.Configuration.Production.Setting);
        Assert.True(site.Configuration.Daily);
        Assert.Single(site.Configuration.Backups);
        await Assert.ThrowsAsync<NetworkError>(() => Act(db, storage, "Delete"));
    }
}
