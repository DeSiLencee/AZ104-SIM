using AzureScope.Core.Management;
using AzureScope.Core.Identity;
using System.Text.Json;

namespace AzureScope.Simulation.Iam;

public sealed record Operation(string Id,string Target,bool Data,string Description,string Source)
{
    public string Provider => Id.Split('/')[0];
    public string Category => Id[(Target.Length+1)..];
    public bool AppliesTo(AssignmentScope scope) =>
        Id.Equals("Microsoft.Authorization/roleDefinitions/read", StringComparison.OrdinalIgnoreCase) ||
        Target is "Microsoft.Authorization/roleAssignments" or "Microsoft.Resources/tags" ||
        (Target is "Microsoft.Authorization/roleDefinitions" or "Microsoft.Authorization/permissions" or
            "Microsoft.Resources/deployments" or "Microsoft.Resources/deployments/operations" &&
            scope.Kind is "Subscription" or "Group") ||
        (Target is "Microsoft.Compute/locations/vmSizes" or "Microsoft.Compute/locations/usages" or
            "Microsoft.Insights/eventtypes/values" or "Microsoft.Resources/subscriptions/resources" &&
            scope.Kind == "Subscription") ||
        (Target.Equals("Microsoft.Resources/subscriptions/resourceGroups/resources",StringComparison.OrdinalIgnoreCase)
            && scope.Kind == "Group") ||
        Target.Equals(scope.Kind switch {
            "Subscription"=>"Microsoft.Resources/subscriptions",
            "Group"=>"Microsoft.Resources/subscriptions/resourceGroups",
            "Analysis" or "StorageService" or "StorageCollection"=>scope.Type,
            _=>string.Join("/",scope.ArmId.Split('/').TakeLast(3).Take(2))
        },StringComparison.OrdinalIgnoreCase);
}

public enum Outcome { Granted, NotGranted, Indeterminate, InvalidRequest }
public sealed record Origin(RoleAssignment Row,AssignmentScope Source,AssignmentScope Target)
{
    public bool Inherited => Source.Id!=Target.Id;
    public string Label => Inherited ? Source.Name+" (Inherited)" : "This resource";
    public RoleDefinition? Role {get;init;}
}
public sealed record Match(int Block,string? Include,string? Exclude)
{
    public bool Grants => Include!=null && Exclude==null;
}
public sealed record Evidence(Origin Assignment,bool ViaGroup,IReadOnlyList<Match> Matches);
public sealed record Decision(Outcome Result,string Operation,Guid Target,Guid Principal,PrincipalState State,
    IReadOnlyList<Evidence> Evidence,string Limitation);

public static class Permissions
{
    public static readonly IReadOnlyList<Operation> Operations=Load();
    static IReadOnlyList<Operation> Load()
    {
        using var stream=typeof(Permissions).Assembly.GetManifestResourceStream("AzureOperations")!;
        return Array.AsReadOnly(JsonSerializer.Deserialize<Operation[]>(stream)!);
    }

    // Anchored glob. Only a star in a trusted permission pattern is special.
    public static bool Matches(string pattern,string action)
    {
        if(pattern.Length is 0 or >512 || !Valid(action)) return false;
        int i=0,j=0,star=-1,retry=0;
        while(j<action.Length)
        {
            if(i<pattern.Length && pattern[i]=='*'){star=i++;retry=j;}
            else if(i<pattern.Length && char.ToUpperInvariant(pattern[i])==char.ToUpperInvariant(action[j])){i++;j++;}
            else if(star>=0){i=star+1;j=++retry;}
            else return false;
        }
        while(i<pattern.Length && pattern[i]=='*') i++;
        return i==pattern.Length;
    }
    internal static bool Valid(string? id)=>id is {Length:>0 and <=512} && id.Contains('/') &&
        !id.StartsWith('/') && !id.EndsWith('/') && !id.Contains("//") && !id.Contains("..") &&
        id.All(c=>char.IsAsciiLetterOrDigit(c)||c is '.' or '/' or '-' or '_');

    public static Match[] Inspect(JsonElement permissions,Operation operation)
    {
        var section=operation.Data?"dataActions":"actions";
        var exclusion=operation.Data?"notDataActions":"notActions";
        return permissions.EnumerateArray().Select((block,index)=>{
            string? First(string key)=>block.GetProperty(key).EnumerateArray()
                .Select(x=>x.GetString()!).FirstOrDefault(x=>Matches(x,operation.Id));
            return new Match(index,First(section),First(exclusion));
        }).ToArray();
    }
}

