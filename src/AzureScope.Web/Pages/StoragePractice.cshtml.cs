using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Compute;
using AzureScope.Web.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace AzureScope.Web.Pages;

[ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
public sealed class StoragePracticeModel(AppDbContext db, StorageAccess access, TimeProvider clock) : PageModel
{
    public StorageAccount Account { get; private set; } = null!;
    public StoragePractice Lab { get; private set; } = new();
    public List<StorageCollection> Resources { get; private set; } = [];
    public StorageCollection? Selected { get; private set; }
    public string? Outcome { get; private set; }
    public bool Operator => access.Operator;
    public DateTimeOffset Now => clock.GetUtcNow();
    public string Section { get; private set; } = "";
    public string Link(string lesson) => Account.Route + "/practice/" + lesson;

    private async Task Resolve(Guid id,string lesson,Guid? scope)
    {
        Section = lesson switch
        {
            "keys" => "Access keys", "sas" => "Shared access signature", "policy" => "Access policy",
            "files" => "Identity-based access", "transfer" => "Storage Explorer and AzCopy",
            "encryption" => "Customer-managed keys", _ => throw StorageAccess.Denied()
        };
        access.RequireSession();
        await access.Load(id);
        access.Require(StorageAccount.ResourceType,"read");
        if (!Operator && lesson != "files" && lesson != "encryption") throw StorageAccess.Denied();
        Account = await db.Set<StorageAccount>().Include(a => a.Group).SingleOrDefaultAsync(a => a.Id == id)
            ?? throw StorageAccess.Denied();
        Lab = StoragePractice.Load(Account);
        if (lesson == "encryption") return;
        if (lesson == "keys") return;
        if (!Operator && scope == null) return;
        if (scope.HasValue) await access.Load(id,scope);
        if (!Operator) access.Require(StorageAccess.Shares,"read");
        var accessAll = Operator;
        Resources = await db.Set<StorageCollection>().Where(c => c.AccountId == id && c.Expires == null && (!c.Files || c.Protocol == "SMB") &&
            (lesson != "files" || c.Files) && (accessAll || c.Id == scope))
            .OrderBy(c => c.Name).ToListAsync();
        if (scope.HasValue) Selected = Resources.SingleOrDefault(c => c.Id == scope) ?? throw StorageAccess.Denied();
    }

    public async Task<IActionResult> OnGetAsync([FromRoute] Guid id,[FromRoute] string lesson,Guid? scope)
    {
        try
        {
            await Resolve(id,lesson,scope);
            return Page();
        }
        catch (ResourceAccessError error) { return StatusCode(error.Status,error.Message); }
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] Guid id,[FromRoute] string lesson,Guid? scope,Guid version,string action,
        int slot,string? kind,string? policy,string? rights,DateTimeOffset? start,DateTimeOffset? end,
        string? ip,bool http,Guid ticket,string? operation,string? directory,bool acl,bool identity,bool vault,
        bool permission,string? command,string? method,string? destination,string? shareRole)
    {
        try
        {
            await using var writer = await db.Database.BeginTransactionAsync();
            await Resolve(id,lesson,scope);
            if (!ModelState.IsValid || version != Account.Version) return BadRequest("Refresh and check the submitted fields.");
            var settings = Account.Settings;
            var now = Now;
            var changed = false;
            var resource = Selected;
            if (lesson == "encryption" && action == "check")
                Outcome = !vault ? "Choose a Key Vault key with recovery protection and purge protection." :
                    !identity ? "Assign a managed identity to Storage." :
                    !permission ? "Grant the identity get, wrapKey and unwrapKey on the key." :
                    "Ready to select the key. The identity can wrap and unwrap the account encryption key.";
            else if (lesson == "files" && action == "diagnose" && resource != null)
                Outcome = Lab.Directory == null ? "Configure a directory source first." :
                    (Operator ? shareRole != "Contributor" && !(shareRole == "Reader" && operation == "read") :
                        !access.Can(StorageAccess.Files,operation == "read" ? "read" : "write")) ? "Denied by share RBAC. Review inherited grants." :
                    !acl ? "Ordinary SMB scenario denied by directory permissions. Privileged roles can override ACLs." :
                    "Allowed in the share and directory scenario.";
            else
            {
                if (!Operator) throw StorageAccess.Denied();
                if (!await db.Subscriptions.AnyAsync(s => s.Id == Account.Group.SubscriptionId && s.State == SubscriptionState.Enabled))
                    return BadRequest("Select an enabled subscription.");
                var terms = new StoragePractice.Grant(rights ?? "",start ?? now,end ?? now.AddHours(1));
                switch (lesson,action)
                {
                    case ("keys","rotate"):
                        Lab.Rotate(slot);
                        Outcome = $"Regenerated key{slot}.";
                        changed = true;
                        break;
                    case ("keys","switch"):
                        Lab.Switch(slot);
                        changed = true;
                        break;
                    case ("files","configure") when directory is "AD DS" or "Microsoft Entra Domain Services" or "Microsoft Entra Kerberos":
                        Lab.Directory = directory;
                        Outcome = "Identity source saved for the SMB exercise.";
                        changed = true;
                        break;
                    case ("policy","save" or "remove") when resource != null:
                        Lab.Edit(resource.Id,policy ?? "",action == "remove" ? null : terms);
                        changed = true;
                        Outcome = "Policy updated. Evaluate the same service SAS again.";
                        break;
                    case ("sas","issue") when resource != null:
                        if (ip != null && (!System.Net.IPAddress.TryParse(ip,out var parsed) ||
                            parsed.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || parsed.ToString() != ip))
                            return BadRequest("Enter one IPv4 address.");
                        if (kind != "User delegation" && !settings.SharedKey)
                            return BadRequest("Allow storage account key access or use user delegation.");
                        Lab.Issue(kind ?? "",resource,slot,policy,terms,!http,ip,now);
                        changed = true;
                        Outcome = "Generated the first token in the list.";
                        break;
                    case ("sas","revoke"):
                        Lab.Delegation = Guid.NewGuid();
                        changed = true;
                        Outcome = "Previous delegation keys revoked.";
                        break;
                    case ("transfer","connect") when method == "Entra":
                        Outcome = "Connected with the current training identity. Open Containers to upload or download.";
                        break;
                    case ("transfer","connect") when method == "Key":
                        Outcome = Lab.ClientResult(settings.SharedKey);
                        break;
                    case ("transfer","copy") when resource is { Files:false }:
                        if (command != "copy") Outcome = "Choose copy to transfer one blob without comparing directories.";
                        else if (!Resources.Any(c => !c.Files && c.Name == destination && c.Id != resource.Id))
                            Outcome = "Select another active destination container.";
                        else Outcome = "Copy plan accepted. The destination receives a copy and the source remains available.";
                        break;
                    case ("sas" or "transfer","test") when resource != null:
                        var token = Lab.Tickets.SingleOrDefault(t => t.Id == ticket) ?? throw StorageAccess.Denied();
                        Outcome = Lab.Check(token,resource,operation ?? "",start ?? now,!http,ip,settings.SharedKey);
                        break;
                    default: return BadRequest("Select an applicable operation and resource.");
                }
            }
            if ((lesson is "transfer" or "sas") && (action is "connect" or "test") && settings.Secure && http)
                Outcome = "Denied · secure transfer required.";
            if ((lesson is "transfer" or "files" or "sas") && (action is "connect" or "test" or "diagnose" or "copy") &&
                (settings.PublicAccess != "Enabled" || settings.Firewall.DefaultAction != "Allow"))
                Outcome = "Denied · the public exercise client is blocked by networking.";
            if (changed)
            {
                Lab.Save(Account);
                await db.SaveChangesAsync();
            }
            access.RequireSession();
            await writer.CommitAsync();
            return Page();
        }
        catch (ResourceAccessError error) { return StatusCode(error.Status,error.Message); }
        catch (InvalidDataException error) { return BadRequest(error.Message); }
        catch (DbUpdateException) { return StatusCode(409,"Refresh the storage account."); }
    }
}
