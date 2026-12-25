using AzureScope.Core.Compute;
using AzureScope.Simulation.Iam;
using AzureScope.Core.Management;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using AzureScope.Simulation.Networking;
using AzureScope.Simulation.Management;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Outcome = AzureScope.Simulation.Iam.Outcome;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    [Fact]
    public async Task StorageRolePlanesAtAccountAndDescendants()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-planes");
        var service = new ComputeService(new ComputeStore(db), new NetworkStore(db), new ManagementStore(db));
        var account = await service.Create("storage-accounts", new()
        {
            Name = "planes104", Subscription = sub.Id, Group = group.Id, Account = new() { Entra = true }
        });
        var scope = await Iam.Scope(account.Id);
        const string root = StorageAccount.ResourceType;
        const string containers = root + "/blobServices/containers";
        const string blobs = containers + "/blobs";
        var index = 0;
        foreach (var role in new[] { "Owner", "Contributor", "Reader", "Storage Account Contributor",
            "Storage Blob Data Reader", "Storage Blob Data Contributor" })
        {
            var person = Person();
            person.LocalName = "planes" + ++index;
            var user = (await users.Save(person)).Id;
            await AddRole(scope, role, user);
            var access = await Iam.Check(scope.Id, user);
            void Expect(string type, string verb, bool grant)
            {
                var target = type == root ? access : access with { Target = scope with { Kind = "Analysis", Type = type } };
                Assert.Equal(grant ? Outcome.Granted : Outcome.NotGranted, target.Evaluate(type + "/" + verb).Result);
            }
            var admin = role is "Owner" or "Contributor" or "Storage Account Contributor";
            var writer = role == "Storage Blob Data Contributor";
            var reader = writer || role == "Storage Blob Data Reader";
            Expect(root, "read", admin || role == "Reader");
            Expect(root, "write", admin);
            Expect(root, "delete", admin);
            Expect(root, "listkeys/action", admin);
            Expect(containers, "read", true);
            Expect(containers, "write", admin || writer);
            Expect(blobs, "read", reader);
            Expect(blobs, "write", writer);
        }
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("abcdefghijklmnopqrstuvwxy")]
    [InlineData("Bad")]
    [InlineData("a-b")]
    [InlineData("a_b")]
    [InlineData("ab ")]
    [InlineData("ab９")]
    public void StorageNamespaceRejectsInvalidNames(string name) =>
        Assert.Throws<NetworkError>(() => StorageAccount.ValidateAccountName(name));

    [Theory]
    [InlineData("BlockBlobStorage", "LRS", "Premium_LRS")]
    [InlineData("BlockBlobStorage", "ZRS", "Premium_ZRS")]
    [InlineData("FileStorage", "LRS", "Premium_LRS")]
    [InlineData("StorageV2", "LRS", "Premium_LRS")]
    public void StoragePremiumProfiles(string kind, string redundancy, string sku)
    {
        var premium = new StorageSettings
        {
            Performance = "Premium", Kind = kind, Redundancy = redundancy, ReadAccess = false, Tier = null
        };
        StoragePolicy.Validate(premium, "eastus");
        Assert.Equal(sku, premium.Sku);
        foreach (var invalid in new[] { premium with { Redundancy = "GZRS" }, premium with { ReadAccess = true },
            premium with { Tier = "Cold" }, premium with { Kind = "BlobStorage" } })
            Assert.Throws<NetworkError>(() => StoragePolicy.Validate(invalid, "eastus"));

        if (kind == "BlockBlobStorage")
        {
            StoragePolicy.Validate(premium with { Hns = true, Sftp = true, Nfs = true }, "westeurope");
            StoragePolicy.Validate(premium with { CrossTenant = true, CopyScope = "AAD" }, "eastus");
            return;
        }
        foreach (var invalid in new[] { premium with { Hns = true }, premium with { CrossTenant = true },
            premium with { Anonymous = true }, premium with { CopyScope = "PrivateLink" } })
            Assert.Throws<NetworkError>(() => StoragePolicy.Validate(invalid, "eastus"));
        if (kind == "StorageV2")
            Assert.Throws<NetworkError>(() => StoragePolicy.Validate(premium with { Redundancy = "ZRS" }, "eastus"));
    }

    [Fact]
    public void StorageNamespaceAndProtocolDependencies()
    {
        var standard = new StorageSettings { Tier = "Cold" };
        Assert.Equal("Standard_RAGRS", standard.Sku);
        StoragePolicy.Validate(standard with { Hns = true, Sftp = true }, "eastus");
        StoragePolicy.Validate(standard with { CrossTenant = true, CopyScope = "PrivateLink" }, "westeurope");
        var lake = standard with { Redundancy = "ZRS", ReadAccess = false, Hns = true, Nfs = true };
        StoragePolicy.Validate(lake, "eastus");
        Assert.True(lake.Secure);
        StoragePolicy.Validate(lake with { Secure = false, Redundancy = "LRS" }, "eastus");
        foreach (var forged in new[] { standard with { Sftp = true }, lake with { Hns = false },
            lake with { Redundancy = "GRS" }, lake with { Redundancy = "GZRS" },
            lake with { CrossTenant = true }, standard with { CopyScope = "Other" } })
            Assert.Throws<NetworkError>(() => StoragePolicy.Validate(forged, "eastus"));
    }

    [Fact]
    public void StoragePreviousSettingsKeepExplicitSecurityChoices()
    {
        const string json = """
            {"Kind":"StorageV2","Performance":"Standard","Tier":"Cool","Secure":false,
             "SharedKey":false,"Entra":true,"Anonymous":true,"BlobDays":14}
            """;
        var settings = System.Text.Json.JsonSerializer.Deserialize<StorageSettings>(json)!;
        StoragePolicy.Validate(settings, "eastus");
        Assert.False(settings.Secure || settings.SharedKey);
        Assert.True(settings.Entra && settings.Anonymous);
        Assert.Equal(14, settings.BlobDays);
        Assert.Equal("Cool", settings.Tier);
        Assert.False(settings.Hns || settings.Nfs || settings.Sftp || settings.CrossTenant);
        Assert.Equal("All", settings.CopyScope);
    }

    [Fact]
    public async Task StorageNetworkManagementAndServiceEndpointScopes()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-netroles");
        var vnet = await NewNet(group, "net104");
        var subnet = Assert.Single(Assert.Single(await new NetworkStore(db).Load()).Subnets);
        var service = new ComputeService(new ComputeStore(db), new NetworkStore(db), new ManagementStore(db));
        var account = await service.Create("storage-accounts", new()
        {
            Subscription = sub.Id, Group = group.Id, Name = "netroles104"
        });
        var person = Person();
        person.LocalName = "firewallwriter";
        var user = (await users.Save(person)).Id;
        var scope = await Iam.Scope(account.Id);
        await AddRole(scope, "Storage Account Contributor", user);
        const string write = "Microsoft.Storage/storageAccounts/write";
        const string join = "Microsoft.Network/virtualNetworks/subnets/joinViaServiceEndpoint/action";
        var request = new OperationRequest(Workflow.NetworkChild, vnet.Id, join, Child: subnet.Id);
        var plan = await Planner.Resolve(sub.Subscription.TenantId, request);
        var check = Assert.Single(Assert.Single(plan.Requirements).Alternatives);
        Assert.Equal(vnet.Id, check.Target.Anchor);
        Assert.Equal(vnet.ArmId + "/subnets/" + subnet.Name, check.Target.Scope.ArmId);
        Assert.Equal(join, check.Operation);
        Assert.NotNull((await Planner.Resolve(sub.Subscription.TenantId, request with { Child = Guid.NewGuid() })).Invalid);
        Assert.Equal(Outcome.Granted, (await Iam.Evaluate(scope.Id, user, write)).Result);
        var access = await Iam.Check(vnet.Id, user);
        Assert.Equal(Outcome.NotGranted, (access with { Target = check.Target.Scope }).Evaluate(join).Result);
        var assignment = Assert.Single(await Iam.Direct(scope));
        await Iam.Remove(scope.Id, scope.ArmId, new Dictionary<Guid, Guid> { [assignment.Id] = assignment.Version });
        await AddRole(vnet, "Contributor", user);
        Assert.Equal(Outcome.NotGranted, (await Iam.Evaluate(scope.Id, user, write)).Result);
        access = await Iam.Check(vnet.Id, user);
        var linked = access with { Target = check.Target.Scope };
        Assert.Equal(Outcome.Granted, linked.Evaluate(join).Result);
        Assert.Equal(Outcome.Granted, linked.Evaluate("Microsoft.Network/virtualNetworks/subnets/write").Result);
    }

    [Fact]
    public void StorageFirewallPublicRangesAndLimits()
    {
        Assert.Equal("1.1.1.0/24\n1.1.1.1\n8.8.8.8",
            StorageNetworkPolicy.NormalizeRules(" 8.8.8.8 \r\n1.1.1.1\n1.1.1.0/24\n"));
        Assert.Null(StorageNetworkPolicy.NormalizeRules(" \n "));
        var rules = Enumerable.Range(0, 400).Select(i => $"8.9.{i / 256}.{i % 256}");
        var full = string.Join("\n", rules);
        Assert.Equal(400, StorageNetworkPolicy.NormalizeRules(full)!.Split('\n').Length);
        Assert.Throws<NetworkError>(() => StorageNetworkPolicy.NormalizeRules(full + "\n1.0.0.1"));
        Assert.Throws<NetworkError>(() => StorageNetworkPolicy.NormalizeRules(new string(' ', 12001)));
    }

    [Theory]
    [InlineData("10.0.0.0/8")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.1.1")]
    [InlineData("127.0.0.1")]
    [InlineData("169.254.1.1")]
    [InlineData("0.0.0.0")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("192.0.2.1")]
    [InlineData("100.64.0.1")]
    [InlineData("8.0.0.0/6")]
    [InlineData("2001:db8::1")]
    [InlineData("::ffff:8.8.8.8")]
    [InlineData("8.8.8.8/31")]
    [InlineData("8.8.8.8/32")]
    [InlineData("8.8.8.8/33")]
    [InlineData("8.8.8.8/24")]
    [InlineData("8.8.8.0/024")]
    [InlineData("8.8.8.0/")]
    [InlineData("8.8.8.0/24/8")]
    [InlineData("1.1.1.1\r\n 1.1.1.1 ")]
    [InlineData("1.1.1.1,8.8.8.8")]
    [InlineData("1.1.01.1")]
    [InlineData("8.8.8.256")]
    [InlineData("8.8.8")]
    [InlineData("134744072")]
    public void StorageFirewallRejectsUnsupportedInput(string input) =>
        Assert.Throws<NetworkError>(() => StorageNetworkPolicy.NormalizeRules(input));

    [Fact]
    public void StorageFirewallHistoricalDefaultsAndInvalidModes()
    {
        var legacy = System.Text.Json.JsonSerializer.Deserialize<StorageSettings>(
            """{"PublicAccess":"Disabled","Routing":"Microsoft"}""")!;
        Assert.Equal("Disabled", legacy.PublicAccess);
        Assert.Equal("Allow", legacy.Firewall.DefaultAction);
        Assert.Null(legacy.Firewall.IpRules);
        Assert.False(legacy.Firewall.AzureServices || legacy.Firewall.Metrics || legacy.Firewall.Logging);
        var settings = new StorageSettings();
        Assert.Equal("Enabled", settings.PublicAccess);
        Assert.Equal("Allow", settings.Firewall.DefaultAction);
        foreach (var invalid in new[] { settings with { PublicAccess = "Selected" },
            settings with { Firewall = new() { DefaultAction = "Accept" } },
            settings with { Firewall = null! }, settings with { Routing = "Other" },
            settings with { PublicAccess = "Disabled", Firewall = new() { IpRules = "localhost" } } })
            Assert.Throws<NetworkError>(() => StoragePolicy.Validate(invalid, "eastus"));
    }

    [Fact]
    public async Task StorageNetworkingReviewTransitionsAndWriteHistory()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-firewall");
        var store = new ComputeStore(db);
        var service = new ComputeService(store, new NetworkStore(db), new ManagementStore(db));
        var input = new ComputeInput
        {
            Name = "firewall104", Subscription = sub.Id, Group = group.Id,
            Account = new() { Tier = "Cool", Routing = "Internet", Firewall = new()
            {
                DefaultAction = "Deny", IpRules = "8.8.8.8\r\n1.1.1.0/24", AzureServices = true,
                Logging = true, Metrics = true, PublishInternet = true, PublishMicrosoft = true
            } }
        };
        var review = Assert.IsType<StorageAccount>(await service.Create("storage-accounts", input, true));
        Assert.Equal("1.1.1.0/24\n8.8.8.8", review.Settings.Firewall.IpRules);
        db.ChangeTracker.Clear();
        Assert.Empty(await store.Load());
        var account = Assert.IsType<StorageAccount>(await service.Create("storage-accounts", input));
        var original = account.Version;
        var expected = review.Settings;
        const string operation = "Microsoft.Storage/storageAccounts/write";
        var before = await db.ManagementEvents.CountAsync(e => e.Operation == operation && e.Status == "Succeeded");
        foreach (var mode in new[] { ("Enabled", "Allow"), ("Disabled", "Deny"), ("Enabled", "Deny") })
        {
            db.ChangeTracker.Clear();
            account = Assert.IsType<StorageAccount>(Assert.Single(await store.Load()));
            Assert.Equal(expected, account.Settings);
            var posted = new StorageSettings
            {
                PublicAccess = mode.Item1, Firewall = expected.Firewall with { DefaultAction = mode.Item2 },
                Routing = "Internet", Tier = "Hot"
            };
            await service.Apply(account.Id, "Networking", new() { Version = account.Version, Account = posted });
            expected = expected with { PublicAccess = mode.Item1, Firewall = expected.Firewall with { DefaultAction = mode.Item2 } };
        }
        db.ChangeTracker.Clear();
        account = Assert.IsType<StorageAccount>(Assert.Single(await store.Load()));
        Assert.Equal("Cool", account.Settings.Tier);
        Assert.Equal("1.1.1.0/24\n8.8.8.8", account.Settings.Firewall.IpRules);
        Assert.True(account.Settings.Firewall.AzureServices && account.Settings.Firewall.Metrics &&
            account.Settings.Firewall.Logging && account.Settings.Firewall.PublishInternet && account.Settings.Firewall.PublishMicrosoft);
        var version = account.Version;
        var remove = expected with { Firewall = expected.Firewall with { IpRules = "8.8.8.8" } };
        await Assert.ThrowsAsync<NetworkError>(() => service.Apply(account.Id, "Networking", new() { Version = original, Account = remove }));
        await Assert.ThrowsAsync<NetworkError>(() => service.Apply(account.Id, "Networking", new() { Version = version, Account = expected }));
        await Assert.ThrowsAsync<NetworkError>(() => service.Apply(account.Id, "Networking",
            new() { Version = version, Account = expected with { Firewall = new() { IpRules = "127.0.0.1" } } }));
        db.ChangeTracker.Clear();
        var unchanged = Assert.IsType<StorageAccount>(Assert.Single(await store.Load()));
        Assert.Equal(version, unchanged.Version);
        Assert.Equal(expected, unchanged.Settings);
        await service.Apply(account.Id, "Networking", new() { Version = version, Account = remove });
        await using var fresh = Open();
        var current = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(fresh).Load()));
        Assert.Equal(remove, current.Settings);
        Assert.Equal(before + 4, await fresh.ManagementEvents.CountAsync(e =>
            e.ResourceId == account.ArmId && e.Operation == operation && e.Status == "Succeeded"));
        Assert.Single(await fresh.Deployments.ToListAsync());
    }

    [Fact]
    public async Task StorageAdvancedReviewSaveAndStaleConfiguration()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-protocols");
        var store = new ComputeStore(db);
        var service = new ComputeService(store, new NetworkStore(db), new ManagementStore(db));
        var input = new ComputeInput
        {
            Name = "lake104", Subscription = sub.Id, Group = group.Id,
            Account = new() { Hns = true, Sftp = true, Nfs = true, Redundancy = "LRS",
                ReadAccess = false, CopyScope = "AAD", Tier = "Cold" }
        };
        var review = Assert.IsType<StorageAccount>(await service.Create("storage-accounts", input, true));
        db.ChangeTracker.Clear();
        Assert.Empty(await store.Load());
        var created = await service.Create("storage-accounts", input);
        db.ChangeTracker.Clear();
        var saved = Assert.IsType<StorageAccount>(Assert.Single(await store.Load()));
        Assert.Equal(review.Settings, saved.Settings);
        Assert.Equal(input.Account, saved.Settings);
        var original = created.Version;
        foreach (var forged in new[] { saved.Settings with { Hns = false, Nfs = false, Sftp = false },
            saved.Settings with { Nfs = false }, saved.Settings with { Sftp = false, CopyScope = "invalid" } })
        {
            Assert.Throws<NetworkError>(() => StoragePolicy.Configure(saved, forged));
            Assert.Equal(input.Account, saved.Settings);
        }
        var update = saved.Settings with { Sftp = false, CopyScope = "PrivateLink", Entra = true };
        await service.Apply(saved.Id, "Configure", new() { Version = original, Account = update });
        db.ChangeTracker.Clear();
        await Assert.ThrowsAsync<NetworkError>(() => service.Apply(saved.Id, "Configure",
            new() { Version = original, Account = input.Account }));
        await using var fresh = Open();
        var current = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(fresh).Load()));
        Assert.Equal(update, current.Settings);
        Assert.NotEqual(original, current.Version);
    }

    [Fact]
    public void StorageCapabilityBoundaries()
    {
        StorageAccount.ValidateAccountName("123");
        StorageAccount.ValidateAccountName(new string('z', 24));
        var standard = new StorageSettings();
        foreach (var type in new[] { "GRS", "GZRS", "LRS", "ZRS" })
        {
            var account = standard with { Redundancy = type, ReadAccess = false };
            StoragePolicy.Validate(account, "eastus");
            Assert.Equal("Standard_" + type, account.Sku);
            if (type.StartsWith('G')) StoragePolicy.Validate(account with { ReadAccess = true }, "westeurope");
            else Assert.Throws<NetworkError>(() => StoragePolicy.Validate(account with { ReadAccess = true }, "eastus"));
        }
        foreach (var invalid in new[] { standard with { Performance = "Premium" }, standard with { Keys = "Customer" },
            standard with { Kind = "Storage" }, standard with { Tier = "Archive" }, standard with { BlobDays = 0 },
            standard with { BlobDays = 366 }, standard with { Routing = "unknown" }, standard with { Tls = "1.0" } })
            Assert.Throws<NetworkError>(() => StoragePolicy.Validate(invalid, "eastus"));
        var files = standard with { Kind = "FileStorage", Performance = "Premium", Tier = null, Redundancy = "ZRS", ReadAccess = false };
        StoragePolicy.Validate(files, "eastus");
        Assert.Equal("Premium_ZRS", files.Sku);
        Assert.Throws<NetworkError>(() => StoragePolicy.Validate(files with { BlobDays = 7 }, "eastus"));
        Assert.Throws<NetworkError>(() => StoragePolicy.Validate(files with { Tier = "Hot" }, "eastus"));
        Assert.Throws<NetworkError>(() => StoragePolicy.Validate(files with { Redundancy = "GRS" }, "eastus"));
        Assert.Throws<NetworkError>(() => StoragePolicy.Validate(files, "unknown"));
    }

    [Fact]
    public async Task StorageCreationChecksProposedAccountAndOptionalChild()
    {
        var sub = await SubscriptionScope();
        var g = await NewGroup(sub, "rg-permissions");
        var tenant = sub.Subscription.TenantId;
        const string provider = StorageAccount.ResourceType;
        var create = new OperationRequest(Workflow.CreateStorage, g.Id, provider + "/write", Name: "exam104");
        var plan = await Planner.Resolve(tenant, create);
        var account = Assert.Single(Assert.Single(plan.Requirements).Alternatives);
        Assert.Equal(g.Id, account.Target.Anchor);
        Assert.Equal(provider + "/write", account.Operation);
        Assert.Equal(g.ArmId + "/providers/" + provider + "/exam104", account.Target.Scope.ArmId);
        var linked = await Planner.Resolve(tenant, create with { Operation = provider + "/blobServices/write" });
        Assert.Equal(2, linked.Requirements.Count);
        var child = Assert.Single(linked.Requirements[1].Alternatives);
        Assert.Equal(account.Target.Scope.ArmId + "/blobServices/default", child.Target.Scope.ArmId);
        Assert.Equal(provider + "/blobServices/write", child.Operation);
        var shares = await Planner.Resolve(tenant, create with { Operation = provider + "/fileServices/write" });
        var file = Assert.Single(shares.Requirements[1].Alternatives);
        Assert.Equal(account.Target.Scope.ArmId + "/fileServices/default", file.Target.Scope.ArmId);
        Assert.Equal(provider + "/fileServices/write", file.Operation);
        foreach (var altered in new[] { create with { Target = sub.Id }, create with { Name = "bad/target" },
            create with { Operation = provider + "/listKeys/action" } })
            Assert.NotNull((await Planner.Resolve(tenant, altered)).Invalid);
        Assert.NotNull((await Planner.Resolve(Guid.NewGuid(), create)).Invalid);
    }

    [Fact]
    public async Task StorageFailedCommitHasNoAccountOrDeployment()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-transaction");
        var compute = new ComputeStore(db);
        var service = new ComputeService(compute, new NetworkStore(db), new ManagementStore(db));
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER fail_storage_history BEFORE INSERT ON Deployments
            BEGIN SELECT RAISE(ABORT, 'disposable deployment failure'); END;
            """);
        await Assert.ThrowsAsync<DbUpdateException>(() => service.Create("storage-accounts",
            new() { Name = "atomic104", Group = group.Id, Subscription = sub.Id }));
        await using var clean = Open();
        Assert.Empty(await new ComputeStore(clean).Load());
        Assert.Empty(await clean.Deployments.ToListAsync());
        Assert.False(await clean.ManagementEvents.AnyAsync(e => e.Operation == StorageAccount.ResourceType + "/write" && e.Status == "Succeeded"));
    }

    [Fact]
    public async Task StorageUpgradePreservesLinkedResourcesAndDirectGrants()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-before-upgrade");
        var net = await NewNet(group, "net-before-upgrade");
        var network = (await new NetworkStore(db).Load()).Single();
        var compute = new ComputeStore(db);
        var management = new ManagementStore(db);
        var service = new ComputeService(compute, new NetworkStore(db), management);
        var vm = await service.Create("virtual-machines", new()
        {
            Name = "linkedvm", Subscription = sub.Id, Group = group.Id, Subnet = network.Subnets[0].Id
        });
        var user = (await users.Save(Person())).Id;
        await AddRole(await Iam.Scope(vm.Id), "Reader", user);
        var role = (await Iam.Direct(await Iam.Scope(vm.Id))).Single();
        var expected = (await compute.Load()).Select(x => (x.Id, x.Version, x.ParentId)).Order().ToArray();
        // Pin the last pre-account schema even when later migrations are added.
        await db.GetService<IMigrator>().MigrateAsync("20261223000200_CustomRoles");
        await using var upgraded = Open();
        DatabaseInitializer.Initialize(upgraded);
        Assert.Equal("ok", await upgraded.Database.SqlQueryRaw<string>("SELECT integrity_check AS Value FROM pragma_integrity_check").SingleAsync());
        Assert.Equal(expected, (await new ComputeStore(upgraded).Load()).Select(x => (x.Id, x.Version, x.ParentId)).Order().ToArray());
        Assert.Equal(network.Id, (await new NetworkStore(upgraded).Load()).Single().Id);
        Assert.Equal(group.Id, (await new ManagementStore(upgraded).Group(group.Id))!.Id);
        Assert.Equal(role.Id, (await new AssignmentStore(upgraded).Direct(await Iam.Scope(vm.Id))).Single().Id);
        Assert.Equal(0, await upgraded.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Fact]
    public async Task StorageUpgradeFromAccountsPreservesFirewallAndSubnet()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-legacy-storage");
        await db.GetService<IMigrator>().MigrateAsync("20261225000100_StorageAccounts");
        var net = await HistoricalSchemaFixtures.CreateNetwork(db, group.Id, "legacy-net", "web", "10.0.1.0/24");
        var id = Guid.NewGuid();
        var version = Guid.NewGuid();
        var now = DateTime.UtcNow;
        const string json = """
            {"Tier":"Cool","PublicAccess":"Enabled","Routing":"Internet","Firewall":{"DefaultAction":"Deny","IpRules":"8.8.8.8","AzureServices":true}}
            """;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO ComputeResources (Id, Kind, GroupId, Name, Location, Zone, CreatedUtc, UpdatedUtc,
                Version, Tags, DeleteWithVm, Settings)
            VALUES ({id}, 'account', {group.Id}, 'legacy104', 'eastus', 0, {now}, {now}, {version}, '[]', 0, {json})
            """);

        await using var upgraded = Open();
        DatabaseInitializer.Initialize(upgraded);
        var account = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(upgraded).Load()));
        Assert.Equal(id, account.Id);
        Assert.Equal(version, account.Version);
        Assert.Equal(group.Id, account.GroupId);
        Assert.Equal(sub.Id, account.Group.SubscriptionId);
        Assert.Equal("Cool", account.Settings.Tier);
        Assert.Equal("Enabled", account.Settings.PublicAccess);
        Assert.Equal("Internet", account.Settings.Routing);
        Assert.Equal("Deny", account.Settings.Firewall.DefaultAction);
        Assert.Equal("8.8.8.8", account.Settings.Firewall.IpRules);
        Assert.True(account.Settings.Firewall.AzureServices);
        Assert.Equal(json, await upgraded.Database.SqlQueryRaw<string>(
            "SELECT Settings AS Value FROM ComputeResources WHERE Kind = 'account'").SingleAsync());
        var network = Assert.Single(await new NetworkStore(upgraded).Load());
        Assert.Equal(net.Id, network.Id);
        Assert.Equal(net.Version, network.Version);
        var subnet = Assert.Single(network.Subnets);
        Assert.Equal(net.Subnets[0].Id, subnet.Id);
        Assert.Equal("10.0.1.0/24", subnet.Prefix);
        Assert.Null(subnet.StorageEndpoint);
        Assert.Empty(await upgraded.Set<StorageSubnetRule>().ToListAsync());
        Assert.Empty(await upgraded.Database.GetPendingMigrationsAsync());
        Assert.Equal(0, await upgraded.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Fact]
    public async Task StorageReadIsolationAndMixedGroupDeletion()
    {
        var sub = await SubscriptionScope();
        var g = await NewGroup(sub, "rg-mixed");
        await NewNet(g, "labnet");
        var compute = new ComputeStore(db);
        var network = new NetworkStore(db);
        var management = new ManagementStore(db);
        var service = new ComputeService(compute, network, management);
        var config = new ComputeInput { Name = "first104", Subscription = sub.Id, Group = g.Id };
        var first = await service.Create("storage-accounts", config);
        config.Name = "second104";
        var second = await service.Create("storage-accounts", config);
        var user = (await users.Save(Person())).Id;
        var resource = await Iam.Scope(first.Id);
        await AddRole(resource, "Reader", user);
        Assert.Equal(Outcome.Granted, (await Iam.Evaluate(first.Id, user, first.Provider + "/read")).Result);
        foreach (var verb in new[] { "write", "delete" })
            Assert.Equal(Outcome.NotGranted, (await Iam.Evaluate(first.Id, user, first.Provider + "/" + verb)).Result);
        Assert.Equal(Outcome.NotGranted, (await Iam.Evaluate(second.Id, user, second.Provider + "/read")).Result);
        var grant = Assert.Single(await Iam.Direct(resource));
        await Iam.Remove(first.Id, first.ArmId, new Dictionary<Guid, Guid> { [grant.Id] = grant.Version });
        Assert.Equal(Outcome.NotGranted, (await Iam.Evaluate(first.Id, user, first.Provider + "/read")).Result);
        var group = (await management.Group(g.Id))!;
        var networks = new Networks(network, management, compute);
        var versions = (await network.Load()).Select(n => n.Version).Concat((await compute.Load()).Select(r => r.Version)).ToArray();
        Assert.False((await networks.DeleteGroup(group.Id, group.Version, group.Name, versions.Skip(1).ToArray())).Success);
        Assert.Equal(2, (await compute.Load()).Count);
        var deleted = await networks.DeleteGroup(group.Id, group.Version, group.Name, versions);
        Assert.True(deleted.Success, deleted.Error);
        Assert.Empty(await compute.Load());
        Assert.Empty(await network.Load());
    }

    [Fact]
    public async Task StorageLifecycleAndInheritedManagementAccess()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-storage");
        var sibling = await NewGroup(sub, "rg-sibling");
        var store = new ComputeStore(db);
        var service = new ComputeService(store, new NetworkStore(db), new ManagementStore(db));
        var input = new ComputeInput { Name = "storage104", Subscription = sub.Id, Group = group.Id,
            Tags = [new("lab", "storage")], Account = new() { BlobDays = 7, Infrastructure = true } };
        var review = await service.Create("storage-accounts", input, true);
        db.ChangeTracker.Clear();
        Assert.Empty(await store.Load());
        var created = await service.Create("storage-accounts", input);
        Assert.Equal(group.ArmId + "/providers/Microsoft.Storage/storageAccounts/storage104", created.ArmId);
        Assert.True(await db.ManagementEvents.AnyAsync(e =>
            e.ResourceId == created.ArmId + "/blobServices/default" &&
            e.Operation == "Microsoft.Storage/storageAccounts/blobServices/write" && e.Status == "Succeeded"));
        var original = created.Version;
        db.ChangeTracker.Clear();
        var account = Assert.IsType<StorageAccount>(Assert.Single(await store.Load()));
        Assert.Equal(input.Account, account.Settings);
        Assert.Equal("lab", account.Tags.Single().Name);
        var scope = await Iam.Scope(account.Id);
        var person = Person();
        person.LocalName = "storagewriter";
        var principal = (await users.Save(person)).Id;
        await AddRole(group, "Storage Account Contributor", principal);
        foreach (var verb in new[] { "read", "write", "delete" })
            Assert.Equal(Outcome.Granted, (await Iam.Evaluate(scope.Id, principal, account.Provider + "/" + verb)).Result);
        var nested = await Create(new() { Name = "Storage operators", Members = [principal] });
        var parent = await Create(new() { Name = "Storage team", Members = [nested.Id] });
        await AddRole(sub, "Contributor", parent.Id);
        var other = await service.Create("storage-accounts", new()
        {
            Subscription = sub.Id, Group = sibling.Id, Name = "storage105"
        });
        Assert.Equal(Outcome.Granted, (await Iam.Evaluate(other.Id, principal, account.Provider + "/write")).Result);
        await Change(nested, "Remove members", principal);
        Assert.Equal(Outcome.NotGranted, (await Iam.Evaluate(other.Id, principal, account.Provider + "/write")).Result);
        await service.Apply(other.Id, "Delete", new() { Version = other.Version, Confirm = other.Name });
        input.Group = sibling.Id;
        await Assert.ThrowsAsync<NetworkError>(() => service.Create("storage-accounts", input));
        Assert.Equal(2, await db.Deployments.CountAsync());
        await service.Apply(account.Id, "Configure", new() { Version = original, Account = input.Account with { SharedKey = false } });
        await Assert.ThrowsAsync<NetworkError>(() => service.Apply(account.Id, "Delete", new() { Version = original, Confirm = account.Name }));
        db.ChangeTracker.Clear();
        account = (StorageAccount)(await store.Load()).Single();
        Assert.False(account.Settings.SharedKey);
        Assert.Throws<NetworkError>(() => StoragePolicy.Configure(account, account.Settings with { Infrastructure = false }));
        await service.Apply(account.Id, "Delete", new() { Version = account.Version, Confirm = account.Name });
        Assert.Empty(await store.Load());
        Assert.True(await db.ManagementEvents.AnyAsync(e => e.Operation == "Microsoft.Storage/storageAccounts/delete" && e.Status == "Succeeded"));
        Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(365, true)]
    [InlineData(366, false)]
    public void StorageRetentionBoundaries(int days, bool allowed)
    {
        StorageSettings[] cases =
        [
            new() { BlobDays = days },
            new() { ContainerDays = days },
            new() { ShareDays = days, Performance = "Premium", Kind = "FileStorage" }
        ];
        foreach (var settings in cases)
        {
            if (allowed) StoragePolicy.ValidateProtection(settings);
            else Assert.Throws<NetworkError>(() => StoragePolicy.ValidateProtection(settings));
        }
    }

    [Fact]
    public void StorageRestoreRequiresAllPrerequisitesOnEveryUpdate()
    {
        var policy = new StorageSettings { BlobDays = 7, RestoreDays = 6, Versioning = true, ChangeFeed = true };
        StoragePolicy.ValidateProtection(policy);
        foreach (var invalid in new[] { policy with { BlobDays = null }, policy with { BlobDays = 6 },
            policy with { ChangeFeed = false }, policy with { Versioning = false }, policy with { Hns = true },
            policy with { Performance = "Premium", Kind = "BlockBlobStorage" }, policy with { RestoreDays = 0 } })
            Assert.Throws<NetworkError>(() => StoragePolicy.Protection(policy, invalid));
        Assert.Throws<NetworkError>(() => StoragePolicy.Protection(policy, policy with { ImmutableVersions = true }));
        Assert.Equal(6, policy.RestoreDays);
    }

    [Fact]
    public async Task StorageSharedPairCleanupPreservesOtherRulesAndBothAccounts()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-shared-storage");
        var management = new ManagementStore(db);
        var topology = new NetworkStore(db);
        var store = new ComputeStore(db);
        var network = await new Networks(topology, management, store).Create(new(true, sub.Id, group.Id,
            "sharedpair", "northeurope", "10.8.0.0/16", [new("first", "10.8.1.0/24"), new("second", "10.8.2.0/24")], []));
        foreach (var child in network.Subnets) child.SetStorageEndpoint("Microsoft.Storage");
        await db.SaveChangesAsync();
        var first = network.Subnets.Single(child => child.Name == "first").Id;
        var second = network.Subnets.Single(child => child.Name == "second").Id;
        var service = new ComputeService(store, topology, management);
        foreach (var name in new[] { "pair104one", "pair104two" })
        {
            db.ChangeTracker.Clear();
            await service.Create("storage-accounts", new()
            {
                Group = group.Id, Subscription = sub.Id, Location = "westeurope", Name = name,
                AddSubnets = [first, second], SubnetVersions = new() { [first] = network.Version, [second] = network.Version },
                Account = new() { Firewall = new() { DefaultAction = "Deny", IpRules = "8.8.8.8" } }
            });
        }
        db.ChangeTracker.Clear();
        var before = (await store.Load()).OfType<StorageAccount>().ToDictionary(a => a.Id, a => a.Version);
        Assert.Equal(2, before.Count);
        Assert.Equal(4, await db.Set<StorageSubnetRule>().CountAsync());
        db.Remove(Assert.Single((await topology.Load()).Single().Subnets, child => child.Id == first));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var accounts = (await store.Load()).OfType<StorageAccount>().ToList();
        Assert.Equal(2, accounts.Count);
        foreach (var account in accounts)
        {
            Assert.NotEqual(before[account.Id], account.Version);
            Assert.Equal(second, Assert.Single(account.NetworkRules).SubnetId);
            Assert.Equal("8.8.8.8", account.Settings.Firewall.IpRules);
        }
    }

    [Fact]
    public async Task StorageEndpointAndRulesSurviveReloadUntilSubnetDeletion()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-storage-network");
        await NewNet(group, "storage-network");
        var networks = new NetworkStore(db);
        var network = Assert.Single(await networks.Load());
        var subnet = Assert.Single(network.Subnets);
        Assert.Null(subnet.StorageEndpoint);
        subnet.SetStorageEndpoint("Microsoft.Storage");
        Assert.Throws<NetworkError>(() => subnet.SetStorageEndpoint("Microsoft.Storage.Global"));
        Assert.Throws<NetworkError>(() => subnet.SetStorageEndpoint("microsoft.storage"));
        subnet.SetStorageEndpoint(null);
        subnet.SetStorageEndpoint("Microsoft.Storage.Global");
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var service = new ComputeService(new ComputeStore(db), networks, new ManagementStore(db));
        var input = new ComputeInput
        {
            Subscription = sub.Id, Group = group.Id, Name = "network104", AddSubnets = [subnet.Id],
            SubnetVersions = new() { [subnet.Id] = network.Version },
            Account = new() { Firewall = new() { DefaultAction = "Deny" } }
        };
        var account = Assert.IsType<StorageAccount>(await service.Create("storage-accounts", input));
        db.ChangeTracker.Clear();
        var saved = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(db).Load()));
        Assert.Equal(account.Id, saved.Id);
        Assert.Equal(subnet.Id, Assert.Single(saved.NetworkRules).SubnetId);
        var loaded = Assert.Single((await networks.Load()).Single().Subnets);
        Assert.Equal("Microsoft.Storage.Global", loaded.StorageEndpoint);
        loaded.SetStorageEndpoint(null);
        await db.SaveChangesAsync();
        Assert.Single(await db.Set<StorageSubnetRule>().ToListAsync());
        db.ChangeTracker.Clear();
        var previousVersion = saved.Version;
        db.Remove(Assert.Single((await networks.Load()).Single().Subnets));
        await db.SaveChangesAsync();
        Assert.Empty(await db.Set<StorageSubnetRule>().ToListAsync());
        await using var reloaded = Open();
        var survivor = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(reloaded).Load()));
        Assert.NotEqual(previousVersion, survivor.Version);
        Assert.Empty(survivor.NetworkRules);
    }

    [Theory]
    [InlineData("eastus", "eastus", "Microsoft.Storage", true)]
    [InlineData("westeurope", "northeurope", "Microsoft.Storage", true)]
    [InlineData("eastus", "eastus2", "Microsoft.Storage", false)]
    [InlineData("eastus", "westus", "Microsoft.Storage", false)]
    [InlineData("eastus", "northeurope", "Microsoft.Storage.Global", true)]
    [InlineData("eastus", "eastus", null, false)]
    [InlineData("eastus", "eastus", "Microsoft.Sql", false)]
    [InlineData("northeurope", "northeurope", "Microsoft.Storage.Global", false)]
    public void StorageEndpointEligibilityUsesCuratedRegions(string account, string network, string? endpoint, bool allowed)
    {
        Assert.Equal(allowed, StorageNetworkPolicy.Compatible(account, network, endpoint));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(146000)]
    public void StorageChangeFeedRetentionCanReturnToIndefinite(int days)
    {
        var current = new StorageSettings { ChangeFeed = true, ShareDays = 12 };
        Assert.Null(current.ChangeFeedDays);
        var finite = StoragePolicy.Protection(current, current with { ChangeFeedDays = days });
        Assert.Equal(days, finite.ChangeFeedDays);
        Assert.Equal(current, StoragePolicy.Protection(finite, current));
        Assert.Throws<NetworkError>(() => StoragePolicy.ValidateProtection(finite with { ChangeFeed = false }));
        Assert.Throws<NetworkError>(() => StoragePolicy.ValidateProtection(finite with { ChangeFeedDays = 0 }));
        Assert.Throws<NetworkError>(() => StoragePolicy.ValidateProtection(finite with { ChangeFeedDays = 146001 }));
    }

    [Fact]
    public void StorageProtectionScopePreservesUnsubmittedChild()
    {
        var old = new StorageSettings { ShareDays = 18, ChangeFeed = true, ChangeFeedDays = 40 };
        var files = StoragePolicy.MergeProtection(old, new() { ShareDays = 7 }, ProtectionScope.Files);
        Assert.Equal(old with { ShareDays = 7 }, StoragePolicy.Protection(old, files));
        var blobs = StoragePolicy.MergeProtection(old, new() { BlobDays = 9 }, ProtectionScope.Blobs);
        Assert.Equal(new StorageSettings { BlobDays = 9, ShareDays = 18 }, StoragePolicy.Protection(old, blobs));
        Assert.Throws<NetworkError>(() => StoragePolicy.MergeProtection(old, new(), (ProtectionScope)99));
    }

    [Fact]
    public async Task StorageRuleAcrossSubscriptionsRequiresCurrentNetworkVersion()
    {
        var sub = await SubscriptionScope();
        var management = new ManagementStore(db);
        await management.EnsureTrainingSubscription(true);
        var second = await Iam.Scope((await management.Subscriptions()).Single(x => x.Id != sub.Id).Id);
        var group = await NewGroup(sub, "rg-account");
        await NewNet(await NewGroup(second, "rg-linked"), "linked-network");
        var networks = new NetworkStore(db);
        var network = Assert.Single(await networks.Load());
        var subnet = Assert.Single(network.Subnets);
        subnet.SetStorageEndpoint("Microsoft.Storage.Global");
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var input = new ComputeInput
        {
            Subscription = sub.Id, Group = group.Id, Name = "linked104", AddSubnets = [subnet.Id],
            SubnetVersions = new() { [subnet.Id] = Guid.NewGuid() },
            Account = new() { Firewall = new() { DefaultAction = "Deny" } }
        };
        var service = new ComputeService(new ComputeStore(db), networks, management);
        await Assert.ThrowsAsync<NetworkError>(() => service.Create("storage-accounts", input));
        db.ChangeTracker.Clear();
        Assert.Empty(await new ComputeStore(db).Load());
        input.SubnetVersions[subnet.Id] = network.Version;
        input.AddSubnets.Add(subnet.Id);
        await Assert.ThrowsAsync<NetworkError>(() => service.Create("storage-accounts", input));
        db.ChangeTracker.Clear();
        Assert.Empty(await new ComputeStore(db).Load());
        input.AddSubnets = [subnet.Id];
        await service.Create("storage-accounts", input);
        await using var fresh = Open();
        var saved = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(fresh).Load()));
        Assert.Equal(subnet.Id, Assert.Single(saved.NetworkRules).SubnetId);

        db.ChangeTracker.Clear();
        await service.Apply(saved.Id, "Networking", new()
        {
            Version = saved.Version, RemoveSubnets = [subnet.Id], Account = saved.Settings
        });
        await using var after = Open();
        var updated = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(after).Load()));
        Assert.Empty(updated.NetworkRules);
        Assert.Equal(saved.Settings.Firewall, updated.Settings.Firewall);
        Assert.Equal("Microsoft.Storage.Global", Assert.Single(Assert.Single(await new NetworkStore(after).Load()).Subnets).StorageEndpoint);
    }

    [Fact]
    public async Task StorageProtectionPersistsBothChildrenAndRejectsStaleSave()
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-protect");
        var service = new ComputeService(new ComputeStore(db), new NetworkStore(db), new ManagementStore(db));
        var account = await service.Create("storage-accounts", new()
        {
            Subscription = sub.Id, Group = group.Id, Name = "protect104"
        });
        var change = new ComputeInput { Version = account.Version, Account = new() { ContainerDays = 9, ShareDays = 14, ChangeFeed = true, ChangeFeedDays = 30 } };
        await service.Apply(account.Id, "Protect", change);
        await Assert.ThrowsAsync<NetworkError>(() => service.Apply(account.Id, "Protect", change));
        await using var fresh = Open();
        var saved = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(fresh).Load()));
        Assert.Equal(9, saved.Settings.ContainerDays);
        Assert.Equal(14, saved.Settings.ShareDays);
        Assert.True(saved.Settings.ChangeFeed);
        Assert.Equal(30, saved.Settings.ChangeFeedDays);
        foreach (var segment in new[] { "blobServices", "fileServices" })
            Assert.Single(await fresh.ManagementEvents.Where(e => e.ResourceId == saved.ArmId + "/" + segment + "/default" &&
                e.Operation == StorageAccount.ResourceType + "/" + segment + "/write" && e.Status == "Succeeded").ToListAsync());
    }
}
