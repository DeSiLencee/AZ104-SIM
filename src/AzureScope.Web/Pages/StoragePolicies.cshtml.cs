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
    public string Title => Replication ? "Object replication" : "Lifecycle management";
    private string Target => StorageAccount.ResourceType + (Replication ? "/objectReplicationPolicies" : "/managementPolicies");
    public List<StorageLifecycleRule> Rules { get; private set; } = [];
    public StorageLifecycleRule? Preview { get; private set; }
    public List<LifecycleCandidate> Candidates { get; private set; } = [];
    public List<(Guid Id, string Label)> Destinations { get; } = [];
    public List<StorageCollection> Sources { get; private set; } = [];
    public List<StorageReplicationRule> Links { get; private set; } = [];
    public int Advance { get; private set; }
    public bool Write => access.Can(Target,"write");
    public bool Delete => access.Can(Target,"delete");
    public bool ReadData => access.Can(StorageAccess.Containers,"read") && access.Can(StorageAccess.Blobs,"read");

    private async Task<StorageAccount> Resolve(Guid id, string verb)
    {
        access.RequireSession();
        var account = await db.Set<StorageAccount>().Include(a => a.Group).SingleOrDefaultAsync(a => a.Id == id) ?? throw StorageAccess.Denied();
        await access.Load(id);
        access.Require(Target, verb);
        if (verb != "read" && !await db.Subscriptions.AnyAsync(s => s.Id == account.Group.SubscriptionId && s.State == SubscriptionState.Enabled))
            throw new InvalidDataException("An enabled subscription is required.");
        if (account.Settings.Hns || account.Settings is not { Kind: "StorageV2", Performance: "Standard" })
            throw new InvalidDataException("This policy profile requires a flat standard GPv2 account.");
        return account;
    }

    private IQueryable<StorageCollection> Containers(Guid account) => db.Set<StorageCollection>()
        .Where(c => c.AccountId == account && !c.Files && c.Expires == null);

    public async Task<IActionResult> OnGetAsync([FromRoute] Guid id, [FromRoute] string kind, Guid? rule, int advance)
    {
        try
        {
            Replication = kind == "replication";
            if (!Replication && kind != "lifecycle") return NotFound();
            await using var tx = db.Database.CurrentTransaction == null ? await db.Database.BeginTransactionAsync() : null;
            Account = await Resolve(id, "read");
            if (Replication)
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
                    if (!ReadData) throw StorageAccess.Denied();
                    Preview = Rules.SingleOrDefault(r => r.Id == rule) ?? throw StorageAccess.Denied();
                    if (Preview.TagKey != null) access.Require(StorageAccess.Blobs + "/tags","read");
                    Advance = advance;
                    Candidates = await policies.Candidates(Account, Preview, advance).OrderBy(x => x.Collection.Name)
                        .ThenBy(x => x.Entry.Path).Take(100).ToListAsync();
                }
            }
            ViewData["Title"] = Title;
            return Page();
        }
        catch (ResourceAccessError e) { return StatusCode(e.Status, e.Message); }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] Guid id, [FromRoute] string kind, string action,
        Guid? rule, Guid? version, Guid? entry, Guid? revision, int advance, string? name, string? prefix, string? effect,
        string? scope, string? tagKey, string? tagValue, int days, bool enabled, bool confirm, Guid source, Guid destination)
    {
        try
        {
            if (!ModelState.IsValid) return BadRequest("Invalid policy form.");
            Replication = kind == "replication";
            if (!Replication && kind != "lifecycle") return NotFound();
            await using var tx = await db.Database.BeginTransactionAsync();
            string verb = action == "remove" ? "delete" : "write";
            Account = await Resolve(id, verb);
            if (Replication)
            {
                access.Require(StorageAccess.Containers, "read");
                var from = await Containers(id).SingleOrDefaultAsync(c => c.Id == source) ?? throw StorageAccess.Denied();
                var to = await db.Set<StorageCollection>().SingleOrDefaultAsync(c => c.Id == destination && !c.Files && c.Expires == null)
                    ?? throw StorageAccess.Denied();
                if (action == "copy")
                {
                    await access.Load(id,from.Id);
                    access.Require(StorageAccess.Blobs, "read");
                }
                var other = await Resolve(to.AccountId, verb);
                access.Require(StorageAccess.Containers, "read");
                StorageReplicationRule link;
                if (action == "save")
                    link = await policies.Connect(Account, from, other, to, prefix ?? "");
                else if (action is "copy" or "remove" && confirm)
                {
                    link = await db.Set<StorageReplicationRule>().SingleOrDefaultAsync(r => r.Id == rule && r.SourceId == source &&
                        r.DestinationId == destination) ?? throw StorageAccess.Denied();
                    if (action == "remove") db.Remove(link);
                    else
                    {
                        await access.Load(other.Id,to.Id);
                        access.Require(StorageAccess.Blobs, "write");
                        var key = StorageNames.Key(name ?? "", false);
                        var current = await objects.Entries(from.Id, from.Id).SingleOrDefaultAsync(e => e.PathKey == key);
                        if (!Account.Settings.Versioning || !Account.Settings.ChangeFeed || !other.Settings.Versioning ||
                            current == null || current.Created < link.Created || !key.StartsWith(link.Prefix, StringComparison.Ordinal) ||
                            await db.Set<StorageEntry>().AnyAsync(e => e.CollectionId == from.Id && e.ViewId != from.Id && e.PathKey == key) ||
                            await db.Set<StorageEntry>().AnyAsync(e => e.CollectionId == to.Id && e.PathKey == key))
                            throw new InvalidDataException("Select a new matching source blob with no history and an unused destination name.");
                        var bytes = await objects.Download(current, HttpContext.RequestAborted);
                        var copy = await objects.Put(other, to, current.Path, bytes, current.ContentType, null, false);
                        copy.Metadata = current.Metadata;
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
                var current = rule.HasValue ? await db.Set<StorageLifecycleRule>().SingleOrDefaultAsync(r => r.Id == rule && r.AccountId == id)
                    ?? throw StorageAccess.Denied() : new StorageLifecycleRule { AccountId = id };
                if (rule.HasValue && version != current.Version) return StatusCode(409, "Refresh the rule before changing it.");
                if (action == "execute" && rule.HasValue && confirm)
                {
                    if (!ReadData) throw StorageAccess.Denied();
                    access.Require(StorageAccess.Blobs, current.Action == "Delete" ? "delete" : "write");
                    if (current.TagKey != null) access.Require(StorageAccess.Blobs + "/tags","read");
                    var item = await policies.Candidates(Account, current, advance).SingleOrDefaultAsync(i => i.Entry.Id == entry && i.Entry.Version == revision);
                    if (item == null) return StatusCode(409, "Preview again. The object is no longer eligible.");
                    if (current.Action == "Delete" && item.Entry.ViewId != item.Collection.Id)
                    {
                        var historical = await db.Set<StorageView>().SingleAsync(v => v.CollectionId == item.Collection.Id && v.Id == item.Entry.ViewId);
                        await objects.RetireView(Account,item.Collection,historical);
                    }
                    else if (current.Action == "Delete") await objects.Remove(Account, item.Collection, item.Entry);
                    else { item.Entry.Tier = current.Action; item.Entry.Version = Guid.NewGuid(); }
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
                    current.Days = days;
                    current.Enabled = enabled;
                    Infrastructure.StoragePolicies.ValidateRule(Account.Settings, current);
                    if (!rule.HasValue) db.Add(current);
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
        ResourceId = account.ArmId + "/" + Target.Split('/')[^1] + "/" + suffix,
        Operation = Target + "/" + verb, Status = "Succeeded", Detail = "Local storage policy change."
    });
}
