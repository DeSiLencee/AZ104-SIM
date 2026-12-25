using AzureScope.Core.Management;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AzureScope.Simulation.Iam;

public record PermissionSet(string[] Actions,string[] NotActions,string[] DataActions,string[] NotDataActions);
public record RoleProperties(string RoleName,string Description,string[] AssignableScopes,PermissionSet[] Permissions);
public record PortalRole(RoleProperties Properties)
{
    static readonly JsonSerializerOptions Format=new()
    {
        PropertyNamingPolicy=JsonNamingPolicy.CamelCase,MaxDepth=12,
        UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties=false,RespectNullableAnnotations=true,RespectRequiredConstructorParameters=true
    };
    public string Export()=>JsonSerializer.Serialize(this,Format);
    public static PortalRole Parse(string json)
    {
        if(string.IsNullOrEmpty(json)||Encoding.UTF8.GetByteCount(json)>262144)
            throw new IamError("Choose a JSON document up to 256 KiB.");
        try
        {
            var result=JsonSerializer.Deserialize<PortalRole>(json,Format)??throw new JsonException();
            var p=result.Properties;
            if(p.Permissions.Any(b=>b==null) || p.AssignableScopes.Any(s=>string.IsNullOrWhiteSpace(s)))throw new JsonException();
            return result;
        }
        catch(JsonException){throw new IamError("Invalid portal JSON. Check properties, types, duplicate fields and immutable metadata.");}
    }

    public static RoleDefinition Resolve(CustomRole role)
    {
        var p=Parse(role.Json).Properties;
        var definition=JsonSerializer.SerializeToElement(new{
            name=role.Id,id=role.ArmId,roleType="CustomRole",p.RoleName,p.Description,p.AssignableScopes,p.Permissions
        },Format);
        return new("None","",definition,role.Version);
    }
    public static PortalRole From(RoleDefinition role,string initialScope)
    {
        return new(new RoleProperties(role.Name,role.Description,role.Custom?role.Scopes:[initialScope],
            role.Definition.GetProperty("permissions").Deserialize<PermissionSet[]>(Format)!));
    }

    static readonly Lazy<string[]> Additional=new(()=>{
        using var reader=new StreamReader(typeof(PortalRole).Assembly.GetManifestResourceStream("VerifiedExpressions")!);
        return reader.ReadToEnd().Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
    });
    static bool Supported(string expression,bool data)
    {
        if(string.IsNullOrEmpty(expression)||expression.Length>512 || expression.Count(c=>c=='*')>1)return false;
        if(expression.Contains('*') && expression.Split('/').Any(part=>part.Contains('*') && part!="*"))return false;
        if(Permissions.Operations.Any(o=>o.Data==data && Permissions.Matches(expression,o.Id)))return true;
        if(Additional.Value.Any(s=>s[0]==(data?'D':'M') &&
            (expression.Contains('*')?Permissions.Matches(expression,s[2..]):expression.Equals(s[2..],StringComparison.OrdinalIgnoreCase))))return true;
        // A built-in source can contain verified operations beyond the standalone evaluator.
        var keys=data?new[]{"dataActions","notDataActions"}:new[]{"actions","notActions"};
        return Catalog.Roles.Any(role=>role.Definition.GetProperty("permissions").EnumerateArray()
            .Any(block=>keys.Any(k=>block.GetProperty(k).EnumerateArray().Any(x=>
                string.Equals(expression,x.GetString(),StringComparison.OrdinalIgnoreCase)))));
    }
    public void Validate(IEnumerable<string> available)
    {
        var p=Properties;
        if(string.IsNullOrWhiteSpace(p.RoleName)||p.RoleName.Length>512||p.RoleName.Trim()!=p.RoleName||p.RoleName.Any(char.IsControl))
            throw new IamError("Enter a unique name of 1–512 characters without control characters or surrounding spaces.");
        if(p.Description.Length>2048)throw new IamError("Use at most 2,048 description characters.");
        var choices=available.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if(p.AssignableScopes.Length is <1 or >2000 || p.AssignableScopes.Any(s=>!choices.Remove(s)))
            throw new IamError("Select distinct existing subscriptions or resource groups in this tenant.");
        if(p.Permissions.Length is <1 or >64 || !p.Permissions.Any(x=>x.Actions.Length+x.DataActions.Length>0))
            throw new IamError("Include a positive permission in up to 64 blocks.");
        int count=0;
        foreach(var b in p.Permissions)
        foreach(var (values,data) in new[]{(b.Actions,false),(b.NotActions,false),(b.DataActions,true),(b.NotDataActions,true)})
        {
            if((count+=values.Length)>2048)
                throw new IamError("Use at most 2,048 permissions.");
            if(values.Distinct(StringComparer.OrdinalIgnoreCase).Any(x=>!Supported(x,data)))throw new IamError("Unsupported permission expression or wrong plane. Use verified permissions or matching single-star patterns.");
        }
    }
}

