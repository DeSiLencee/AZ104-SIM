using AzureScope.Core.Management;
using AzureScope.Simulation.Iam;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using AzureScope.Web.Identity;

namespace AzureScope.Web.Pages;

public class IamModel(IamService iam, ResourceCommands commands) : PageModel
{
    public AssignmentScope Target { get; private set; } = null!;
    public Dictionary<Guid,Candidate> Members { get; private set; } = [];
    public async Task<IActionResult> OnGetAsync([FromRoute]Guid id)
    {
        try { Target=await iam.Scope(id); }
        catch(IamError) { return NotFound(); }
        Members=await iam.Candidates();
        return Page();
    }
    public async Task<IActionResult> OnPostAsync([FromRoute] Guid id,string operation,string arm,
        Guid role,Guid[] principals,string? description,string[] selected,bool unrestricted)
    {
        if (!ModelState.IsValid || Request.Query.Count!=0 || Request.Form.Keys.Any(k=>k is not
            ("__RequestVerificationToken" or "operation" or "arm" or "role" or "principals" or "description"
            or "selected" or "unrestricted" or "assignmentType" or "duration" or "condition"))) return BadRequest();
        try { Target=await iam.Scope(id); }
        catch(IamError) { return NotFound(); }
        try
        {
            if (operation=="assign")
            {
                if(Request.Form["assignmentType"]!="Active" || Request.Form["duration"]!="Permanent" ||
                    Request.Form["condition"]!="None" || Request.Form["role"].Count!=1) return BadRequest();
                await commands.Assign(id,arm,role,principals,description,unrestricted);
                TempData["IamNotice"]=$"Added {principals.Length} role assignment(s).";
            }
            else if(operation=="remove")
            {
                var versions=new Dictionary<Guid,Guid>();
                foreach(var key in selected)
                {
                    var parts=key.Split(':');
                    if(parts.Length!=2||!Guid.TryParse(parts[0],out var assignment)||!Guid.TryParse(parts[1],out var version)
                        || !versions.TryAdd(assignment,version)) return BadRequest();
                }
                await commands.Remove(id,arm,versions);
                TempData["IamNotice"]=$"Removed {versions.Count} role assignment(s).";
            }
            else return BadRequest();
        }
        catch(IamError e) { TempData["IamError"]=e.Message; }
        return LocalRedirect(Target.AssignmentsUrl);
    }
}
