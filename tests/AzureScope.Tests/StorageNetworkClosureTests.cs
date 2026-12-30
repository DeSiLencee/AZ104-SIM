using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using AzureScope.Simulation.Networking;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    static Networks StorageTopology(AppDbContext context) =>
        new(new NetworkStore(context), new ManagementStore(context), new ComputeStore(context));

    static ComputeService StorageCommands(AppDbContext context) =>
        new(new ComputeStore(context), new NetworkStore(context), new ManagementStore(context));

    private async Task SetGovernance(Guid tenant, params Control[] controls)
    {
        var state = new GovernanceState();
        state.Controls.AddRange(controls);
        var row = await db.Set<GovernanceDocument>().FindAsync(tenant);
        if (row == null)
        {
            row = new GovernanceDocument { Id = tenant };
            db.Add(row);
        }
        row.Payload = System.Text.Json.JsonSerializer.Serialize(state);
        row.Version = Guid.NewGuid();
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task GovernanceReportingTracksInheritedDenialExclusionAndCorrection()
    {
        var root = Guid.NewGuid();
        var branch = Guid.NewGuid();
        var subscription = Guid.NewGuid();
        var state = new GovernanceState();
        state.Parents[subscription] = branch;
        var group = new Asset(Guid.NewGuid(),subscription,null,"rg","Resource group","eastus",[]);
        var child = new Asset(Guid.NewGuid(),subscription,group.Id,"disk","Disk","eastus",[]);
        var deny = new Control(branch,"Require tag","Owner",child.Id);
        state.Controls.Add(new(subscription,"Audit tag","Cost"));
        state.Guard(group,root,false);
        state.Controls.Add(deny);
        Assert.True(state.Evaluates(deny,group,root));
        Assert.False(state.Evaluates(deny,child,root));
        Assert.False(state.Evaluates(new(subscription,"Allowed locations","westus"),group,root));
        state.Guard(child,root,false);
        var included = child with { Id = Guid.NewGuid() };
        Assert.True(state.Evaluates(deny,included,root));
        Assert.Throws<NetworkError>(() => state.Guard(included,root,false));
        Assert.False(GovernanceState.Compliant(deny,group,null));
        Assert.Throws<NetworkError>(() => state.Guard(group,root,false));
        group.Tags.Add(new("Owner","Lab"));
        state.Guard(group,root,false);
        Assert.True(GovernanceState.Compliant(deny,group,null));

        var sub = await SubscriptionScope();
        var target = await NewGroup(sub,"rg-tagcheck");
        var requirement = new Control(target.Id,deny.Kind,deny.Parameter);
        await SetGovernance(sub.Subscription.TenantId,requirement);
        db.ChangeTracker.Clear();
        var stored = await db.ResourceGroups.Include(g => g.Tags).SingleAsync(g => g.Id == target.Id);
        stored.Tags.Add(new() { GroupId = stored.Id, Name = "Cost", NameKey = "COST", Value = "Lab" });
        await Assert.ThrowsAsync<NetworkError>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        var corrected = await db.ResourceGroups.Include(g => g.Tags).SingleAsync(g => g.Id == target.Id);
        Assert.Empty(corrected.Tags);
        corrected.Tags.Add(new()
        {
            GroupId = corrected.Id, Name = deny.Parameter, NameKey = deny.Parameter.ToUpperInvariant(), Value = "Lab"
        });
        await db.SaveChangesAsync();
        await using var fresh = Open();
        var saved = await fresh.ResourceGroups.Include(g => g.Tags).SingleAsync(g => g.Id == target.Id);
        var reported = new Asset(saved.Id,saved.SubscriptionId,null,saved.Name,"Resource group",saved.Location,
            saved.Tags.Select(t => new TagInput(t.Name,t.Value)).ToList());
        Assert.True(GovernanceState.Compliant(requirement,reported,null));
    }

    [Fact]
    public async Task GovernanceLockedChildPreservesGroupAndSibling()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub,"rg-atomic");
        var one = await StorageTopology(db).Create(new(true,sub.Id,group.Id,"firstnet","eastus","10.6.0.0/16",
            [new("data","10.6.1.0/24")],[]));
        db.ChangeTracker.Clear();
        var two = await StorageTopology(db).Create(new(true,sub.Id,group.Id,"secondnet","eastus","10.7.0.0/16",
            [new("data","10.7.1.0/24")],[]));
        await SetGovernance(sub.Subscription.TenantId,new Control(two.Id,"CanNotDelete","Keep"));
        db.ChangeTracker.Clear();
        var current = (await new ManagementStore(db).Group(group.Id))!;
        await Assert.ThrowsAsync<NetworkError>(() => StorageTopology(db).DeleteGroup(group.Id,current.Version,
            group.Name,[one.Version,two.Version]));
        await using var fresh = Open();
        Assert.True(await fresh.ResourceGroups.AnyAsync(g => g.Id == group.Id));
        Assert.Equal(2,await fresh.Set<NetworkResource>().CountAsync(n => n.GroupId == group.Id));
        Assert.Equal(2,await fresh.Set<Subnet>().CountAsync(x => x.ParentId == one.Id || x.ParentId == two.Id));
    }

    [Fact]
    public async Task GovernanceFirewallCleanupChecksSurvivingAccountBeforeCascade()
    {
        var sub = await SubscriptionScope();
        var netGroup = await NewGroup(sub, "rg-linknet");
        var accounts = await NewGroup(sub, "rg-linkaccounts");
        var layout = new Creation(true, sub.Id, netGroup.Id, "linknet", "eastus", "10.6.0.0/16",
            [new("data", "10.6.1.0/24"), new("other", "10.6.2.0/24")], []);
        var net = await StorageTopology(db).Create(layout);
        foreach (var child in net.Subnets) child.SetStorageEndpoint("Microsoft.Storage");
        await db.SaveChangesAsync();
        var ids = net.Subnets.Select(s => s.Id).ToList();
        const string name = "linkpair104a";
        db.ChangeTracker.Clear();
        await StorageCommands(db).Create("storage-accounts", new()
        {
            Group = accounts.Id, Subscription = sub.Id, Name = name, AddSubnets = ids,
            SubnetVersions = ids.ToDictionary(id => id, _ => net.Version),
            Account = new() { Firewall = new() { DefaultAction = "Deny", IpRules = "8.8.8.8" } }
        });
        db.ChangeTracker.Clear();
        var account = await db.Set<StorageAccount>().SingleAsync(x => x.GroupId == accounts.Id);
        await SetGovernance(sub.Subscription.TenantId,new Control(accounts.Id,"ReadOnly","Freeze"));
        db.ChangeTracker.Clear();
        db.Remove(await db.Set<NetworkResource>().SingleAsync(x => x.Id == net.Id));
        await Assert.ThrowsAsync<NetworkError>(() => db.SaveChangesAsync());
        await using var fresh = Open();
        Assert.Equal(account.Version,(await fresh.Set<StorageAccount>().SingleAsync(a => a.Id == account.Id)).Version);
        Assert.Equal(ids.Count,await fresh.Set<StorageSubnetRule>().CountAsync(x => x.AccountId == account.Id));
        Assert.True(await fresh.Set<NetworkResource>().AnyAsync(x => x.Id == net.Id));
    }

    [Fact]
    public async Task GovernanceReadOnlyPermitsBlobUploadAndBlocksManagementUntilRemoval()
    {
        var account = await DataAccount("govplane104");
        var subscriptionId = await db.ResourceGroups.Where(g => g.Id == account.GroupId).Select(g => g.SubscriptionId).SingleAsync();
        var subscription = await db.Subscriptions.SingleAsync(s => s.Id == subscriptionId);
        var objects = new StorageObjects(db,clock,new(100));
        await using var tx = await db.Database.BeginTransactionAsync();
        var container = await objects.Create(account,false,"inbox","Private",0);
        await db.SaveChangesAsync();
        await SetGovernance(subscription.TenantId,new Control(subscription.Id,"ReadOnly","Freeze"));
        await Assert.ThrowsAsync<NetworkError>(() => db.GuardStorageManagement(account.Id));
        var tracked = await db.Set<StorageAccount>().SingleAsync(x => x.Id == account.Id);
        tracked.Tags.Add(new("Owner","Lab"));
        await Assert.ThrowsAsync<NetworkError>(() => db.SaveChangesAsync());
        tracked.Tags.Clear();
        db.Entry(tracked).State = EntityState.Unchanged;
        await objects.Put(account,container,"example",[1],"",null,false);
        await db.SaveChangesAsync();
        Assert.True(await db.Set<StorageEntry>().AnyAsync(x => x.CollectionId == container.Id));
        await SetGovernance(subscription.TenantId);
        await db.GuardStorageManagement(account.Id);
        await tx.CommitAsync();
    }

    [Theory]
    [InlineData("vnet")]
    [InlineData("network-group")]
    [InlineData("account-group")]
    [InlineData("both")]
    [InlineData("unloaded")]
    public async Task StoragePrincipalCleanup(string path)
    {
        var sub = await SubscriptionScope();
        var netGroup = await NewGroup(sub, "rg-linknet");
        var accounts = path == "both" ? netGroup : await NewGroup(sub, "rg-linkaccounts");
        var layout = new Creation(true, sub.Id, netGroup.Id, "linknet", "eastus", "10.6.0.0/16",
            [new("data", "10.6.1.0/24"), new("other", "10.6.2.0/24")], []);
        var net = await StorageTopology(db).Create(layout);
        foreach (var child in net.Subnets) child.SetStorageEndpoint("Microsoft.Storage");
        await db.SaveChangesAsync();
        var ids = net.Subnets.Select(s => s.Id).ToList();
        foreach (var name in new[] { "linkpair104a", "linkpair104b" })
        {
            db.ChangeTracker.Clear();
            await StorageCommands(db).Create("storage-accounts", new()
            {
                Group = accounts.Id, Subscription = sub.Id, Name = name, AddSubnets = ids,
                SubnetVersions = ids.ToDictionary(id => id, _ => net.Version),
                Account = new() { Firewall = new() { DefaultAction = "Deny", IpRules = "8.8.8.8" } }
            });
        }
        db.ChangeTracker.Clear();
        var before = (await new ComputeStore(db).Load()).OfType<StorageAccount>().ToDictionary(a => a.Id);
        Assert.Equal(2, before.Count);
        Assert.Equal(4, await db.Set<StorageSubnetRule>().CountAsync());
        db.ChangeTracker.Clear();
        if (path == "unloaded")
        {
            await using var duplicate = Open();
            var previous = before.Values.First();
            duplicate.Add(new StorageSubnetRule { AccountId = previous.Id, SubnetId = ids[0] });
            await Assert.ThrowsAsync<DbUpdateException>(() => duplicate.SaveChangesAsync());
            await using var unchanged = Open();
            Assert.Equal(4, await unchanged.Set<StorageSubnetRule>().CountAsync());
            Assert.Equal(previous.Version, (await unchanged.Set<StorageAccount>().SingleAsync(a => a.Id == previous.Id)).Version);
        }
        if (path == "network-group")
        {
            await using var dependency = Open();
            var adapter = await StorageCommands(dependency).Create("network-interfaces", new()
            {
                Name = "externalnic", Subscription = sub.Id, Group = accounts.Id, Subnet = ids[0]
            });
            // Allocating the NIC's private IP advances the VNet concurrency token.
            var allocated = await dependency.Set<NetworkResource>().AsNoTracking().SingleAsync(n => n.Id == net.Id);
            Assert.NotEqual(net.Version, allocated.Version);
            await using var blocked = Open();
            var owner = (await new ManagementStore(blocked).Group(netGroup.Id))!;
            var result = await StorageTopology(blocked).DeleteGroup(owner.Id, owner.Version, owner.Name, [allocated.Version]);
            Assert.False(result.Success);
            Assert.Equal("Detach cross-group compute dependencies first.", result.Error);
            await using var intact = Open();
            Assert.Equal(4, await intact.Set<StorageSubnetRule>().CountAsync());
            var preserved = await intact.Set<NetworkResource>().SingleAsync();
            Assert.Equal(net.Id, preserved.Id);
            Assert.Equal(allocated.Version, preserved.Version);
            foreach (var account in await intact.Set<StorageAccount>().ToListAsync())
                Assert.Equal(before[account.Id].Version, account.Version);
            await using var detach = Open();
            await StorageCommands(detach).Apply(adapter.Id, "Delete", new() { Version = adapter.Version, Confirm = adapter.Name });
        }
        if (path == "vnet")
        {
            await using var pending = Open();
            var snapshot = (await new ComputeStore(pending).Load()).OfType<StorageAccount>().First();
            await using var winner = Open();
            await StorageCommands(winner).Apply(snapshot.Id, "Networking", new()
            {
                Version = snapshot.Version, Account = snapshot.Settings with { PublicAccess = "Disabled" }
            });
            await Assert.ThrowsAsync<NetworkError>(() => StorageTopology(pending).Change(net.Id, "Delete",
                new() { Version = net.Version, Confirm = net.Name }));
            await using var retained = Open();
            Assert.Equal(4, await retained.Set<StorageSubnetRule>().CountAsync());
            Assert.Equal(2, await retained.Set<Subnet>().CountAsync());
            Assert.Equal(net.Version, (await retained.Set<NetworkResource>().SingleAsync()).Version);
            before = (await new ComputeStore(retained).Load()).OfType<StorageAccount>().ToDictionary(a => a.Id);
            Assert.Equal("Disabled", before[snapshot.Id].Settings.PublicAccess);
        }
        if (path == "vnet")
            await StorageTopology(db).Change(net.Id, "Delete", new() { Version = net.Version, Confirm = net.Name });
        else if (path == "unloaded")
        {
            db.Remove(await db.Set<NetworkResource>().SingleAsync(n => n.Id == net.Id));
            Assert.Empty(db.ChangeTracker.Entries<Subnet>());
            await db.SaveChangesAsync();
        }
        else
        {
            var target = path == "account-group" ? accounts : netGroup;
            var group = (await new ManagementStore(db).Group(target.Id))!;
            var versions = before.Values.Where(a => a.GroupId == group.Id).Select(a => a.Version).ToList();
            if (group.Id == netGroup.Id)
                versions.Add(await db.Set<NetworkResource>().Where(n => n.Id == net.Id).Select(n => n.Version).SingleAsync());
            Assert.True((await StorageTopology(db).DeleteGroup(group.Id, group.Version, group.Name, versions.ToArray())).Success);
        }

        await using var fresh = Open();
        Assert.Empty(await fresh.Set<StorageSubnetRule>().ToListAsync());
        var survivors = (await new ComputeStore(fresh).Load()).OfType<StorageAccount>().ToList();
        if (path is "both" or "account-group") Assert.Empty(survivors);
        else
        {
            Assert.Equal(2, survivors.Count);
            foreach (var survivor in survivors)
            {
                var original = before[survivor.Id];
                Assert.NotEqual(original.Version, survivor.Version);
                Assert.Equal(original.Settings, survivor.Settings);
                Assert.Empty(survivor.NetworkRules);
                await Assert.ThrowsAsync<NetworkError>(() => StorageCommands(fresh).Apply(survivor.Id, "Networking",
                    new() { Version = original.Version, Account = original.Settings with { PublicAccess = "Disabled" } }));
                fresh.ChangeTracker.Clear();
            }
        }
        var topology = await new NetworkStore(fresh).Load();
        if (path == "account-group")
        {
            var retained = Assert.Single(topology);
            Assert.Equal(net.Version, retained.Version);
            Assert.All(retained.Subnets, child => Assert.Equal("Microsoft.Storage", child.StorageEndpoint));
            var replacement = await StorageCommands(fresh).Create("storage-accounts", new()
            {
                Group = netGroup.Id, Subscription = sub.Id, Name = "linkpair104a"
            });
            Assert.DoesNotContain(replacement.Id, before.Keys);
        }
        else
        {
            Assert.Empty(topology);
            if (path == "vnet")
            {
                var replacement = await StorageTopology(fresh).Create(layout);
                Assert.NotEqual(net.Id, replacement.Id);
                Assert.All(replacement.Subnets, child => Assert.DoesNotContain(child.Id, ids));
            }
        }
        await using var final = Open();
        Assert.Empty(await final.Set<StorageSubnetRule>().ToListAsync());
        await final.Database.OpenConnectionAsync();
        await using var integrity = final.Database.GetDbConnection().CreateCommand();
        integrity.CommandText = "PRAGMA foreign_key_check";
        Assert.Null(await integrity.ExecuteScalarAsync());
    }

    [Theory]
    [InlineData("valid")]
    [InlineData("disabled")]
    [InlineData("deleted")]
    [InlineData("replaced")]
    public async Task CrossSubscriptionLinkRechecksPersistedTopology(string change)
    {
        var primary = await SubscriptionScope();
        var local = await NewGroup(primary, "rg-localstore");
        await new ManagementStore(db).EnsureTrainingSubscription(true);
        var remote = await db.Set<Subscription>().SingleAsync(s => s.Id != primary.Id && s.TenantId == primary.Subscription.TenantId);
        var group = await new AzureScope.Simulation.Management.ResourceGroups(new ManagementStore(db))
            .Create(new(remote.Id, "rg-remotelink", "eastus", []));
        var net = await StorageTopology(db).Create(new(true, remote.Id, group.GroupId!.Value, "remotelink",
            "eastus", "10.9.0.0/16", [new("data", "10.9.1.0/24")], []));
        var child = Assert.Single(net.Subnets);
        child.SetStorageEndpoint("Microsoft.Storage");
        await db.SaveChangesAsync();
        var account = await StorageCommands(db).Create("storage-accounts", new()
        {
            Subscription = primary.Id, Group = local.Id, Name = "remotecheck104"
        });
        var input = new ComputeInput
        {
            Version = account.Version, AddSubnets = [child.Id], SubnetVersions = new() { [child.Id] = net.Version },
            Account = new() { Firewall = new() { DefaultAction = "Deny" } }
        };
        async Task<NetworkResource> Snapshot()
        {
            await using var reader = Open();
            return (await new NetworkStore(reader).Load()).Single(n => n.Id == net.Id);
        }
        var original = await Snapshot();
        Assert.Equal(net.Version, original.Version);
        Assert.Equal("Microsoft.Storage", Assert.Single(original.Subnets).StorageEndpoint);

        async Task<NetworkResource> Edit(NetworkResource prior, string? endpoint)
        {
            await using var writer = Open();
            await StorageTopology(writer).Change(net.Id, "Subnet", new()
            {
                Version = prior.Version, Child = child.Id, Name = child.Name, Prefix = child.Prefix,
                EditEndpoint = true, StorageEndpoint = endpoint, Confirm = child.Name
            });
            var persisted = await Snapshot();
            Assert.NotEqual(prior.Version, persisted.Version);
            var subnet = Assert.Single(persisted.Subnets);
            Assert.Equal(child.Id, subnet.Id);
            Assert.Equal(endpoint, subnet.StorageEndpoint);
            return persisted;
        }
        var expectedVersion = original.Version;
        if (change == "replaced")
        {
            var cleared = await Edit(original, null);
            var replacement = await Edit(cleared, "Microsoft.Storage.Global");
            Assert.NotEqual(original.Version, replacement.Version);
            expectedVersion = replacement.Version;
        }
        else if (change is "disabled" or "deleted")
        {
            await using var writer = Open();
            if (change == "disabled")
            {
                var subscription = await writer.Set<Subscription>().SingleAsync(s => s.Id == remote.Id);
                writer.Entry(subscription).Property(s => s.State).CurrentValue = SubscriptionState.Disabled;
            }
            else
                writer.Remove(await writer.Set<NetworkResource>().SingleAsync(n => n.Id == net.Id));
            await writer.SaveChangesAsync();
        }
        await using var submit = Open();
        if (change == "valid")
        {
            await StorageCommands(submit).Apply(account.Id, "Networking", input);
            await using var committed = Open();
            var link = Assert.Single(await committed.Set<StorageSubnetRule>().ToListAsync());
            Assert.Equal(account.Id, link.AccountId);
            Assert.Equal(child.Id, link.SubnetId);
            Assert.NotEqual(account.Version, (await committed.Set<StorageAccount>().SingleAsync()).Version);
            return;
        }
        var rejection = await Assert.ThrowsAsync<NetworkError>(() => StorageCommands(submit).Apply(account.Id, "Networking", input));
        if (change == "replaced")
        {
            Assert.Equal("Virtual network changed. Refresh your subnet selection.", rejection.Message);
            var retained = await Snapshot();
            Assert.Equal("Microsoft.Storage.Global", Assert.Single(retained.Subnets).StorageEndpoint);
            Assert.Equal(original.Version, input.SubnetVersions[child.Id]);
            Assert.Equal(expectedVersion, retained.Version);
        }
        await using var check = Open();
        Assert.Empty(await check.Set<StorageSubnetRule>().ToListAsync());
        Assert.Equal(account.Version, (await check.Set<StorageAccount>().SingleAsync()).Version);
        Assert.Single(await check.ManagementEvents.Where(e => e.ResourceId == account.ArmId &&
            e.Status == "Succeeded" && e.Operation == "Microsoft.Storage/storageAccounts/write").ToListAsync());
    }

    [Fact]
    public async Task EndpointEditingPreservesAllocatedTopology()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-endpoint");
        var networks = StorageTopology(db);
        var vnet = await networks.Create(new(true, sub.Id, group.Id, "endpointnet", "eastus", "10.6.0.0/16",
            [new("data", "10.6.1.0/24"), new("unused", "10.6.2.0/24")], []));
        var data = vnet.Subnets.Single(s => s.Name == "data");
        var sibling = vnet.Subnets.Single(s => s.Name == "unused");
        var nsg = await networks.Create(new(false, sub.Id, group.Id, "endpointnsg", "eastus", "", [], []));
        await networks.Change(nsg.Id, "Associate", new() { Version = nsg.Version, Child = data.Id });
        var peer = await networks.Create(new(true, sub.Id, group.Id, "endpointpeer", "eastus", "10.7.0.0/16",
            [new("remote", "10.7.1.0/24")], []));
        var nic = await StorageCommands(db).Create("network-interfaces", new()
        {
            Group = group.Id, Subscription = sub.Id, Name = "endpointnic", Subnet = data.Id,
            Static = true, Address = "10.6.1.9"
        });
        db.ChangeTracker.Clear();
        var parent = (await new NetworkStore(db).Load()).Single(n => n.Id == vnet.Id);
        await networks.Change(parent.Id, "Peer", new()
        {
            Version = parent.Version, Target = peer.Id, Name = peer.Name, RemoteName = parent.Name,
            Access = true, RemoteAccess = true
        });
        var link = Assert.Single(parent.Links).Id;
        var stale = parent.Version;
        var successCount = 0;
        var reviewed = new ComputeInput
        {
            Name = "reviewendpoint104", Subscription = sub.Id, Group = group.Id,
            Account = new() { Firewall = new() { DefaultAction = "Deny" } },
            AddSubnets = [data.Id]
        };
        foreach (var endpoint in new string?[] { "Microsoft.Storage", "Microsoft.Storage.Global", null, "Microsoft.Storage.Global" })
        {
            await using var writer = Open();
            var current = (await new NetworkStore(writer).Load()).Single(n => n.Id == parent.Id);
            var change = new Change
            {
                Version = current.Version, Child = data.Id, Name = "data", Prefix = "10.6.1.0/24",
                Target = nsg.Id, EditEndpoint = true, StorageEndpoint = endpoint, Confirm = "data"
            };
            var expected = endpoint;
            var reject = endpoint == "Microsoft.Storage.Global" &&
                current.Subnets.Single(s => s.Id == data.Id).StorageEndpoint == "Microsoft.Storage";
            if (reject)
            {
                await Assert.ThrowsAsync<NetworkError>(() => StorageTopology(writer).Change(parent.Id, "Subnet", change));
                expected = "Microsoft.Storage";
            }
            else
            {
                await StorageTopology(writer).Change(parent.Id, "Subnet", change);
                successCount++;
            }
            await using var check = Open();
            var saved = (await new NetworkStore(check).Load()).Single(n => n.Id == parent.Id);
            var child = saved.Subnets.Single(s => s.Id == data.Id);
            Assert.Equal(expected, child.StorageEndpoint);
            Assert.Equal("10.6.1.0/24", child.Prefix);
            Assert.Equal(nsg.Id, child.NsgId);
            Assert.Equal(link, Assert.Single(saved.Links).Id);
            var untouched = saved.Subnets.Single(s => s.Id == sibling.Id);
            Assert.Equal("10.6.2.0/24", untouched.Prefix);
            Assert.Null(untouched.StorageEndpoint);
            var adapter = Assert.IsType<Nic>(Assert.Single(await new ComputeStore(check).Load()));
            Assert.Equal(nic.Id, adapter.Id);
            Assert.Equal(data.Id, adapter.SubnetId);
            Assert.Equal("10.6.1.9", adapter.PrivateIp);
            if (successCount == 1 && !reject)
            {
                reviewed.SubnetVersions[data.Id] = saved.Version;
                await using var review = Open();
                await StorageCommands(review).Create("storage-accounts", reviewed, true);
            }
            if (endpoint == null)
            {
                await using var expired = Open();
                await Assert.ThrowsAsync<NetworkError>(() => StorageCommands(expired).Create("storage-accounts", reviewed));
                await using var latest = Open();
                reviewed.SubnetVersions[data.Id] = saved.Version;
                await Assert.ThrowsAsync<NetworkError>(() => StorageCommands(latest).Create("storage-accounts", reviewed));
                await using var unchanged = Open();
                Assert.Empty(await unchanged.Set<StorageAccount>().ToListAsync());
                Assert.Empty(await unchanged.Set<StorageSubnetRule>().ToListAsync());
            }
            var resource = child.ArmId(saved);
            var successes = await check.ManagementEvents.Where(e => e.ResourceId == resource &&
                e.Detail == "Subnet" && e.Status == "Succeeded").ToListAsync();
            Assert.Equal(successCount, successes.Count);
            Assert.All(successes, e =>
            {
                Assert.Equal("Microsoft.Network/virtualNetworks/subnets/write", e.Operation);
                Assert.False(string.IsNullOrWhiteSpace(e.Caller));
            });
            Assert.Equal(successCount, successes.Select(e => e.CorrelationId).Distinct().Count());
        }
        await using var last = Open();
        await Assert.ThrowsAsync<NetworkError>(() => StorageTopology(last).Change(parent.Id, "Delete",
            new() { Version = stale, Confirm = parent.Name }));
        await using var reload = Open();
        Assert.Equal("Microsoft.Storage.Global", (await reload.Set<Subnet>().SingleAsync(s => s.Id == data.Id)).StorageEndpoint);
    }

    [Fact]
    public async Task CompetingFirewallUpdatesCommitOneVersionAndOneAuditWrite()
    {
        var subscription = await SubscriptionScope();
        var group = await NewGroup(subscription, "rg-aclrace");
        var created = await StorageCommands(db).Create("storage-accounts", new()
        {
            Subscription = subscription.Id, Group = group.Id, Name = "aclcompete104",
            Account = new() { Firewall = new() { DefaultAction = "Deny", IpRules = "8.8.8.8" } }
        });
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ready = 0;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        async Task<bool> Edit(string address)
        {
            await using var writer = Open();
            var snapshot = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(writer).Load()));
            Assert.Equal(created.Version, snapshot.Version);
            if (Interlocked.Increment(ref ready) == 2) gate.TrySetResult();
            await gate.Task.WaitAsync(timeout.Token);
            try
            {
                await StorageCommands(writer).Apply(created.Id, "Networking", new()
                {
                    Version = snapshot.Version,
                    Account = snapshot.Settings with { Firewall = snapshot.Settings.Firewall with { IpRules = address } }
                });
                return true;
            }
            catch (NetworkError) { return false; }
        }
        var outcomes = await Task.WhenAll(Task.Run(() => Edit("1.1.1.1")), Task.Run(() => Edit("9.9.9.9")))
            .WaitAsync(timeout.Token);
        Assert.NotEqual(outcomes[0], outcomes[1]);
        await using var check = Open();
        var winner = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(check).Load()));
        Assert.NotEqual(created.Version, winner.Version);
        Assert.Equal(outcomes[0] ? "1.1.1.1" : "9.9.9.9", winner.Settings.Firewall.IpRules);
        var resource = winner.ArmId;
        var writes = await check.ManagementEvents.Where(e => e.ResourceId == resource &&
            e.Operation == "Microsoft.Storage/storageAccounts/write" && e.Status == "Succeeded").ToListAsync();
        Assert.Equal(2, writes.Count);
        Assert.All(writes, e => Assert.Equal(new ManagementEvent().Caller, e.Caller));
        Assert.Equal(2, writes.Select(e => e.CorrelationId).Distinct().Count());
    }

    [Fact]
    public async Task HiddenFirewallChangesFailWithoutRemovingRetainedRules()
    {
        var subscription = await SubscriptionScope();
        var group = await NewGroup(subscription, "rg-hiddenrules");
        var net = await StorageTopology(db).Create(new(true, subscription.Id, group.Id, "retainednet",
            "eastus", "10.8.0.0/16", [new("data", "10.8.0.0/24")], []));
        var child = Assert.Single(net.Subnets);
        child.SetStorageEndpoint("Microsoft.Storage");
        await db.SaveChangesAsync();
        var account = Assert.IsType<StorageAccount>(await StorageCommands(db).Create("storage-accounts", new()
        {
            Subscription = subscription.Id, Group = group.Id, Name = "retainedlinks104",
            AddSubnets = [child.Id], SubnetVersions = new() { [child.Id] = net.Version },
            Account = new() { Routing = "Internet", Firewall = new()
            {
                DefaultAction = "Deny", IpRules = "8.8.8.8", AzureServices = true, Logging = true,
                Metrics = true, PublishInternet = true, PublishMicrosoft = true
            } }
        }));
        var expected = account.Settings;
        var version = account.Version;
        foreach (var (access, action) in new[] { ("Enabled", "Allow"), ("Disabled", "Deny"), ("Enabled", "Deny") })
        {
            var settings = expected with { PublicAccess = access, Firewall = expected.Firewall with { DefaultAction = action } };
            if (access == "Disabled" || action == "Allow")
            {
                await using var invalid = Open();
                await Assert.ThrowsAsync<NetworkError>(() => StorageCommands(invalid).Apply(account.Id, "Networking",
                    new() { Version = version, Account = settings with { Firewall = settings.Firewall with { IpRules = null } } }));
                await Assert.ThrowsAsync<NetworkError>(() => StorageCommands(invalid).Apply(account.Id, "Networking",
                    new() { Version = version, Account = settings, RemoveSubnets = [child.Id] }));
            }
            await using var writer = Open();
            await StorageCommands(writer).Apply(account.Id, "Networking", new() { Version = version, Account = settings });
            await using var check = Open();
            var saved = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(check).Load()));
            Assert.Equal(settings, saved.Settings);
            Assert.NotEqual(version, saved.Version);
            version = saved.Version;
            Assert.Equal(child.Id, Assert.Single(saved.NetworkRules).SubnetId);
            var parent = Assert.Single(await new NetworkStore(check).Load());
            Assert.Equal(net.Version, parent.Version);
            Assert.Equal("Microsoft.Storage", Assert.Single(parent.Subnets).StorageEndpoint);
        }
        await using var final = Open();
        await Assert.ThrowsAsync<NetworkError>(() => StorageCommands(final).Apply(account.Id, "Networking",
            new() { Version = version, Account = expected }));
        await using var audit = Open();
        var target = account.ArmId;
        var writes = await audit.ManagementEvents.Where(e => e.ResourceId == target &&
            e.Operation == "Microsoft.Storage/storageAccounts/write").ToListAsync();
        Assert.Equal(4, writes.Count(e => e.Status == "Succeeded"));
        Assert.Equal(5, writes.Count(e => e.Status == "Failed"));
        Assert.Equal(version, (await audit.Set<StorageAccount>().SingleAsync()).Version);
    }
}
