using AzureScope.Core.Compute;
using AzureScope.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Xunit;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StorageRegionalMixedGenerationAndHistoryMatchesRebuild(bool versioning)
    {
        var account = await DataAccount("geomixed104",new(){Redundancy="GRS",Versioning=versioning,BlobDays=7});
        var store = new StorageObjects(db,clock,new(100));
        var worker = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var blobs = await store.Create(account,false,"logs","Private",0);
        var share = await store.Create(account,true,"reports","Hot",1);
        var ended = await store.Create(account,false,"vacant","Private",0);
        await db.SaveChangesAsync();
        var blob = await store.Put(account,blobs,"key",[1],"text/plain",null,false);
        var directory = await store.Put(account,share,"root",null,"",null,false);
        var file = await store.Put(account,share,"root/item",[2],"text/plain",null,false);
        await worker.Sync(account,null,store);
        var replica = await db.Set<StorageReplica>().SingleAsync(r => r.AccountId == account.Id);
        var oldRevision = replica.Revision;
        await db.Set<StorageCollection>().Where(c => c.Id == ended.Id).ExecuteDeleteAsync();
        var replacement = await store.Create(account,false,"vacant","Private",0);
        await store.Capture(blobs,blob,"Blob snapshot");
        await db.SaveChangesAsync();
        blob = await store.Put(account,blobs,"key",[3],"application/octet-stream",blob.Version,true);
        db.Add(new StorageIndexTag { EntryId=blob.Id, Key="project", Value="training" });
        await store.Metadata(account,blobs,blob,"{\"stage\":\"updated\"}");
        await db.SaveChangesAsync();
        var removed = await store.Put(account,blobs,"retire",[4],"",null,false);
        await store.Remove(account,blobs,removed);
        await store.Capture(share,null,"Share snapshot");
        await store.MoveTree(account,share,directory,"archive");
        await db.SaveChangesAsync();
        file = await store.Put(account,share,"archive/item",[5],"text/plain",file.Version,true);
        await store.Remove(account,share,file);
        await worker.Sync(account,oldRevision,store);
        var image = await db.Set<StorageImage>().AsNoTracking().SingleAsync(i => i.AccountId == account.Id && !i.Safeguard);
        var incremental = System.Text.Json.JsonSerializer.Deserialize<StoragePolicies.ImageData>(image.Manifest)!;
        Assert.Contains(incremental.Collections,c => c.Id == replacement.Id);
        Assert.DoesNotContain(incremental.Collections,c => c.Id == ended.Id);
        Assert.Contains(incremental.Views,v => v.Kind == (versioning ? "Version" : "Deleted snapshot"));
        Assert.Contains(incremental.Tags,t => t.EntryId == blob.Id && t.Value == "training");
        Assert.Contains(incremental.Views,v => v.Kind == "Blob snapshot");
        Assert.Contains(incremental.Entries,e => e.Path == "root/item" && e.ViewId != share.Id);
        Assert.DoesNotContain(incremental.Entries,e => e.Path == "archive/item" && e.ViewId == share.Id);
        var usage = await db.Set<StoragePayload>().SumAsync(p => p.Length);
        var pins = await db.Set<StoragePin>().Where(p => p.ImageId == image.Id).OrderBy(p => p.PayloadId).Select(p => p.PayloadId).ToListAsync();
        await worker.Sync(account,replica.Revision,store,true);
        var full = await db.Set<StorageImage>().AsNoTracking().SingleAsync(i => i.AccountId == account.Id && !i.Safeguard);
        Assert.Equal(image.Manifest,full.Manifest);
        Assert.Equal(pins,await db.Set<StoragePin>().Where(p => p.ImageId == full.Id).OrderBy(p => p.PayloadId).Select(p => p.PayloadId).ToListAsync());
        Assert.Equal(usage,await db.Set<StoragePayload>().SumAsync(p => p.Length));
        await tx.CommitAsync();
    }

    [Theory]
    [InlineData("detached")]
    [InlineData("checksum")]
    [InlineData("pin")]
    [InlineData("stale replica")]
    [InlineData("stale account")]
    [InlineData("pending edit")]
    public async Task StorageRegionalInvalidEvidencePreservesPriorCheckpoint(string failure)
    {
        var account = await DataAccount("geointegrity104",new(){Redundancy="GRS"});
        var worker = new StoragePolicies(db,clock);
        var store = new StorageObjects(db,clock,new(100));
        Guid imageId;
        DateTime synced;
        Guid revision;
        long boundary;
        await using (var writer = await db.Database.BeginTransactionAsync())
        {
            var container = await store.Create(account,false,"content","Private",0);
            await db.SaveChangesAsync();
            var item = await store.Put(account,container,"key",[42],"",null,false);
            await worker.Sync(account,null,store);
            var replica = await db.Set<StorageReplica>().SingleAsync(r => r.AccountId == account.Id);
            var image = await db.Set<StorageImage>().AsNoTracking().SingleAsync(i => i.AccountId == account.Id && !i.Safeguard);
            imageId = image.Id;
            synced = replica.Synced;
            revision = replica.Revision;
            boundary = replica.Cursor;
            // Roll back only the deliberately damaged fixture after verifying the rejected command.
            await writer.CreateSavepointAsync("FixtureFault");
            if (failure == "checksum")
                await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE StoragePayloads SET Bytes=X'00' WHERE CollectionId={container.Id} AND Id={item.PayloadId}");
            else if (failure == "pin")
                await db.Set<StoragePin>().Where(p => p.ImageId == imageId).ExecuteDeleteAsync();
            else if (failure == "stale replica")
            {
                var competing = Guid.NewGuid();
                await db.Set<StorageReplica>().Where(r => r.AccountId == account.Id).ExecuteUpdateAsync(s => s.SetProperty(r => r.Revision,competing));
            }
            else if (failure == "stale account")
            {
                var competing = Guid.NewGuid();
                await db.Set<StorageAccount>().Where(r => r.Id == account.Id).ExecuteUpdateAsync(s => s.SetProperty(r => r.Version,competing));
            }
            else if (failure == "pending edit") container.Metadata = "{\"pending\":\"true\"}";
            else db.Entry(account).State = EntityState.Detached;
            await Assert.ThrowsAsync<InvalidDataException>(() => worker.Sync(account,revision,store));
            Assert.Equal(imageId,await db.Set<StorageImage>().Where(i => i.AccountId == account.Id && !i.Safeguard).Select(i => i.Id).SingleAsync());
            await writer.RollbackToSavepointAsync("FixtureFault");
            await writer.CommitAsync();
        }
        await using var reopened = Open();
        var saved = await reopened.Set<StorageReplica>().SingleAsync(r => r.AccountId == account.Id);
        Assert.Equal(revision,saved.Revision);
        Assert.Equal(boundary,saved.Cursor);
        Assert.Equal(synced,saved.Synced);
        Assert.Single(await reopened.Set<StoragePin>().Where(p => p.ImageId == imageId).ToListAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StorageRegionalManifestInterruptionOrGenerationDriftRollsBack(bool drift)
    {
        var account = await DataAccount("geodrift104",new(){Redundancy="GRS"});
        var store = new StorageObjects(db,clock,new(100));
        var worker = new StoragePolicies(db,clock);
        await using var writer = await db.Database.BeginTransactionAsync();
        var c = await store.Create(account,false,"source","Private",0);
        await db.SaveChangesAsync();
        await store.Put(account,c,"blob",[1],"",null,false);
        await worker.Sync(account,null,store);
        var original = await db.Set<StorageImage>().AsNoTracking().SingleAsync(i => i.AccountId == account.Id && !i.Safeguard);
        var replica = await db.Set<StorageReplica>().AsNoTracking().SingleAsync(r => r.AccountId == account.Id);
        if (drift)
        {
            const string changed = """{"change":"drift"}""";
            Assert.NotEqual(changed,c.Metadata);
            await db.Database.ExecuteSqlRawAsync("CREATE TEMP TABLE DriftInput(Metadata TEXT NOT NULL)");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO DriftInput(Metadata) VALUES ({changed})");
            // Trigger bodies cannot bind parameters. Observe the stored value before the savepoint rolls back.
            string? observed = null;
            var connection = (SqliteConnection)db.Database.GetDbConnection();
            connection.CreateFunction("observe_drift",(string metadata) => { observed = metadata; return 1; });
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TEMP TRIGGER Drift AFTER INSERT ON StorageImages
                BEGIN
                    UPDATE StorageCollections SET Metadata=(SELECT Metadata FROM DriftInput) WHERE AccountId=NEW.AccountId;
                    SELECT observe_drift(Metadata) FROM StorageCollections WHERE AccountId=NEW.AccountId;
                END
                """);
            var rejection = await Assert.ThrowsAsync<InvalidDataException>(() => worker.Sync(account,replica.Revision,store));
            Assert.Equal(changed,observed);
            Assert.Contains("primary changed",rejection.Message);
        }
        else
        {
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TEMP TRIGGER StopManifest BEFORE INSERT ON StorageImages
                BEGIN SELECT RAISE(ABORT,'manifest interruption'); END
                """);
            await Assert.ThrowsAsync<DbUpdateException>(() => worker.Sync(account,replica.Revision,store));
        }
        await writer.CommitAsync();
        await using var reopened = Open();
        var saved = await reopened.Set<StorageImage>().SingleAsync(i => i.AccountId == account.Id && !i.Safeguard);
        var restored = await reopened.Set<StorageCollection>().SingleAsync(x => x.AccountId == account.Id && x.Id == c.Id);
        Assert.Equal(c.Metadata,restored.Metadata);
        Assert.Equal(1L,await reopened.Set<StorageEntry>().Where(e => e.CollectionId == c.Id && e.ViewId == c.Id).SumAsync(e => e.Length));
        Assert.Equal(await reopened.Set<StorageEntry>().Where(e => e.CollectionId == c.Id).Select(e => e.PayloadId).SingleAsync(),
            await reopened.Set<StoragePin>().Where(p => p.ImageId == original.Id && p.CollectionId == c.Id).Select(p => (Guid?)p.PayloadId).SingleAsync());
        Assert.Equal(original.Id,saved.Id);
        Assert.Equal(original.Manifest,saved.Manifest);
        var prior = await reopened.Set<StorageReplica>().SingleAsync(r => r.AccountId == account.Id);
        Assert.Equal(replica.Revision,prior.Revision);
        Assert.Equal(replica.Synced,prior.Synced);
        Assert.Equal(replica.Cursor,prior.Cursor);
        Assert.Equal(1L,await reopened.Set<StoragePayload>().SumAsync(p => p.Length));
    }
}
