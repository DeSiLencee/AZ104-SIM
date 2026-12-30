using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Infrastructure;
using AzureScope.Web.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Web.Pages;

[RequestSizeLimit(StorageObjects.UploadLimit + 65536)]
public sealed class StorageBrowserModel(AppDbContext db, StorageObjects objects, StorageAccess access, TimeProvider clock, Portal.PortalInventory inventory) : PageModel
{
    public StorageAccount Account { get; private set; } = null!;
    public StorageCollection? Collection { get; private set; }
    public StorageView? Selected { get; private set; }
    public List<StorageCollection> Collections { get; private set; } = [];
    public List<StorageEntry> Rows { get; private set; } = [];
    public List<string> Folders { get; private set; } = [];
    public int HistoryOffset { get; private set; }
    public bool MoreHistory { get; private set; }
    public List<StorageView> History { get; private set; } = [];
    public Dictionary<string,Guid> CurrentVersions { get; private set; } = [];
    public List<StorageVersionProtection> Protections { get; private set; } = [];
    public List<StorageIndexTag> IndexTags { get; private set; } = [];
    public const string RestoreOperation = "restoreBlobRanges/action";
    public List<StorageRestore> Restores { get; private set; } = [];
    public bool Files { get; private set; }
    public string Folder { get; private set; } = "";
    public string ParentType => Files ? StorageAccess.Shares : StorageAccess.Containers;
    public Dictionary<Guid,string> DeliveryStatus { get; } = [];
    public List<StorageEntry> SecondaryRows { get; private set; } = [];
    public bool SecondaryIndex { get; private set; }
    public List<StorageCollection> RegionalCollections { get; private set; } = [];
    public bool RegionalEndpoint => !Files && !Hierarchical && Account.Settings.ReadAccess &&
        Account.Settings.Redundancy is ("GRS" or "GZRS");
    public Guid? SecondaryRevision { get; private set; }
    public bool Hierarchical => !Files && Account.Settings.Hns;
    public string ObjectType => Files ? StorageAccess.Files : StorageAccess.Blobs;
    public bool Can(string target, string verb) => access.Can(target, verb);
    public int Offset { get; private set; }
    public bool More { get; private set; }
    public string Search { get; private set; } = "";
    public DateTime Now => clock.GetUtcNow().UtcDateTime;
    public bool Premium => Files && Account.Settings.Kind == "FileStorage";
    public Guid? ServiceId { get; private set; }
    public bool Iam { get; private set; }
    public bool Desc { get; private set; }
    public string Section => Files ? "Classic file shares" : "Containers";
    public string Link(Guid? collection = null, Guid? view = null, string? folder = null, Guid? download = null,
        int offset = 0, string? search = null, bool desc = false, int historyOffset = 0) =>
        Url.Page("/StorageBrowser", new { id = Account.Id, service = Files ? "files" : "blobs", collection, view, folder, download, offset, search, desc, historyOffset })!;

    private async Task Load(Guid id, string service, Guid? collection)
    {
        access.RequireSession();
        Files = service switch { "files" => true, "blobs" => false, _ => throw Unavailable() };
        Account = await db.Set<StorageAccount>().AsNoTracking().Include(a => a.Group).SingleOrDefaultAsync(a => a.Id == id)
            ?? throw Unavailable();
        ServiceId = await db.Set<StorageServiceScope>().Where(s => s.AccountId == id && s.Files == Files).Select(s => (Guid?)s.Id).SingleOrDefaultAsync();
        await access.Load(id, ServiceId);
        if (Files ? Account.Settings is not ({ Performance: "Standard", Kind: "StorageV2" } or { Performance: "Premium", Kind: "FileStorage" }) :
            Account.Settings.Kind != "BlockBlobStorage" && Account.Settings.Performance != "Standard")
            throw Unavailable();
        if (collection.HasValue)
        {
            Collection = await db.Set<StorageCollection>().SingleOrDefaultAsync(c => c.Id == collection && c.AccountId == id && c.Files == Files)
                ?? throw Unavailable();
            if (Collection.Expires == null) await access.Load(id, Collection.Id);
            access.Require(ParentType, "read");
        }
    }

