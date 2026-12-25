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
    private async Task<StorageAccount> DataAccount(string name, StorageSettings? settings = null)
    {
        var sub = await SubscriptionScope();
        var group = await NewGroup(sub, "rg-" + name);
        var service = new ComputeService(new ComputeStore(db), new NetworkStore(db), new ManagementStore(db));
        return Assert.IsType<StorageAccount>(await service.Create("storage-accounts", new()
        {
            Name = name, Group = group.Id, Subscription = sub.Id, Account = settings ?? new()
        }));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("abc--def")]
    [InlineData("abc-")]
    [InlineData("Abc")]
    public void StorageCollectionNameRejection(string name) =>
        Assert.Throws<InvalidDataException>(() => StorageNames.Collection(name));

    [Theory]
    [InlineData("../leaf", false)]
    [InlineData("a//b", false)]
    [InlineData("/a", true)]
    [InlineData("x/NUL.txt", true)]
    [InlineData("a/../b", true)]
    public void StorageUnsafeLogicalPath(string path, bool files) =>
        Assert.Throws<InvalidDataException>(() => StorageNames.Key(path, files));

    [Fact]
    public async Task StorageUpgradeFromNetworksKeepsSettingsAndAddsEmptyCollections()
    {
        var account = await DataAccount("oldstorage104");
        var json = await db.Database.SqlQueryRaw<string>("SELECT Settings AS Value FROM ComputeResources WHERE Kind='account'").SingleAsync();
        await db.GetService<IMigrator>().MigrateAsync("20261226000100_StorageNetworks");
        await using var upgraded = Open();
        DatabaseInitializer.Initialize(upgraded);
        Assert.Equal(account.Version, (await upgraded.Set<StorageAccount>().SingleAsync()).Version);
        Assert.Equal(json, await upgraded.Database.SqlQueryRaw<string>("SELECT Settings AS Value FROM ComputeResources WHERE Kind='account'").SingleAsync());
        Assert.Empty(await upgraded.Set<StorageCollection>().ToListAsync());
        Assert.Equal(0, await upgraded.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Fact]
    public async Task StorageBlobHistoryAndAggregateRollback()
    {
        var account = await DataAccount("history104", new() { Versioning = true });
        var store = new StorageObjects(db, clock, new(6));
        StorageCollection c;
        StorageEntry blob;
        byte[] first = [0, 255, 22];
        byte[] second = [255, 0, 12];
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => store.Create(account, false, "docs", "Blob", 0));
            c = await store.Create(account, false, "docs", "Private", 0);
            await db.SaveChangesAsync();
            await Assert.ThrowsAsync<InvalidDataException>(() => store.Create(account, false, "docs", "Private", 0));
            blob = await store.Put(account, c, "a/b.pdf", first, "application/pdf", null, false);
            await store.Capture(c, blob, "Blob snapshot");
            var previous = blob.Version;
            await store.Put(account, c, blob.Path, second, blob.ContentType, previous, true);
            await Assert.ThrowsAsync<InvalidDataException>(() => store.Put(account,c,blob.Path,first,blob.ContentType,previous,true));
            await tx.CommitAsync();
        }
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => store.Put(account, c, "too-big", [42], "text/plain", null, false));
            await tx.RollbackAsync();
        }
        await using var fresh = Open();
        var reader = new StorageObjects(fresh, clock, new(6));
        var current = await reader.Entries(c.Id,c.Id).SingleAsync();
        Assert.Equal(second, await reader.Download(current, default));
        var history = await fresh.Set<StorageEntry>().Where(e => e.ViewId != c.Id).ToListAsync();
        Assert.Equal(2, history.Count);
        Assert.Equal(history[0].PayloadId, history[1].PayloadId);
        foreach (var h in history) Assert.Equal(first, await reader.Download(h, default));
        Assert.Equal(2, await fresh.Set<StoragePayload>().CountAsync());
        await using var write = await fresh.Database.BeginTransactionAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => reader.Restore(account, c, history[0]));
        current.Tier = "Archive";
        await Assert.ThrowsAsync<InvalidDataException>(() => reader.Download(current, default));
    }

    [Fact]
    public async Task StorageFileShareSnapshotKeepsBytesAndDirectoryIsolation()
    {
        var account = await DataAccount("shares104");
        var store = new StorageObjects(db, clock, new(512));
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account, true, "files", "Hot", 1);
        var other = await store.Create(account, true, "other", "Cool", 1);
        await db.SaveChangesAsync();
        var directory = await store.Put(account, c, "Reports", null, "", null, false);
        await Assert.ThrowsAsync<InvalidDataException>(() => store.Put(account, other, "Reports/a", [1], "", null, false));
        var file = await store.Put(account, c, "Reports/A", [17], "text/plain", null, false);
        await store.Capture(c,null,"Share snapshot");
        await store.Put(account,c,"reports/a",[18],"text/plain",file.Version,true);
        await Assert.ThrowsAsync<InvalidDataException>(() => store.Remove(account, c, directory));
        await store.Remove(account,c,file);
        var snapshot = await db.Set<StorageView>().SingleAsync(v => v.Kind == "Share snapshot");
        var old = await store.Entries(c.Id,snapshot.Id).SingleAsync(e => e.PayloadId != null);
        Assert.Equal(new byte[]{17}, await store.Download(old, default));
        await store.Restore(account,c,old);
        await store.DeleteView(c,snapshot);
        Assert.Equal(new byte[]{17}, await store.Download(await store.Entries(c.Id,c.Id).SingleAsync(e => e.PayloadId != null), default));
        await tx.CommitAsync();
    }

    [Fact]
    public async Task StorageSoftDeleteExpiryAndLifecycleFiltering()
    {
        var account = await DataAccount("retained104", new() { BlobDays = 2 });
        var store = new StorageObjects(db, clock, new(100));
        var policy = new StoragePolicies(db, clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,false,"docs","Private",0);
        await db.SaveChangesAsync();
        var old = await store.Put(account,c,"records/a",[0],"",null,false);
        await store.Put(account,c,"Records/b",[1],"",null,false);
        var rule = new StorageLifecycleRule { AccountId = account.Id, Name = "cool1", Prefix = "docs/records/", Enabled = true, Days = 2 };
        Assert.Empty(await policy.Candidates(account,rule,2).ToListAsync());
        Assert.Equal(old.Id, (await policy.Candidates(account,rule,3).SingleAsync()).Entry.Id);
        var original = account.Settings;
        account.Settings = original with { Versioning = true, ImmutableVersions = true };
        Assert.Empty(await policy.Candidates(account,rule,3).ToListAsync());
        account.Settings = original;
        await store.Remove(account,c,old);
        var history = await db.Set<StorageEntry>().SingleAsync(e => e.Expires != null);
        await Assert.ThrowsAsync<InvalidDataException>(() => store.Download(history,default));
        clock.Days = 2;
        await Assert.ThrowsAsync<InvalidDataException>(() => store.Restore(account,c,history));
        clock.Days = 1;
        await store.Restore(account,c,history);
        Assert.Equal(new byte[]{0}, await store.Download(await store.Entries(c.Id,c.Id).SingleAsync(e => e.Path == "records/a"),default));
    }

    [Fact]
    public async Task StorageReplicationRequiresDistinctEligibleContainersAndPreservesOtherAccount()
    {
        var source = await DataAccount("src104", new() { Versioning = true, ChangeFeed = true });
        var dest = await DataAccount("dst104", new() { Versioning = true });
        var policy = new StoragePolicies(db,clock);
        var store = new StorageObjects(db,clock,new(500));
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var a = await store.Create(source,false,"alpha","Private",0);
            var b = await store.Create(dest,false,"beta","Private",0);
            await db.SaveChangesAsync();
            await Assert.ThrowsAsync<InvalidDataException>(() => policy.Connect(source,a,source,a,""));
            await Assert.ThrowsAsync<InvalidDataException>(() => policy.Connect(dest,b,source,a,""));
            await policy.Connect(source,a,dest,b,"public/");
            await store.Put(source,a,"public/a",[42],"",null,false);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        await using var fresh = Open();
        fresh.Remove(await fresh.Set<StorageAccount>().SingleAsync(a => a.Id == source.Id));
        await fresh.SaveChangesAsync();
        Assert.Empty(await fresh.Set<StorageReplicationRule>().ToListAsync());
        Assert.Empty(await fresh.Set<StoragePayload>().ToListAsync());
        Assert.Equal(dest.Id,(await fresh.Set<StorageCollection>().SingleAsync()).AccountId);
    }

    [Fact]
    public async Task StorageCompetingBlobReplacementsAcceptOneRevision()
    {
        var account = await DataAccount("writers104");
        var store = new StorageObjects(db, clock, new(100));
        StorageCollection c;
        Guid version;
        await using (var setup = await db.Database.BeginTransactionAsync())
        {
            c = await store.Create(account,false,"container","Private",0);
            await db.SaveChangesAsync();
            version = (await store.Put(account,c,"file",[0],"",null,false)).Version;
            await setup.CommitAsync();
        }
        await using var winner = await db.Database.BeginTransactionAsync();
        await store.Put(account,c,"file",[1],"",version,true);
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var competitor = Task.Run(async () =>
        {
            await using var fresh = Open();
            var other = new StorageObjects(fresh,clock,new(100));
            ready.SetResult();
            await using var attempt = await fresh.Database.BeginTransactionAsync();
            await Assert.ThrowsAsync<InvalidDataException>(() => other.Put(account,c,"file",[2],"",version,true));
        });
        await ready.Task;
        await winner.CommitAsync();
        await competitor;
        await using var verify = Open();
        Assert.Equal(new byte[]{1},(await verify.Set<StoragePayload>().SingleAsync()).Bytes);
    }

    [Fact]
    public async Task StorageShareQuotaCountsLiveFileReferencesAtCommit()
    {
        var account = await DataAccount("quotas104");
        var store = new StorageObjects(db,clock,new(16L << 20));
        await using var tx = await db.Database.BeginTransactionAsync();
        var share = await store.Create(account,true,"share","Hot",1);
        await db.SaveChangesAsync();
        var one = await store.Put(account,share,"file0",new byte[StorageObjects.UploadLimit],"",null,false);
        // Populate a valid 1 GiB logical share with 128 references to one immutable 8 MiB payload.
        for (int i = 1; i < 128; i++)
        {
            var file = one.CopyTo(share.Id);
            file.ObjectId = Guid.NewGuid();
            file.Path = "file" + i;
            file.PathKey = StorageNames.Key(file.Path,true);
            db.Add(file);
        }
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => store.Put(account,share,"overflow",[1],"",null,false));
        await store.Put(account,share,"file0",[1],"",one.Version,true);
        await store.Put(account,share,"fits",[2],"",null,false);
        Assert.Equal(129,await store.Entries(share.Id,share.Id).CountAsync());
    }

    [Theory]
    [InlineData("LRS","GRS",true)]
    [InlineData("GRS","LRS",false)]
    [InlineData("ZRS","GZRS",true)]
    [InlineData("GZRS","ZRS",false)]
    public void StorageGeographicChangePreservesZoneAndOtherSettings(string before,string after,bool secondary)
    {
        var initial = new StorageSettings { Redundancy = before, ReadAccess = false, Versioning = true };
        Assert.Equal(initial with { Redundancy = after, ReadAccess = secondary },
            StoragePolicy.GeographicChange(initial,after,secondary,"eastus"));
        var otherZone = before is "LRS" or "GRS" ? "ZRS" : "LRS";
        Assert.Throws<AzureScope.Core.Networking.NetworkError>(() => StoragePolicy.GeographicChange(initial,otherZone,false,"eastus"));
    }

    [Fact]
    public async Task StorageHistoricalHoldAndRetentionPreventDeletion()
    {
        var account = await DataAccount("hold104",new(){ Versioning=true,ImmutableVersions=true });
        var store = new StorageObjects(db,clock,new(16));
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,false,"records","Private",0);
        await db.SaveChangesAsync();
        var original = await store.Put(account,c,"a",[1],"",null,false);
        await store.Put(account,c,"a",[2],"",original.Version,true);
        var view = await db.Set<StorageView>().SingleAsync(v => v.Kind == "Version");
        var historical = await store.Entries(c.Id,view.Id).SingleAsync();
        await store.ProtectVersion(account,c,historical,true,true,0);
        await db.SaveChangesAsync();
        await store.ProtectVersion(account,c,historical,false,true,7);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => store.RetireView(account,c,view));
        clock.Days = 8;
        await Assert.ThrowsAsync<InvalidDataException>(() => store.RetireView(account,c,view));
        await store.ProtectVersion(account,c,historical,true,false,0);
        await db.SaveChangesAsync();
        await store.RetireView(account,c,view);
        Assert.Equal(new byte[]{2},await store.Download(await store.Entries(c.Id,c.Id).SingleAsync(),default));
        Assert.Single(await db.Set<StoragePayload>().ToListAsync());
    }

    [Fact]
    public async Task StorageSnapshotPromotionChecksCurrentRevisionAndSharesPayload()
    {
        var account = await DataAccount("promote104",new(){Versioning=true});
        var store = new StorageObjects(db,clock,new(2));
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,false,"docs","Private",0);
        await db.SaveChangesAsync();
        var row = await store.Put(account,c,"memo",[1],"text/plain",null,false);
        var firstVersion = row.Version;
        await store.Put(account,c,"memo",[2],"text/plain",firstVersion,true);
        var old = await db.Set<StorageEntry>().SingleAsync(e => e.ViewId != c.Id);
        await Assert.ThrowsAsync<InvalidDataException>(() => store.Restore(account,c,old,firstVersion));
        await store.Restore(account,c,old,row.Version);
        Assert.Equal(old.PayloadId,row.PayloadId);
        Assert.Equal(new byte[]{1},await store.Download(row,default));
        Assert.Equal(2,await db.Set<StoragePayload>().CountAsync());
    }

    [Fact]
    public async Task StorageForeignPayloadCannotCrossCollectionBoundary()
    {
        var account = await DataAccount("isolated104");
        var store = new StorageObjects(db,clock,new(100));
        await using var tx = await db.Database.BeginTransactionAsync();
        var a = await store.Create(account,false,"left","Private",0);
        var b = await store.Create(account,false,"right","Private",0);
        await db.SaveChangesAsync();
        var row = await store.Put(account,a,"private",[42],"",null,false);
        var invalid = row.CopyTo(b.Id);
        invalid.CollectionId = b.Id;
        db.Add(invalid);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        await tx.RollbackAsync();
        await using var fresh = Open();
        Assert.Empty(await fresh.Set<StoragePayload>().ToListAsync());
        Assert.Empty(await fresh.Set<StorageCollection>().ToListAsync());
        Assert.Equal(account.Id,(await fresh.Set<StorageAccount>().SingleAsync()).Id);
    }
}
