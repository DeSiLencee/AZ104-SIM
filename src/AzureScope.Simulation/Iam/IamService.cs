using AzureScope.Core.Management;
using AzureScope.Core.Compute;
using AzureScope.Core.Networking;
using AzureScope.Core.Identity;

namespace AzureScope.Simulation.Iam;

public record Candidate(Guid Id,string Name,string Type,string Detail,string Route);
public sealed partial class IamService(IManagementStore management, INetworkStore networks, IComputeStore compute,
    IDirectoryStore directory, IGroupStore groups, IMembershipResolver resolver, IAssignmentStore assignments, TimeProvider clock, AzureScope.Core.Management.IExecutionBoundary? boundary = null)
{
    internal Task<T> InReadSnapshot<T>(Func<Task<T>> read) => assignments.InReadSnapshot(read);

    public const string Write="Microsoft.Authorization/roleAssignments/write";
    public const string Delete="Microsoft.Authorization/roleAssignments/delete";

    private static AssignmentScope ServiceScope(StorageServiceScope service, AssignmentScope account)
    {
        var type = service.Files ? "fileServices" : "blobServices";
        return new(service.Id,account.Subscription,account.Group,"default",StorageAccount.ResourceType + "/" + type,
            account.ArmId + "/" + type + "/default",account.Route + "/data/" + (service.Files ? "files" : "blobs") +
            "?serviceIam=true","StorageService") { StorageAccountId = account.Id };
    }

    internal async Task<AssignmentScope?> StorageService(AssignmentScope account, bool files)
    {
        var found = (await assignments.StorageServices()).SingleOrDefault(s => s.AccountId == account.Id && s.Files == files);
        return found == null ? null : ServiceScope(found,account);
    }

    private static AssignmentScope CollectionScope(StorageCollection c, AssignmentScope account)
    {
        var service = c.Files ? "fileServices/default/shares" : "blobServices/default/containers";
        var type = StorageAccount.ResourceType + (c.Files ? "/fileServices/shares" : "/blobServices/containers");
        return new(c.Id, account.Subscription, account.Group, c.Name, type, account.ArmId + "/" + service + "/" + c.Name,
            account.Route + "/data/" + (c.Files ? "files" : "blobs") + "?collection=" + c.Id, "StorageCollection")
            { StorageAccountId = account.Id, ServiceScopeId = c.ServiceId };
    }

    public async Task<AssignmentScope> Scope(Guid id)
    {
        var s=await management.Subscription(id);
        AssignmentScope target;
        if(s!=null) target=new(id,s,null,s.Name,"Subscription","/subscriptions/"+s.Id,"/subscriptions/"+s.Id,"Subscription");
        else
        {
            var g=await management.Group(id);
            var n=g==null?(await networks.Load()).SingleOrDefault(x=>x.Id==id):null;
            var c=n==null&&g==null?(await compute.Load()).SingleOrDefault(x=>x.Id==id):null;
            if (g == null && n == null && c == null && (await assignments.StorageCollections(id)).SingleOrDefault() is {} collection)
                return CollectionScope(collection, await Scope(collection.AccountId));
            if (g == null && n == null && c == null && (await assignments.StorageServices(id)).SingleOrDefault() is {} service)
                return ServiceScope(service,await Scope(service.AccountId));
            var parent=g??n?.Group??c?.Group??throw new IamError("Resource unavailable.");
            s=await management.Subscription(parent.SubscriptionId)??throw new IamError("Subscription unavailable.");
            target=g!=null?new(id,s,g,g.Name,"Resource group",g.ArmId,"/resource-groups/"+id,"Group"):
                n!=null?new(id,s,parent,n.Name,n.Type,n.ArmId,n.Route,"Network"):
                new(id,s,parent,c!.Name,c.Type,c.ArmId,c.Route,"Compute");
        }
        if(s.TenantId!=(await directory.Tenant()).Id || s.State==SubscriptionState.Deleted)
            throw new IamError("Subscription unavailable in this directory.");
        return target;
    }
    public async Task<Dictionary<Guid,Candidate>> Candidates()
    {
        var tenant=(await directory.Tenant()).Id;
        var users=(await directory.Users(tenant)).Where(u=>u.DeletedUtc==null)
            .Select(u=>new Candidate(u.Id,u.DisplayName,"User",u.Upn+" · "+u.UserType+" · "+u.Status,"/entra/users/"+u.Id));
        var security=(await groups.Groups(tenant)).Where(g=>g.DeletedUtc==null && g.SecurityEnabled)
            .Select(g=>new Candidate(g.Id,g.Name,"Group","Security · "+g.Membership,"/entra/groups/"+g.Id));
        return users.Concat(security).GroupBy(c=>c.Id).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single());
    }
    public Task<List<RoleAssignment>> Direct(AssignmentScope scope)=>assignments.Direct(scope);

    public async Task Assign(Guid target,string arm,Guid roleId,Guid[] principals,string? description,bool unrestricted)
    {
        boundary?.RequireResourceCommand();
        var scope=await Scope(target);
        var tenant=await directory.Tenant();
        if(!scope.Matches(arm)) throw new IamError("Scope changed. Reopen Access control (IAM).");
        var role=(await Definitions()).SingleOrDefault(r=>r.Id==roleId && r.Available(scope.ArmId))??throw new IamError("Choose a role available at this scope.");
        if(role.Delegation && !unrestricted) throw new IamError("Explicitly confirm unrestricted delegation.");
        if(principals.Length==0 || principals.Distinct().Count()!=principals.Length)
            throw new IamError("Select distinct members.");
        if(description?.Length>512) throw new IamError("Use up to 512 characters in the local description.");
        var existing=await Direct(scope);
        var rows=new List<RoleAssignment>();
        foreach(var principal in principals)
        {
            var identity=await resolver.Resolve(scope.Subscription.TenantId,principal);
            if(!identity.SupportedAssignmentTarget) throw new IamError("Selected principal is unavailable or ineligible.");
            if(existing.Any(x=>x.PrincipalId==principal && x.RoleId==roleId)) throw new IamError("The role assignment already exists at this scope.");
            rows.Add(new(){
                TenantId=scope.Subscription.TenantId,SubscriptionId=scope.Subscription.Id,GroupId=scope.Group?.Id,
                NetworkId=scope.Kind=="Network"?target:null,ComputeId=scope.StorageAccountId ?? (scope.Kind=="Compute"?target:null), CollectionId=scope.Kind=="StorageCollection"?target:null,
                ServiceScopeId=scope.Kind=="StorageService"?scope.Id:scope.ServiceScopeId,
                Scope=scope.ArmId,ScopeType=scope.Type,RoleId=roleId,PrincipalId=principal,
                PrincipalType=identity.Kind==PrincipalKind.User?"User":"Group",Description=description,CreatedUtc=clock.GetUtcNow().UtcDateTime
            });
        }
        await Commit(scope,rows,false,tenant.Version,role.Version);
    }
    public async Task Remove(Guid target,string arm,IReadOnlyDictionary<Guid,Guid> selected)
    {
        boundary?.RequireResourceCommand();
        var scope=await Scope(target);
        if(!scope.Matches(arm)||selected.Count==0) throw new IamError("Select direct assignments on this scope.");
        var rows=(await Direct(scope)).Where(x=>selected.TryGetValue(x.Id,out var version)&&x.Version==version).ToList();
        if(rows.Count!=selected.Count) throw new IamError("Stale or unrelated assignment. Refresh this scope.");
        await Commit(scope,rows,true,Guid.Empty);
    }
    Task Commit(AssignmentScope scope,List<RoleAssignment> rows,bool remove,Guid revision,Guid? roleVersion=null)
    {
        var correlation=Guid.NewGuid();
        var events=rows.Select(r=>new ManagementEvent{
            CorrelationId=correlation,SubscriptionId=r.SubscriptionId,GroupName=scope.Group?.Name??"",
            TimestampUtc=clock.GetUtcNow().UtcDateTime,ResourceId=r.ResourceId,Caller=r.Actor,
            Operation=remove?Delete:Write,Status="Succeeded",
            Detail=$"Scope {r.Scope} · Principal {r.PrincipalId} · Role definition {r.DefinitionId}"
        }).ToList();
        return assignments.Commit(rows,events,remove,revision,roleVersion);
    }
}
