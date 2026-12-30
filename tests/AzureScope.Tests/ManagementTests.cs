using AzureScope.Core.Management;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Management;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AzureScope.Tests;

public sealed class ManagementTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("azurescope-management-");

    private AppDbContext Open()
    {
        var connection = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(_root.FullName, "data", "management.db"),
            ForeignKeys = true, Pooling = false
        };
        return new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection.ToString()).Options);
    }

    [Fact]
    public async Task InheritedDeleteLockAndPolicyRejectGroupWritesBeforePersistence()
    {
        {
            var root = Guid.NewGuid();
            var exampleSubscription = Guid.NewGuid();
            var exampleGroup = Guid.NewGuid();
            var child = new Asset(Guid.NewGuid(),exampleSubscription,exampleGroup,"child","Virtual machine","eastus",[]);
            var exampleState = new GovernanceState();
            var policy = new Control(exampleSubscription,"Require tag","Environment",exampleGroup);
            exampleState.Controls.Add(policy);
            exampleState.Guard(child,root,false);
            Assert.False(GovernanceState.Compliant(policy,child,null));
            exampleState.Controls.Add(new(exampleSubscription,"ReadOnly","Freeze"));
            Assert.Throws<AzureScope.Core.Networking.NetworkError>(() => exampleState.Guard(child,root,false));
        }
        await using var db = Open();
        DatabaseInitializer.Initialize(db);
        var subscription = await db.Subscriptions.FirstAsync();
        var group = new ResourceGroup { SubscriptionId=subscription.Id, Name="rg-policy", NameKey="RG-POLICY", Location="eastus" };
        db.Add(group);
        await db.SaveChangesAsync();
        var state = new GovernanceState();
        state.Controls.Add(new(subscription.Id,"CanNotDelete","Preserve"));
        state.Controls.Add(new(subscription.Id,"Require tag","CostCenter"));
        var document = new GovernanceDocument { Id=subscription.TenantId,Payload=System.Text.Json.JsonSerializer.Serialize(state) };
        db.Add(document);
        await db.SaveChangesAsync();
        db.Remove(group);
        await Assert.ThrowsAsync<AzureScope.Core.Networking.NetworkError>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        var persisted = await db.ResourceGroups.SingleAsync(x => x.Id == group.Id);
        persisted.Version = Guid.NewGuid();
        await Assert.ThrowsAsync<AzureScope.Core.Networking.NetworkError>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();
        Assert.Equal(group.Version,(await db.ResourceGroups.SingleAsync(x => x.Id == group.Id)).Version);
    }

    [Fact]
    public void BudgetForecastCanTriggerBeforeActual()
    {
        var budget = new Budget(100,90,100,"ops@example.invalid",1);
        var evaluation = GovernanceState.Evaluate(budget,80);
        Assert.Contains("Actual alert: False",evaluation);
        Assert.Contains("Forecast alert: True",evaluation);
        Assert.Contains(budget.Recipient,evaluation);

    }

    [Theory]
    [InlineData("a", true)]
    [InlineData("RéSeau_東京(1)-٢", true)]
    [InlineData("é", true)]
    [InlineData("rg.", false)]
    [InlineData("rg name", false)]
    [InlineData("rg/other", false)]
    [InlineData("", false)]
    [InlineData("²", false)]
    public void Naming(string name, bool expected) => Assert.Equal(expected, AzureNames.IsResourceGroup(name));

    [Fact]
    public void NamingAndTagLimits()
    {
        Assert.True(AzureNames.IsResourceGroup(new string('a', 90)));
        Assert.False(AzureNames.IsResourceGroup(new string('a', 91)));
        Assert.Null(ResourceGroups.ValidateTags([new(new string('a', 512), new string('b', 256))]));
        Assert.NotNull(ResourceGroups.ValidateTags([new(new string('a', 513), "x")]));
        Assert.NotNull(ResourceGroups.ValidateTags([new("x", new string('b', 257))]));
        Assert.NotNull(ResourceGroups.ValidateTags([new("Environment", "A"), new("environment", "a")]));
        Assert.NotNull(ResourceGroups.ValidateTags([new("key/name", "")]));
        Assert.Null(ResourceGroups.ValidateTags(Enumerable.Range(0, 50).Select(i => new TagInput($"k{i}", "")).ToArray()));
        Assert.NotNull(ResourceGroups.ValidateTags(Enumerable.Range(0, 51).Select(i => new TagInput($"k{i}", "")).ToArray()));
    }

    [Fact]
    public void ArmPathsPreserveDisplayAndSupportNestedAndExtensionScopes()
    {
        var subscription = Guid.NewGuid();
        var group = ArmResourceId.Group(subscription, "RéSeau");
        Assert.Equal($"/subscriptions/{subscription:D}/resourceGroups/RéSeau", group.Value);
        Assert.Equal(group, ArmResourceId.Parse(group.Value.ToLowerInvariant()));
        Assert.Equal($"/subscriptions/{subscription:D}", group.Parent);
        var nested = group.Value + "/providers/Microsoft.Network/virtualNetworks/net/subnets/sub";
        Assert.Equal(ArmScope.Resource, ArmResourceId.Parse(nested)?.Scope);
        Assert.Equal(group.Value + "/providers/Microsoft.Network/virtualNetworks/net", ArmResourceId.Parse(nested)?.Parent);
        Assert.Equal(nested, ArmResourceId.Parse(nested + "/providers/Microsoft.Authorization/locks/guard")?.Parent);
        Assert.Equal(ArmScope.Resource, ArmResourceId.Parse("/providers/Microsoft.Management/managementGroups/root")?.Scope);
        Assert.Null(ArmResourceId.Parse(group.Value + "/providers/Microsoft.Network/virtualNetworks"));
        Assert.Null(ArmResourceId.Parse("/subscriptions/not-a-guid/resourceGroups/example"));
    }

    [Fact]
    public async Task MigrationPreservesExistingContentAndSeedsStableTrainingIdentifiers()
    {
        Guid primary;
        await using (var db = Open())
        {
            Directory.CreateDirectory(Path.Combine(_root.FullName, "data"));
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE LearnerMarker (Value TEXT); INSERT INTO LearnerMarker VALUES ('preserve');");
            DatabaseInitializer.Initialize(db);
            var store = new ManagementStore(db);
            primary = (await store.Subscriptions()).Single().Id;
            await store.EnsureTrainingSubscription(true);
            await store.EnsureTrainingSubscription(true);
            Assert.Empty(await store.Groups());
        }
        await using var reopened = Open();
        DatabaseInitializer.Initialize(reopened);
        var tenant = await reopened.Tenants.SingleAsync();
        var subscriptions = await new ManagementStore(reopened).Subscriptions();
        Assert.Equal(2, subscriptions.Count);
        Assert.Equal(primary, subscriptions[0].Id);
        Assert.All(subscriptions, item => Assert.Equal(tenant.Id, item.TenantId));
        Assert.Equal("preserve", await reopened.Database.SqlQueryRaw<string>("SELECT Value FROM LearnerMarker").SingleAsync());
        var migrations=(await reopened.Database.GetAppliedMigrationsAsync()).ToArray();
        Assert.Equal(21, migrations.Length);
        Assert.Equal("20261223000200_CustomRoles", migrations[^14]);
        Assert.Equal("20261225000100_StorageAccounts",migrations[^13]);
        Assert.Equal("20261226000100_StorageNetworks", migrations[^12]);
        Assert.Equal("20261227000100_StorageData", migrations[^11]);
        Assert.Equal("20261228000100_StorageHistory", migrations[^10]);
        Assert.Equal("20261229000100_StorageContinuity", migrations[^9]);
        Assert.Equal("20261230000100_StorageRecovery", migrations[^8]);
        Assert.Equal("20261231000100_StorageCopies", migrations[^7]);
        Assert.Equal("20270101000100_StorageIntervals", migrations[^6]);
        Assert.Equal("20270102000100_NetworkPractice", migrations[^5]);
        Assert.Equal("20270102000200_EndpointReservations", migrations[^4]);
        Assert.Equal("20270103000100_ComputeEssentials", migrations[^3]);
        Assert.Equal("20270104000100_Hosting", migrations[^2]);
        Assert.Equal("20270105000100_Governance", migrations.Last());
    }

    [Fact]
    public async Task LifecycleProtectsDependenciesAndPreservesHistory()
    {
        Guid primary;
        Guid groupId;
        await using (var db = Open())
        {
            DatabaseInitializer.Initialize(db);
            var store = new ManagementStore(db);
            var service = new ResourceGroups(store);
            await store.EnsureTrainingSubscription(true);
            var subscriptions = await store.Subscriptions();
            primary = subscriptions[0].Id;
            GroupRequest input = new(primary, "RéSeau", "westeurope", [new("Environment", "Training"), new("Remove", "")]);
            Assert.NotNull(await service.Review(input with { Location = "unknown" }));
            var created = await service.Create(input);
            Assert.True(created.Success, created.Error);
            groupId = created.GroupId!.Value;
            Assert.False((await service.Create(input with { Name = "réseau" })).Success);
            Assert.True((await service.Create(input with { SubscriptionId = subscriptions[1].Id })).Success);
            Assert.Single(await store.Groups([primary]));
            var group = (await store.Group(groupId))!;
            var version = group.Version;
            Assert.True((await service.UpdateTags(groupId, version, [new("environment", "  Prod  "), new("Owner", "")])).Success);
            Assert.False((await service.UpdateTags(groupId, version, [])).Success);
            Assert.False((await service.Delete(groupId, group.Version, "wrong")).Success);
            db.GroupDependencies.Add(new() { GroupId = groupId, ResourceId = group.ArmId + "/providers/Example.Test/resources/guard" });
            await db.SaveChangesAsync();
            Assert.False((await service.Delete(groupId, group.Version, group.Name)).Success);
            await store.RecordView(groupId);
            await store.RecordView(groupId);
            Assert.Single(await store.Recent());
        }
        await using var reopened = Open();
        var persisted = new ManagementStore(reopened);
        var persistedGroup = (await persisted.Group(groupId))!;
        Assert.Equal("westeurope", persistedGroup.Location);
        Assert.Equal("  Prod  ", persistedGroup.Tags.Single(t => t.Name == "environment").Value);
        Assert.DoesNotContain(persistedGroup.Tags, t => t.Name == "Remove");
        reopened.GroupDependencies.Remove(await reopened.GroupDependencies.SingleAsync());
        await reopened.SaveChangesAsync();
        Assert.True((await new ResourceGroups(persisted).Delete(groupId, persistedGroup.Version, persistedGroup.Name)).Success);
        Assert.Null(await persisted.Group(groupId));
        Assert.Empty(await persisted.Recent());
        var events = await persisted.Events(primary, "RéSeau", null, null, null);
        Assert.Contains(events, e => e.Operation == ResourceGroups.TagWrite && e.Status == "Succeeded");
        Assert.Contains(events, e => e.Operation == ResourceGroups.DeleteOperation && e.Status == "Failed");
        Assert.Contains(events, e => e.Operation == ResourceGroups.DeleteOperation && e.Status == "Succeeded");
        Assert.Empty(await reopened.Deployments.ToListAsync());
    }

    [Fact]
    public async Task ConcurrentDuplicateRequestsProduceOneGroupAndOneSuccessfulEvent()
    {
        Guid subscription;
        await using (var setup = Open())
        {
            DatabaseInitializer.Initialize(setup);
            subscription = (await setup.Subscriptions.SingleAsync()).Id;
        }

        async Task<OperationResult> Create(string name)
        {
            await using var db = Open();
            return await new ResourceGroups(new ManagementStore(db)).Create(new(subscription, name, "eastus", []));
        }
        var results = await Task.WhenAll(Task.Run(() => Create("Équipe")), Task.Run(() => Create("équipe")));
        Assert.Single(results, result => result.Success);
        await using var verify = Open();
        Assert.Single(await verify.ResourceGroups.ToListAsync());
        Assert.Single(await verify.ManagementEvents.Where(e => e.Status == "Succeeded").ToListAsync());
    }

    [Fact]
    public async Task FailedEventWriteRollsBackGroupAndTags()
    {
        await using var db = Open();
        DatabaseInitializer.Initialize(db);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER test_fail BEFORE INSERT ON ManagementEvents
            BEGIN SELECT RAISE(ABORT, 'test rollback'); END;
            """);
        var subscription = await db.Subscriptions.SingleAsync();
        var service = new ResourceGroups(new ManagementStore(db));
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            service.Create(new(subscription.Id, "rollback", "eastus", [new("Department", "IT")])));
        await using var reopened = Open();
        Assert.Empty(await reopened.ResourceGroups.ToListAsync());
        Assert.Empty(await reopened.GroupTags.ToListAsync());
        Assert.Empty(await reopened.ManagementEvents.ToListAsync());
    }

    public void Dispose() => _root.Delete(recursive: true);
}