public sealed partial class IamService
{
    public const string DefinitionWrite="Microsoft.Authorization/roleDefinitions/write";
    public const string DefinitionDelete="Microsoft.Authorization/roleDefinitions/delete";
    internal Task<List<string>> DefinitionDependencies(Guid tenant, Guid role) => assignments.DefinitionDependencies(tenant, role);
    internal Task<IReadOnlyList<ResourceGroup>> GroupsIn(Guid subscription) => management.Groups([subscription]);


    public async Task<RoleDefinition[]> Definitions()
    {
        var tenant=await directory.Tenant();
        return Catalog.Roles.Concat((await assignments.Definitions(tenant.Id)).Select(PortalRole.Resolve)).ToArray();
    }

    public async Task<Dictionary<string,string>> Choices()
    {
        var tenant=await directory.Tenant();
        var subs=(await management.Subscriptions()).Where(s=>s.TenantId==tenant.Id && s.State!=SubscriptionState.Deleted).ToArray();
        var names=subs.ToDictionary(s=>"/subscriptions/"+s.Id,s=>s.Name,StringComparer.OrdinalIgnoreCase);
        foreach(var g in await management.Groups(subs.Select(s=>s.Id).ToArray()))
            if(subs.Any(s=>s.Id==g.SubscriptionId)) names[g.ArmId]=g.Name;
        return names;
    }

    public async Task<CustomRole> SaveRole(Guid context,string json,Guid? id=null,Guid? version=null,bool delete=false,bool validateOnly=false)
    {
        boundary?.RequireResourceCommand();
        var scope=await Scope(context);
        if(scope.Kind is not ("Subscription" or "Group"))throw new IamError("Open a subscription or resource group.");
        var tenant=scope.Subscription.TenantId;
        var existing=await assignments.Definitions(tenant);
        var old=existing.SingleOrDefault(x=>x.Id==id);
        if(id.HasValue!=version.HasValue || (id.HasValue && (old==null || old.Version!=version)) || (delete && old==null))
            throw new IamError("Role unavailable or changed. Refresh before editing.");
        var doc=PortalRole.Parse(delete?old!.Json:json);
        var p=doc.Properties;
        if(old!=null && !PortalRole.Resolve(old).Visible(scope))
            throw new IamError("Open the original subscription or an applicable role scope.");
        if(!delete)
        {
            doc.Validate((await Choices()).Keys);
            if(existing.Any(r=>r.Id!=id && r.NameKey==p.RoleName.ToUpperInvariant()) ||
                Catalog.Roles.Any(r=>r.Name.Equals(p.RoleName,StringComparison.OrdinalIgnoreCase)))
                throw new IamError("A role with that name already exists in this directory.");
            if(old==null&&existing.Count>=5000)throw new IamError("The directory role limit was reached.");
        }
        var now=clock.GetUtcNow().UtcDateTime;
        var row=new CustomRole{
            Id=old?.Id??Guid.NewGuid(),SubscriptionId=old?.SubscriptionId??scope.Subscription.Id,
            TenantId=tenant,NameKey=p.RoleName.ToUpperInvariant(),Json=doc.Export(),
            CreatedUtc=old?.CreatedUtc??now,ModifiedUtc=now
        };
        if(Catalog.Roles.Any(r=>r.Id==row.Id))throw new IamError("Reserved role identifier.");
        if(Encoding.UTF8.GetByteCount(row.Json)>262144)throw new IamError("The saved JSON exceeds 256 KiB.");
        if(!validateOnly)await assignments.SaveDefinition(row,version,delete,p.AssignableScopes,new(){
            Operation=delete?DefinitionDelete:DefinitionWrite,SubscriptionId=scope.Subscription.Id,GroupName=scope.Group?.Name??"",
            TimestampUtc=now,Status="Succeeded",ResourceId=row.ArmId,
            Detail=$"{(delete?"Deleted":old==null?"Created":"Updated")} {p.RoleName} · {scope.ArmId} · {p.Permissions.Length} blocks · {p.AssignableScopes.Length} scopes · {row.Version}"
        });
        return row;
    }
}
