using AzureScope.Core.Compute;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    [Theory]
    [InlineData("eastus","westus")]
    [InlineData("westeurope","northeurope")]
    public void StorageContinuityRegionsAreReversible(string primary, string secondary)
    {
        Assert.Equal(secondary,StoragePolicies.Pair(primary));
        Assert.Equal(primary,StoragePolicies.Pair(secondary));
        Assert.Null(StoragePolicies.Pair("unknown"));
    }

    [Fact]
    public async Task StorageContinuityUnplannedRecoversPriorBytesAndPinsDivergentWrites()
    {
        var account = await DataAccount("recoverytest104",new(){Redundancy="GRS",ReadAccess=true});
        var objects = new StorageObjects(db,clock,new(100));
        var policies = new StoragePolicies(db,clock);
        Guid collection;
        Guid operation;
        Guid checkpoint;
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var c = await objects.Create(account,false,"blobs","Private",0);
            await db.SaveChangesAsync();
            collection = c.Id;
            var initial = await objects.Put(account,c,"a",[1],"text/plain",null,false);
            await policies.Sync(account,null,objects);
            checkpoint = (await db.Set<StorageReplica>().SingleAsync()).Revision;
            await objects.Put(account,c,"a",[2],"text/plain",initial.Version,true);
            await objects.Put(account,c,"b",[3],"text/plain",null,false);
            await policies.Failover(account,checkpoint,null,"unplanned",objects);
            await db.SaveChangesAsync();
            operation = (await db.Set<StoragePromotion>().SingleAsync()).Revision;
            await tx.CommitAsync();
        }
        await using (var next = Open())
        {
            var owner = await next.Set<StorageAccount>().SingleAsync();
            var worker = new StoragePolicies(next,clock);
            var service = new StorageObjects(next,clock,new(100));
            await using var tx = await next.Database.BeginTransactionAsync();
            await Assert.ThrowsAsync<InvalidDataException>(() => worker.Sync(owner,checkpoint,service));
            await Assert.ThrowsAsync<InvalidDataException>(() => worker.Failover(owner,checkpoint,Guid.NewGuid(),"complete",service));
            Assert.Equal(2,await service.Entries(collection,collection).CountAsync());
            await worker.Failover(owner,checkpoint,operation,"complete",service);
            await tx.CommitAsync();
        }
        await using var fresh = Open();
        var result = await fresh.Set<StorageAccount>().SingleAsync();
        Assert.Equal(account.Id,result.Id);
        Assert.Equal(StoragePolicies.Pair(account.Location),result.Location);
        Assert.Equal("LRS",result.Settings.Redundancy);
        Assert.False(result.Settings.ReadAccess);
        Assert.Empty(await fresh.Set<StorageReplica>().ToArrayAsync());
        var online = await fresh.Set<StorageEntry>().SingleAsync(e => e.ViewId == collection);
        Assert.Equal("a",online.Path);
        Assert.Equal(new byte[]{1},await new StorageObjects(fresh,clock,new(100)).Download(online,default));
        Assert.Equal(3,await fresh.Set<StoragePayload>().CountAsync());
        Assert.True((await fresh.Set<StorageImage>().SingleAsync()).Safeguard);
        Assert.Equal(2,await fresh.Set<StoragePin>().CountAsync());
        Assert.Equal("Completed",(await fresh.Set<StoragePromotion>().SingleAsync()).State);
        await using (var reenable = await fresh.Database.BeginTransactionAsync())
        {
            result.Settings = StoragePolicy.GeographicChange(result.Settings,"GRS",true,result.Location);
            result.Version = Guid.NewGuid();
            await fresh.SaveChangesAsync();
            var recovery = new StoragePolicies(fresh,clock);
            var onlineStore = new StorageObjects(fresh,clock,new(100));
            var last = await fresh.Set<StoragePromotion>().SingleAsync();
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                recovery.Failover(result,checkpoint,last.Revision,"planned",onlineStore));
            await recovery.Sync(result,null,onlineStore);
            var newCheckpoint = (await fresh.Set<StorageReplica>().SingleAsync()).Revision;
            Assert.NotEqual(checkpoint,newCheckpoint);
            await recovery.Failover(result,newCheckpoint,last.Revision,"planned",onlineStore);
            await fresh.SaveChangesAsync();
            await recovery.Failover(result,newCheckpoint,last.Revision,"complete",onlineStore);
            await reenable.CommitAsync();
        }
        await using var returned = Open();
        var primary = await returned.Set<StorageAccount>().SingleAsync();
        Assert.Equal(account.Location,primary.Location);
        Assert.Equal("GRS",primary.Settings.Redundancy);
        Assert.True(primary.Settings.ReadAccess);
        Assert.True(await returned.Set<StorageImage>().AnyAsync(x => x.Safeguard));
        Assert.Single(await returned.Set<StorageEntry>().Where(x => x.ViewId == collection).ToListAsync());
        Assert.Equal(0,await fresh.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Theory]
    [InlineData(null,0)]
    [InlineData(1,2)]
    public async Task StorageContinuityFeedPreviewProtectsCheckpoint(int? days, int expected)
    {
        var account = await DataAccount("retentiontest104",new(){ChangeFeed=true,ChangeFeedDays=days});
        var objects = new StorageObjects(db,clock,new(10));
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await objects.Create(account,false,"feed","Private",0);
        await db.SaveChangesAsync();
        var blob = await objects.Put(account,c,"key",[1],"",null,false);
        await policies.Sync(account,null,objects);
        await objects.Put(account,c,"key",[2],"",blob.Version,true);
        await db.Set<StorageChange>().ExecuteUpdateAsync(s => s.SetProperty(x => x.Recorded,DateTime.UnixEpoch));
        clock.Days = 4;
        var preview = await policies.Evaluate(account,objects);
        Assert.Equal(expected,preview.Eligible);
        Assert.Equal(2,await db.Set<StorageChange>().CountAsync(x => x.Feed));
        if (days.HasValue)
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => policies.Evaluate(account,objects,preview.Boundary-1,preview.At.Ticks,expected));
            Assert.Equal(2,await db.Set<StorageChange>().CountAsync(x => x.Feed));
            await policies.Evaluate(account,objects,preview.Boundary,preview.At.Ticks,expected);
            Assert.False(await db.Set<StorageChange>().AnyAsync(x => x.Feed));
            Assert.Equal(2,await db.Set<StoragePayload>().CountAsync());
            await policies.Sync(account,(await db.Set<StorageReplica>().SingleAsync()).Revision,objects);
            Assert.Single(await db.Set<StoragePayload>().ToArrayAsync());
        }
        await tx.CommitAsync();
    }

    [Fact]
    public async Task StorageUpgradeContinuityKeepsJournalWithoutInventingCheckpoint()
    {
        var account = await DataAccount("continuity104");
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var objects = new StorageObjects(db,clock,new(100));
            var c = await objects.Create(account,false,"upgrade","Private",0);
            await db.SaveChangesAsync();
            await objects.Put(account,c,"a",[19],"",null,false);
            await tx.CommitAsync();
        }
        await db.GetService<IMigrator>().MigrateAsync("20261228000100_StorageHistory");
        await using var fresh = Open();
        DatabaseInitializer.Initialize(fresh);
        var journal = await fresh.Set<StorageChange>().SingleAsync();
        Assert.False(journal.Feed);
        Assert.Equal((await fresh.Set<StoragePayload>().SingleAsync()).Id,journal.PayloadId);
        Assert.Empty(await fresh.Set<StorageImage>().ToArrayAsync());
        Assert.Empty(await fresh.Set<StoragePromotion>().ToArrayAsync());
        Assert.Equal(0,await fresh.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Theory]
    [InlineData("ZRS","LRS")]
    [InlineData("GZRS","GRS")]
    public async Task StorageContinuityReverseConversionRetainsReadFlag(string before,string after)
    {
        var account = await DataAccount("reversezone104",new(){Redundancy=before,ReadAccess=before=="GZRS"});
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        await policies.ConvertZones(account,null,"request");
        await db.SaveChangesAsync();
        var conversion = await db.Set<StorageConversion>().SingleAsync();
        await policies.ConvertZones(account,conversion.Revision,"finish");
        await tx.CommitAsync();
        await using var fresh = Open();
        var settings = (await fresh.Set<StorageAccount>().SingleAsync()).Settings;
        Assert.Equal(after,settings.Redundancy);
        Assert.Equal(after=="GRS",settings.ReadAccess);
    }

    [Fact]
    public async Task StorageContinuityBaselineReplicatesRetainedVersionsWithoutSnapshots()
    {
        var from = await DataAccount("priorfrom104",new(){ChangeFeed=true,Versioning=true});
        var to = await DataAccount("priorto104",new(){Versioning=true});
        var service = new StorageObjects(db,clock,new(100));
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var source = await service.Create(from,false,"origin","Private",0);
        var target = await service.Create(to,false,"replica","Private",0);
        await db.SaveChangesAsync();
        var prior = await service.Put(from,source,"in/path",[6],"",null,false);
        await service.Capture(source,prior,"Blob snapshot");
        await db.SaveChangesAsync();
        await service.Put(from,source,"in/path",[7],"",prior.Version,true);
        await service.Put(from,source,"outside",[8],"",null,false);
        var link = await policies.Connect(from,source,to,target,"in/",true);
        await db.SaveChangesAsync();
        Assert.Equal(2,await policies.Deliver(service,link,from,source,to,target,default));
        Assert.Equal(0,await policies.Deliver(service,link,from,source,to,target,default));
        await tx.CommitAsync();
        await using var fresh = Open();
        var rows = await fresh.Set<StorageEntry>().Where(e => e.CollectionId == target.Id).ToArrayAsync();
        Assert.Equal(2, rows.Length);
        var current = rows.Single(e => e.ViewId == target.Id);
        var old = rows.Single(e => e.ViewId != target.Id);
        var store = new StorageObjects(fresh,clock,new(100));
        Assert.Equal(new byte[]{7},await store.Download(current,default));
        Assert.Equal(new byte[]{6},await store.Download(old,default));
        Assert.Equal(2,await fresh.Set<StorageAttempt>().CountAsync(x => x.RuleId == link.Id && x.Result == "Completed"));
    }
}
