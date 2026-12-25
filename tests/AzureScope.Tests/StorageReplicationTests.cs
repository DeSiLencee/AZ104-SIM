using AzureScope.Core.Compute;
using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using Xunit;

namespace AzureScope.Tests;

public class StorageReplicationTests
{
    [Theory]
    [InlineData("GRS")]
    [InlineData("GZRS")]
    public void SecondaryReadRoundTrip(string redundancy)
    {
        var original = new StorageSettings { Redundancy = redundancy, ReadAccess = false };
        var enabled = StoragePolicy.SecondaryRead(original, true, "eastus");
        Assert.Equal("Standard_RA" + redundancy, enabled.Sku);
        Assert.False(original.ReadAccess);
        Assert.Equal(original, StoragePolicy.SecondaryRead(enabled, false, "eastus"));
    }

    [Theory]
    [InlineData("LRS")]
    [InlineData("ZRS")]
    public void LocalCopiesRejectSecondaryRead(string redundancy)
    {
        var original = new StorageSettings { Redundancy = redundancy, ReadAccess = false };
        Assert.Throws<NetworkError>(() => StoragePolicy.SecondaryRead(original, true, "eastus"));
        Assert.False(original.ReadAccess);
    }

    [Fact]
    public async Task BinaryUploadBoundary()
    {
        byte[] payload = [0, 255, 13];
        using var source = new MemoryStream(payload);
        Assert.Equal(payload, await StorageContent.ReadBoundedAsync(source, 3));
        source.Position = 0;
        await Assert.ThrowsAsync<InvalidDataException>(() => StorageContent.ReadBoundedAsync(source, 2));
    }
}
