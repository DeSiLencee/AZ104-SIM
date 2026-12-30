using AzureScope.Core.Compute;
using AzureScope.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    [Fact]
    public async Task StorageA2RetentionCompetingWriterReplacesSnapshotWithIdenticalBytes()
    {
        var account = await DataAccount("a2snapshot104",new(){ChangeFeed=true,ChangeFeedDays=1});
        var objects = new StorageObjects(db,clock,new(10));
        var policies = new StoragePolicies(db,clock);
        StorageCollection collection;
        StoragePolicies.Evaluation preview;
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            collection = await objects.Create(account,false,"source","Private",0);
            await db.SaveChangesAsync();
            var blob = await objects.Put(account,collection,"same",[3],"",null,false);
            await objects.Capture(collection,blob,"Blob snapshot");
            await db.SaveChangesAsync();
            await db.Set<StorageChange>().Where(j => j.CollectionId == collection.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(j => j.Recorded,DateTime.UnixEpoch));
            clock.Days = 3;
            preview = await policies.Evaluate(account,objects);
            await tx.CommitAsync();
        }
        await using (var other = Open())
        {
            await using var writer = await other.Database.BeginTransactionAsync();
            // A version update would advance StorageHistoryUPDATE and mask an identity-only swap.
            var replacement = Guid.NewGuid();
            Assert.Equal(1,await other.Set<StorageEntry>().Where(e => e.CollectionId == collection.Id && e.ViewId != collection.Id)
                .ExecuteUpdateAsync(update => update.SetProperty(e => e.Id,replacement)));
            await writer.CommitAsync();
        }
        await using var retry = await db.Database.BeginTransactionAsync();
        var updated = await policies.Evaluate(account,objects);
        Assert.Equal(preview.Boundary,updated.Boundary);
        Assert.Equal(preview.Eligible,updated.Eligible);
        Assert.Equal(preview.Historical,updated.Historical);
        Assert.NotEqual(preview.Review,updated.Review);
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            policies.Evaluate(account,objects,preview.Boundary,preview.At.Ticks,preview.Eligible,preview.Review));
        await retry.CommitAsync();
        await using var reopened = Open();
        Assert.Equal(2L,await reopened.Set<StorageEntry>().Where(e => e.CollectionId == collection.Id).SumAsync(e => e.Length));
        Assert.Equal(1L,await reopened.Set<StoragePayload>().Where(p => p.CollectionId == collection.Id).SumAsync(p => p.Length));
    }

    private sealed class ProtectionClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task StorageA2RetentionExpirationKeepsHeldVersion()
    {
        var account = await DataAccount("a2expired104",new(){Versioning=true,ImmutableVersions=true,ChangeFeed=true,ChangeFeedDays=1});
        var time = new ProtectionClock();
        var store = new StorageObjects(db,time,new(100));
        var policies = new StoragePolicies(db,time);
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,false,"history","Private",0);
        await db.SaveChangesAsync();
        var row = await store.Put(account,c,"item",[1],"",null,false);
        await store.Put(account,c,"item",[2],"",row.Version,true);
        var version = await db.Set<StorageEntry>().SingleAsync(e => e.CollectionId == c.Id && e.ViewId != c.Id);
        await store.ProtectVersion(account,c,version,false,true,3);
        await db.SaveChangesAsync();
        await db.Set<StorageChange>().Where(j => j.CollectionId == c.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(j => j.Recorded,DateTime.UnixEpoch));
        var expiry = DateTimeOffset.UnixEpoch.AddDays(3);
        time.Now = expiry.AddTicks(-1);
        var before = await policies.Evaluate(account,store);
        Assert.True(before.PolicyEvidence > 0);
        Assert.True(before.Eligible > 0);
        time.Now = expiry;
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            policies.Evaluate(account,store,before.Boundary,before.At.Ticks,before.Eligible,before.Review));
        Assert.Equal(0,(await policies.Evaluate(account,store)).PolicyEvidence);
        time.Now = expiry.AddTicks(1);
        Assert.Equal(0,(await policies.Evaluate(account,store)).PolicyEvidence);
        await store.ProtectVersion(account,c,version,true,true,0);
        await db.SaveChangesAsync();
        time.Now = expiry.AddDays(1);
        Assert.True((await policies.Evaluate(account,store)).PolicyEvidence > 0);
        Assert.Equal(new byte[]{1},await store.Download(version,default));
        await tx.CommitAsync();
    }

    [Fact]
    public async Task StorageA2RetentionDeliveryRequiresExactSuccessfulRevision()
    {
        var account = await DataAccount("a2source104",new(){Versioning=true,ChangeFeed=true});
        var destination = await DataAccount("a2target104",new(){Versioning=true});
        var store = new StorageObjects(db,clock,new(100));
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var from = await store.Create(account,false,"source","Private",0);
        var to = await store.Create(destination,false,"source","Private",0);
        await db.SaveChangesAsync();
        var rule = await policies.Connect(account,from,destination,to,"");
        await db.SaveChangesAsync();
        var row = await store.Put(account,from,"same",[1],"",null,false);
        var sequence = await db.Set<StorageChange>().Where(j => j.CollectionId == from.Id).MaxAsync(j => j.Sequence);
        var failure = new StorageAttempt { RuleId=rule.Id, ObjectId=row.ObjectId, SourceVersion=row.Version,
            Sequence=sequence, Recorded=clock.GetUtcNow().UtcDateTime, Result="Conflict" };
        db.Add(failure);
        await db.SaveChangesAsync();
        Assert.Equal(1,(await policies.Evaluate(account,store)).DeliveryEvidence);
        Assert.Equal(1,await policies.Deliver(store,rule,account,from,destination,to,default));
        Assert.Equal(0,(await policies.Evaluate(account,store)).DeliveryEvidence);
        await tx.CommitAsync();
        await using var reopened = Open();
        Assert.Equal(2,await reopened.Set<StorageAttempt>().CountAsync(a => a.RuleId == rule.Id && a.Sequence == sequence));
    }

    [Theory]
    [InlineData("success")]
    [InlineData("directory")]
    [InlineData("payload")]
    [InlineData("history")]
    [InlineData("competing")]
    public async Task StorageA2HnsCompetingWriterAndAtomicTree(string stage)
    {
        var account = await DataAccount("a2lake104",new(){Hns=true});
        var store = new StorageObjects(db,clock,new(20));
        var policies = new StoragePolicies(db,clock);
        Guid image,root,target;
        StoragePolicies.TreeReview review;
        StoragePolicies.TreeDestination choice;
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var c = await store.Create(account,false,"lake","Private",0);
            target = c.Id;
            await db.SaveChangesAsync();
            await store.Put(account,c,"Parent",null,"",null,false);
            await policies.Sync(account,null,store);
            var replica = await db.Set<StorageReplica>().SingleAsync(r => r.AccountId == account.Id);
            root = (await store.Put(account,c,"Root",null,"",null,false)).Id;
            await store.Put(account,c,"Root/empty",null,"",null,false);
            await store.Put(account,c,"Root/sub",null,"",null,false);
            await store.Put(account,c,"Root/sub/A",[1],"",null,false);
            await store.Put(account,c,"Root/sub/a",[2],"",null,false);
            await policies.Failover(account,replica.Revision,null,"unplanned",store);
            await db.SaveChangesAsync();
            var op = await db.Set<StoragePromotion>().SingleAsync(r => r.AccountId == account.Id);
            await policies.Failover(account,replica.Revision,op.Revision,"complete",store);
            db.ChangeTracker.Clear();
            account = await db.Set<StorageAccount>().SingleAsync(a => a.Id == account.Id);
            image = Assert.Single(await policies.Safeguards(account.Id),e => e.Entry == root).Image;
            choice = new(target,Parent:"Parent",Leaf:"Recovered");
            review = await policies.PreviewTree(account,image,root,"",store,"operator",choice,"session");
            Assert.Equal(3,review.Directories);
            Assert.Equal(2,review.Files);
            Assert.Equal(0L,review.PhysicalBytes);
            await Assert.ThrowsAsync<InvalidDataException>(() => policies.PreviewTree(account,image,root,"",store,"operator",
                choice with {Parent="parent"},"session"));
            await tx.CommitAsync();
        }
        if (stage == "competing")
        {
            await using var other = Open();
            await using var tx = await other.Database.BeginTransactionAsync();
            var owner = await other.Set<StorageAccount>().SingleAsync(a => a.Id == account.Id);
            var destination = await other.Set<StorageCollection>().SingleAsync(c => c.Id == target && c.AccountId == owner.Id);
            await new StorageObjects(other,clock,new(20)).Put(owner,destination,"Parent/Recovered",null,"",null,false);
            await tx.CommitAsync();
        }
        await using var writer = await db.Database.BeginTransactionAsync();
        if (stage is "directory" or "payload")
        {
            var path = stage == "directory" ? "Parent/Recovered/sub" : "Parent/Recovered/sub/a";
            await db.Database.ExecuteSqlRawAsync("CREATE TEMP TABLE StopAt(Path TEXT)");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO StopAt VALUES ({path})");
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TEMP TRIGGER StopTree AFTER INSERT ON StorageEntries WHEN NEW.Path=(SELECT Path FROM StopAt)
                BEGIN SELECT RAISE(ABORT,'nested interruption'); END
                """);
        }
        if (stage == "history")
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TEMP TRIGGER StopAudit BEFORE INSERT ON StorageRecoveryEvents WHEN NEW.Result='Copied'
                BEGIN SELECT RAISE(ABORT,'history interruption'); END
                """);
        var result = await policies.CopyTree(account,image,root,"",store,"operator",review.Token,choice,"session");
        Assert.StartsWith(stage == "success" ? "Copied" : stage == "competing" ? "Rejected" : "Failed",result.Result);
        await writer.CommitAsync();
        await using var reopened = Open();
        var live = new StorageObjects(reopened,clock,new(20));
        var entries = await live.Entries(target,target).ToListAsync();
        Assert.Equal(stage == "success" ? 6 : stage == "competing" ? 2 : 1,entries.Count);
        Assert.Equal(2L,await reopened.Set<StoragePayload>().Where(p => p.CollectionId == target).SumAsync(p => p.Length));
        Assert.Equal(2,await reopened.Set<StoragePin>().CountAsync(p => p.ImageId == image && p.CollectionId == target));
        Assert.Equal(result.Result,await reopened.Set<StorageRecoveryEvent>().Where(e => e.AccountId == account.Id && e.Id == result.Id).Select(e => e.Result).SingleAsync());
        if (stage == "success")
        {
            Assert.Contains(entries,e => e.Path == "Parent/Recovered/empty" && e.PayloadId == null);
            Assert.Equal(new byte[]{1},await live.Download(Assert.Single(entries,e => e.Path == "Parent/Recovered/sub/A"),default));
            Assert.Equal(new byte[]{2},await live.Download(Assert.Single(entries,e => e.Path == "Parent/Recovered/sub/a"),default));
        }
    }

    [Fact]
    public async Task StorageA2LegacyMissingPhysicalPayloadRejectsRecovery()
    {
        var source = await CreateDirectorySafeguard();
        await using var context = Open();
        var policies = new StoragePolicies(context,clock);
        var store = new StorageObjects(context,clock,new(20));
        await using var tx = await context.Database.BeginTransactionAsync();
        var account = await context.Set<StorageAccount>().SingleAsync(a => a.Id == source.Account);
        var review = await policies.PreviewTree(account,source.Image,source.Root,"backup",store,"operator");
        await tx.CreateSavepointAsync("Damage");
        await context.Database.ExecuteSqlRawAsync("PRAGMA defer_foreign_keys=ON");
        Assert.Equal(1,await context.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM StorageVault WHERE CollectionId={review.SourceGeneration}"));
        var error = await Assert.ThrowsAsync<InvalidDataException>(() =>
            policies.PreviewTree(account,source.Image,source.Root,"backup",store,"operator"));
        Assert.Contains("physical payload",error.Message);
        await tx.RollbackToSavepointAsync("Damage");
        await tx.CommitAsync();
        await using var fresh = Open();
        Assert.False(await fresh.Set<StorageCollection>().AnyAsync(c => c.AccountId == source.Account && c.Name == "backup"));
        Assert.Equal(0,await fresh.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Theory]
    [InlineData("metadata")]
    [InlineData("path")]
    [InlineData("generation")]
    public async Task StorageA2LegacyMalformedEvidenceKeepsOriginalPins(string damage)
    {
        var source = await CreateDirectorySafeguard(true);
        await using var context = Open();
        var policies = new StoragePolicies(context,clock);
        await using var transaction = await context.Database.BeginTransactionAsync();
        var image = await context.Set<StorageImage>().SingleAsync(i => i.AccountId == source.Account && i.Id == source.Image);
        var data = System.Text.Json.JsonSerializer.Deserialize<StoragePolicies.ImageData>(image.Manifest)!;
        var broken = Assert.Single(data.Entries,e => e.Path == "tree/item");
        if (damage == "metadata") broken.Metadata = "invalid";
        if (damage == "path") broken.Path = "../escape";
        if (damage == "generation") broken.CollectionId = Guid.NewGuid();
        image.Manifest = System.Text.Json.JsonSerializer.Serialize(data);
        image.Digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(image.Manifest)));
        await context.SaveChangesAsync();
        var reasons = new List<string>();
        var rows = await policies.Safeguards(source.Account,reasons);
        Assert.NotEmpty(reasons);
        Assert.DoesNotContain(rows,e => e.Entry == broken.Id);
        if (damage != "generation") Assert.Contains(rows,e => e.Path == "sibling");
        var account = await context.Set<StorageAccount>().SingleAsync(a => a.Id == source.Account);
        await Assert.ThrowsAsync<InvalidDataException>(() => policies.PreviewTree(account,image.Id,source.Root,"backup",
            new StorageObjects(context,clock,new(100)),"operator"));
        await transaction.CommitAsync();
        await using var reopened = Open();
        Assert.Equal(2,await reopened.Database.SqlQuery<int>($"SELECT COUNT(*) AS Value FROM StorageVaultPins WHERE ImageId={source.Image}").SingleAsync());
    }

    [Fact]
    public async Task StorageA2RegionalMissingPhysicalBytesPreservesCheckpoint()
    {
        var account = await DataAccount("a2regional104");
        var store = new StorageObjects(db,clock,new(100));
        var worker = new StoragePolicies(db,clock);
        await using var writer = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,false,"source","Private",0);
        await db.SaveChangesAsync();
        await store.Put(account,c,"item",[7],"",null,false);
        await worker.Sync(account,null,store);
        var previous = await db.Set<StorageReplica>().AsNoTracking().SingleAsync(r => r.AccountId == account.Id);
        var image = await db.Set<StorageImage>().AsNoTracking().SingleAsync(i => i.AccountId == account.Id && !i.Safeguard);
        await db.Set<StorageCollection>().Where(x => x.AccountId == account.Id && x.Id == c.Id).ExecuteDeleteAsync();
        db.ChangeTracker.Clear();
        account = await db.Set<StorageAccount>().SingleAsync(a => a.Id == account.Id);
        await writer.CreateSavepointAsync("Fault");
        await db.Database.ExecuteSqlRawAsync("PRAGMA defer_foreign_keys=ON");
        Assert.Equal(1,await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM StorageVault WHERE CollectionId={c.Id}"));
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => worker.Sync(account,previous.Revision,store));
        Assert.Contains("physical payload",error.Message);
        Assert.True(await db.Set<StorageImage>().AnyAsync(i => i.Id == image.Id && i.AccountId == account.Id));
        await writer.RollbackToSavepointAsync("Fault");
        await writer.CommitAsync();
        await using var reopened = Open();
        var saved = await reopened.Set<StorageReplica>().SingleAsync(r => r.AccountId == account.Id);
        Assert.Equal(previous.Revision,saved.Revision);
        Assert.Equal(previous.Synced,saved.Synced);
        Assert.Equal(previous.Cursor,saved.Cursor);
        Assert.Equal(0,await reopened.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Fact]
    public async Task StorageA2RegionalCompetingWriterTransfersPayloadReferenceBeforeRetry()
    {
        var account = await DataAccount("a2compete104");
        var store = new StorageObjects(db,clock,new(2));
        var regional = new StoragePolicies(db,clock);
        Guid generation,checkpoint,original;
        await using (var initial = await db.Database.BeginTransactionAsync())
        {
            var c = await store.Create(account,false,"source","Private",0);
            generation = c.Id;
            await db.SaveChangesAsync();
            original = (await store.Put(account,c,"item",[1],"",null,false)).PayloadId!.Value;
            await regional.Sync(account,null,store);
            checkpoint = await db.Set<StorageReplica>().Where(r => r.AccountId == account.Id).Select(r => r.Revision).SingleAsync();
            await initial.CommitAsync();
        }
        await using (var other = Open())
        {
            await using var writer = await other.Database.BeginTransactionAsync();
            var owner = await other.Set<StorageAccount>().SingleAsync(a => a.Id == account.Id);
            var collection = await other.Set<StorageCollection>().SingleAsync(c => c.Id == generation);
            var competing = new StorageObjects(other,clock,new(2));
            var current = await competing.Entries(generation,generation).SingleAsync();
            await competing.Put(owner,collection,"item",[2],"",current.Version,true);
            Assert.Equal(2L,await other.Set<StoragePayload>().Where(p => p.CollectionId == generation).SumAsync(p => p.Length));
            await new StoragePolicies(other,clock).Sync(owner,checkpoint,competing);
            await writer.CommitAsync();
        }
        await using (var stale = await db.Database.BeginTransactionAsync())
        {
            var error = await Assert.ThrowsAsync<InvalidDataException>(() => regional.Sync(account,checkpoint,store));
            Assert.Contains("checkpoint",error.Message);
            await stale.CommitAsync();
        }
        await using var fresh = Open();
        await using var retry = await fresh.Database.BeginTransactionAsync();
        var refreshed = await fresh.Set<StorageAccount>().SingleAsync(a => a.Id == account.Id);
        var saved = await fresh.Set<StorageReplica>().SingleAsync(r => r.AccountId == account.Id);
        Assert.NotEqual(checkpoint,saved.Revision);
        var objects = new StorageObjects(fresh,clock,new(2));
        await new StoragePolicies(fresh,clock).Sync(refreshed,saved.Revision,objects);
        await retry.CommitAsync();
        await using var reopened = Open();
        var remaining = await reopened.Set<StoragePayload>().SingleAsync(p => p.CollectionId == generation);
        Assert.NotEqual(original,remaining.Id);
        Assert.Equal(new byte[]{2},remaining.Bytes);
        Assert.Equal(remaining.Id,await reopened.Set<StoragePin>().Where(p => p.CollectionId == generation).Select(p => p.PayloadId).SingleAsync());
        Assert.Equal(remaining.Id,await reopened.Set<StorageReplicaItem>().Where(p => p.AccountId == account.Id).Select(p => p.PayloadId).SingleAsync());
    }
}
