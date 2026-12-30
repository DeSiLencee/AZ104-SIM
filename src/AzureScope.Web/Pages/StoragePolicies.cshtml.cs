using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Infrastructure;
using AzureScope.Web.Identity;
using AzureScope.Web.Portal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Web.Pages;

public sealed class StoragePoliciesModel(AppDbContext db, StorageAccess access, StorageObjects objects,
    Infrastructure.StoragePolicies policies, PortalInventory inventory) : PageModel
{
    public StorageAccount Account { get; private set; } = null!;
    public bool Replication { get; private set; }
    public bool Geographic { get; private set; }
    public StorageConversion? Conversion { get; private set; }
    public string? Proposed => Infrastructure.StoragePolicies.ZoneTarget(Account.Settings);
    public StoragePromotion? Promotion { get; private set; }
    public Infrastructure.StoragePolicies.Evaluation? Retention { get; private set; }
    public Infrastructure.StoragePolicies.TreeReview? DirectoryReview { get; private set; }
    public Infrastructure.StoragePolicies.PayloadReview? PayloadReview { get; private set; }
    public List<string> Exclusions { get; } = [];
    public List<StorageCollection> RecoveryDestinations { get; private set; } = [];
    public sealed record RecoveryInput(Guid Image, Guid Entry, Guid? Target, string? Name, string? Parent, string? Leaf, string Quota);
    public RecoveryInput? Correction { get; private set; }
    public bool Operator => access.Operator;
    public List<StorageRecoveryEvent> History { get; private set; } = [];
    public List<Infrastructure.StoragePolicies.ProtectedObject> Offline { get; private set; } = [];
    public bool CanFailover => access.Can(StorageAccount.ResourceType,"failover/action");
    public Infrastructure.StoragePolicies.IntervalReview? JournalInterval { get; private set; }
    public long? PendingEvents { get; private set; }
    public bool Initialized { get; private set; }
    public StorageReplica? Secondary { get; private set; }
    public string Title => Geographic ? "Redundancy" : Replication ? "Object replication" : "Lifecycle management";
    private string Target => Geographic ? StorageAccount.ResourceType : StorageAccount.ResourceType + (Replication ? "/objectReplicationPolicies" : "/managementPolicies");
    public List<StorageLifecycleRule> Rules { get; private set; } = [];
    public StorageLifecycleRule? Preview { get; private set; }
    public List<LifecycleCandidate> Candidates { get; private set; } = [];
    public List<(Guid Id, string Label)> Destinations { get; } = [];
    public List<StorageCollection> Sources { get; private set; } = [];
    public List<StorageAttempt> Attempts { get; private set; } = [];
    public List<StorageReplicationRule> Links { get; private set; } = [];
    public int Advance { get; private set; }
    public bool Write => access.Can(Target,"write");
    public bool Delete => access.Can(Target,"delete");
    public bool ReadData => access.Can(StorageAccess.Containers,"read") && access.Can(StorageAccess.Blobs,"read");

    private static void RequireEndpoint(StorageAccount account)
    {
        if (account.Settings.PublicAccess != "Enabled" || account.Settings.Firewall.DefaultAction != "Allow")
            throw StorageAccess.Denied();
    }

    private async Task<StorageAccount> Resolve(Guid id, string verb)
    {
        access.RequireSession();
        var account = await db.Set<StorageAccount>().Include(a => a.Group).SingleOrDefaultAsync(a => a.Id == id) ?? throw StorageAccess.Denied();
        await access.Load(id);
        access.Require(Target, verb);
        if (verb != "read" && !await db.Subscriptions.AnyAsync(s => s.Id == account.Group.SubscriptionId && s.State == SubscriptionState.Enabled))
            throw new InvalidDataException("An enabled subscription is required.");
        if (account.Settings.Hns && (!Geographic || account.Settings.Nfs || account.Settings.Sftp) || account.Settings is not { Kind: "StorageV2", Performance: "Standard" })
            throw new InvalidDataException("This policy profile requires a compatible Standard GPv2 account.");
        return account;
    }

    private IQueryable<StorageCollection> Containers(Guid account) => db.Set<StorageCollection>()
        .Where(c => c.AccountId == account && !c.Files && c.Expires == null);

    public async Task<IActionResult> OnGetAsync([FromRoute] Guid id, [FromRoute] string kind, Guid? rule, int advance, bool safeguards = false)
    {
        try
        {
            Replication = kind == "replication";
            Geographic = kind == "secondary";
            if (!Geographic && !Replication && kind != "lifecycle") return NotFound();
            await using var tx = db.Database.CurrentTransaction == null ? await db.Database.BeginTransactionAsync() : null;
            Account = await Resolve(id, "read");
            if (Geographic)
            {
                if (Account.Settings.Redundancy is not ("GRS" or "GZRS") && !(Account.Settings.Hns && Account.Settings.Redundancy == "LRS") && Proposed == null && !Account.Settings.ChangeFeed && !await db.Set<StorageRecoveryEvent>().AnyAsync(x => x.AccountId == id)) return NotFound();
                if (CanFailover || Write) History = await db.Set<StorageRecoveryEvent>().AsNoTracking().Where(x =>
                    x.AccountId == id && (Operator && Account.Settings.PublicAccess == "Enabled" && Account.Settings.Firewall.DefaultAction == "Allow" || x.EntryId == null && x.SourceEntry == null))
                    .OrderByDescending(x => x.Recorded).ThenByDescending(x => x.Id).ToListAsync();
                if (safeguards)
                {
                    Response.Headers.CacheControl = "private, no-store";
                    if (!Operator) throw StorageAccess.Denied();
                    RequireEndpoint(Account);
                    RecoveryDestinations = await db.Set<StorageCollection>().AsNoTracking().Where(c =>
                        c.AccountId == id && (!c.Files || c.Protocol == "SMB") && c.Expires == null)
                        .OrderBy(c => c.Name).ToListAsync();
                    Offline = await policies.Safeguards(id,Exclusions);
                }
                Conversion = await db.Set<StorageConversion>().SingleOrDefaultAsync(x => x.AccountId == id);
                Promotion = await db.Set<StoragePromotion>().SingleOrDefaultAsync(x => x.AccountId == id);
                Initialized = await db.Set<StorageImage>().AnyAsync(x => x.AccountId == id && !x.Safeguard && x.Digest != null);
                if (Operator && Account.Settings.ChangeFeed && ReadData && access.Can(StorageAccount.ResourceType + "/blobServices","write") &&
                    Account.Settings.PublicAccess == "Enabled" && Account.Settings.Firewall.DefaultAction == "Allow")
                    Retention = await policies.Evaluate(Account,objects);
                Secondary = await db.Set<StorageReplica>().SingleOrDefaultAsync(r => r.AccountId == id);
                if (Operator && Account.Settings.PublicAccess == "Enabled" && Account.Settings.Firewall.DefaultAction == "Allow" && Initialized && Secondary is { } checkpoint)
                {
                    JournalInterval = await policies.Availability(id,checkpoint.Cursor);
                    var owned = db.Set<StorageCollection>().Where(x => x.AccountId == id).Select(x => x.Id);
                    PendingEvents = await db.Set<StorageChange>().LongCountAsync(x => owned.Contains(x.CollectionId) && x.Sequence > checkpoint.Cursor);
                }
            }
            else if (Replication)
            {
                access.Require(StorageAccess.Containers, "read");
                Sources = await Containers(id).OrderBy(c => c.Name).ToListAsync();
                var sourceIds = Sources.Select(c => c.Id).ToArray();
                var links = await db.Set<StorageReplicationRule>().Where(r => sourceIds.Contains(r.SourceId)).ToListAsync();
                foreach (var other in (await inventory.Compute()).OfType<StorageAccount>().Where(a => a.Id != id))
                {
                    await access.Load(other.Id);
                    if (!access.Can(Target, "read") || !access.Can(StorageAccess.Containers, "read")) continue;
                    foreach (var c in await Containers(other.Id).OrderBy(c => c.Name).ToListAsync())
                    {
                        Destinations.Add((c.Id, other.Name + " / " + c.Name));
                        Links.AddRange(links.Where(r => r.DestinationId == c.Id));
                    }
                }
                await access.Load(id);
            }
            else
            {
                Rules = await db.Set<StorageLifecycleRule>().Where(r => r.AccountId == id).OrderBy(r => r.Name).ToListAsync();
                if (rule.HasValue)
                {
                    RequireEndpoint(Account);
                    if (!ReadData) throw StorageAccess.Denied();
                    Preview = Rules.SingleOrDefault(r => r.Id == rule) ?? throw StorageAccess.Denied();
                    if (Rules.Any(r => r.Enabled && r.TagKey != null)) access.Require(StorageAccess.Blobs + "/tags","read");
                    Advance = advance;
                    Candidates = await (await policies.Winning(Account, Preview, advance)).OrderBy(x => x.Collection.Name)
                        .ThenBy(x => x.Entry.Path).Take(100).ToListAsync();
                }
            }
            ViewData["Title"] = Title;
            if (Replication && Links.Count > 0 && ReadData && Operator)
            {
                var ids = Links.Select(x => x.Id).ToArray();
                Attempts = await db.Set<StorageAttempt>().Where(x => ids.Contains(x.RuleId))
                    .OrderByDescending(x => x.Recorded).ThenByDescending(x => x.Sequence).Take(50).ToListAsync();
            }
            return Page();
        }
        catch (ResourceAccessError e) { return StatusCode(e.Status, e.Message); }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] Guid id, [FromRoute] string kind, string action,
        Guid? rule, Guid? version, Guid? entry, Guid? revision, int advance, string? name, string? prefix, string? effect,
        string? scope, string? tagKey, string? tagValue, int days, bool enabled, bool confirm, Guid source, Guid destination, bool existing, Guid? checkpoint, bool creationAge, long? boundary, DateTimeOffset? since, long? evaluatedTicks, int? expected, string? acknowledgment, string? treeToken = null,
        Guid? targetShare = null, long quotaGiB = 1, string? parentDirectory = null, string? directoryName = null, string? retentionReview = null)
    {
        try
        {
            var reviewCopy = kind == "secondary" && action is "reviewTree" or "reviewPayload";
            if (!ModelState.IsValid && !reviewCopy) return BadRequest("Invalid policy form.");
            Replication = kind == "replication";
            Geographic = kind == "secondary";
            if (!Geographic && !Replication && kind != "lifecycle") return NotFound();
            await using var tx = await db.Database.BeginTransactionAsync();
            string verb = action == "remove" ? "delete" : "write";
            if (Geographic && action is ("planned" or "unplanned" or "complete" or "abandon"))
                verb = "failover/action";
            Account = await Resolve(id, verb);
            if (Geographic)
            {
                if (action is "reviewTree" or "copyTree" or "reviewPayload" or "copyProtected")
                {
                    if (!Operator) throw StorageAccess.Denied();
                    RequireEndpoint(Account);
                    Response.Headers.CacheControl = "private, no-store";
                    if (checkpoint == null || entry == null || version != Account.Version)
                        return BadRequest("Refresh the safeguard and select a destination.");
                    if (Request.Form.ContainsKey("retryOf")) return BadRequest("Retry attribution comes from the current review.");
                    if (targetShare is Guid targetId && !await db.Set<StorageCollection>().AnyAsync(c =>
                        c.Id == targetId && c.AccountId == id && c.Expires == null)) throw StorageAccess.Denied();
                    if (!await db.Set<StorageImage>().AnyAsync(i => i.Id == checkpoint && i.AccountId == id && i.Safeguard))
                        throw StorageAccess.Denied();
                    var selected = new Infrastructure.StoragePolicies.TreeDestination(targetShare,quotaGiB,parentDirectory ?? "",directoryName);
                    var generation = ((SessionIdentity)HttpContext.Items[IdentitySessionMiddleware.StateKey]!).Generation;
                    if (action is "reviewPayload" or "reviewTree")
                    {
                        try
                        {
                            if (!ModelState.IsValid) throw new InvalidDataException("Check the destination and enter a valid whole-number quota.");
                            if (action == "reviewPayload")
                                PayloadReview = await policies.PreviewPayload(Account,checkpoint.Value,entry.Value,name ?? "",objects,access.Caller,quotaGiB,generation,selected);
                            else
                                DirectoryReview = await policies.PreviewTree(Account,checkpoint.Value,entry.Value,name ?? "",objects,access.Caller,selected,generation);
                        }
                        catch (InvalidDataException error)
                        {
                            await policies.RecordRejectedReview(Account,checkpoint.Value,entry.Value,access.Caller,action == "reviewTree");
                            access.RequireSession();
                            Correction = new(checkpoint.Value,entry.Value,targetShare,name,parentDirectory,directoryName,
                                Request.Form["quotaGiB"].FirstOrDefault() ?? "1");
                            ModelState.AddModelError(string.Empty,error.Message);
                            Response.StatusCode = StatusCodes.Status400BadRequest;
                            var correctedPage = await OnGetAsync(id,kind,null,0,true);
                            access.RequireSession();
                            await tx.CommitAsync();
                            return correctedPage;
                        }
                        return await OnGetAsync(id,kind,null,0,true);
                    }
                    if (!confirm || acknowledgment != "copy" || treeToken == null)
                        return BadRequest("Review the copy, confirm and type copy.");
                    var outcome = action == "copyProtected"
                        ? await policies.CopyProtected(Account,checkpoint.Value,entry.Value,name ?? "",objects,access.Caller,quotaGiB,treeToken,generation,selected)
                        : await policies.CopyTree(Account,checkpoint.Value,entry.Value,name ?? "",objects,access.Caller,treeToken,selected,generation);
                    access.RequireSession();
                    await tx.CommitAsync();
                    TempData["RecoveryResult"] = outcome.Result + " · safeguard retained.";
                    return RedirectToPage(new { id,kind,safeguards = true });
                }
                if (!confirm || version != Account.Version) return BadRequest("Refresh and confirm the operation.");
                if (verb == "failover/action")
                {
                    await db.GuardStorageManagement(id);
                    if (action == "complete" && acknowledgment != "yes") return BadRequest("Type yes to confirm failover.");
                    if (action != "abandon" && !checkpoint.HasValue) return BadRequest("Select an initialized secondary.");
                    try
                    {
                        await policies.Failover(Account,checkpoint,revision,action,objects,access.Caller);
                    }
                    catch (InvalidDataException ex)
                    {
                        db.ChangeTracker.Clear();
                        var current = await Resolve(id,verb);
                        var now = DateTime.UtcNow;
                        db.Add(new StorageRecoveryEvent
                        {
                            AccountId = id, Caller = access.Caller, Action = action, Correlation = revision ?? Guid.NewGuid(),
                            Origin = current.Location, Region = current.Location, Before = current.Settings.Redundancy,
                            After = current.Settings.Redundancy, Requested = now, Recorded = now,
                            Result = ex.Message.Contains("refresh",StringComparison.OrdinalIgnoreCase) ?
                                "Rejected · stale request" : "Blocked · review prerequisites"
                        });
                        access.RequireSession();
                        await db.SaveChangesAsync();
                        await tx.CommitAsync();
                        return BadRequest(ex.Message);
                    }
                    if (action is "planned" or "unplanned" or "complete") Log(Account,verb,"failover");
                }
                else if (action == "expire" && boundary.HasValue)
                {
                    if (!Operator) throw StorageAccess.Denied();
                    RequireEndpoint(Account);
                    if (!ReadData) throw StorageAccess.Denied();
                    access.Require(StorageAccount.ResourceType + "/blobServices","write");
                    if (retentionReview == null) return BadRequest("Refresh the retention preview.");
                    var result = await policies.Evaluate(Account,objects,boundary,evaluatedTicks,expected,retentionReview);
                    TempData["Retention"] = $"{result.Eligible} local feed records expired at {result.At:u}.";
                }
                else if (action is "sync" or "rebuild")
                {
                    var replica = await db.Set<StorageReplica>().AsNoTracking().SingleOrDefaultAsync(x => x.AccountId == id);
                    if (checkpoint != replica?.Revision) return BadRequest("Refresh the regional checkpoint.");
                    var now = DateTime.UtcNow;
                    var attempt = new StorageRecoveryEvent
                    {
                        AccountId = id, Caller = access.Caller, Action = action, Correlation = Guid.NewGuid(),
                        Origin = Account.Location, Region = Account.Location, Before = Account.Settings.Redundancy,
                        After = Account.Settings.Redundancy, Requested = now, Recorded = now, Synced = replica?.Synced
                    };
                    await tx.CreateSavepointAsync("RegionalSync");
                    try
                    {
                        await policies.Sync(Account,checkpoint,objects,action == "rebuild");
                        await tx.ReleaseSavepointAsync("RegionalSync");
                        attempt.Result = action == "rebuild" ? "Rebuilt from current primary" : "Synchronized";
                        attempt.Synced = (await db.Set<StorageReplica>().SingleAsync(x => x.AccountId == id)).Synced;
                        db.Add(attempt);
                    }
                    catch (Exception ex) when (ex is InvalidDataException or DbUpdateException or Microsoft.Data.Sqlite.SqliteException)
                    {
                        await tx.RollbackToSavepointAsync("RegionalSync",CancellationToken.None);
                        await tx.ReleaseSavepointAsync("RegionalSync",CancellationToken.None);
                        db.ChangeTracker.Clear();
                        attempt.Result = ex is InvalidDataException && ex.Message.Contains("interval",StringComparison.Ordinal) ?
                            "History gap · rebuild required" : "Blocked · review primary and retry";
                        db.Add(attempt);
                        access.RequireSession();
                        await db.SaveChangesAsync();
                        await tx.CommitAsync();
                        return BadRequest(ex is InvalidDataException ? ex.Message : "Regional synchronization failed. The previous checkpoint is retained.");
                    }
                }
                else
                {
                    await db.GuardStorageManagement(id);
                    await policies.ConvertZones(Account,checkpoint,action);
                    Log(Account,verb,"conversion");
                }
            }
            else if (Replication)
            {
                access.Require(StorageAccess.Containers, "read");
                var from = await Containers(id).SingleOrDefaultAsync(c => c.Id == source) ?? throw StorageAccess.Denied();
                var to = await db.Set<StorageCollection>().SingleOrDefaultAsync(c => c.Id == destination && !c.Files && c.Expires == null)
                    ?? throw StorageAccess.Denied();
                if (action == "edit")
                {
                    RequireEndpoint(Account);
                    await access.Load(id,from.Id);
                    access.Require(StorageAccess.Blobs, "read");
                }
                var other = await Resolve(to.AccountId, verb);
                if (action is "save" or "edit" or "remove")
                {
                    await db.GuardStorageManagement(id,action == "remove");
                    await db.GuardStorageManagement(to.AccountId,action == "remove");
                }
                access.Require(StorageAccess.Containers, "read");
                StorageReplicationRule link;
                if (action == "save")
                {
                    link = await policies.Connect(Account, from, other, to, prefix ?? "", existing, since?.DateTime);
                }
                else if (action is "copy" or "remove" or "edit" && confirm)
                {
                    link = await db.Set<StorageReplicationRule>().SingleOrDefaultAsync(r => r.Id == rule && r.SourceId == source &&
                        r.DestinationId == destination) ?? throw StorageAccess.Denied();
                    if (action == "edit")
                    {
                        if (await db.Database.SqlQuery<int>($"""
                            SELECT COUNT(*) AS Value FROM StorageHistoryLoss WHERE CollectionId={from.Id} AND ThroughSequence>{link.Cursor}
                            """).SingleAsync() != 0)
                            throw new InvalidDataException("History is incomplete. Establish a new baseline before changing filters.");
                        if (link.Revision != version || await db.Set<StorageChange>().AnyAsync(e => e.CollectionId == from.Id &&
                            e.Sequence > link.Cursor && e.ViewId == from.Id && e.Operation != "Properties" &&
                            e.Path.Substring(0,link.Prefix.Length) == link.Prefix))
                            return StatusCode(409,"Process pending changes and refresh the policy before editing.");
                        var updated = prefix ?? "";
                        if (updated.Length > 1024 || updated.Any(char.IsControl) || updated == link.Prefix)
                            throw new InvalidDataException("Enter a different valid prefix.");
                        link.Revision = Guid.NewGuid();
                        link.Prefix = updated;
                        link.Cursor = await db.Set<StorageChange>().Where(e => e.CollectionId == from.Id)
                            .MaxAsync(e => (long?)e.Sequence) ?? 0;
                        await db.SaveChangesAsync();
                        await objects.CollectUnreferenced(from.Id);
                    }
                    else if (action == "remove")
                    {
                        if (version != link.Revision) return StatusCode(409, "Refresh the policy before removal.");
                        db.Remove(link);
                        await db.SaveChangesAsync();
                        await objects.CollectUnreferenced(from.Id);
                    }
                    else
                    {
                        if (version.HasValue ? link.Revision != version.Value : name == null)
                            return StatusCode(409,"Refresh the replication checkpoint.");
                        if (!version.HasValue && name != null)
                        {
                            await access.Load(id,from.Id);
                            access.Require(StorageAccess.Blobs,"read");
                            RequireEndpoint(Account);
                            var next = await db.Set<StorageChange>().Where(x => x.CollectionId == from.Id && x.ViewId == from.Id &&
                                x.Sequence > link.Cursor && x.Operation != "Properties" && x.Path.Substring(0,link.Prefix.Length) == link.Prefix)
                                .OrderBy(x => x.Sequence).FirstOrDefaultAsync();
                            if (next?.Path != name) throw new InvalidDataException("Refresh the pending changes.");
                        }
                        var previousCursor = link.Cursor;
                        await tx.CreateSavepointAsync("Delivery");
                        int count;
                        try
                        {
                            count = await policies.Deliver(objects,link,Account,from,other,to,HttpContext.RequestAborted);
                        }
                        catch (InvalidDataException ex) when (policies.LastAttempt is { } failure)
                        {
                            await tx.RollbackToSavepointAsync("Delivery");
                            db.ChangeTracker.Clear();
                            failure.PriorCursor = previousCursor;
                            failure.DestinationEntry = null;
                            failure.Result = failure.Result == "Missing history" ? failure.Result :
                                ex.Message.Contains("archiv",StringComparison.OrdinalIgnoreCase) ? "Archive" :
                                ex.Message.Contains("conflict",StringComparison.OrdinalIgnoreCase) ? "Conflict" :
                                ex.Message.Contains("limit",StringComparison.OrdinalIgnoreCase) ? "Capacity" : "Unavailable";
                            db.Add(failure);
                            access.RequireSession();
                            await db.SaveChangesAsync();
                            await tx.CommitAsync();
                            return BadRequest("Delivery failed. Check local attempts and retry from the last saved checkpoint.");
                        }
                        if (previousCursor == link.Cursor) throw new InvalidDataException("No pending changes for the selected revision.");
                        TempData["Delivery"] = $"{count} matching changes processed in this local batch.";
                    }
                }
                else return BadRequest("Confirm the policy change.");
                if (action != "copy")
                {
                    Log(other, verb, link.Id.ToString());
                    Log(Account, verb, link.Id.ToString());
                }
            }
            else
            {
                if (action is "save" or "remove")
                    await db.GuardStorageManagement(id,action == "remove");
                var current = rule.HasValue ? await db.Set<StorageLifecycleRule>().SingleOrDefaultAsync(r => r.Id == rule && r.AccountId == id)
                    ?? throw StorageAccess.Denied() : new StorageLifecycleRule { AccountId = id };
                if (rule.HasValue && version != current.Version) return StatusCode(409, "Refresh the rule before changing it.");
                if (action == "execute" && rule.HasValue && confirm)
                {
                    RequireEndpoint(Account);
                    if (!ReadData) throw StorageAccess.Denied();
                    access.Require(StorageAccess.Blobs, current.Action == "Delete" ? "delete" : "write");
                    if (await db.Set<StorageLifecycleRule>().AnyAsync(r => r.AccountId == id && r.Enabled && r.TagKey != null)) access.Require(StorageAccess.Blobs + "/tags","read");
                    var item = await (await policies.Winning(Account, current, advance)).SingleOrDefaultAsync(i => i.Entry.Id == entry && i.Entry.Version == revision);
                    if (item == null) return StatusCode(409, "Preview again. The object is no longer eligible.");
                    if (current.Action == "Delete" && item.Entry.ViewId != item.Collection.Id)
                    {
                        var historical = await db.Set<StorageView>().SingleAsync(v => v.CollectionId == item.Collection.Id && v.Id == item.Entry.ViewId);
                        await objects.RetireView(Account,item.Collection,historical);
                    }
                    else if (current.Action == "Delete") await objects.Remove(Account, item.Collection, item.Entry);
                    else
                    {
                        item.Entry.Tier = current.Action;
                        item.Entry.Version = Guid.NewGuid();
                    }
                }
                else if (action == "remove" && rule.HasValue && confirm) db.Remove(current);
                else if (action == "save")
                {
                    current.Name = name ?? "";
                    current.Prefix = prefix ?? "";
                    current.Scope = scope ?? "Current";
                    current.TagKey = string.IsNullOrEmpty(tagKey) ? null : tagKey;
                    current.TagValue = current.TagKey == null ? null : tagValue ?? "";
                    current.Action = effect ?? "";
                    current.CreationAge = creationAge;
                    current.Days = days;
                    current.Enabled = enabled;
                    Infrastructure.StoragePolicies.ValidateRule(Account.Settings, current);
                    if (!rule.HasValue)
                    {
                        if (await db.Set<StorageLifecycleRule>().CountAsync(r => r.AccountId == id) >= 100)
                            throw new InvalidDataException("A policy supports up to 100 rules.");
                        db.Add(current);
                    }
                    current.Version = Guid.NewGuid();
                }
                else return BadRequest("Confirm the selected rule operation.");
                if (action != "execute") Log(Account, verb, "default");
            }
            await db.SaveChangesAsync();
            access.RequireSession();
            await tx.CommitAsync();
            return RedirectToPage(new { id, kind });
        }
        catch (ResourceAccessError e) { return StatusCode(e.Status, e.Message); }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
        catch (DbUpdateException) { return StatusCode(409, "The policy conflicts with current storage state."); }
    }

    private void Log(StorageAccount account, string verb, string suffix) => db.ManagementEvents.Add(new ManagementEvent
    {
        Caller = access.Caller, SubscriptionId = account.Group.SubscriptionId, GroupName = account.Group.Name,
        ResourceId = Geographic ? account.ArmId : account.ArmId + "/" + Target.Split('/')[^1] + "/" + suffix,
        Operation = Target + "/" + verb, Status = "Succeeded", Detail = "Local storage policy change."
    });
}
