using AzureScope.Core.Management;
using AzureScope.Simulation.Iam;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using AzureScope.Web.Identity;

namespace AzureScope.Web.Pages;

[RequestSizeLimit(400000)]
public class CustomRolesModel(AzureScope.Web.Portal.PortalInventory inventory, IamService service, ResourceCommands commands):PageModel
{
    public AssignmentScope Target { get; private set; }=null!;
    public RoleDefinition? Editing {get;private set;}
    public Guid? Clone {get;private set;}
    public object Data {get;private set;}=null!;
    public async Task<IActionResult> OnGetAsync([FromRoute] Guid id,[FromRoute]Guid? role,Guid? clone)
    {
        try{Target=await service.Scope(id);}catch(IamError){return NotFound();}
        if(Target.Kind is not ("Subscription" or "Group") || !ModelState.IsValid)return BadRequest();
        var definitions=(await service.Definitions()).Where(x=>x.Visible(Target)).ToArray();
        Editing=definitions.SingleOrDefault(x=>x.Custom && x.Id==role);
        if(role!=null && (Editing==null || clone!=null) || clone!=null && !definitions.Any(x=>x.Id==clone))return NotFound();
        Clone=clone;
        Data=new{ scopes=await inventory.RoleScopes(),current=Target.ArmId,edit=role,clone,
            definitions=definitions.Select(r=>new{id=r.Id,doc=PortalRole.From(r,Target.ArmId)}),
            ops=Permissions.Operations.Select(o=>new{o.Id,o.Provider,o.Description,o.Data,o.Target})};
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] Guid id,[FromRoute]Guid? role,
        Guid? version,string operation,string? document)
    {
        if(!ModelState.IsValid || Request.Query.Count!=0 || !Request.HasFormContentType ||
            Request.Form.Files.Count!=0 || Request.Form.Any(x=>x.Value.Count!=1 || x.Key is not
            ("operation" or "version" or "document" or "__RequestVerificationToken")))return BadRequest();
        AssignmentScope scope;
        try{scope=await service.Scope(id);}catch(IamError){return NotFound();}
        var url=scope.IamUrl+"&view=roles";
        try
        {
            if(operation=="parse")return new JsonResult(PortalRole.Parse(document??""));
            if(operation is not ("save" or "validate" or "delete"))return BadRequest();
            var row=await commands.SaveRole(id,document??"",role,version,operation=="delete",operation=="validate");
            if(operation=="validate")return new JsonResult(PortalRole.Parse(row.Json));
            TempData["IamNotice"]=operation=="delete"?"Custom role deleted.":role==null?"Custom role created.":"Custom role updated.";
            return operation=="delete"?LocalRedirect(url):new JsonResult(new{url});
        }
        catch(IamError e)
        {
            if(operation!="delete")return new JsonResult(new{error=e.Message});
            TempData["IamError"]=e.Message;
            return LocalRedirect(url);
        }
    }
}
