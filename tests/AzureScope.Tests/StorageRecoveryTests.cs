using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Simulation.Iam;
using Microsoft.Data.Sqlite;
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
    public async Task StorageUpgradeRecoveryPreservesContinuityEvidenceWithoutInventingIntegrity()
    {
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
        await db.GetService<IMigrator>().MigrateAsync("20261229000100_StorageContinuity");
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