    private void RequireDataEndpoint()
    {
        if (Collection?.Protocol == "NFS" || Account.Settings.PublicAccess != "Enabled" || Account.Settings.Firewall.DefaultAction != "Allow")
            throw new ResourceAccessError("Unavailable", "Local content browsing requires SMB or Blob Storage and an enabled public endpoint allowing all networks.", 403);
    }

    private static ResourceAccessError Unavailable() => new("Unavailable", "The selected storage resource is unavailable.", 404);

    public async Task<IActionResult> OnGetAsync([FromRoute] Guid id, [FromRoute] string service, Guid? collection, Guid? view,
        string? folder, Guid? download, string? search, int offset, bool desc, int historyOffset, Guid? secondary)
    {
        try
        {
            await using var tx = db.Database.CurrentTransaction == null ? await db.Database.BeginTransactionAsync() : null;
            await Load(id, service, collection);
            if (Request.Query.ContainsKey("secondary") && (!secondary.HasValue || Request.Query["secondary"].Count != 1))
                throw Unavailable();
            if (secondary.HasValue && (!ModelState.IsValid ||
                !await db.Subscriptions.AnyAsync(s => s.Id == Account.Group.SubscriptionId && s.State == SubscriptionState.Enabled)))
                throw Unavailable();
            if (collection == null && secondary.HasValue)
            {
                if (!RegionalEndpoint || view.HasValue || ServiceId == null) throw Unavailable();
                RequireDataEndpoint();
                access.Require(ParentType,"read");
                access.Require(ObjectType,"read");
                Response.Headers.CacheControl = "private, no-store";
                var image = await db.Set<StorageImage>().AsNoTracking().SingleOrDefaultAsync(x =>
                    x.AccountId == id && !x.Safeguard && x.Digest != null) ?? throw Unavailable();
                if (!Infrastructure.StoragePolicies.ValidImage(image)) throw Unavailable();
                if (!await db.Set<StorageReplica>().AnyAsync(x => x.AccountId == id && x.Revision == secondary))
                    throw Unavailable();
                var data = System.Text.Json.JsonSerializer.Deserialize<Infrastructure.StoragePolicies.ImageData>(image.Manifest)
                    ?? throw Unavailable();
                RegionalCollections = data.Collections.Where(c => !c.Files && c.AccountId == id &&
                    c.ServiceId == ServiceId && c.Expires == null).OrderBy(c => c.Name).ToList();
                SecondaryIndex = true;
                SecondaryRevision = secondary;
                var ids = RegionalCollections.Select(c => c.Id).ToHashSet();
                var online = data.Views.Where(v => ids.Contains(v.CollectionId) &&
                    v.Kind is ("Live" or "Version" or "Blob snapshot")).Select(v => (v.CollectionId,v.Id)).ToHashSet();
                SecondaryRows = data.Entries.Where(e => online.Contains((e.CollectionId,e.ViewId)) &&
                    e.PayloadId.HasValue && e.Expires == null && e.Tier != "Archive" && e.PendingTier == null)
                    .OrderBy(e => e.Path).ToList();
                if (!download.HasValue) return Page();
                var item = SecondaryRows.SingleOrDefault(e => e.Id == download) ?? throw Unavailable();
                var bytes = await db.Set<StoragePayload>().Where(p => p.CollectionId == item.CollectionId && p.Id == item.PayloadId &&
                    db.Set<StoragePin>().Any(pin => pin.ImageId == image.Id && pin.CollectionId == p.CollectionId && pin.PayloadId == p.Id))
                    .Select(p => p.Bytes).SingleOrDefaultAsync();
                bytes ??= await db.Database.SqlQuery<byte[]>($"""
                    SELECT b.Bytes AS Value FROM StorageVault b JOIN StorageVaultPins p
                    ON b.CollectionId=p.CollectionId AND b.PayloadId=p.PayloadId
                    WHERE p.ImageId={image.Id} AND p.CollectionId={item.CollectionId} AND p.PayloadId={item.PayloadId}
                    """).SingleOrDefaultAsync();
                if (bytes == null || bytes.LongLength != item.Length || data.Checksums == null ||
                    !data.Checksums.TryGetValue(item.PayloadId!.Value,out var expected) ||
                    Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)) != expected) throw Unavailable();
                access.RequireSession();
                Response.Headers["X-Content-Type-Options"] = "nosniff";
                return File(bytes,"application/octet-stream",item.Path.Split('/')[^1]);
            }
            Search = search ?? "";
            Offset = Math.Clamp(offset, 0, 1000000);
            Desc = desc;
            if (Collection == null)
            {
                if (Request.Query["serviceIam"] == "true" && ServiceId.HasValue)
                {
                    access.Require(StorageAccount.ResourceType + (Files ? "/fileServices" : "/blobServices"), "read");
                    Iam = true;
                    ViewData["Title"] = "Access control (IAM)";
                    return Page();
                }
                if (view.HasValue || download.HasValue) throw Unavailable();
                var visibleIds = new List<Guid>();
                var inherited = access.Can(ParentType, "read");
                if (RegionalEndpoint && inherited && access.Can(ObjectType,"read") && Account.Settings.PublicAccess == "Enabled" &&
                    Account.Settings.Firewall.DefaultAction == "Allow")
                    SecondaryRevision = await db.Set<StorageReplica>().Where(r => r.AccountId == id)
                        .Select(r => (Guid?)r.Revision).SingleOrDefaultAsync();
                if (!inherited)
                    foreach (var child in await db.Set<StorageCollection>().Where(c => c.AccountId == id && c.Files == Files && c.Expires == null).Select(c => c.Id).ToListAsync())
                        if (await inventory.Read(child)) visibleIds.Add(child);
                var query = db.Set<StorageCollection>().Where(c => c.AccountId == id && c.Files == Files && (inherited || visibleIds.Contains(c.Id)) && c.Name.Contains(Search));
                Collections = await (desc ? query.OrderByDescending(c => c.Name) : query.OrderBy(c => c.Name))
                    .ThenBy(c => c.Id).Skip(Offset).Take(26).ToListAsync();
                More = Collections.Count == 26;
                if (More) Collections.RemoveAt(25);
            }
            else
            {
                if (Collection.Expires != null) throw Unavailable();
                Iam = Request.Query["iam"] == "true";
                if (Iam)
                {
                    ViewData["Title"] = "Access control (IAM)";
                    return Page();
                }
                RequireDataEndpoint();
                access.Require(ObjectType, "read");
                var views = db.Set<StorageView>().Where(v => v.CollectionId == Collection.Id);
                Selected = await views.SingleOrDefaultAsync(v => v.Id == (view ?? Collection.Id)) ?? throw Unavailable();
                var entries = objects.Entries(Collection.Id, Selected.Id);
                Infrastructure.StoragePolicies.ImageData? proof = null;
                if (!Files && !Hierarchical && Account.Settings.ReadAccess && Account.Settings.Redundancy is ("GRS" or "GZRS"))
                {
                    var regional = await db.Set<StorageImage>().AsNoTracking()
                        .SingleOrDefaultAsync(x => x.AccountId == id && !x.Safeguard);
                    var manifest = regional != null && Infrastructure.StoragePolicies.ValidImage(regional) ? regional.Manifest : null;
                    if (manifest != null)
                    {
                        SecondaryRevision = await db.Set<StorageReplica>().Where(r => r.AccountId == id)
                            .Select(r => (Guid?)r.Revision).SingleOrDefaultAsync();
                        var data = System.Text.Json.JsonSerializer.Deserialize<Infrastructure.StoragePolicies.ImageData>(manifest) ?? throw Unavailable();
                        proof = data;
                        if (data.Collections.Any(c => c.Id == Collection.Id && c.Expires == null))
                            SecondaryRows = data.Entries.Where(e => e.CollectionId == Collection.Id && e.PayloadId.HasValue &&
                                e.Expires == null && e.Tier != "Archive" && data.Views.Any(v => v.Id == e.ViewId &&
                                    v.CollectionId == e.CollectionId &&
                                    v.Kind is ("Live" or "Version" or "Blob snapshot"))).ToList();
                    }
                }
                if (secondary.HasValue)
                {
                    Response.Headers.CacheControl = "private, no-store";
                    if (!download.HasValue || secondary != SecondaryRevision || Selected.Id != Collection.Id)
                        throw Unavailable();
                    var item = SecondaryRows.SingleOrDefault(e => e.Id == download) ?? throw Unavailable();
                    var content = await db.Set<StoragePayload>().Where(p => p.CollectionId == item.CollectionId && p.Id == item.PayloadId)
                        .Select(p => p.Bytes).SingleOrDefaultAsync(HttpContext.RequestAborted) ?? throw Unavailable();
                    if (content.LongLength != item.Length) throw Unavailable();
                    if (proof?.Checksums == null || !proof.Checksums.TryGetValue(item.PayloadId!.Value,out var expectedHash) ||
                        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(content)) != expectedHash) throw Unavailable();
                    access.RequireSession();
                    Response.Headers["X-Content-Type-Options"] = "nosniff";
                    return File(content,"application/octet-stream",item.Path.Split('/')[^1]);
                }
                if (download.HasValue)
                {
                    var entry = await entries.SingleOrDefaultAsync(e => e.Id == download) ?? throw Unavailable();
                    var bytes = await objects.Download(entry, HttpContext.RequestAborted);
                    access.RequireSession();
                    Response.Headers["X-Content-Type-Options"] = "nosniff";
                    return File(bytes, "application/octet-stream", entry.Path.Split('/')[^1]);
                }
                Folder = folder ?? "";
                if (Folder.Length != 0) StorageNames.Key(Folder, Files);
                var prefix = Folder.Length == 0 ? "" : StorageNames.Key(Folder, Files) + "/";
                if ((Files || Hierarchical) && prefix.Length != 0 && !await entries.AnyAsync(e => e.PathKey == prefix.Substring(0,prefix.Length-1) && e.PayloadId == null))
                    throw Unavailable();
                var filtered = entries.Where(e => e.PathKey.Substring(0, prefix.Length) == prefix && e.Path.Contains(Search));
                int objectOffset = Offset;
                if (!Files && !Hierarchical)
                {
                    var suffixes = filtered.Select(e => e.Path.Substring(prefix.Length)).Where(path => path.Contains("/"));
                    var folders = suffixes.Select(path => path.Substring(0,path.IndexOf("/"))).Distinct();
                    var totalFolders = await folders.CountAsync();
                    Folders = await (desc ? folders.OrderByDescending(f => f) : folders.OrderBy(f => f)).Skip(Offset).Take(26).ToListAsync();
                    objectOffset = Math.Max(0, Offset-totalFolders);
                }
                filtered = filtered.Where(e => !e.PathKey.Substring(prefix.Length).Contains("/"));
                var space = 26 - Folders.Count;
                if (space > 0)
                    Rows = await (desc ? filtered.OrderByDescending(e => e.PathKey) : filtered.OrderBy(e => e.PathKey))
                        .Skip(objectOffset).Take(space).ToListAsync();
                if (Selected.Id != Collection.Id)
                {
                    var keys = Rows.Select(e => e.PathKey).ToArray();
                    CurrentVersions = await objects.Entries(Collection.Id,Collection.Id).Where(e => keys.Contains(e.PathKey))
                        .ToDictionaryAsync(e => e.PathKey,e => e.Version);
                }
                More = Rows.Count + Folders.Count == 26;
                if (More && Rows.Count > 0) Rows.RemoveAt(Rows.Count-1);
                else if (More) Folders.RemoveAt(25);
                if (!Files && !Hierarchical && access.Can(StorageAccess.Blobs + "/tags","read"))
                {
                    var ids = Rows.Select(e => e.Id).ToArray();
                    IndexTags = await db.Set<StorageIndexTag>().Where(t => ids.Contains(t.EntryId)).OrderBy(t => t.Key).ToListAsync();
                }
                if (!Files && Selected.Id == Collection.Id && Rows.Count > 0 &&
                    Can(StorageAccount.ResourceType + "/objectReplicationPolicies","read"))
                {
                    var link = await db.Set<StorageReplicationRule>().SingleOrDefaultAsync(r => r.SourceId == Collection.Id);
                    if (link != null)
                    {
                        var keys = Rows.Select(e => e.Path).ToArray();
                        var latest = await db.Set<StorageChange>().Where(change => change.CollectionId == link.SourceId &&
                            change.ViewId == link.SourceId && keys.Contains(change.Path) && change.Operation != "Properties")
                            .GroupBy(change => change.Path).Select(g => new { Path = g.Key, Position = g.Max(x => x.Sequence) })
                            .ToDictionaryAsync(x => x.Path,x => x.Position);
                        foreach (var blob in Rows.Where(b => b.Path.StartsWith(link.Prefix,StringComparison.Ordinal)))
                            DeliveryStatus[blob.Id] = !latest.TryGetValue(blob.Path,out var sequence) || sequence <= link.Cursor && blob.Created < link.Created
                                ? "Outside recorded delivery scope" : sequence > link.Cursor ? "Pending" : "Processed locally";
                    }
                }
                if (Account.Settings.ImmutableVersions && Selected.Kind == "Version")
                {
                    var ids = Rows.Select(e => e.Id).ToArray();
                    Protections = await db.Set<StorageVersionProtection>().Where(p => ids.Contains(p.EntryId)).ToListAsync();
                }
                HistoryOffset = Math.Clamp(historyOffset,0,1000000);
                History = await views.Where(v => v.Id != Collection.Id).OrderByDescending(v => v.Created).ThenBy(v => v.Id)
                    .Skip(HistoryOffset).Take(26).ToListAsync();
                MoreHistory = History.Count == 26;
                if (MoreHistory) History.RemoveAt(25);
            }
            if (!Files && Collection is { Expires: null, RestoreStart: not null, HoldTag: null } liveContainer &&
                Can(ObjectType,"write") && Can(ObjectType,"delete") && Can(StorageAccess.Blobs + "/tags","read") &&
                Can(ObjectType,"read") && Can(StorageAccount.ResourceType, RestoreOperation) &&
                Account.Settings.RestoreDays.HasValue)
                Restores = await db.Set<StorageRestore>().Where(r => r.CollectionId == liveContainer.Id && r.Caller == access.Caller)
                    .OrderByDescending(r => r.Boundary).Take(10).ToListAsync();
            ViewData["Title"] = Section;
            return Page();
        }
        catch (ResourceAccessError e) { return StatusCode(e.Status, e.Message); }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] Guid id, [FromRoute] string service, Guid? collection, Guid? view,
        Guid? entry, Guid? version, string action, string? name, string? option, long quota, string? folder,
        IFormFile? upload, bool confirm, string? metadata, Guid? destinationVersion, string? protocol, string? squash)
    {
        try
        {
            if (!ModelState.IsValid) return BadRequest("Invalid storage form.");
            byte[]? staged = null;
            if (action is "upload" or "replace")
            {
                await Load(id, service, collection);
                RequireDataEndpoint();
                access.Require(ObjectType, "write");
                if (upload == null || upload.Length > StorageObjects.UploadLimit) throw new InvalidDataException("Choose a file up to 8 MiB.");
                using var stream = upload.OpenReadStream();
                staged = await StorageContent.ReadBoundedAsync(stream, StorageObjects.UploadLimit, HttpContext.RequestAborted);
                if (staged.LongLength != upload.Length) throw new InvalidDataException("Incomplete upload.");
            }
            await using var tx = await db.Database.BeginTransactionAsync(HttpContext.RequestAborted);
            db.ChangeTracker.Clear();
            Collection = null;
            await Load(id, service, collection);
            if (!await db.Subscriptions.AnyAsync(s => s.Id == Account.Group.SubscriptionId && s.State == SubscriptionState.Enabled))
                throw new InvalidDataException("An enabled subscription is required.");
            if ((action is "previewRestore" or "applyRestore") && !Files && Collection is { Expires: null } container)
            {
                RequireDataEndpoint();
                await access.Load(id);
                access.Require(StorageAccount.ResourceType, RestoreOperation);
                if (action == "applyRestore") await db.GuardStorageManagement(id);
                await access.Load(id,container.Id);
                access.Require(ParentType,"read");
                access.Require(ObjectType,"read");
                access.Require(ObjectType,"write");
                access.Require(ObjectType,"delete");
                access.Require(StorageAccess.Blobs + "/tags","read");
                if (!DateTime.TryParseExact(option, new[] { "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm" }, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var utc) ||
                    action == "applyRestore" && (!confirm || entry == null)) return BadRequest("Enter UTC time and confirm the selected restore.");
                await objects.RecoverAt(Account,container,name ?? "",utc,access.Caller,action == "applyRestore" ? entry : null);
                if (action == "applyRestore")
                    db.ManagementEvents.Add(new ManagementEvent
                    {
                        SubscriptionId = Account.Group.SubscriptionId, GroupName = Account.Group.Name, Caller = access.Caller,
                        ResourceId = Account.ArmId, Operation = StorageAccount.ResourceType + "/" + RestoreOperation,
                        Status = "Succeeded", Detail = "Local block blob range restore."
                    });
            }
            else if (!Files && Collection is { Expires: null } protectedContainer && action is "setLegalHold" or "clearLegalHold")
            {
                var operation = action + "/action";
                access.Require(ParentType,operation);
                await db.GuardStorageManagement(id);
                if (!confirm || version == null) return BadRequest("Refresh and confirm the legal hold change.");
                await objects.ChangeContainerHold(Account,protectedContainer,version.Value,action == "setLegalHold" ? name ?? "" : null);
                Audit(operation);
            }
            else if (action == "create" && Collection == null)
            {
                access.Require(ParentType, "write");
                await db.GuardStorageManagement(id);
                Collection = await objects.Create(Account, Files, name ?? "", option ?? "", quota, protocol ?? "SMB");
                Collection.RootSquash = StorageObjects.SquashMode(Collection,squash);
                Collection.Metadata = StorageNames.ParseMetadata(metadata);
                Audit("write");
            }
            else if (Collection != null && action is "settings" or "deleteCollection" or "recover" or "purge")
            {
                string verb = action switch { "deleteCollection" or "purge" => "delete", "recover" when Files => "restore/action", _ => "write" };
                access.Require(ParentType, verb);
                await db.GuardStorageManagement(id,verb == "delete");
                if (Collection.Version != version) throw new InvalidDataException("Refresh the collection before saving.");
                if (action == "purge")
                {
                    if (!confirm || Collection.Expires == null || Collection.Expires > clock.GetUtcNow().UtcDateTime ||
                        !Files && Account.Settings.ImmutableVersions) throw new InvalidDataException("Only expired collections can be purged.");
                    if (await db.Set<StorageCollection>().Where(c => c.Id == Collection.Id && c.Version == version).ExecuteDeleteAsync() != 1)
                        throw Unavailable();
                }
                else if (action == "recover")
                {
                    if (Collection.Expires == null || Collection.Expires <= clock.GetUtcNow().UtcDateTime ||
                        await db.Set<StorageCollection>().AnyAsync(c => c.AccountId == id && c.Files == Files && c.Name == Collection.Name && c.Expires == null))
                        throw new InvalidDataException("Retention expired or the name is already in use.");
                    Collection.Expires = null;
                }
                else if (Collection.Expires != null) throw Unavailable();
                else if (action == "deleteCollection")
                {
                    if (Collection.HoldTag != null) throw new InvalidDataException("Clear the legal hold before deletion.");
                    if (await db.Set<StorageReplicationRule>().AnyAsync(r => r.SourceId == Collection.Id || r.DestinationId == Collection.Id))
                        throw new InvalidDataException("Remove the replication policy before deleting this container.");
                    if (!confirm || !Files && Account.Settings.ImmutableVersions) throw new InvalidDataException("Deletion requires confirmation and eligible content.");
                    await db.Set<RoleAssignment>().Where(a => a.CollectionId == Collection.Id).ExecuteDeleteAsync();
                    if ((Files ? Account.Settings.ShareDays : Account.Settings.ContainerDays) is int days)
                        Collection.Expires = clock.GetUtcNow().UtcDateTime.AddDays(days);
                    else if (await db.Set<StorageCollection>().Where(c => c.Id == Collection.Id && c.Version == version).ExecuteDeleteAsync() != 1)
                        throw Unavailable();
                }
                else
                {
                    StorageObjects.ValidateOptions(Account, Files, option ?? "", quota);
                    if (Premium && (quota << 30) < Collection.QuotaBytes)
                        throw new InvalidDataException("Reducing provisioned capacity is outside the local premium profile.");
                    if (Files && (quota << 30) < await objects.Entries(Collection.Id, Collection.Id).SumAsync(e => e.Length))
                        throw new InvalidDataException("Quota is below current usage.");
                    Collection.RootSquash = StorageObjects.SquashMode(Collection,squash);
                    if (metadata != null) Collection.Metadata = StorageNames.ParseMetadata(metadata);
                    Collection.Access = option!;
                    Collection.QuotaBytes = Files ? quota << 30 : 0;
                }
                Collection.Version = Guid.NewGuid();
                if (action != "purge") Audit(verb);
            }
            else if (Collection is { Expires: null } c)
                await ChangeObjects(c, view ?? c.Id, entry, version, action, name, option, folder, upload, staged, confirm, metadata, destinationVersion);
            else throw Unavailable();
            await db.SaveChangesAsync(HttpContext.RequestAborted);
            access.RequireSession();
            await tx.CommitAsync(HttpContext.RequestAborted);
            return LocalRedirect(Link(action is "recover" or "purge" or "deleteCollection" or "create" or "settings" or "setLegalHold" or "clearLegalHold" ? null : collection,
                folder: action is "deleteView" or "restore" ? null : folder));
        }
        catch (ResourceAccessError e) { return StatusCode(e.Status, e.Message); }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
        catch (DbUpdateException) { return StatusCode(409, "Storage changed. Refresh and try again."); }
    }

    private async Task ChangeObjects(StorageCollection c, Guid view, Guid? entry, Guid? version, string action, string? name,
        string? option, string? folder, IFormFile? upload, byte[]? bytes, bool confirm, string? metadata, Guid? destinationVersion)
    {
        RequireDataEndpoint();
        var verb = action is "delete" or "deleteView" ? "delete" : "write";
        if (Files && action is ("snapshot" or "deleteView"))
        {
                access.Require(ParentType, action == "deleteView" ? "delete" : "write");
            await db.GuardStorageManagement(c.AccountId,action == "deleteView");
        }
        else access.Require(ObjectType, verb);
        access.Require(ObjectType, "read");
        if (c.Id != view && action is not ("restore" or "deleteView" or "hold" or "retention" or "lockRetention")) throw Unavailable();
        if (!Files && Account.Settings.ImmutableVersions && action is not ("upload" or "replace" or "hold" or "retention" or "lockRetention" or "deleteView"))
            throw new InvalidDataException("This immutable-enabled account supports versioned uploads and previous-version protection.");
        if (action is not ("tier" or "completeRehydration") &&
            await db.Set<StorageReplicationRule>().AnyAsync(r => r.DestinationId == c.Id))
            throw new InvalidDataException("Writes to the replication destination are unavailable.");
        var selected = await db.Set<StorageView>().SingleOrDefaultAsync(v => v.CollectionId == c.Id && v.Id == view) ?? throw Unavailable();
        var row = entry.HasValue ? await objects.Entries(c.Id, view).SingleOrDefaultAsync(e => e.Id == entry) ?? throw Unavailable() : null;
        if (row != null && !version.HasValue) throw Unavailable();
        if (row != null && row.Version != version) throw new InvalidDataException("The object changed. Refresh and retry.");
        if (!Files && row is { PayloadId: null } && action is not ("move" or "delete" or "metadata"))
            throw Unavailable();
        var path = string.IsNullOrEmpty(folder) ? "" : folder + "/";
        switch (action)
        {
            case "upload" when row == null:
            case "mkdir" when row == null && (Files || Hierarchical):
                var leaf = name ?? upload?.FileName ?? "";
                if ((Files || Hierarchical) && leaf.Contains('/')) throw new InvalidDataException("Enter a single file or directory name.");
                await objects.Put(Account, c, path + leaf, bytes, upload?.ContentType ?? "", null, false);
                break;
            case "hold" or "retention" or "lockRetention" when !Files && row != null && confirm && option is "set" or "clear":
                if (action == "hold")
                {
                    access.Require(ParentType,"write");
                    await db.GuardStorageManagement(c.AccountId);
                }
                else access.Require(StorageAccess.Blobs,"immutableStorage/runAsSuperUser/action");
                int.TryParse(name,out var days);
                await objects.ProtectVersion(Account,c,row,action == "hold",option == "set",days,action == "lockRetention");
                break;
            case "removeTag" when !Files && !Hierarchical && row != null && confirm:
                access.Require(StorageAccess.Blobs + "/tags","write");
                access.Require(StorageAccess.Blobs + "/tags","read");
                var existingTag = await db.Set<StorageIndexTag>().SingleOrDefaultAsync(t => t.EntryId == row.Id && t.Key == name)
                    ?? throw Unavailable();
                db.Remove(existingTag);
                row.Version = Guid.NewGuid();
                break;
            case "tag" when !Files && !Hierarchical && row != null:
                access.Require(StorageAccess.Blobs + "/tags","write");
                StorageIndexTag.Validate(name ?? "",option ?? "");
                var tags = db.Set<StorageIndexTag>().Where(t => t.EntryId == row.Id);
                var tag = await tags.SingleOrDefaultAsync(t => t.Key == name);
                if (tag != null) tag.Value = option ?? "";
                else
                {
                    if (await tags.CountAsync() >= 10) throw new InvalidDataException("A blob supports up to ten index tags.");
                    db.Add(new StorageIndexTag { EntryId = row.Id, Key = name!, Value = option ?? "" });
                }
                row.Version = Guid.NewGuid();
                break;
            case "metadata" when row != null && row.Tier != "Archive":
                await objects.Metadata(Account,c,row,StorageNames.ParseMetadata(metadata));
                break;
            case "copy" when row?.PayloadId != null:
                await objects.Copy(Account,c,row,name ?? "",null);
                break;
            case "move" when (Files || Hierarchical) && row != null:
                access.Require(ObjectType, "delete");
                if (Hierarchical) access.Require(ObjectType,"move/action");
                if (row.PayloadId == null && !confirm) throw new InvalidDataException("Confirm moving the directory and its contents.");
                await objects.MoveTree(Account,c,row,name ?? "");
                break;
            case "replace" when row != null && confirm:
                await objects.Put(Account, c, row.Path, bytes, upload?.ContentType ?? "", version, true);
                break;
            case "delete" when row != null && confirm:
                await objects.Remove(Account, c, row);
                break;
            case "snapshot" when Files ? row == null : !Hierarchical && row?.PayloadId != null && row.Tier != "Archive":
                await objects.Capture(c, row, Files ? "Share snapshot" : "Blob snapshot");
                break;
            case "restore" when row != null && confirm:
                await objects.Restore(Account, c, row, destinationVersion);
                break;
            case "deleteView" when confirm && view != c.Id:
                await objects.RetireView(Account,c,selected);
                break;
            case "tier" when !Files && row?.PayloadId != null && Account.Settings.Performance == "Standard":
                if (option is not ("Hot" or "Cool" or "Cold" or "Archive") ||
                    option == "Archive" && Account.Settings.Redundancy is not ("LRS" or "GRS") ||
                    row.Tier == "Archive" && !confirm) throw new InvalidDataException("Choose an eligible tier. Confirm simulated rehydration to leave Archive.");
                if (row.PendingTier != null) throw new InvalidDataException("Complete the pending local rehydration first.");
                if (option == "Archive" && (row.PayloadId == null ||
                    await db.Set<StorageReplicationRule>().AnyAsync(r => r.SourceId == c.Id || r.DestinationId == c.Id)))
                    throw new InvalidDataException("The local replication profile requires online source and destination blobs.");
                if (row.Tier == "Archive" && option != "Archive") row.PendingTier = option;
                else row.Tier = option;
                row.Version = Guid.NewGuid();
                break;
            case "completeRehydration" when !Files && row is { Tier: "Archive", PendingTier: not null } && confirm:
                row.Tier = row.PendingTier;
                row.PendingTier = null;
                row.Version = Guid.NewGuid();
                break;
            default: throw new InvalidDataException("Select an available action and confirm the change.");
        }
    }

    private void Audit(string verb) => db.ManagementEvents.Add(new ManagementEvent
    {
        SubscriptionId = Account.Group.SubscriptionId, GroupName = Account.Group.Name, Caller = access.Caller,
        ResourceId = Account.ArmId + (Files ? "/fileServices/default/shares/" : "/blobServices/default/containers/") + Collection!.Name,
        Operation = ParentType + "/" + verb, Status = "Succeeded", Detail = "Local storage collection change."
    });
}
