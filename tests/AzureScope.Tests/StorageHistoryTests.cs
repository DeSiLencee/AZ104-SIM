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
    [Fact]
    public async Task StorageUpgradeFromDataPreservesLiveAndSnapshotWithoutInventingChanges()
    {
        var account = await DataAccount("upgradeab104");
        var store = new StorageObjects(db, clock, new(100));
        Guid container;
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var c = await store.Create(account,false,"history","Private",0);
            container = c.Id;
            await db.SaveChangesAsync();
            var row = await store.Put(account,c,"log",[1,2],"text/plain",null,false);
            await store.Capture(c,row,"Blob snapshot");
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        await db.GetService<IMigrator>().MigrateAsync("20261227000100_StorageData");
        await using var fresh = Open();
        DatabaseInitializer.Initialize(fresh);
        Assert.Empty(await fresh.Set<StorageChange>().ToListAsync());
        var collection = await fresh.Set<StorageCollection>().SingleAsync();
        Assert.Equal(container,collection.Id);
        Assert.Equal(account.Id,collection.AccountId);
        Assert.Null(collection.RestoreStart);
        var rows = await fresh.Set<StorageEntry>().ToListAsync();
        Assert.Equal(2,rows.Count);
        Assert.Single(rows.Select(e => e.PayloadId).Distinct());
        Assert.Equal(new byte[]{1,2},(await fresh.Set<StoragePayload>().SingleAsync()).Bytes);
        Assert.Equal(0, await fresh.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Fact]
    public async Task StorageHistoryRollsBackWithWriter()
    {
        var account = await DataAccount("changes104");
        var store = new StorageObjects(db, clock, new(4));
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var c = await store.Create(account,false,"journal","Private",0);
            await db.SaveChangesAsync();
            var a = await store.Put(account,c,"a",[10],"",null,false);
            await store.Put(account,c,"a",[11],"",a.Version,true);
            await store.Remove(account,c,a);
            var changes = await db.Set<StorageChange>().OrderBy(e => e.Sequence).ToListAsync();
            Assert.Equal(new[]{"Put","Put","Delete"},changes.Select(x => x.Operation).ToArray());
            Assert.True(changes.Zip(changes.Skip(1)).All(pair => pair.First.Sequence < pair.Second.Sequence));
            await tx.RollbackAsync();
        }
        await using var fresh = Open();
        Assert.Empty(await fresh.Set<StorageChange>().ToListAsync());
        Assert.Empty(await fresh.Set<StoragePayload>().ToListAsync());
    }

    [Fact]
    public async Task StorageReplicationCheckpointsApplyOverwritesDeletesAndPrefixOnlyOnce()
    {
        var source = await DataAccount("historysrc104",new(){Versioning=true,ChangeFeed=true});
        var other = await DataAccount("historydst104",new(){Versioning=true});
        var store = new StorageObjects(db,clock,new(100));
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var a = await store.Create(source,false,"origin","Private",0);
        var b = await store.Create(other,false,"replica","Private",0);
        await db.SaveChangesAsync();
        var first = await store.Put(source,a,"in/a",[1],"",null,false);
        var rule = await policies.Connect(source,a,other,b,"in/",true);
        await db.SaveChangesAsync();
        await store.Put(source,a,"In/a",[3],"",null,false);
        var latest = await store.Put(source,a,"in/a",[2],"",first.Version,true);
        Task<int> Tick() => policies.Deliver(store,rule,source,a,other,b,default);
        Assert.Equal(2,await Tick());
        var copy = await store.Entries(b.Id,b.Id).SingleAsync();
        Assert.Equal(new byte[]{2},await store.Download(copy,default));
        var cursor = rule.Cursor;
        Assert.Equal(0,await Tick());
        Assert.Equal(cursor,rule.Cursor);
        Assert.Equal(2,await db.Set<StorageEntry>().CountAsync(e => e.CollectionId == b.Id));
        await store.Remove(source,a,latest);
        Assert.Equal(1,await Tick());
        Assert.Empty(await store.Entries(b.Id,b.Id).ToListAsync());
        Assert.Equal(2,await db.Set<StorageEntry>().CountAsync(e => e.CollectionId == b.Id && e.ViewId != b.Id));
        await tx.CommitAsync();
        await using var fresh = Open();
        Assert.Equal(rule.Cursor,(await fresh.Set<StorageReplicationRule>().SingleAsync()).Cursor);
    }

    [Fact]
    public async Task StorageSecondaryCheckpointKeepsOldBytesAndRejectsStaleSync()
    {
        var account = await DataAccount("secondary104",new(){Redundancy="GRS",ReadAccess=true});
        var store = new StorageObjects(db,clock,new(20));
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,false,"records","Private",0);
        await db.SaveChangesAsync();
        var blob = await store.Put(account,c,"path",[10],"",null,false);
        await policies.Sync(account,null,store);
        var checkpoint = await db.Set<StorageReplica>().SingleAsync();
        var original = checkpoint.Revision;
        await store.Put(account,c,"path",[11],"",blob.Version,true);
        var item = await db.Set<StorageReplicaItem>().SingleAsync();
        Assert.NotEqual(blob.PayloadId,item.PayloadId);
        await Assert.ThrowsAsync<InvalidDataException>(() => policies.Sync(account,null,store));
        await policies.Sync(account,original,store);
        Assert.NotEqual(original,checkpoint.Revision);
        Assert.Single(await db.Set<StoragePayload>().ToListAsync());
    }

    [Fact]
    public async Task StorageLockedPreviousVersionRejectsRemovalAndShortening()
    {
        var account = await DataAccount("lockab104",new(){Versioning=true,ImmutableVersions=true});
        var store = new StorageObjects(db,clock,new(10));
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,false,"records","Private",0);
        await db.SaveChangesAsync();
        var blob = await store.Put(account,c,"x",[1],"",null,false);
        await store.Put(account,c,"x",[2],"",blob.Version,true);
        var history = await db.Set<StorageEntry>().SingleAsync(e => e.ViewId != c.Id);
        await store.ProtectVersion(account,c,history,false,true,10);
        await db.SaveChangesAsync();
        await store.ProtectVersion(account,c,history,false,true,0,true);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => store.ProtectVersion(account,c,history,false,false,0));
        await Assert.ThrowsAsync<InvalidDataException>(() => store.ProtectVersion(account,c,history,false,true,2));
        await store.ProtectVersion(account,c,history,false,true,15);
        await db.SaveChangesAsync();
        var saved = await db.Set<StorageVersionProtection>().AsNoTracking().SingleAsync();
        Assert.True(saved.Locked);
        Assert.Equal(clock.GetUtcNow().UtcDateTime.AddDays(15),saved.RetainUntil);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StorageDirectoryMoveKeepsSnapshotsAndRejectsCycles(bool lake)
    {
        var account = await DataAccount("dirtree104",new(){ Hns=lake });
        var store = new StorageObjects(db,clock,new(128));
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,!lake,"paths",lake ? "Private" : "Hot",lake ? 0 : 1);
        await db.SaveChangesAsync();
        var rootEntry = await store.Put(account,c,"Root",null,"",null,false);
        await store.Put(account,c,"Root/nested",null,"",null,false);
        await store.Put(account,c,"Root/nested/A",[7],"",null,false);
        if (!lake) await store.Capture(c,null,"Share snapshot");
        await Assert.ThrowsAsync<InvalidDataException>(() => store.MoveTree(account,c,rootEntry,"Root/nested/fail"));
        await store.MoveTree(account,c,rootEntry,"Renamed");
        await db.SaveChangesAsync();
        Assert.Equal(3,await store.Entries(c.Id,c.Id).CountAsync(e => e.Path.StartsWith("Renamed")));
        if (!lake) Assert.Equal(3,await db.Set<StorageEntry>().CountAsync(e => e.ViewId != c.Id && e.Path.StartsWith("Root")));
        else await Assert.ThrowsAsync<InvalidDataException>(() => store.Put(account,c,"renamed/child",[1],"",null,false));
    }

    [Fact]
    public async Task StorageLifecycleDeleteTakesPriorityAndPendingRehydrationIsExcluded()
    {
        var account = await DataAccount("precedence104");
        var store = new StorageObjects(db,clock,new(20));
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,false,"records","Private",0);
        await db.SaveChangesAsync();
        var row = await store.Put(account,c,"a",[1],"",null,false);
        var cool = new StorageLifecycleRule { Name = "cold1", Action = "Cool", AccountId = account.Id, Enabled = true, CreationAge = true };
        var delete = new StorageLifecycleRule { Name = "delete1", Action = "Delete", AccountId = account.Id, Enabled = true };
        db.AddRange(cool,delete);
        await db.SaveChangesAsync();
        Assert.Empty(await (await policies.Winning(account,cool,1)).ToListAsync());
        Assert.Single(await (await policies.Winning(account,delete,1)).ToListAsync());
        row.PendingTier = "Hot";
        row.Tier = "Archive";
        await db.SaveChangesAsync();
        Assert.Empty(await policies.Candidates(account,delete,1).ToListAsync());
    }

    [Fact]
    public async Task StorageRestoreUsesRecordedRevisionAndRejectsStalePreview()
    {
        var account = await DataAccount("restoreab104",new(){Versioning=true,ChangeFeed=true,BlobDays=7,RestoreDays=4});
        var store = new StorageObjects(db,clock,new(16));
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,false,"recover","Private",0);
        await db.SaveChangesAsync();
        var row = await store.Put(account,c,"a",[1],"",null,false);
        var first = await db.Set<StorageChange>().AsNoTracking().SingleAsync();
        clock.Days = 2;
        await store.Put(account,c,"a",[2],"",row.Version,true);
        // Align the disposable SQLite history with this fixture's epoch clock.
        await db.Set<StorageChange>().Where(x => x.Sequence == first.Sequence)
            .ExecuteUpdateAsync(q => q.SetProperty(x => x.Recorded,DateTime.UnixEpoch));
        var time = DateTime.UnixEpoch.AddHours(1);
        await db.Set<StorageChange>().Where(x => x.Sequence > first.Sequence)
            .ExecuteUpdateAsync(q => q.SetProperty(x => x.Recorded,DateTime.UnixEpoch.AddHours(2)));
        var preview = await store.RecoverAt(account,c,"a",time,"alice",null);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => store.RecoverAt(account,c,"a",time,"bob",preview.Id));
        await store.Put(account,c,"a",[3],"",row.Version,true);
        await Assert.ThrowsAsync<InvalidDataException>(() => store.RecoverAt(account,c,"a",time,"alice",preview.Id));
        var fresh = await store.RecoverAt(account,c,"a",time,"alice",null);
        await db.SaveChangesAsync();
        await store.RecoverAt(account,c,"a",time,"alice",fresh.Id);
        await db.SaveChangesAsync();
        Assert.Equal(new byte[]{1},await store.Download(await store.Entries(c.Id,c.Id).SingleAsync(),default));
    }

    [Fact]
    public async Task StorageConversionKeepsOldSettingsUntilValidatedCompletion()
    {
        var account = await DataAccount("zoneab104",new(){Redundancy="GRS",ReadAccess=true});
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        await policies.ConvertZones(account,null,"request");
        await db.SaveChangesAsync();
        var operation = await db.Set<StorageConversion>().SingleAsync();
        Assert.Equal("Pending",operation.State);
        Assert.Equal("GRS",account.Settings.Redundancy);
        await Assert.ThrowsAsync<InvalidDataException>(() => policies.ConvertZones(account,null,"finish"));
        await policies.ConvertZones(account,operation.Revision,"finish");
        Assert.Equal("GZRS",account.Settings.Redundancy);
        Assert.True(account.Settings.ReadAccess);
        Assert.Equal("Completed",operation.State);
        await tx.CommitAsync();
        await using var fresh = Open();
        Assert.Equal("GZRS",(await fresh.Set<StorageAccount>().SingleAsync()).Settings.Redundancy);
    }

    [Fact]
    public async Task StorageContainerHoldAllowsNewContentButRejectsOverwriteAndDelete()
    {
        var account = await DataAccount("policyab104");
        var store = new StorageObjects(db,clock,new(100));
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,false,"evidence","Private",0);
        await db.SaveChangesAsync();
        var first = await store.Put(account,c,"record",[1],"",null,false);
        var stale = c.Version;
        await store.ChangeContainerHold(account,c,stale,"case104");
        await db.SaveChangesAsync();
        await store.Put(account,c,"new",[2],"",null,false);
        await Assert.ThrowsAsync<InvalidDataException>(() => store.ChangeContainerHold(account,c,stale,null));
        await Assert.ThrowsAsync<InvalidDataException>(() => store.Remove(account,c,first));
        await Assert.ThrowsAsync<InvalidDataException>(() => store.Put(account,c,"record",[3],"",first.Version,true));
        await store.ChangeContainerHold(account,c,c.Version,null);
        await db.SaveChangesAsync();
        await store.Remove(account,c,first);
        Assert.Single(await store.Entries(c.Id,c.Id).ToListAsync());
    }

    [Theory]
    [InlineData("NoRootSquash")]
    [InlineData("RootSquash")]
    [InlineData("AllSquash")]
    public void StorageNfsSquashRequiresAFileShareWithNfsProtocol(string mode)
    {
        var share = new StorageCollection { Files=true, Protocol="NFS" };
        Assert.Equal(mode,StorageObjects.SquashMode(share,mode));
        Assert.Throws<InvalidDataException>(() => StorageObjects.SquashMode(share,"unknown"));
        share.Protocol = "SMB";
        Assert.Throws<InvalidDataException>(() => StorageObjects.SquashMode(share,mode));
        share.Files = false;
        share.Protocol = "NFS";
        Assert.Throws<InvalidDataException>(() => StorageObjects.SquashMode(share,mode));
    }

    [Fact]
    public async Task StorageFailedReplicaBatchRollsBackBothCursorAndPartialWrites()
    {
        var origin = await DataAccount("limitfrom104",new(){Versioning=true,ChangeFeed=true});
        var target = await DataAccount("limitto104",new(){Versioning=true});
        var store = new StorageObjects(db,clock,new(3));
        var policies = new StoragePolicies(db,clock);
        await using (var setup = await db.Database.BeginTransactionAsync())
        {
            var from = await store.Create(origin,false,"source","Private",0);
            var to = await store.Create(target,false,"destination","Private",0);
            await db.SaveChangesAsync();
            await policies.Connect(origin,from,target,to,"");
            await db.SaveChangesAsync();
            await store.Put(origin,from,"one",[1],"",null,false);
            await store.Put(origin,from,"two",[2],"",null,false);
            await setup.CommitAsync();
        }
        await using (var batch = await db.Database.BeginTransactionAsync())
        {
            var rule = await db.Set<StorageReplicationRule>().SingleAsync();
            var from = await db.Set<StorageCollection>().SingleAsync(c => c.Id == rule.SourceId);
            var to = await db.Set<StorageCollection>().SingleAsync(c => c.Id == rule.DestinationId);
            await Assert.ThrowsAsync<InvalidDataException>(() => policies.Deliver(store,rule,origin,from,target,to,default));
            await batch.RollbackAsync();
        }
        await using var fresh = Open();
        var saved = await fresh.Set<StorageReplicationRule>().SingleAsync();
        Assert.Equal(0L,saved.Cursor);
        Assert.Empty(await fresh.Set<StorageEntry>().Where(x => x.CollectionId == saved.DestinationId).ToListAsync());
        Assert.Empty(await fresh.Set<StorageChange>().Where(x => x.CollectionId == saved.DestinationId).ToListAsync());
        Assert.Equal(2,await fresh.Set<StoragePayload>().CountAsync());
    }
}
