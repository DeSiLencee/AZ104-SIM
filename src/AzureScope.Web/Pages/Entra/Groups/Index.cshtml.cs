using AzureScope.Core.Identity;
using AzureScope.Simulation.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages.Entra.Groups;

public class IndexModel(GroupService service) : PageModel
{
    public GroupDirectory Data { get; private set; } = null!;
    public DirectoryGroup? Group { get; private set; }
    public DirectoryUser? Person { get; private set; }
    public string Section { get; private set; } = "";
    [BindProperty] public GroupInput Input { get; set; } = new();
    [BindProperty] public Guid Revision { get; set; }
    [BindProperty] public Guid[] Selected { get; set; } = [];
    [BindProperty] public Guid[] Samples { get; set; } = [];
    public Dictionary<string,bool>? Results { get; private set; }
    public DateTime Now => service.Now;
    async Task<bool> Load()
    {
        Data=await service.Read();
        var key=RouteData.Values["key"]?.ToString()?.ToLowerInvariant()??"";
        var section=RouteData.Values["section"]?.ToString()?.ToLowerInvariant();
        if (!Guid.TryParse(key,out var id))
        {
            Section=key;
            return section==null && key is "" or "create" or "deleted";
        }
        if (Request.Path.StartsWithSegments("/entra/users"))
        {
            Section="user";
            Person=Data.Users.GetValueOrDefault(id);
            return Person!=null;
        }
        Group=Data.Active.FirstOrDefault(g=>g.Id==id);
        Section=section??"overview";
        return Group!=null && (Section is "overview" or "properties" or "members" or "owners" or "memberships" ||
            Section=="dynamic-membership" && Group.Dynamic);
    }
    public async Task<IActionResult> OnGetAsync()
    {
        if (!await Load()) return NotFound();
        Revision=Data.Tenant.Version;
        if (Group!=null) Input=new(){Name=Group.Name,Description=Group.Description,Rule=Group.Rule,Membership=Group.Membership};
        return Page();
    }
    public async Task<IActionResult> OnPostAsync(string operation,Guid parent)
    {
        if (!await Load()) return NotFound();
        try
        {
            if (!ModelState.IsValid) throw new DirectoryError("Check the selected values.");
            if(operation=="Validate" && Section is "create" or "dynamic-membership" or "properties")
            {
                var rule=new MembershipRule(Input.Rule);
                Results=Data.Users.Values.Where(u=>Samples.Contains(u.Id)).ToDictionary(u=>u.Upn,rule.Matches);
                return Page();
            }
            string path=Request.Path.Value!;
            if (Section=="create" && operation=="Create")
                path="/entra/groups/"+(await service.Create(Input,Revision)).Id;
            else if (Section is "" or "deleted")
                await service.Lifecycle(operation,Selected,Revision);
            else if (Section is "memberships" or "user" && operation is "Add membership" or "Remove membership")
                await service.Change(parent,Revision,operation=="Add membership"?"Add members":"Remove members",
                    [Person?.Id??Group!.Id],Input);
            else if (Group!=null && operation=="Delete group")
            {
                await service.Lifecycle(operation,[Group.Id],Revision);
                path="/entra/groups";
            }
            else if (Group!=null)
            {
                if (operation=="Change membership type" && Section!="properties") return BadRequest();
                if (operation=="Properties" && Input.Membership!=Group.Membership)
                    throw new DirectoryError("Confirm the membership type change before saving.");
                await service.Change(Group.Id,Revision,operation,Selected,Input);
                if (operation is "Properties" or "Rule" or "Change membership type") path="/entra/groups/"+Group.Id;
            }
            else return BadRequest();
            TempData["Notice"]=operation+" completed.";
            return LocalRedirect(path);
        }
        catch(DirectoryError error)
        {
            if (Section is not ("create" or "properties" or "dynamic-membership"))
            {
                TempData["Notice"]=error.Message;
                return LocalRedirect(Request.Path.Value!);
            }
            ModelState.AddModelError("",error.Message);
            return Page();
        }
    }
}

public record Picker(GroupDirectory View,string Field,string Label,bool IncludeGroups,Guid[] Selected,Guid[]? Exclude=null);