public sealed record Access(AssignmentScope Target,PrincipalInfo Principal,IReadOnlySet<Guid> SecurityGroups,
    IReadOnlyList<Origin> Assignments,IReadOnlyList<MembershipEdge> Edges)
{
    public Decision Evaluate(string id,bool unsupportedRestriction=false)
    {
        Decision Result(Outcome outcome,string message,IReadOnlyList<Evidence>? evidence=null)=>
            new(outcome,id,Target.Id,Principal.Id,Principal.State,evidence??[],message);
        if(!Principal.SupportedAssignmentTarget || !Permissions.Valid(id))
            return Result(Outcome.InvalidRequest,"Invalid principal or operation.");
        var op=Permissions.Operations.SingleOrDefault(o=>o.Id.Equals(id,StringComparison.OrdinalIgnoreCase));
        if(op==null) return Result(Outcome.Indeterminate,"Operation outside the local catalog.");
        if(!op.AppliesTo(Target)) return Result(Outcome.InvalidRequest,"Operation does not target this resource type.");
        if(unsupportedRestriction || Assignments.Any(a=>a.Role==null))
            return Result(Outcome.Indeterminate,"Unsupported restriction or unresolved role.");
        var evidence=Assignments.Select(a=>new Evidence(a,a.Row.PrincipalId!=Principal.Id,
            Permissions.Inspect(a.Role!.Definition.GetProperty("permissions"),op))).ToArray();
        return Result(evidence.Any(e=>e.Matches.Any(m=>m.Grants))?Outcome.Granted:Outcome.NotGranted,
            "Local role entitlement only. Authentication, conditions and deny assignments are outside the local model.",evidence);
    }
}

public sealed partial class IamService
{
    public async Task<IReadOnlyList<AssignmentScope>> Hierarchy(Guid id)
    {
        var target=await Scope(id);
        var path=new List<AssignmentScope>{target};
        if (target.ServiceScopeId is Guid serviceScope) path.Add(await Scope(serviceScope));
        if (target.StorageAccountId is Guid account) path.Add(await Scope(account));
        if(target.Group is {} group && target.Id!=group.Id) path.Add(await Scope(group.Id));
        if(target.Kind!="Subscription") path.Add(await Scope(target.Subscription.Id));
        if(path.Any(s=>s.Subscription.Id!=target.Subscription.Id || s.Subscription.TenantId!=target.Subscription.TenantId)
            || path.Select(s=>s.Id).Distinct().Count()!=path.Count) throw new IamError("Invalid scope relationship.");
        for(int i=0;i<path.Count;i++)
        {
            var parsed=ArmResourceId.Parse(path[i].ArmId);
            var parent=i+1<path.Count?path[i+1].ArmId:"/";
            if(parsed==null || parsed.SubscriptionId!=target.Subscription.Id ||
                !string.Equals(parsed.Parent,parent,StringComparison.OrdinalIgnoreCase))
                throw new IamError("Invalid ARM ancestry.");
        }
        return path;
    }
    public async Task<IReadOnlyList<Origin>> Discover(Guid id)
    {
        var path=await Hierarchy(id);
        var roles=(await Definitions()).ToDictionary(r=>r.Id);
        var results=new List<Origin>();
        foreach(var scope in path)
            foreach(var row in (await Direct(scope)).OrderBy(r=>r.Id))
                {
                    var role=roles.GetValueOrDefault(row.RoleId);
                    results.Add(new(row,scope,path[0]){Role=role?.Available(scope.ArmId)==true?role:null});
                }
        var state = await assignments.Governance(path[0].Subscription.TenantId);
        results.AddRange(InheritedRoles(state,path[0],roles));
        return results;
    }

    internal static IEnumerable<Origin> InheritedRoles(GovernanceState state, AssignmentScope target,
        IReadOnlyDictionary<Guid,RoleDefinition> roles)
    {
        var sub = target.Subscription;
        foreach (var id in state.Ancestors(sub.Id,sub.TenantId))
        {
            var arm = "/providers/Microsoft.Management/managementGroups/" + id;
            var source = new AssignmentScope(id,sub,null,state.Names.GetValueOrDefault(id,"Tenant Root Group"),
                "Management group",arm,"/Governance?section=Management%20groups","ManagementGroup");
            foreach (var grant in state.Grants.Where(g => g.Scope == id))
            {
                if (roles.GetValueOrDefault(grant.Role) is not { Custom:false } role) continue;
                var row = new RoleAssignment { Id=grant.Id, TenantId=sub.TenantId, SubscriptionId=sub.Id, Scope=arm,
                    ScopeType=source.Type, PrincipalId=grant.Principal, PrincipalType=grant.Type, RoleId=role.Id };
                yield return new Origin(row,source,target) { Role=role };
            }
        }
    }
    public async Task<Access> Check(Guid id,Guid principal)
    {
        var target=await Scope(id);
        var tenant=target.Subscription.TenantId;
        var info=await resolver.Resolve(tenant,principal);
        if(!info.SupportedAssignmentTarget) return new(target,info,new HashSet<Guid>(),[],[]);
        var memberships=await resolver.SecurityMembershipFor(tenant,principal,true);
        var grants=(await Discover(id)).Where(a=>a.Row.PrincipalId==principal ||
            (a.Row.PrincipalType=="Group" && memberships.Groups.Contains(a.Row.PrincipalId))).ToArray();
        return new(target,info,memberships.Groups,grants,memberships.Edges);
    }
    public async Task<Decision> Evaluate(Guid target,Guid principal,string operation,bool unsupportedRestriction=false)
    {
        try {return (await Check(target,principal)).Evaluate(operation,unsupportedRestriction);}
        catch(Exception e) when(e is IamError or DirectoryError)
        {
            return new(Outcome.InvalidRequest,operation,target,principal,PrincipalState.Missing,[],e.Message);
        }
    }
}
