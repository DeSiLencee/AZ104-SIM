using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Simulation.Iam;
using Microsoft.Data.Sqlite;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AzureScope.Tests;

public sealed partial class GroupTests
{
    [Fact]
    public async Task StorageRecoveryDeltaDetectsMissingIntervalAndRebuildsWithoutAdvancingOnFailure()
    {
        var account = await DataAccount("drincrement104",new(){Redundancy="GRS"});
        var store = new StorageObjects(db,clock,new(100));
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var left = await store.Create(account,false,"stable","Private",0);
        await db.SaveChangesAsync();
        var right = await store.Create(account,true,"reports","Hot",1);
        await db.SaveChangesAsync();
        await store.Put(account,left,"kept",[17],"",null,false);
        await policies.Sync(account,null,store);
        var replica = await db.Set<StorageReplica>().SingleAsync();
        await store.Put(account,right,"dir",null,"",null,false);
        var file = await store.Put(account,right,"dir/file",[34],"",null,false);
        await policies.Sync(account,replica.Revision,store);
        var checkpoint = replica.Revision;
        var previous = await db.Set<StorageImage>().AsNoTracking().SingleAsync();
        var delta = System.Text.Json.JsonSerializer.Deserialize<StoragePolicies.ImageData>(previous.Manifest)!;
        Assert.Contains(delta.Entries,e => e.Path == "kept");
        Assert.Contains(delta.Entries,e => e.Path == "dir" && e.PayloadId == null);
        Assert.Contains(delta.Entries,e => e.Id == file.Id);
        var next = await store.Put(account,right,"dir/file",[51],"",file.Version,true);
        await db.Set<StorageChange>().Where(e => e.Version == next.Version).ExecuteDeleteAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => policies.Sync(account,checkpoint,store));
        Assert.Equal(checkpoint,(await db.Set<StorageReplica>().AsNoTracking().SingleAsync()).Revision);
        Assert.Equal(previous.Id,(await db.Set<StorageImage>().AsNoTracking().SingleAsync()).Id);
        await policies.Sync(account,checkpoint,store,true);
        var rebuilt = await db.Set<StorageImage>().AsNoTracking().SingleAsync();
        var baseline = System.Text.Json.JsonSerializer.Deserialize<StoragePolicies.ImageData>(rebuilt.Manifest)!;
        Assert.Contains(baseline.Entries,e => e.PayloadId == next.PayloadId);
        Assert.DoesNotContain(baseline.Entries,e => e.Id == next.Id && e.Version != next.Version);
        Assert.Equal(2,await db.Set<StoragePin>().CountAsync());
        Assert.NotEqual(checkpoint,replica.Revision);
        await tx.CommitAsync();
    }

    [Fact]
    public async Task StorageRecoveryEmptyDeletedGenerationReturnsAndLaterEmptyShareStaysOffline()
    {
        var account = await DataAccount("drempty104",new(){Redundancy="GRS"});
        var store = new StorageObjects(db,clock,new(100));
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var old = await store.Create(account,false,"empty","Private",0);
        await db.SaveChangesAsync();
        await policies.Sync(account,null,store);
        var checkpoint = (await db.Set<StorageReplica>().SingleAsync()).Revision;
        await db.Set<StorageCollection>().Where(c => c.Id == old.Id).ExecuteDeleteAsync();
        db.ChangeTracker.Clear();
        account = await db.Set<StorageAccount>().SingleAsync();
        var share = await store.Create(account,true,"unsynced","Hot",1);
        await db.SaveChangesAsync();
        await policies.Failover(account,checkpoint,null,"unplanned",store);
        await db.SaveChangesAsync();
        var op = await db.Set<StoragePromotion>().SingleAsync();
        await policies.Failover(account,checkpoint,op.Revision,"complete",store);
        var item = await db.Set<StorageCollection>().SingleAsync();
        Assert.Equal(old.Id,item.Id);
        Assert.Equal(old.Id,(await db.Set<StorageView>().SingleAsync()).Id);
        Assert.Empty(await db.Set<StorageEntry>().ToArrayAsync());
        var safeguard = await db.Set<StorageImage>().AsNoTracking().SingleAsync();
        var primary = System.Text.Json.JsonSerializer.Deserialize<StoragePolicies.ImageData>(safeguard.Manifest)!;
        Assert.True(safeguard.Safeguard);
        Assert.Equal(share.Id,Assert.Single(primary.Collections).Id);
        Assert.Equal(2,await db.Set<StorageRecoveryEvent>().CountAsync());
        await tx.CommitAsync();
    }

    [Fact]
    public async Task StorageRecoveryRejectsTamperedVaultEvidenceBeforeDisplacement()
    {
        var account = await DataAccount("drintegrity104",new(){Redundancy="GRS"});
        var store = new StorageObjects(db,clock,new(100));
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var old = await store.Create(account,false,"saved","Private",0);
        await db.SaveChangesAsync();
        await store.Put(account,old,"a",[7],"",null,false);
        await policies.Sync(account,null,store);
        var checkpoint = (await db.Set<StorageReplica>().SingleAsync()).Revision;
        await db.Set<StorageCollection>().Where(c => c.Id == old.Id).ExecuteDeleteAsync();
        await db.Database.ExecuteSqlRawAsync("UPDATE StorageVault SET Bytes=X'01'");
        await Assert.ThrowsAsync<InvalidDataException>(() => policies.Failover(account,checkpoint,null,"unplanned",store));
        Assert.Empty(await db.Set<StoragePromotion>().ToArrayAsync());
        Assert.False((await db.Set<StorageImage>().AsNoTracking().SingleAsync()).Safeguard);
        Assert.Equal(checkpoint,(await db.Set<StorageReplica>().AsNoTracking().SingleAsync()).Revision);
        await tx.RollbackAsync();
    }

    [Theory]
    [InlineData(false,false)]
    [InlineData(true,false)]
    [InlineData(false,true)]
    [InlineData(true,true)]
    public async Task StorageRecoveryGenerationRestoresBytesAndIsolatesReplacement(bool files, bool retained)
    {
        var owner = await DataAccount("drgeneration104",new(){Redundancy="GRS"});
        var store = new StorageObjects(db,clock,new(100));
        var policies = new StoragePolicies(db,clock);
        Guid saved;
        Guid replacement;
        Guid checkpoint;
        Guid revision;
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var old = await store.Create(owner,files,"original",files ? "Hot" : "Private",1);
            saved = old.Id;
            await db.SaveChangesAsync();
            var sibling = await store.Create(owner,!files,"sibling",files ? "Private" : "Hot",1);
            await db.SaveChangesAsync();
            if (files) await store.Put(owner,old,"dir",null,"",null,false);
            var entry = await store.Put(owner,old,"dir/a",[42],"text/plain",null,false);
            await store.Capture(old,files ? null : entry,files ? "Share snapshot" : "Blob snapshot");
            await db.SaveChangesAsync();
            await policies.Sync(owner,null,store);
            checkpoint = (await db.Set<StorageReplica>().SingleAsync()).Revision;
            if (retained)
            {
                old.Expires = clock.GetUtcNow().UtcDateTime.AddDays(7);
                old.Version = Guid.NewGuid();
                await db.SaveChangesAsync();
            }
            else
                await db.Set<StorageCollection>().Where(c => c.Id == saved).ExecuteDeleteAsync();
            db.ChangeTracker.Clear();
            owner = await db.Set<StorageAccount>().SingleAsync();
            var other = await store.Create(owner,files,"original",files ? "Hot" : "Private",1);
            replacement = other.Id;
            await db.SaveChangesAsync();
            await store.Put(owner,other,"other",[99],"",null,false);
            await store.Create(owner,!files,"later",files ? "Private" : "Hot",1);
            await db.SaveChangesAsync();
            await policies.Failover(owner,checkpoint,null,"unplanned",store);
            await db.SaveChangesAsync();
            revision = (await db.Set<StoragePromotion>().SingleAsync()).Revision;
            await tx.CommitAsync();
        }
        await using (var next = Open())
        {
            await using var tx = await next.Database.BeginTransactionAsync();
            await new StoragePolicies(next,clock).Failover(await next.Set<StorageAccount>().SingleAsync(),
                checkpoint,revision,"complete",new StorageObjects(next,clock,new(100)));
            await tx.CommitAsync();
        }
        await using var fresh = Open();
        var restored = await fresh.Set<StorageCollection>().SingleAsync(c => c.Name == "original");
        Assert.Equal(saved,restored.Id);
        Assert.Null(restored.Expires);
        Assert.Equal(files ? 1L << 30 : 0L,restored.QuotaBytes);
        Assert.Equal(2,await fresh.Set<StorageCollection>().CountAsync());
        Assert.True(await fresh.Set<StorageCollection>().AnyAsync(c => c.Name == "sibling"));
        Assert.False(await fresh.Set<StorageEntry>().AnyAsync(e => e.CollectionId == replacement));
        Assert.False(await fresh.Set<StoragePayload>().AnyAsync(p => p.CollectionId == replacement));
        Assert.Equal(2,await fresh.Set<StorageEntry>().CountAsync(e => e.Path == "dir/a"));
        Assert.Equal(files,await fresh.Set<StorageEntry>().AnyAsync(e => e.Path == "dir" && e.ViewId == saved));
        var online = await fresh.Set<StorageEntry>().SingleAsync(e => e.ViewId == saved && e.PayloadId != null);
        var reader = new StorageObjects(fresh,clock,new(100));
        Assert.Equal(new byte[]{42},await reader.Download(online,default));
        var worker = new StoragePolicies(fresh,clock);
        var displaced = Assert.Single(await worker.Safeguards(owner.Id),e => e.Path == "other");
        await using (var tx = await fresh.Database.BeginTransactionAsync())
        {
            var account = await fresh.Set<StorageAccount>().SingleAsync();
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                worker.CopyProtected(account,displaced.Image,displaced.Entry,"original",reader,"Training Operator"));
            await worker.CopyProtected(account,displaced.Image,displaced.Entry,"recovered",reader,"Training Operator");
            await tx.CommitAsync();
        }
        var recovered = await fresh.Set<StorageEntry>().SingleAsync(e => e.Path == "other");
        Assert.Equal(new byte[]{99},await reader.Download(recovered,default));
        Assert.NotEqual(replacement,recovered.CollectionId);
        Assert.True(await fresh.Set<StorageRecoveryEvent>().AnyAsync(x => x.EntryId == displaced.Entry));
        Assert.Equal(0,await fresh.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Fact]
    public async Task StorageRecoveryRejectsEmptyCollectionDriftAndRollsBackFinalWrite()
    {
        var principal = await users.Save(Person());
        var account = await DataAccount("drrollback104",new(){Redundancy="GRS"});
        var subscription = await db.Subscriptions.SingleAsync(x => x.Id == account.Group.SubscriptionId);
        var policies = new StoragePolicies(db,clock);
        Guid syncedId;
        Guid laterId;
        Guid grantId;
        Guid objectId;
        Guid payloadId;
        Guid checkpoint;
        Guid requested;
        Guid imageId;
        string manifest;
        var store = new StorageObjects(db,clock,new(100));
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var original = await store.Create(account,false,"before","Private",0);
            syncedId = original.Id;
            await db.SaveChangesAsync();
            await store.Put(account,original,"saved",[42],"text/plain",null,false);
            await policies.Sync(account,null,store);
            var image = await db.Set<StorageImage>().SingleAsync(x => x.AccountId == account.Id && !x.Safeguard);
            imageId = image.Id;
            manifest = image.Manifest;
            checkpoint = (await db.Set<StorageReplica>().SingleAsync(x => x.AccountId == account.Id)).Revision;
            await policies.Failover(account,checkpoint,null,"unplanned",store);
            await db.SaveChangesAsync();
            var op = await db.Set<StoragePromotion>().SingleAsync(x => x.AccountId == account.Id);
            var later = await store.Create(account,false,"later","Private",0);
            await db.SaveChangesAsync();
            var stale = await Assert.ThrowsAsync<InvalidDataException>(() =>
                policies.Failover(account,checkpoint,op.Revision,"complete",store));
            Assert.Contains("Primary content changed after confirmation",stale.Message);
            await policies.Failover(account,checkpoint,op.Revision,"abandon",store);
            await db.SaveChangesAsync();
            // Only the empty collection changed before the stale confirmation above.
            // This second review must both restore one generation and displace a granted one.
            await db.Set<StorageCollection>().Where(c => c.Id == syncedId).ExecuteDeleteAsync();
            laterId = later.Id;
            var written = await store.Put(account,later,"post",[12],"",null,false);
            objectId = written.Id;
            payloadId = written.PayloadId!.Value;
            var grant = new RoleAssignment
            {
                TenantId = subscription.TenantId, SubscriptionId = subscription.Id, GroupId = account.GroupId,
                ComputeId = account.Id, ServiceScopeId = later.ServiceId, CollectionId = later.Id,
                Scope = account.ArmId + "/blobServices/default/containers/" + later.Name,
                ScopeType = StorageAccount.ResourceType + "/blobServices/containers",
                RoleId = Catalog.Roles.Single(r => r.Name == "Storage Blob Data Reader").Id,
                PrincipalId = principal.Id, PrincipalType = "User"
            };
            grantId = grant.Id;
            db.Add(grant);
            await db.SaveChangesAsync();
            await policies.Failover(account,checkpoint,op.Revision,"unplanned",store);
            await db.SaveChangesAsync();
            requested = op.Revision;
            await tx.CommitAsync();
        }
        await using (var next = Open())
        {
            await using var tx = await next.Database.BeginTransactionAsync();
            var op = await next.Set<StoragePromotion>().SingleAsync(x => x.AccountId == account.Id);
            var worker = new StoragePolicies(next,clock);
            var objects = new StorageObjects(next,clock,new(100));
            var detached = await Assert.ThrowsAsync<InvalidDataException>(() =>
                worker.Failover(account,checkpoint,requested,"complete",objects));
            Assert.Contains("Reload the storage account in the failover transaction",detached.Message);
            var owner = await next.Set<StorageAccount>().AsTracking().SingleAsync(a => a.Id == account.Id);
            Assert.Equal(requested,op.Revision);
            Assert.Equal(checkpoint,op.Checkpoint);

            // Abort only the location update after promotion has replaced the views,
            // captured the safeguard and retired the active regional replica.
            await next.Database.ExecuteSqlRawAsync("""
                CREATE TEMP TRIGGER FailLocation BEFORE UPDATE OF Location ON ComputeResources
                WHEN NEW.Location <> OLD.Location
                  AND EXISTS(SELECT 1 FROM StoragePromotions WHERE AccountId=OLD.Id AND State='Completed')
                  AND EXISTS(SELECT 1 FROM StorageImages WHERE AccountId=OLD.Id AND Safeguard=1)
                  AND NOT EXISTS(SELECT 1 FROM StorageReplicas WHERE AccountId=OLD.Id)
                BEGIN SELECT RAISE(ABORT,'rollback fixture'); END;
                """);
            var failure = await Assert.ThrowsAsync<DbUpdateException>(() =>
                worker.Failover(owner,checkpoint,requested,"complete",objects));
            var sqlite = Assert.IsType<SqliteException>(failure.InnerException);
            Assert.Equal(1811,sqlite.SqliteExtendedErrorCode); // SQLITE_CONSTRAINT_TRIGGER
            Assert.Contains("rollback fixture",sqlite.Message);
            // Commit the outer writer: a full transaction rollback would mask a broken service savepoint.
            await tx.CommitAsync();
        }
        await using var fresh = Open();
        var primary = await fresh.Set<StorageAccount>().SingleAsync(a => a.Id == account.Id);
        Assert.Equal(account.Location,primary.Location);
        Assert.Equal(account.Version,primary.Version);
        Assert.Equal("GRS",primary.Settings.Redundancy);
        var pending = await fresh.Set<StoragePromotion>().SingleAsync(x => x.AccountId == account.Id);
        Assert.Equal("Pending",pending.State);
        Assert.Equal(requested,pending.Revision);
        Assert.Equal(checkpoint,pending.Checkpoint);
        var events = await fresh.Set<StorageRecoveryEvent>().Where(x => x.AccountId == account.Id &&
            x.Correlation == requested).ToArrayAsync();
        Assert.Equal("Pending",Assert.Single(events).Result);
        var replica = await fresh.Set<StorageReplica>().SingleAsync(x => x.AccountId == account.Id);
        Assert.Equal(checkpoint,replica.Revision);
        var saved = await fresh.Set<StorageImage>().SingleAsync(x => x.AccountId == account.Id);
        Assert.False(saved.Safeguard);
        Assert.Equal(imageId,saved.Id);
        Assert.Equal(manifest,saved.Manifest);
        var live = await fresh.Set<StorageCollection>().SingleAsync(x => x.AccountId == account.Id);
        Assert.Equal(laterId,live.Id);
        Assert.Equal("later",live.Name);
        Assert.Null(live.Expires);
        var reader = new StorageObjects(fresh,clock,new(100));
        var online = await reader.Entries(laterId,laterId).SingleAsync();
        Assert.Equal(objectId,online.Id);
        Assert.Equal(payloadId,online.PayloadId.GetValueOrDefault());
        Assert.Equal("post",online.Path);
        Assert.Equal(1L,online.Length);
        Assert.Equal(new byte[]{12},await reader.Download(online,default));
        Assert.Equal(1L,await fresh.Set<StoragePayload>().SumAsync(p => p.Length));
        Assert.Equal(1L,await fresh.Database.SqlQueryRaw<long>(
            "SELECT SUM(Length) AS Value FROM StorageVault").SingleAsync());
        Assert.Equal(new byte[]{42},await fresh.Database.SqlQuery<byte[]>($"""
            SELECT Bytes AS Value FROM StorageVault WHERE CollectionId={syncedId}
            """).SingleAsync());
        Assert.Equal(1,await fresh.Database.SqlQuery<int>($"""
            SELECT COUNT(*) AS Value FROM StorageVaultPins WHERE ImageId={imageId} AND CollectionId={syncedId}
            """).SingleAsync());
        var grantAfter = await fresh.Set<RoleAssignment>().SingleAsync(a => a.CollectionId == laterId);
        Assert.Equal(grantId,grantAfter.Id);
        Assert.Equal(principal.Id,grantAfter.PrincipalId);
        Assert.Equal(0,await fresh.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Fact]
    public async Task StorageRecoveryRegionalLateFailurePreservesCheckpointAcrossWriterCommit()
    {
        var account = await DataAccount("dratomic104",new(){Redundancy="GRS"});
        var store = new StorageObjects(db,clock,new(100));
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var container = await store.Create(account,false,"reports","Private",0);
        await db.SaveChangesAsync();
        var first = await store.Put(account,container,"a",[1],"",null,false);
        await policies.Sync(account,null,store);
        var checkpoint = await db.Set<StorageReplica>().AsNoTracking().SingleAsync();
        var image = await db.Set<StorageImage>().AsNoTracking().SingleAsync();
        var originalPayload = first.PayloadId;
        var latest = await store.Put(account,container,"a",[2],"",first.Version,true);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TEMP TRIGGER StopRefresh BEFORE INSERT ON StorageReplicaItems
            BEGIN SELECT RAISE(ABORT,'regional commit interrupted'); END;
            """);
        var error = await Assert.ThrowsAsync<SqliteException>(() => policies.Sync(account,checkpoint.Revision,store));
        Assert.Equal(1811,error.SqliteExtendedErrorCode);
        Assert.Contains("regional commit interrupted",error.Message);
        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER StopRefresh");
        await tx.CommitAsync();

        await using var restarted = Open();
        var prior = await restarted.Set<StorageReplica>().AsNoTracking().SingleAsync();
        Assert.Equal(checkpoint.Revision,prior.Revision);
        Assert.Equal(checkpoint.Cursor,prior.Cursor);
        Assert.Equal(checkpoint.Synced,prior.Synced);
        Assert.Equal(image.Manifest,(await restarted.Set<StorageImage>().AsNoTracking().SingleAsync()).Manifest);
        Assert.Equal(image.Id,(await restarted.Set<StoragePin>().AsNoTracking().SingleAsync()).ImageId);
        Assert.Equal(originalPayload,(await restarted.Set<StorageReplicaItem>().AsNoTracking().SingleAsync()).PayloadId);
        await using var retry = await restarted.Database.BeginTransactionAsync();
        var owner = await restarted.Set<StorageAccount>().SingleAsync();
        var worker = new StoragePolicies(restarted,clock);
        var reader = new StorageObjects(restarted,clock,new(100));
        var reports = await reader.Create(owner,true,"files","Hot",1);
        await restarted.SaveChangesAsync();
        await reader.Put(owner,reports,"empty",null,"",null,false);
        await reader.Put(owner,reports,"log",[3],"",null,false);
        await reader.Create(owner,false,"vacant","Private",0);
        await restarted.SaveChangesAsync();
        await worker.Sync(owner,prior.Revision,reader);
        var delta = await restarted.Set<StorageImage>().AsNoTracking().SingleAsync();
        var revision = (await restarted.Set<StorageReplica>().AsNoTracking().SingleAsync()).Revision;
        await worker.Sync(owner,revision,reader,true);
        var full = await restarted.Set<StorageImage>().AsNoTracking().SingleAsync();
        Assert.Equal(delta.Manifest,full.Manifest);
        var pins = await restarted.Set<StoragePin>().AsNoTracking().ToListAsync();
        Assert.Equal(2,pins.Count);
        Assert.Contains(pins,p => p.PayloadId == latest.PayloadId);
        Assert.Equal(2L,await restarted.Set<StoragePayload>().SumAsync(p => p.Length));
        await retry.CommitAsync();
    }

    [Fact]
    public async Task StorageRecoveryDirectoryReviewRollbackRetryAndRestart()
    {
        var account = await DataAccount("drtree104",new(){Redundancy="GRS"});
        var store = new StorageObjects(db,clock,new(100));
        var policies = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        var old = await store.Create(account,false,"empty","Private",0);
        await db.SaveChangesAsync();
        await policies.Sync(account,null,store);
        var checkpoint = (await db.Set<StorageReplica>().SingleAsync()).Revision;
        await db.Set<StorageCollection>().Where(c => c.Id == old.Id).ExecuteDeleteAsync();
        db.ChangeTracker.Clear();
        account = await db.Set<StorageAccount>().SingleAsync();
        var share = await store.Create(account,true,"unsynced","Hot",1);
        await db.SaveChangesAsync();
        var root = await store.Put(account,share,"root",null,"",null,false);
        await store.Put(account,share,"root/empty",null,"",null,false);
        await store.Put(account,share,"root/sub",null,"",null,false);
        await store.Put(account,share,"root/sub/a",[7,8],"text/plain",null,false);
        await store.Put(account,share,"root/b",[9],"text/plain",null,false);
        await policies.Failover(account,checkpoint,null,"unplanned",store);
        await db.SaveChangesAsync();
        var op = await db.Set<StoragePromotion>().SingleAsync();
        await policies.Failover(account,checkpoint,op.Revision,"complete",store);
        db.ChangeTracker.Clear();
        account = await db.Set<StorageAccount>().SingleAsync();
        var row = Assert.Single(await policies.Safeguards(account.Id),e => e.Entry == root.Id);
        Assert.True(row.Directory);
        await store.Create(account,true,"occupied","Hot",1);
        await db.SaveChangesAsync();
        const string caller = "Training Operator";
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            policies.PreviewTree(account,row.Image,row.Entry,"occupied",store,caller));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            policies.PreviewTree(account,row.Image,row.Entry,"backup",new StorageObjects(db,clock,new(5)),caller));
        var review = await policies.PreviewTree(account,row.Image,row.Entry,"backup",store,caller);
        Assert.Equal(3,review.Directories);
        Assert.Equal(2,review.Files);
        Assert.Equal(3L,review.Bytes);
        var rejected = await policies.CopyTree(account,row.Image,row.Entry,"substitute",store,caller,review.Token);
        Assert.StartsWith("Rejected",rejected.Result);
        account = await db.Set<StorageAccount>().SingleAsync();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TEMP TRIGGER HaltTree BEFORE INSERT ON StorageEntries WHEN NEW.Path='root/sub/a'
            BEGIN SELECT RAISE(ABORT,'tree interruption'); END;
            """);
        review = await policies.PreviewTree(account,row.Image,row.Entry,"backup",store,caller);
        var failed = await policies.CopyTree(account,row.Image,row.Entry,"backup",store,caller,review.Token);
        Assert.StartsWith("Failed",failed.Result);
        Assert.Equal(rejected.Id,failed.RetryOf);
        Assert.False(await db.Set<StorageCollection>().AnyAsync(c => c.Name == "backup"));
        Assert.Empty(await db.Set<StoragePayload>().ToArrayAsync());
        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER HaltTree");
        account = await db.Set<StorageAccount>().SingleAsync();
        review = await policies.PreviewTree(account,row.Image,row.Entry,"backup",store,caller);
        var copied = await policies.CopyTree(account,row.Image,row.Entry,"backup",store,caller,review.Token);
        Assert.Equal("Copied",copied.Result);
        Assert.Equal(failed.Id,copied.RetryOf);
        await tx.CommitAsync();
        await using var reopened = Open();
        var saved = await reopened.Set<StorageRecoveryEvent>().SingleAsync(e => e.EntryId == row.Entry);
        Assert.Equal(review.Operation,saved.Correlation);
        Assert.Equal(failed.Id,saved.RetryOf);
        var target = await reopened.Set<StorageCollection>().SingleAsync(c => c.Name == "backup");
        Assert.Equal(target.Id,saved.CopyTarget);
        var entries = await reopened.Set<StorageEntry>().Where(e => e.CollectionId == target.Id).ToListAsync();
        Assert.Equal(5,entries.Count);
        Assert.Contains(entries,e => e.Path == "root/empty" && e.PayloadId == null);
        var file = Assert.Single(entries,e => e.Path == "root/sub/a");
        Assert.Equal(new byte[]{7,8},await new StorageObjects(reopened,clock,new(100)).Download(file,default));
        Assert.True(await reopened.Set<StorageImage>().AnyAsync(i => i.Id == row.Image && i.Safeguard));
        Assert.Equal(3L,await reopened.Set<StoragePayload>().SumAsync(p => p.Length));
    }

    private async Task<(Guid Account, Guid Image, Guid Root)> CreateDirectorySafeguard(bool includeSibling = false)
    {
        var account = await DataAccount("safetreelab",new(){Redundancy="GRS"});
        var store = new StorageObjects(db,clock,new(100));
        var worker = new StoragePolicies(db,clock);
        await using var tx = await db.Database.BeginTransactionAsync();
        await worker.Sync(account,null,store);
        var revision = await db.Set<StorageReplica>().Where(r => r.AccountId == account.Id)
            .Select(r => r.Revision).SingleAsync();
        var share = await store.Create(account,true,"source","Hot",1);
        await db.SaveChangesAsync();
        var root = await store.Put(account,share,"tree",null,"",null,false);
        var item = await store.Put(account,share,"tree/item",[1,2],"text/plain",null,false);
        if (includeSibling) await store.Put(account,share,"sibling",[3],"",null,false);
        await store.Metadata(account,share,item,"{\"owner\":\"training\"}");
        await db.SaveChangesAsync();
        await worker.Failover(account,revision,null,"unplanned",store);
        await db.SaveChangesAsync();
        var promotion = await db.Set<StoragePromotion>().SingleAsync(r => r.AccountId == account.Id);
        await worker.Failover(account,revision,promotion.Revision,"complete",store);
        var image = await db.Set<StorageImage>().SingleAsync(r => r.AccountId == account.Id && r.Safeguard);
        await tx.CommitAsync();
        return (account.Id,image.Id,root.Id);
    }

    [Fact]
    public async Task StorageRecoveryExistingDestinationBindsGenerationPathCapacityAndSession()
    {
        var source = await CreateDirectorySafeguard();
        await using var fresh = Open();
        var worker = new StoragePolicies(fresh,clock);
        var store = new StorageObjects(fresh,clock,new(100));
        var account = await fresh.Set<StorageAccount>().SingleAsync(a => a.Id == source.Account);
        await using var tx = await fresh.Database.BeginTransactionAsync();
        var share = await store.Create(account,true,"target","Hot",3);
        await fresh.SaveChangesAsync();
        var parent = await store.Put(account,share,"parent",null,"",null,false);
        await store.Put(account,share,"existing",[7],"",null,false);
        var choice = new StoragePolicies.TreeDestination(share.Id,1,parent.Path,"saved");
        Task<StoragePolicies.TreeReview> Preview(StoragePolicies.TreeDestination target, string session = "current") =>
            worker.PreviewTree(account,source.Image,source.Root,"backup",store,"operator",target,session);
        var review = await Preview(choice);
        Assert.Equal(3L,review.QuotaGiB);
        Assert.Equal((3L << 30)-1,review.AvailableBytes);
        Assert.NotEqual(review.Token,(await Preview(choice,"different")).Token);
        Assert.Equal(7L,(await Preview(new(null,7))).QuotaGiB);
        await Assert.ThrowsAsync<InvalidDataException>(() => Preview(new(null,5121)));
        await Assert.ThrowsAsync<InvalidDataException>(() => Preview(choice with { Collection = Guid.NewGuid() }));
        await Assert.ThrowsAsync<InvalidDataException>(() => Preview(choice with { Parent = "missing" }));
        await Assert.ThrowsAsync<InvalidDataException>(() => Preview(choice with { Parent = "", Leaf = "existing" }));
        var wrongService = await store.Create(account,false,"blobs","Private",0);
        await fresh.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => Preview(choice with { Collection = wrongService.Id }));
        await Assert.ThrowsAsync<InvalidDataException>(() => Preview(choice with { Leaf = "../escape" }));
        var oldId = share.Id;
        await fresh.Set<StorageCollection>().Where(c => c.Id == oldId).ExecuteDeleteAsync();
        share = await store.Create(account,true,"target","Hot",4);
        await fresh.SaveChangesAsync();
        await store.Put(account,share,"parent",null,"",null,false);
        await Assert.ThrowsAsync<InvalidDataException>(() => Preview(choice));
        choice = choice with { Collection = share.Id };
        var stale = await worker.CopyTree(account,source.Image,source.Root,"backup",store,"operator",review.Token,choice,"current");
        Assert.StartsWith("Rejected",stale.Result);
        account = await fresh.Set<StorageAccount>().SingleAsync(a => a.Id == source.Account);
        review = await Preview(choice);
        var result = await worker.CopyTree(account,source.Image,source.Root,"backup",store,"operator",review.Token,choice,"current");
        Assert.Equal("Copied",result.Result);
        Assert.Equal(stale.Id,result.RetryOf);
        await tx.CommitAsync();
        await using var restarted = Open();
        var file = await restarted.Set<StorageEntry>().SingleAsync(e => e.CollectionId == share.Id && e.Path == "parent/saved/item");
        Assert.Contains("training",file.Metadata);
        Assert.Equal(new byte[]{1,2},await new StorageObjects(restarted,clock,new(100)).Download(file,default));
    }

    [Theory]
    [InlineData("collection")]
    [InlineData("directory")]
    [InlineData("payload")]
    [InlineData("history")]
    [InlineData("quota")]
    public async Task StorageRecoveryTreeFailureSurvivesOuterCommit(string stage)
    {
        var source = await CreateDirectorySafeguard();
        await using var fresh = Open();
        var worker = new StoragePolicies(fresh,clock);
        var store = new StorageObjects(fresh,clock,new(100));
        var account = await fresh.Set<StorageAccount>().SingleAsync(a => a.Id == source.Account);
        await using var tx = await fresh.Database.BeginTransactionAsync();
        var choice = new StoragePolicies.TreeDestination(null,8);
        var review = await worker.PreviewTree(account,source.Image,source.Root,"backup",store,"operator",choice);
        var table = stage switch
        {
            "collection" => "StorageCollections",
            "directory" or "quota" => "StorageEntries",
            "payload" => "StoragePayloads",
            "history" => "StorageRecoveryEvents",
            _ => throw new ArgumentOutOfRangeException(nameof(stage))
        };
        var condition = stage == "history" ? " WHEN NEW.Result='Copied'" : "";
        var reached = false;
        var connection = (SqliteConnection)fresh.Database.GetDbConnection();
        connection.CreateFunction("mark_copy_stage", () => { reached = true; return 1; });
        // Table and condition come exclusively from the fixed fixture stages.
        var trigger = $"CREATE TEMP TRIGGER StopCopy BEFORE INSERT ON {table}{condition} BEGIN SELECT mark_copy_stage(); SELECT RAISE(ABORT,'stop'); END";
        if (stage == "quota")
            trigger = """
                CREATE TEMP TRIGGER FillQuota AFTER INSERT ON StorageEntries WHEN NEW.Path='tree'
                BEGIN SELECT mark_copy_stage(); UPDATE StorageEntries SET Length=8589934592 WHERE Id=NEW.Id; END
                """;
        await fresh.Database.ExecuteSqlRawAsync(trigger);
        var attempt = await worker.CopyTree(account,source.Image,source.Root,"backup",store,"operator",review.Token,choice);
        Assert.True(reached,stage);
        Assert.StartsWith("Failed",attempt.Result);
        await tx.CommitAsync();
        await using var restarted = Open();
        Assert.False(await restarted.Set<StorageCollection>().AnyAsync(c => c.AccountId == account.Id && c.Name == "backup"));
        Assert.Empty(await restarted.Set<StoragePayload>().ToListAsync());
        Assert.Empty(await restarted.Set<StorageEntry>().ToListAsync());
        Assert.False(await restarted.Set<StorageRecoveryEvent>().AnyAsync(e => e.ImageId == source.Image && e.Result == "Copied"));
        var failure = await restarted.Set<StorageRecoveryEvent>().SingleAsync(e => e.Id == attempt.Id);
        Assert.Null(failure.CopyTarget);
        Assert.True(await restarted.Set<StorageImage>().AnyAsync(i => i.Id == source.Image && i.Safeguard));
        Assert.Equal(2L,await restarted.Database.SqlQueryRaw<long>("SELECT SUM(Length) AS Value FROM StorageVault").SingleAsync());
        Assert.Equal(0,await restarted.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync());
    }

    [Fact]
    public async Task StorageRecoveryPayloadCapacityFailureAndFreshRetry()
    {
        var source = await CreateDirectorySafeguard();
        Guid failure;
        Guid targetId;
        Guid entry;
        string stale;
        const string caller = "Training Operator";
        var choice = new StoragePolicies.TreeDestination();
        await using (var fresh = Open())
        {
            var worker = new StoragePolicies(fresh,clock);
            var store = new StorageObjects(fresh,clock,new(16L << 20));
            var account = await fresh.Set<StorageAccount>().SingleAsync(a => a.Id == source.Account);
            await using var writer = await fresh.Database.BeginTransactionAsync();
            var target = await store.Create(account,true,"capacity","Hot",1);
            targetId = target.Id;
            await fresh.SaveChangesAsync();
            var file = await store.Put(account,target,"original",new byte[StorageObjects.UploadLimit],"",null,false);
            // Populate logical usage with distinct entries sharing one immutable fixture payload.
            for (var i = 1; i < 128; i++)
            {
                var reference = file.CopyTo(target.Id);
                reference.ObjectId = Guid.NewGuid();
                reference.Path = $"copy-{i}";
                reference.PathKey = StorageNames.Key(reference.Path,true);
                fresh.Add(reference);
            }
            await fresh.SaveChangesAsync();
            entry = Assert.Single(await worker.Safeguards(account.Id),e => !e.Directory).Entry;
            choice = choice with { Collection = targetId, Leaf = "saved" };
            var insufficient = await Assert.ThrowsAsync<InvalidDataException>(() =>
                worker.PreviewPayload(account,source.Image,entry,"",store,caller,1,"session",choice));
            Assert.Contains("logical capacity",insufficient.Message);
            target.QuotaBytes = 2L << 30;
            target.Version = Guid.NewGuid();
            await fresh.SaveChangesAsync();
            var review = await worker.PreviewPayload(account,source.Image,entry,"",store,caller,1,"session",choice);
            stale = review.Token;
            await fresh.Database.ExecuteSqlRawAsync("""
                CREATE TEMP TRIGGER StopPayload BEFORE INSERT ON StorageRecoveryEvents
                WHEN NEW.Result='Copied' BEGIN SELECT RAISE(ABORT,'copy interruption'); END
                """);
            var failed = await worker.CopyProtected(account,source.Image,entry,"",store,caller,1,stale,"session",choice);
            Assert.StartsWith("Failed",failed.Result);
            failure = failed.Id;
            await fresh.Database.ExecuteSqlRawAsync("DROP TRIGGER StopPayload");
            await writer.CommitAsync();
        }
        await using var restarted = Open();
        var retry = new StoragePolicies(restarted,clock);
        var objects = new StorageObjects(restarted,clock,new(16L << 20));
        var owner = await restarted.Set<StorageAccount>().SingleAsync(a => a.Id == source.Account);
        await using var tx = await restarted.Database.BeginTransactionAsync();
        Assert.False(await objects.Entries(targetId,targetId).AnyAsync(e => e.Path == "saved"));
        Assert.Equal((long)StorageObjects.UploadLimit,await restarted.Set<StoragePayload>().SumAsync(p => p.Length));
        var renewed = await retry.PreviewPayload(owner,source.Image,entry,"",objects,caller,1,"session",choice);
        Assert.Equal(failure,renewed.RetryOf);
        Assert.NotEqual(stale,renewed.Token);
        var success = await retry.CopyProtected(owner,source.Image,entry,"",objects,caller,1,renewed.Token,"session",choice);
        Assert.Equal("Copied",success.Result);
        Assert.Equal(failure,success.RetryOf);
        Assert.Equal(targetId,success.CopyTarget);
        Assert.Equal(renewed.Generation,success.SourceGeneration);
        Assert.Equal(new byte[]{1,2},await objects.Download(await objects.Entries(targetId,targetId).SingleAsync(e => e.Path == "saved"),default));
        await tx.CommitAsync();
    }

    [Fact]
    public async Task StorageUpgradeRecoveryAuthenticatedPreCopiesDirectory()
    {
        await PrepareHistoricalDatabase("20261230000100_StorageRecovery");
        var source = await CreateDirectorySafeguard();
        await SeedHistoricalDatabase();
        await using var fresh = Open();
        DatabaseInitializer.Initialize(fresh);
        var worker = new StoragePolicies(fresh,clock);
        var store = new StorageObjects(fresh,clock,new(100));
        await using var tx = await fresh.Database.BeginTransactionAsync();
        var account = await fresh.Set<StorageAccount>().SingleAsync(a => a.Id == source.Account);
        var review = await worker.PreviewTree(account,source.Image,source.Root,"backup",store,"operator");
        var copy = await worker.CopyTree(account,source.Image,source.Root,"backup",store,"operator",review.Token);
        Assert.Equal("Copied",copy.Result);
        Assert.Equal(review.Operation,copy.Correlation);
        await tx.CommitAsync();
    }

    [Fact]
    public async Task StorageUpgradeRecoveryLegacyPartialEvidencePermitsOnlyIntactPayload()
    {
        await PrepareHistoricalDatabase("20261230000100_StorageRecovery");
        var source = await CreateDirectorySafeguard(true);
        await SeedHistoricalDatabase();
        await using var fresh = Open();
        DatabaseInitializer.Initialize(fresh);
        var worker = new StoragePolicies(fresh,clock);
        var store = new StorageObjects(fresh,clock,new(100));
        await using var writer = await fresh.Database.BeginTransactionAsync();
        var account = await fresh.Set<StorageAccount>().SingleAsync(a => a.Id == source.Account);
        var image = await fresh.Set<StorageImage>().SingleAsync(i => i.Id == source.Image && i.AccountId == account.Id);
        var manifest = System.Text.Json.JsonSerializer.Deserialize<StoragePolicies.ImageData>(image.Manifest)!;
        var corrupt = Assert.Single(manifest.Entries,e => e.Path == "tree/item");
        await fresh.Database.ExecuteSqlInterpolatedAsync($"UPDATE StorageVault SET Bytes=X'0000' WHERE CollectionId={corrupt.CollectionId} AND PayloadId={corrupt.PayloadId}");
        var exclusions = new List<string>();
        var available = await worker.Safeguards(account.Id,exclusions);
        Assert.DoesNotContain(available,e => e.Entry == corrupt.Id);
        Assert.Contains(exclusions,e => e.Contains("checksum",StringComparison.Ordinal));
        await Assert.ThrowsAsync<InvalidDataException>(() => worker.PreviewTree(account,source.Image,source.Root,"backup",store,"operator"));
        var sibling = Assert.Single(available,e => e.Path == "sibling");
        var copied = await worker.CopyProtected(account,source.Image,sibling.Entry,"healthy",store,"operator");
        Assert.Equal("Copied",copied.Result);
        await writer.CommitAsync();
        await using var restarted = Open();
        Assert.Equal(image.Manifest,await restarted.Set<StorageImage>().Where(i => i.AccountId == account.Id && i.Id == source.Image).Select(i => i.Manifest).SingleAsync());
        Assert.Equal(2,await restarted.Database.SqlQuery<int>($"SELECT COUNT(*) AS Value FROM StorageVaultPins WHERE ImageId={source.Image}").SingleAsync());
    }

    [Fact]
    public async Task StorageUpgradeRecoveryLegacySafeguardRetainsPinsButCannotSupplyTrustedPaths()
    {
        await PrepareHistoricalDatabase("20261229000100_StorageContinuity");
        var account = await DataAccount("drlegacy104",new(){Redundancy="GRS"});
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var objects = new StorageObjects(db,clock,new(100));
            var c = await objects.Create(account,false,"original","Private",0);
            await db.SaveChangesAsync();
            await objects.Put(account,c,"a",[7],"",null,false);
            await new StoragePolicies(db,clock).Sync(account,null,objects);
            await tx.CommitAsync();
        }
        var old = await db.Set<StorageImage>().SingleAsync();
        await SeedHistoricalDatabase();
        await db.Database.ExecuteSqlRawAsync("UPDATE StorageImages SET Safeguard=1");
        await using var fresh = Open();
        DatabaseInitializer.Initialize(fresh);
        var worker = new StoragePolicies(fresh,clock);
        var explanations = new List<string>();
        Assert.Empty(await worker.Safeguards(account.Id,explanations));
        Assert.Contains("digest",Assert.Single(explanations),StringComparison.OrdinalIgnoreCase);
        var retained = await fresh.Set<StorageImage>().AsNoTracking().SingleAsync();
        Assert.True(retained.Safeguard);
        Assert.Null(retained.Digest);
        Assert.Equal(old.Manifest,retained.Manifest);
        Assert.Equal(old.Id,(await fresh.Set<StoragePin>().SingleAsync()).ImageId);
        Assert.Empty(await fresh.Set<StorageRecoveryEvent>().ToArrayAsync());
        await using var writer = await fresh.Database.BeginTransactionAsync();
        var operatorAccount = await fresh.Set<StorageAccount>().SingleAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => worker.PreviewTree(operatorAccount,old.Id,Guid.NewGuid(),
            "backup",new StorageObjects(fresh,clock,new(100)),"Training Operator"));
        await writer.CommitAsync();
    }

    [Fact]
    public async Task StorageUpgradeRecoveryPreservesContinuityEvidenceWithoutInventingIntegrity()
    {
        await PrepareHistoricalDatabase("20261229000100_StorageContinuity");
        var account = await DataAccount("drupgrade104",new(){Redundancy="GRS"});
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var objects = new StorageObjects(db,clock,new(100));
            var c = await objects.Create(account,false,"original","Private",0);
            await db.SaveChangesAsync();
            await objects.Put(account,c,"a",[7],"",null,false);
            await new StoragePolicies(db,clock).Sync(account,null,objects);
            await tx.CommitAsync();
        }
        var old = await db.Set<StorageImage>().SingleAsync();
        await SeedHistoricalDatabase();
        await using var fresh = Open();
        DatabaseInitializer.Initialize(fresh);
        var legacy = await fresh.Set<StorageImage>().SingleAsync();
        Assert.Null(legacy.Digest);
        Assert.Equal(old.Manifest,legacy.Manifest);
        Assert.Equal(old.Id,(await fresh.Set<StoragePin>().SingleAsync()).ImageId);
        Assert.Equal(new byte[]{7},(await fresh.Set<StoragePayload>().SingleAsync()).Bytes);
        Assert.Empty(await fresh.Set<StorageRecoveryEvent>().ToArrayAsync());
        Assert.Empty(await fresh.Database.GetPendingMigrationsAsync());
    }
}
