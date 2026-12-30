using AzureScope.Core.Compute;
using AzureScope.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    [Fact]
    public async Task StorageUpgradeIntervalStartPreservesUnknownHistory()
    {
        await PrepareHistoricalDatabase("20261231000100_StorageCopies");
        var account = await DataAccount("upgradeinterval104");
        await using (var writer = await db.Database.BeginTransactionAsync())
        {
            var objects = new StorageObjects(db,clock,new(20));
            var c = await objects.Create(account,false,"journal","Private",0);
            await db.SaveChangesAsync();
            await objects.Put(account,c,"first",[1],"",null,false);
            await writer.CommitAsync();
        }
        var before = await db.Set<StorageChange>().MaxAsync(j => j.Sequence);
        await SeedHistoricalDatabase();
        await using var fresh = Open();
        DatabaseInitializer.Initialize(fresh);
        var policies = new StoragePolicies(fresh,clock);
        var prior = await policies.Availability(account.Id,0,before);
        Assert.Equal("Before recording",prior.State);
        Assert.Equal(before,prior.Start);
        Assert.Equal("Complete with no events",(await policies.Availability(account.Id,before,before)).State);
        Assert.Equal(before,await fresh.Set<StorageChange>().MaxAsync(j => j.Sequence));
        Assert.Equal(1L,await fresh.Set<StoragePayload>().SumAsync(p => p.Length));
    }

    [Fact]
    public async Task StorageIntervalRetentionMissingAndAdjacentBoundariesSurviveRestart()
    {
        var account = await DataAccount("intervals104",new(){ChangeFeed=true,ChangeFeedDays=1});
        var sibling = await DataAccount("siblinginterval104");
        var policies = new StoragePolicies(db,clock);
        var objects = new StorageObjects(db,clock,new(100));
        long first, second, third;
        await using (var writer = await db.Database.BeginTransactionAsync())
        {
            var c = await objects.Create(account,false,"events","Private",0);
            await db.SaveChangesAsync();
            var entry = await objects.Put(account,c,"item",[1],"",null,false);
            first = await db.Set<StorageChange>().MaxAsync(e => e.Sequence);
            await objects.Put(account,c,"item",[2],"",entry.Version,true);
            second = await db.Set<StorageChange>().MaxAsync(e => e.Sequence);
            await objects.Put(account,c,"item",[3],"",entry.Version,true);
            third = await db.Set<StorageChange>().MaxAsync(e => e.Sequence);
            await db.Set<StorageChange>().Where(j => j.CollectionId == c.Id && j.Sequence == second).ExecuteDeleteAsync();
            await db.Set<StorageChange>().Where(j => j.CollectionId == c.Id).ExecuteUpdateAsync(s => s.SetProperty(j => j.Recorded,DateTime.UnixEpoch));
            clock.Days = 4;
            var preview = await policies.Evaluate(account,objects);
            Assert.Equal(1,preview.Removable);
            await policies.Evaluate(account,objects,preview.Boundary,preview.At.Ticks,preview.Eligible,preview.Review);
            await writer.CommitAsync();
        }
        await using var reopened = Open();
        var history = new StoragePolicies(reopened,clock);
        Assert.Equal("Removed by retention",(await history.Availability(account.Id,first-1,first)).State);
        Assert.Equal("Missing required evidence",(await history.Availability(account.Id,first,second)).State);
        Assert.Equal("Complete",(await history.Availability(account.Id,second,third)).State);
        Assert.Equal("Partially available",(await history.Availability(account.Id,0,third)).State);
        var isolated = await history.Availability(sibling.Id,0);
        Assert.Equal("Complete with no events",isolated.State);
        Assert.Equal(0,isolated.Retired + isolated.Missing);
        Assert.Equal(1L,await reopened.Set<StoragePayload>().SumAsync(p => p.Length));
        Assert.Equal(0,await reopened.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Fact]
    public async Task StorageIntervalRetentionRechecksDependenciesAndRollsBackCleanup()
    {
        var account = await DataAccount("intervalguard104",new(){ChangeFeed=true,ChangeFeedDays=1});
        var policies = new StoragePolicies(db,clock);
        var objects = new StorageObjects(db,clock,new(100));
        long end;
        await using (var writer = await db.Database.BeginTransactionAsync())
        {
            var c = await objects.Create(account,false,"events","Private",0);
            await db.SaveChangesAsync();
            var first = await objects.Put(account,c,"item",[1],"",null,false);
            await objects.Put(account,c,"item",[2],"",first.Version,true);
            await db.Set<StorageChange>().Where(j => j.CollectionId == c.Id).ExecuteUpdateAsync(s => s.SetProperty(j => j.Recorded,DateTime.UnixEpoch));
            clock.Days = 4;
            var before = await policies.Evaluate(account,objects);
            end = before.Boundary;
            await objects.ChangeContainerHold(account,c,c.Version,"retain");
            await db.SaveChangesAsync();
            Assert.Equal(2,(await policies.Availability(account.Id,0)).Protected);
            await Assert.ThrowsAsync<InvalidDataException>(() => policies.Evaluate(account,objects,end,before.At.Ticks,before.Eligible,before.Review));
            await objects.ChangeContainerHold(account,c,c.Version,null);
            await db.SaveChangesAsync();
            var retry = await policies.Evaluate(account,objects);
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TEMP TRIGGER StopExpiry BEFORE UPDATE OF Feed ON StorageChanges
                WHEN NEW.Feed=0 BEGIN SELECT RAISE(ABORT,'expiry interruption'); END
                """);
            await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                policies.Evaluate(account,objects,end,retry.At.Ticks,retry.Eligible,retry.Review));
            await writer.CommitAsync();
        }
        await using var reopened = Open();
        var interval = await new StoragePolicies(reopened,clock).Availability(account.Id,0,end);
        Assert.Equal("Complete",interval.State);
        Assert.Equal(0,interval.Retired);
        Assert.Equal(2,await reopened.Set<StorageChange>().CountAsync(j => j.Feed));
        Assert.Equal(2L,await reopened.Set<StoragePayload>().SumAsync(p => p.Length));
    }

    [Fact]
    public async Task StorageIntervalPendingRecoveryPreservesEvidenceAndFeed()
    {
        var account = await DataAccount("recoverinterval104",new(){ChangeFeed=true,ChangeFeedDays=1});
        var policies = new StoragePolicies(db,clock);
        var objects = new StorageObjects(db,clock,new(100));
        await using var writer = await db.Database.BeginTransactionAsync();
        var c = await objects.Create(account,false,"journal","Private",0);
        await db.SaveChangesAsync();
        var first = await objects.Put(account,c,"item",[1],"",null,false);
        await policies.Sync(account,null,objects);
        var replica = await db.Set<StorageReplica>().SingleAsync(r => r.AccountId == account.Id);
        await objects.Put(account,c,"item",[2],"",first.Version,true);
        await db.Set<StorageChange>().Where(j => j.CollectionId == c.Id).ExecuteUpdateAsync(s => s.SetProperty(j => j.Recorded,DateTime.UnixEpoch));
        clock.Days = 4;
        var before = await policies.Evaluate(account,objects);
        await policies.Failover(account,replica.Revision,null,"unplanned",objects);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            policies.Evaluate(account,objects,before.Boundary,before.At.Ticks,before.Eligible,before.Review));
        var active = await policies.Evaluate(account,objects);
        Assert.Equal(2,active.EvidenceProtected);
        Assert.Equal(0,active.Removable);
        Assert.Equal(0L,active.ReclaimableBytes);
        Assert.True(active.PendingPromotion);
        await Assert.ThrowsAsync<InvalidDataException>(() => policies.Evaluate(account,objects,active.Boundary,active.At.Ticks,active.Eligible,active.Review));
        await writer.CommitAsync();
        await using var fresh = Open();
        Assert.Equal(2,await fresh.Set<StorageChange>().CountAsync(j => j.CollectionId == c.Id));
        Assert.Equal(2,await fresh.Set<StorageChange>().CountAsync(j => j.CollectionId == c.Id && j.Feed));
        Assert.Equal(2L,await fresh.Set<StoragePayload>().SumAsync(p => p.Length));
        Assert.Equal("Pending",await fresh.Set<StoragePromotion>().Where(x => x.AccountId == account.Id).Select(x => x.State).SingleAsync());
    }

    [Fact]
    public async Task StorageIntervalRuleCheckpointExcludesUndeliveredEvidence()
    {
        var source = await DataAccount("eventsource104",new(){Versioning=true,ChangeFeed=true,ChangeFeedDays=1});
        var destination = await DataAccount("eventdest104",new(){Versioning=true});
        var policies = new StoragePolicies(db,clock);
        var objects = new StorageObjects(db,clock,new(100));
        await using var writer = await db.Database.BeginTransactionAsync();
        var from = await objects.Create(source,false,"origin","Private",0);
        var to = await objects.Create(destination,false,"target","Private",0);
        await db.SaveChangesAsync();
        var rule = await policies.Connect(source,from,destination,to,"log");
        await db.SaveChangesAsync();
        await objects.Put(source,from,"log-one",[1],"",null,false);
        await objects.Put(source,from,"other",[2],"",null,false);
        await db.Set<StorageChange>().Where(j => j.CollectionId == from.Id).ExecuteUpdateAsync(s => s.SetProperty(j => j.Recorded,DateTime.UnixEpoch));
        clock.Days = 4;
        var preview = await policies.Evaluate(source,objects);
        Assert.Equal(1,preview.Eligible);
        Assert.Equal(1,preview.Delivery);
        await policies.Evaluate(source,objects,preview.Boundary,preview.At.Ticks,preview.Eligible,preview.Review);
        await writer.CommitAsync();
        await using var fresh = Open();
        Assert.Equal("log-one",await fresh.Set<StorageChange>().Where(j => j.CollectionId == from.Id && j.Feed).Select(j => j.Path).SingleAsync());
        Assert.Equal(rule.Cursor,await fresh.Set<StorageReplicationRule>().Where(r => r.Id == rule.Id).Select(r => r.Cursor).SingleAsync());
        Assert.Equal(1,(await new StoragePolicies(fresh,clock).Availability(source.Id,rule.Cursor)).Protected);
    }

    [Fact]
    public async Task StorageIntervalSafeguardRetainsOfflineBytesThroughCleanupAndCopy()
    {
        var account = await DataAccount("intervalvault104",new(){ChangeFeed=true,ChangeFeedDays=1});
        var objects = new StorageObjects(db,clock,new(2));
        var policies = new StoragePolicies(db,clock);
        await using var writer = await db.Database.BeginTransactionAsync();
        var c = await objects.Create(account,false,"journal","Private",0);
        await db.SaveChangesAsync();
        var first = await objects.Put(account,c,"item",[1],"",null,false);
        await policies.Sync(account,null,objects);
        var replica = await db.Set<StorageReplica>().SingleAsync(r => r.AccountId == account.Id);
        var displaced = await objects.Put(account,c,"item",[2],"",first.Version,true);
        var payload = Assert.IsType<Guid>(displaced.PayloadId);
        var sequence = await db.Set<StorageChange>().Where(j => j.CollectionId == c.Id && j.PayloadId == payload)
            .Select(j => j.Sequence).SingleAsync();
        Assert.True(sequence > replica.Cursor);
        await policies.Failover(account,replica.Revision,null,"unplanned",objects);
        await db.SaveChangesAsync();
        var promotion = await db.Set<StoragePromotion>().SingleAsync(r => r.AccountId == account.Id);
        var operation = promotion.Revision;
        await policies.Failover(account,replica.Revision,operation,"complete",objects);
        db.ChangeTracker.Clear();
        account = await db.Set<StorageAccount>().SingleAsync(a => a.Id == account.Id);
        await db.Set<StorageChange>().Where(j => j.CollectionId == c.Id).ExecuteUpdateAsync(s => s.SetProperty(j => j.Recorded,DateTime.UnixEpoch));
        clock.Days = 4;
        var preview = await policies.Evaluate(account,objects);
        // Displaced writes are hidden from the promoted feed. Their image pins are independent.
        var image = await db.Set<StorageImage>().AsNoTracking().SingleAsync(i => i.AccountId == account.Id && i.Safeguard);
        Assert.True(StoragePolicies.ValidImage(image));
        var evidence = System.Text.Json.JsonSerializer.Deserialize<StoragePolicies.ImageData>(image.Manifest)!;
        var source = Assert.Single(evidence.Entries,e => e.CollectionId == c.Id && e.Id == displaced.Id);
        Assert.Equal(payload,source.PayloadId);
        Assert.Equal(displaced.Version,source.Version);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(new byte[]{2})),evidence.Checksums![payload]);
        Assert.True(await db.Set<StoragePin>().AnyAsync(p => p.ImageId == image.Id && p.CollectionId == c.Id && p.PayloadId == payload));
        var journal = db.Set<StorageChange>().AsNoTracking().Where(j => j.CollectionId == c.Id);
        Assert.True(await journal.AnyAsync(j => j.Sequence == sequence && j.PayloadId == payload && !j.Feed && j.Operation == "Properties"));
        Assert.True(preview.Eligible > 0);
        Assert.Equal(0L,preview.ReclaimableBytes);
        await policies.Evaluate(account,objects,preview.Boundary,preview.At.Ticks,preview.Eligible,preview.Review);
        var offline = Assert.Single(await policies.Safeguards(account.Id),e => e.Path == "item");
        var coverage = await policies.Availability(account.Id,sequence-1,sequence);
        Assert.Equal("Complete",coverage.State);
        Assert.Equal(1,coverage.Recorded);
        Assert.Equal(image.Id,offline.Image);
        Assert.Equal(source.Id,offline.Entry);
        Assert.False(await journal.AnyAsync(j => j.Feed));
        var target = new StoragePolicies.TreeDestination(c.Id,Leaf:"offline-copy");
        var review = await policies.PreviewPayload(account,offline.Image,offline.Entry,"",objects,"operator",1,"session",target);
        Assert.Equal(operation,review.Operation);
        Assert.Equal(0L,review.PhysicalBytes);
        var copied = await policies.CopyProtected(account,offline.Image,offline.Entry,"",objects,"operator",1,review.Token,"session",target);
        Assert.Equal("Copied",copied.Result);
        await writer.CommitAsync();
        await using var fresh = Open();
        var stored = new StorageObjects(fresh,clock,new(2));
        var recovered = await stored.Entries(c.Id,c.Id).SingleAsync(e => e.Path == "offline-copy");
        Assert.Equal(payload,recovered.PayloadId);
        Assert.Equal(new byte[]{2},await stored.Download(recovered,default));
        Assert.Equal(2L,await stored.Entries(c.Id,c.Id).SumAsync(e => e.Length));
        var retained = await fresh.Set<StorageImage>().SingleAsync(i => i.Id == image.Id && i.AccountId == account.Id && i.Safeguard);
        Assert.Equal(image.Manifest,retained.Manifest);
        Assert.Equal(image.Digest,retained.Digest);
        var history = await fresh.Set<StorageRecoveryEvent>().SingleAsync(e => e.AccountId == account.Id && e.Id == copied.Id);
        Assert.Equal("Copied",history.Result);
        Assert.Equal("operator",history.Caller);
        Assert.Equal(operation,history.Correlation);
        Assert.True(await fresh.Set<StorageRecoveryEvent>().AnyAsync(e => e.AccountId == account.Id &&
            e.ImageId == image.Id && e.Correlation == operation && e.Action == "unplanned" && e.Result == "Completed"));
        Assert.Equal(image.Id,history.ImageId);
        Assert.Equal(c.Id,history.SourceGeneration);
        Assert.Equal(c.Id,history.CopyTarget);
        Assert.Equal(source.Id,history.EntryId);
        Assert.Equal(0,await fresh.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
        Assert.Equal(2L,await fresh.Set<StoragePayload>().SumAsync(p => p.Length));
        Assert.True(await fresh.Set<StoragePin>().AnyAsync(p => p.ImageId == offline.Image && p.PayloadId == recovered.PayloadId));
    }

    [Fact]
    public async Task StorageIntervalImmutableVersionRemainsPinnedAfterCleanup()
    {
        var account = await DataAccount("intervalhold104",new(){Versioning=true,ImmutableVersions=true,ChangeFeed=true,ChangeFeedDays=1});
        var objects = new StorageObjects(db,clock,new(100));
        var policies = new StoragePolicies(db,clock);
        await using var writer = await db.Database.BeginTransactionAsync();
        var c = await objects.Create(account,false,"journal","Private",0);
        await db.SaveChangesAsync();
        var blob = await objects.Put(account,c,"item",[1],"",null,false);
        await objects.Put(account,c,"item",[2],"",blob.Version,true);
        var version = await db.Set<StorageEntry>().SingleAsync(e => e.CollectionId == c.Id && e.ViewId != c.Id);
        await objects.ProtectVersion(account,c,version,false,true,30);
        await db.SaveChangesAsync();
        await db.Set<StorageChange>().Where(j => j.CollectionId == c.Id).ExecuteUpdateAsync(s => s.SetProperty(j => j.Recorded,DateTime.UnixEpoch));
        clock.Days = 4;
        var preview = await policies.Evaluate(account,objects);
        Assert.True(preview.EvidenceProtected >= 2);
        Assert.Equal(0,preview.Removable);
        await policies.Evaluate(account,objects,preview.Boundary,preview.At.Ticks,preview.Eligible,preview.Review);
        await writer.CommitAsync();
        await using var fresh = Open();
        Assert.True(await fresh.Set<StorageVersionProtection>().AnyAsync(p => p.EntryId == version.Id));
        Assert.Equal(new byte[]{1},await new StorageObjects(fresh,clock,new(100)).Download(
            await fresh.Set<StorageEntry>().SingleAsync(e => e.Id == version.Id),default));
    }

    [Fact]
    public async Task StorageIntervalNonemptySequenceRangeCanContainOnlySiblingEvents()
    {
        var account = await DataAccount("quietinterval104");
        var sibling = await DataAccount("busyinterval104");
        var policies = new StoragePolicies(db,clock);
        var objects = new StorageObjects(db,clock,new(100));
        await using var tx = await db.Database.BeginTransactionAsync();
        var left = await objects.Create(account,false,"source","Private",0);
        var right = await objects.Create(sibling,false,"source","Private",0);
        await db.SaveChangesAsync();
        await objects.Put(account,left,"first",[1],"",null,false);
        var start = (await policies.Availability(account.Id,0)).Boundary;
        await objects.Put(sibling,right,"sibling",[2],"",null,false);
        var end = (await policies.Availability(sibling.Id,0)).Boundary;
        await objects.Put(account,left,"next",[3],"",null,false);
        var quiet = await policies.Availability(account.Id,start,end);
        Assert.True(end > start);
        Assert.Equal("Complete with no events",quiet.State);
        Assert.Equal(0,quiet.Recorded);
        Assert.Equal(1,(await policies.Availability(sibling.Id,start,end)).Recorded);
        Assert.Equal(1,(await policies.Availability(account.Id,end)).Recorded);
        await tx.CommitAsync();
    }
}
