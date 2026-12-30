using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Compute;
using AzureScope.Core.Identity;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AzureScope.Tests;

public sealed class DirectoryTests : IDisposable
{
    private sealed record HistoricalComputeRow(Guid Id, string Name, Guid GroupId, Guid? ParentId,
        Guid? PublicId, Guid? SubnetId, string Kind);

    sealed class Clock : TimeProvider
    {
        public DateTimeOffset Instant = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Instant;
    }
    readonly Clock clock = new();
    readonly DirectoryInfo root = Directory.CreateTempSubdirectory("directory-");
    readonly AppDbContext db;
    readonly DirectoryService service;

    AppDbContext Open() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlite($"Data Source={root.FullName}/test.db;Pooling=False;Foreign Keys=True").Options);

    public DirectoryTests()
    {
        db = Open();
        DatabaseInitializer.Initialize(db);
        service = new(new DirectoryStore(db), clock);
    }
    public void Dispose()
    {
        db.Dispose();
        root.Delete(true);
    }
    static UserInput Member(string name, Guid? manager = null) => new()
    {
        Domain = "azurescopelab.onmicrosoft.com", LocalName = name,
        DisplayName = "Example " + name, ManagerId = manager
    };
    Task Apply(string operation, params DirectoryUser[] users) =>
        service.Apply(operation, users.ToDictionary(x => x.Id, x => x.Version));

    [Fact]
    public async Task UpgradeFromComputeKeepsSubscriptionAndResourceHistory()
    {
        using var previous = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={root.FullName}/previous.db;Pooling=False;Foreign Keys=True").Options);
        await previous.Database.MigrateAsync("20261218000200_Compute");
        var store = new ManagementStore(previous);
        await store.EnsureTrainingSubscription(false);
        await store.EnsureTrainingSubscription(true);
        var subscriptions = await store.Subscriptions();
        var primary = subscriptions.Single(x => x.TrainingKey == "primary");
        var result = await new AzureScope.Simulation.Management.ResourceGroups(store)
            .Create(new(primary.Id, "previous", "eastus", []));
        var networks = new NetworkStore(previous);
        var compute = new ComputeStore(previous);
        var group = result.GroupId!.Value;
        var net = await HistoricalSchemaFixtures.CreateNetwork(previous, group,
            "previous-net", "web", "10.0.1.0/24", "previous-nsg");
        // The current compute hierarchy selects Settings, which did not exist at Compute or Directory.
        var vm = Guid.NewGuid();
        var ip = Guid.NewGuid();
        var subnet = net.Subnets[0].Id;
        var now = clock.GetUtcNow().UtcDateTime;
        await previous.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO ComputeResources
                (Id, Kind, GroupId, Name, Location, Zone, CreatedUtc, UpdatedUtc, Version, Tags,
                 ParentId, DeleteWithVm, Size, Power, GiB, SubnetId, PublicId, "Primary", Address)
            VALUES
                ({vm}, 'vm', {group}, 'lab-vm', 'eastus', 0, {now}, {now}, {Guid.NewGuid()}, '[]',
                 NULL, 0, 'Standard_B2s_v2', 'Running', NULL, NULL, NULL, NULL, NULL),
                ({ip}, 'ip', {group}, 'lab-ip', 'eastus', 0, {now}, {now}, {Guid.NewGuid()}, '[]',
                 NULL, 0, NULL, NULL, NULL, NULL, NULL, NULL, '203.0.113.1'),
                ({Guid.NewGuid()}, 'disk', {group}, 'lab-os', 'eastus', 0, {now}, {now}, {Guid.NewGuid()}, '[]',
                 {vm}, 1, NULL, NULL, 128, NULL, NULL, NULL, NULL),
                ({Guid.NewGuid()}, 'nic', {group}, 'lab-nic', 'eastus', 0, {now}, {now}, {Guid.NewGuid()}, '[]',
                 {vm}, 1, NULL, NULL, NULL, {subnet}, {ip}, 1, NULL)
            """);
        async Task<string[]> Snapshot(bool current = false)
        {
            // Project only Networking-era columns until startup applies StorageNetworks.
            var ns = current ? await networks.Load() : await previous.Set<NetworkResource>()
                .AsNoTracking().Select(n => new NetworkResource
                {
                    Id = n.Id, Name = n.Name, Group = n.Group, IsVnet = n.IsVnet, Version = n.Version
                }).ToListAsync();
            Assert.Contains(ns, n => n.Id == net.Id && n.Version == net.Version && n.Name == "previous-net");
            Assert.Contains(ns, n => !n.IsVnet && n.Name == "previous-nsg");
            var web = await previous.Set<Subnet>().AsNoTracking()
                .Select(s => new { s.Id, s.ParentId, s.Name, s.Prefix }).SingleAsync();
            Assert.Equal((subnet, net.Id, "web", "10.0.1.0/24"), (web.Id, web.ParentId, web.Name, web.Prefix));
            // Kind predates the ResourceKind discriminator. Even a Nic type test
            // would make EF read ResourceKind before ComputeEssentials runs.
            var rows = await previous.Database.SqlQueryRaw<HistoricalComputeRow>("""
                SELECT Id, Name, GroupId, ParentId, PublicId, SubnetId, Kind FROM ComputeResources
                """).ToListAsync();
            var ownerGroup = await previous.ResourceGroups.AsNoTracking().SingleAsync();
            Assert.All(rows, row => Assert.Equal(ownerGroup.Id, row.GroupId));
            Assert.Contains(rows, x => x.Kind == "disk" && x.ParentId == vm);
            Assert.Contains(rows, x => x.Kind == "nic" && x.ParentId == vm && x.PublicId == ip && x.SubnetId == subnet);
            var cs = current ? await compute.Load() : rows.Select(row =>
            {
                ComputeResource resource = row.Kind switch
                {
                    "vm" => new VirtualMachine { Id = row.Id },
                    "disk" => new ManagedDisk { Id = row.Id },
                    "nic" => new Nic { Id = row.Id },
                    "ip" => new PublicIp { Id = row.Id },
                    _ => throw new InvalidOperationException(row.Kind)
                };
                resource.Group = ownerGroup;
                resource.Name = row.Name;
                return resource;
            }).ToList();
            Assert.Contains(ns, n => n.IsVnet);
            Assert.Contains(ns, n => !n.IsVnet);
            Assert.Contains(cs, x => x is VirtualMachine);
            Assert.Contains(cs, x => x is ManagedDisk);
            Assert.Contains(cs, x => x is Nic);
            Assert.Contains(cs, x => x is PublicIp);
            return ns.Select(n => n.Id + n.ArmId).Concat(cs.Select(c => c.Id + c.ArmId))
                .Append(previous.ResourceGroups.Single().ArmId).Order().ToArray();
        }
        var original = await Snapshot();
        previous.ChangeTracker.Clear();
        var events = previous.ManagementEvents.Select(e => e.Id).ToArray();
        Assert.NotEmpty(events);
        var deployments = await previous.Deployments.Select(d => d.Id).OrderBy(id => id).ToArrayAsync();
        Assert.NotEmpty(deployments);
        await previous.Database.MigrateAsync("20261222000100_Directory");
        Assert.Equal(original, await Snapshot());
        previous.ChangeTracker.Clear();
        DatabaseInitializer.Initialize(previous);
        var directory = new DirectoryService(new DirectoryStore(previous), clock);
        await directory.Save(Member("first"));
        Assert.Equal(primary.TenantId, (await directory.Tenant()).Id);
        Assert.Equal(subscriptions.Select(x => x.Id), (await store.Subscriptions()).Select(x => x.Id));
        Assert.Equal(result.GroupId, previous.ResourceGroups.Single().Id);
        Assert.Equal(events, previous.ManagementEvents.Select(e => e.Id).ToArray());
        previous.ChangeTracker.Clear();
        Assert.Equal(original, await Snapshot(current: true));
        Assert.Equal(deployments, await previous.Deployments.Select(d => d.Id).OrderBy(id => id).ToArrayAsync());
        Assert.Single(await directory.Events());
    }

    [Fact]
    public async Task RestartKeepsTenantSubscriptionProfileManagerAndObjectIdentity()
    {
        var tenant = await service.Tenant();
        var subscription = db.Subscriptions.Single();
        Assert.Empty(await service.Users());
        await service.Rename("Training", tenant.Version);
        var manager = await service.Save(Member("leader"));
        var user = await service.Save(Member("learner", manager.Id));
        var edit = Member("renamed", manager.Id);
        edit.Profile.Department = "Training";
        await service.Save(edit, id:user.Id, version:user.Version);
        using var reopened = Open();
        DatabaseInitializer.Initialize(reopened);
        var directory = new DirectoryService(new DirectoryStore(reopened), clock);
        Assert.Equal(subscription.Id, reopened.Subscriptions.Single().Id);
        Assert.Equal(subscription.TenantId, (await directory.Tenant()).Id);
        Assert.Equal("Training", (await directory.Tenant()).DisplayName);
        var saved = (await directory.Users()).Single(x => x.Id == user.Id);
        Assert.Equal(manager.Id, saved.ManagerId);
        Assert.Equal("Training", saved.Profile.Department);
        Assert.StartsWith("renamed@", saved.Upn);
        Assert.Contains(await directory.Events(user.Id), e => e.Activity == "Change UPN");
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("bad@name")]
    [InlineData("a.")]
    [InlineData("a b")]
    [InlineData("a+b")]
    public async Task InvalidPrincipalDoesNotWrite(string local)
    {
        await Assert.ThrowsAsync<DirectoryError>(() => service.Save(Member(local)));
        Assert.Empty(await service.Events());
        Assert.Empty(await service.Users());
    }

    [Fact]
    public async Task ReviewAndFailedValidationNeverCommit()
    {
        var draft = Member("review");
        await service.Save(draft, review:true);
        Assert.Empty(await service.Users());
        draft.Domain = "example.com";
        await Assert.ThrowsAsync<DirectoryError>(() => service.Save(draft));
        draft = Member("review");
        draft.Profile.UsageLocation = "invalid";
        await Assert.ThrowsAsync<DirectoryError>(() => service.Save(draft));
        Assert.Empty(await service.Events());
    }

    [Fact]
    public async Task StaleWritesAndConcurrentDuplicatesLeaveNoExtraEvents()
    {
        using var second = Open();
        var other = new DirectoryService(new DirectoryStore(second), clock);
        var stale = await other.Tenant();
        var first = await service.Save(Member("example"));
        await Assert.ThrowsAsync<DirectoryError>(() => other.Rename("Race", stale.Version));
        await Assert.ThrowsAsync<DirectoryError>(() => other.Save(Member("EXAMPLE")));
        await Assert.ThrowsAsync<DirectoryError>(() => service.Save(Member("stale"), id:first.Id, version:Guid.Empty));
        Assert.Single(await service.Events());
    }

    [Fact]
    public async Task ManagerChecksAndDeletionCleanup()
    {
        var a = await service.Save(Member("a"));
        var b = await service.Save(Member("b", a.Id));
        foreach (var manager in new[]{a.Id,b.Id,Guid.NewGuid()})
            await Assert.ThrowsAsync<DirectoryError>(() => service.Save(Member("a", manager), id:a.Id, version:a.Version));
        await Apply("Disable account",a);
        await Assert.ThrowsAsync<DirectoryError>(() => service.Save(Member("c",a.Id)));
        await Apply("Delete user",a);
        Assert.Null(b.ManagerId);
        await Apply("Restore user",a);
        Assert.False(a.Enabled);
        Assert.Contains(await service.Events(b.Id), x => x.Activity == "Remove manager");
    }

    [Fact]
    public async Task RestorationConflictsExpiryAndPurge()
    {
        var a = await service.Save(Member("sample"));
        await Apply("Delete user",a);
        var b = await service.Save(Member("SAMPLE"));
        await Assert.ThrowsAsync<DirectoryError>(() => Apply("Restore user",a));
        await Apply("Delete user",b);
        await Assert.ThrowsAsync<DirectoryError>(() => Apply("Restore user",a,b));
        Assert.NotNull(a.DeletedUtc);
        clock.Instant = clock.Instant.AddDays(30).AddSeconds(-1);
        await Apply("Restore user",a);
        Assert.Equal(a.Id,(await service.Users()).Single(x => x.DeletedUtc == null).Id);
        await Apply("Permanently delete",b);
        await Assert.ThrowsAsync<DirectoryError>(() => Apply("Restore user",b));
        await Apply("Delete user",a);
        clock.Instant = clock.Instant.AddDays(30);
        await Assert.ThrowsAsync<DirectoryError>(() => Apply("Restore user",a));
        await Apply("Permanently delete",a);
        Assert.Empty(await service.Users());
        Assert.Contains(await service.Events(a.Id), e => e.Activity == "Permanently delete");
    }

    [Fact]
    public async Task GuestRedemptionAndPasswordStateAreSeparate()
    {
        var member = Member("internal");
        member.RequireChange = false;
        var u = await service.Save(member);
        var g = await service.Save(new(){ExternalEmail="consultant@example.com"}, true);
        Assert.StartsWith("consultant_example.com#EXT#@",g.Upn);
        Assert.Equal("Pending acceptance",g.ExternalState);
        await Assert.ThrowsAsync<DirectoryError>(() => Apply("Reset password",g));
        await Apply("Simulate redemption",g);
        Assert.Equal("Accepted",g.ExternalState);
        await Apply("Reset password",u);
        Assert.True(u.RequireChange);
        Assert.Equal(service.Now,u.ResetUtc);
        await Apply("Disable account",g);
        await Assert.ThrowsAsync<DirectoryError>(() => Apply("Disable account",u,g));
        Assert.True(u.Enabled);
    }

    [Fact]
    public async Task GuestIdentityAndInvalidInputsCannotMutateDirectory()
    {
        var invalid = Member("empty");
        invalid.DisplayName = "  ";
        await Assert.ThrowsAsync<DirectoryError>(() => service.Save(invalid));
        var guest = await service.Save(new(){ExternalEmail="guest@example.com"}, true);
        await Assert.ThrowsAsync<DirectoryError>(() => service.Save(new(){ExternalEmail="GUEST@example.com"}, true));
        var change = UserInput.From(guest);
        change.ExternalEmail = "other@example.com";
        await Assert.ThrowsAsync<DirectoryError>(() => service.Save(change, id:guest.Id, version:guest.Version));
        await Assert.ThrowsAsync<DirectoryError>(() => Apply("Enable account", guest));
        foreach (var op in new[]{"Delete user","Restore user"})
            await Assert.ThrowsAsync<DirectoryError>(() => service.Apply(op, new Dictionary<Guid,Guid>{{Guid.NewGuid(),Guid.NewGuid()}}));
        Assert.Single(await service.Events());
    }

    [Fact]
    public async Task OverlappingSnapshotsRejectStaleEditAndDuplicateInsert()
    {
        var first = await service.Save(Member("original"));
        using var peer = Open();
        var other = new DirectoryService(new DirectoryStore(peer),clock);
        var stale = (await other.Users()).Single();
        await service.Save(Member("new"),id:first.Id,version:first.Version);
        await Assert.ThrowsAsync<DirectoryError>(() => other.Save(Member("old"),id:stale.Id,version:stale.Version));
        // Stage a competing insert before the winning transaction commits.
        var duplicate = new DirectoryUser { TenantId=first.TenantId, Upn="RACE@azurescopelab.onmicrosoft.com", DisplayName="Race", Nickname="race" };
        peer.Add(duplicate);
        await service.Save(Member("race"));
        await Assert.ThrowsAsync<DbUpdateException>(() => peer.SaveChangesAsync());
        Assert.Equal(2,(await service.Users()).Count);
        Assert.Equal(4,(await service.Events()).Count); // Two creates, update and UPN change.
    }

    [Fact]
    public async Task FailedAuditWriteRollsBackUserAndTenantVersion()
    {
        var version = (await service.Tenant()).Version;
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER reject_event BEFORE INSERT ON DirectoryEvents BEGIN SELECT RAISE(ABORT,'test'); END");
        await Assert.ThrowsAsync<DirectoryError>(() => service.Save(Member("rollback")));
        using var fresh = Open();
        Assert.Empty(fresh.Set<DirectoryUser>());
        Assert.Empty(fresh.Set<DirectoryEvent>());
        Assert.Equal(version,fresh.Set<TenantProfile>().Single().Version);
    }

    [Fact]
    public async Task OtherTenantObjectsCannotBeSeenOrLinked()
    {
        var tenant = new TrainingTenant { Name="Other" };
        db.Add(tenant);
        db.Add(new TenantProfile { Id=tenant.Id });
        var outside = new DirectoryUser { TenantId=tenant.Id, DisplayName="Other", Upn="other@example.com", Nickname="other" };
        db.Add(outside);
        db.Add(new DirectoryEvent { TenantId=tenant.Id, TargetId=outside.Id, Activity="Create user" });
        await db.SaveChangesAsync();
        Assert.Empty(await service.Users());
        Assert.Empty(await service.Events());
        await Assert.ThrowsAsync<DirectoryError>(() => Apply("Delete user",outside));
        await Assert.ThrowsAsync<DirectoryError>(() => service.Save(Member("local",outside.Id)));
    }

    [Fact]
    public async Task AuditContainsChangedNamesWithoutProfileValues()
    {
        var user = await service.Save(Member("alex"));
        var change = Member("renamed");
        change.Profile.Department = "Training sample";
        await service.Save(change,id:user.Id,version:user.Version);
        var events = await service.Events(user.Id);
        var update = events.Single(e=>e.Activity=="Update user");
        Assert.Contains("Department",update.ModifiedProperties);
        Assert.Equal(update.CorrelationId,events.Single(e=>e.Activity=="Change UPN").CorrelationId);
        Assert.All(events,e=>{
            Assert.Equal(service.Now,e.TimestampUtc);
            Assert.Equal("UserManagement",e.Category);
            Assert.Equal("Success",e.Result);
            Assert.Equal("Training administrator",e.InitiatedBy);
            Assert.DoesNotContain("Training sample",e.ModifiedProperties!);
        });
        foreach(var type in new[]{typeof(DirectoryUser),typeof(DirectoryEvent),typeof(UserProfile),typeof(UserInput)})
            Assert.DoesNotContain(type.GetProperties(),p=>p.Name.Contains("password",StringComparison.OrdinalIgnoreCase));
    }
}
