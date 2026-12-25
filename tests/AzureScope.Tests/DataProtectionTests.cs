using AzureScope.Infrastructure;
using AzureScope.Simulation.Networking;
using AzureScope.Simulation.Management;
using AzureScope.Core.Compute;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Compute;
using System.Text.Json;
using Xunit;

namespace AzureScope.Tests;

public class DataProtectionTests
{
    [Theory]
    [InlineData("Standard", "StorageV2", false, true, true, true, true)]
    [InlineData("Standard", "StorageV2", true, true, true, false, false)]
    [InlineData("Premium", "BlockBlobStorage", false, true, false, true, false)]
    [InlineData("Premium", "BlockBlobStorage", true, true, false, false, false)]
    [InlineData("Premium", "FileStorage", false, false, true, false, false)]
    [InlineData("Premium", "StorageV2", false, false, false, false, false)]
    public void ServiceEligibility(string performance, string kind, bool lake, bool blobs, bool files,
        bool tracking, bool restore)
    {
        var account = new StorageSettings { Performance = performance, Kind = kind, Hns = lake };
        Assert.Equal(new StoragePolicy.ProtectionCapabilities(blobs, files, tracking, restore),
            StoragePolicy.Capabilities(account));
        void Check(StorageSettings proposed, bool supported)
        {
            if (supported) StoragePolicy.ValidateProtection(proposed);
            else Assert.Throws<NetworkError>(() => StoragePolicy.ValidateProtection(proposed));
        }
        Check(account with { BlobDays = 365 }, blobs);
        Check(account with { ContainerDays = 1 }, blobs);
        Check(account with { ShareDays = 1 }, files);
        Check(account with { Versioning = true, ImmutableVersions = true }, tracking);
        Check(account with { ChangeFeed = true, ChangeFeedDays = 146000 }, tracking);
        Check(account with { Versioning = true, ChangeFeed = true, BlobDays = 365, RestoreDays = 360 }, restore);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    [InlineData(360)]
    public void RestoreTransition(int days)
    {
        var saved = new StorageSettings { Versioning = true, ChangeFeed = true, BlobDays = days + 1, RestoreDays = days };
        StoragePolicy.ValidateProtection(saved);
        Assert.Throws<NetworkError>(() => StoragePolicy.Protection(saved, saved with { BlobDays = days }));
        Assert.Throws<NetworkError>(() => StoragePolicy.Protection(saved, saved with { ChangeFeed = false }));
        Assert.Throws<NetworkError>(() => StoragePolicy.Protection(saved, saved with { Versioning = false }));
        var next = StoragePolicy.Protection(saved, new());
        Assert.Null(next.RestoreDays);
        Assert.False(next.Versioning);
        Assert.Equal(days, saved.RestoreDays);
    }

    [Fact]
    public void HistoricalSettingsPreserveAbsentRetention()
    {
        var old = JsonSerializer.Deserialize<StorageSettings>("""{"ShareDays":19}""")!;
        Assert.Null(old.BlobDays);
        Assert.Null(old.ContainerDays);
        var merged = StoragePolicy.MergeProtection(old, new() { ChangeFeed = true }, ProtectionScope.Blobs);
        var saved = StoragePolicy.Protection(old, merged);
        Assert.Equal(19, saved.ShareDays);
        Assert.Null(saved.ChangeFeedDays);
        Assert.Equal(saved, JsonSerializer.Deserialize<StorageSettings>(JsonSerializer.Serialize(saved)));
    }

    [Fact]
    public void PermanentSupportSurvivesFileEdits()
    {
        var current = new StorageSettings { ImmutableVersions = true, Versioning = true };
        Assert.Throws<NetworkError>(() => StoragePolicy.ValidateProtection(current with
        {
            BlobDays = 14, ChangeFeed = true, RestoreDays = 7
        }));
        var merged = StoragePolicy.MergeProtection(current, new() { ShareDays = 14 }, ProtectionScope.Files);
        Assert.Equal(current with { ShareDays = 14 }, StoragePolicy.Protection(current, merged));
        Assert.Throws<NetworkError>(() => StoragePolicy.Protection(current, current with { Versioning = false }));
        Assert.Throws<NetworkError>(() => StoragePolicy.Protection(current, new()));
        Assert.Throws<NetworkError>(() => StoragePolicy.Protection(current, current));
    }
}

public sealed partial class GroupTests
{
    [Theory]
    [InlineData(ProtectionScope.Files)]
    [InlineData(ProtectionScope.Blobs)]
    public async Task DataProtectionIsolatedSave(ProtectionScope scope)
    {
        var subscription = await SubscriptionScope();
        var group = await NewGroup(subscription, "rg-child-protection");
        var service = new ComputeService(new ComputeStore(db), new NetworkStore(db), new ManagementStore(db));
        var account = await service.Create("storage-accounts", new()
        {
            Subscription = subscription.Id, Group = group.Id, Name = "childscope104",
            Account = new() { BlobDays = 15, ShareDays = 20, ChangeFeed = true }
        });
        var proposed = new ComputeInput
        {
            Version = account.Version, ProtectionScope = scope,
            Account = new() { BlobDays = 10, ShareDays = 30 }
        };
        await service.Apply(account.Id, "Protect", proposed);
        await using var fresh = Open();
        var saved = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(fresh).Load()));
        var file = scope == ProtectionScope.Files;
        Assert.Equal(file ? 15 : 10, saved.Settings.BlobDays);
        Assert.Equal(file ? 30 : 20, saved.Settings.ShareDays);
        Assert.Equal(file, saved.Settings.ChangeFeed);
        Assert.NotEqual(proposed.Version, saved.Version);
    }

    [Fact]
    public async Task DataProtectionRejectsMixedInvalidSave()
    {
        var subscription = await SubscriptionScope();
        var group = await NewGroup(subscription, "rg-protection-reject");
        var service = new ComputeService(new ComputeStore(db), new NetworkStore(db), new ManagementStore(db));
        var account = await service.Create("storage-accounts", new()
        {
            Subscription = subscription.Id, Group = group.Id, Name = "rejectprotect104"
        });
        var original = account.Version;
        await Assert.ThrowsAsync<NetworkError>(() => service.Apply(account.Id, "Protect", new()
        {
            Version = original, Account = new() { BlobDays = 10, ShareDays = 366 }
        }));
        await using var fresh = Open();
        var saved = Assert.IsType<StorageAccount>(Assert.Single(await new ComputeStore(fresh).Load()));
        Assert.Equal(original, saved.Version);
        Assert.Null(saved.Settings.BlobDays);
        Assert.Null(saved.Settings.ShareDays);
        Assert.DoesNotContain(fresh.ManagementEvents, entry => entry.Status == "Succeeded" &&
            entry.ResourceId.StartsWith(saved.ArmId + "/") && entry.Operation.EndsWith("/write"));
    }
}
