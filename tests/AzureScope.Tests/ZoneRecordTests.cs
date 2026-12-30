using AzureScope.Core.Networking;
using AzureScope.Simulation.Networking;
using Xunit;

namespace AzureScope.Tests;

public class ZoneRecordTests
{
    [Fact]
    public void PrivateStorageNamesUseNormalClientHostnames()
    {
        Assert.Equal("lab.blob.core.windows.net",ZoneRecords.StorageHost("lab","blob"));
        Assert.Equal("lab.file.core.windows.net",ZoneRecords.StorageHost("lab","file"));
        Assert.Throws<NetworkError>(() => ZoneRecords.StorageHost("lab","queue"));
    }

    [Fact]
    public void AliasesExcludeApexAndOtherSets()
    {
        Assert.Throws<NetworkError>(() => ZoneRecords.Validate("@","CNAME","lab.example",300,[]));
        Assert.Throws<NetworkError>(() => ZoneRecords.Validate("www","A","10.1.1.4",300,["CNAME"]));
        Assert.Throws<NetworkError>(() => ZoneRecords.Validate("www","CNAME","lab.example",300,["MX"]));
    }

    [Fact]
    public void AddressAndTtlValidation()
    {
        Assert.Equal("lab.example",ZoneRecords.Domain("LAB.Example."));
        Assert.Equal(60,ZoneRecords.Validate("vm","A","10.1.1.4",60,[]).Ttl);
        Assert.Throws<NetworkError>(() => ZoneRecords.Validate("vm","A","10.1.1.256",60,[]));
        Assert.Throws<NetworkError>(() => ZoneRecords.Validate("vm","AAAA","::1",-1,[]));
    }
}
