using AzureScope.Core.Identity;
using System.Text.RegularExpressions;

namespace AzureScope.Simulation.Identity;

public sealed class GroupInput
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string Type { get; set; } = "Security";
    public string? Nickname { get; set; }
    public string Membership { get; set; } = "Assigned";
    public string? Rule { get; set; }
    public bool ConfirmConversion { get; set; }
    public Guid[] Members { get; set; } = [];
    public Guid[] Owners { get; set; } = [];
}

// One request-local view. Paused rules read frozen user links. Running rules use current profiles.
public sealed class GroupDirectory(TenantProfile tenant, List<DirectoryGroup> groups, List<DirectoryUser> users)
{
    public TenantProfile Tenant { get; } = tenant;
    public Dictionary<Guid,DirectoryGroup> Groups { get; } = groups.ToDictionary(g=>g.Id);
    public Dictionary<Guid,DirectoryUser> Users { get; } = users.Where(u=>u.DeletedUtc==null).ToDictionary(u=>u.Id);
    public IEnumerable<DirectoryGroup> Active => Groups.Values.Where(g=>g.DeletedUtc==null);
    public DirectoryGroup Find(Guid id) => Groups.TryGetValue(id,out var g) && g.DeletedUtc==null
        ? g : throw new DirectoryError("Group unavailable.");
    public IEnumerable<Guid> Owners(DirectoryGroup g) =>
        !Groups.TryGetValue(g.Id,out var current) || current.DeletedUtc!=null || g.TenantId!=Tenant.Id ? [] :
        current.Links.Where(l=>l.Owner && Users.ContainsKey(l.Principal)).Select(l=>l.Principal);

    public HashSet<Guid> Members(DirectoryGroup root, bool transitive=false) => Traverse(root,transitive,false);
    internal bool Reaches(DirectoryGroup child, Guid parent) => Traverse(child,true,true).Contains(parent);
    private HashSet<Guid> Traverse(DirectoryGroup root, bool transitive, bool includeDeleted)
    {
        var result = new HashSet<Guid>();
        if (root.TenantId!=Tenant.Id || !Groups.TryGetValue(root.Id,out var current) ||
            (!includeDeleted && current.DeletedUtc!=null)) return result;
        var stack = new Stack<DirectoryGroup>();
        stack.Push(current);
        while (stack.TryPop(out var g))
        {
            if (g.Rule != null && !g.Paused)
            {
                if (!includeDeleted)
                {
                    var rule = new MembershipRule(g.Rule);
                    foreach (var u in Users.Values.Where(rule.Matches)) result.Add(u.Id);
                }
                continue;
            }
            foreach (var edge in g.Links.Where(l=>!l.Owner))
            {
                if (edge.UserId is Guid user && Users.ContainsKey(user)) result.Add(user);
                if (edge.ChildId is Guid child && Groups.TryGetValue(child,out var nested) &&
                    (includeDeleted || nested.DeletedUtc==null) && result.Add(child) && transitive)
                    stack.Push(nested);
            }
        }
        return result;
    }
    public IEnumerable<DirectoryGroup> Parents(Guid id,bool transitive) => Active.Where(g=>Members(g,transitive).Contains(id));
}

public sealed class GroupService(IDirectoryStore directory,IGroupStore store,TimeProvider clock, AzureScope.Core.Management.IExecutionBoundary? boundary = null) : IMembershipResolver
{
    public DateTime Now => clock.GetUtcNow().UtcDateTime;
    public async Task<GroupDirectory> Read()
    {
        var tenant = await directory.Tenant();
        return new(tenant,await store.Groups(tenant.Id),await directory.Users(tenant.Id));
    }
    public async Task<PrincipalInfo> Resolve(Guid tenantId, Guid objectId)
    {
        var tenant=await directory.Tenant();
        if (tenant.Id!=tenantId) return new(objectId,null,PrincipalState.TenantMismatch);
        var user=(await directory.Users(tenantId)).SingleOrDefault(u=>u.Id==objectId);
        var group=(await store.Groups(tenantId)).SingleOrDefault(g=>g.Id==objectId);
        if (user!=null && group!=null) return new(objectId,null,PrincipalState.Ambiguous);
        if (user!=null) return new(objectId,PrincipalKind.User,user.DeletedUtc!=null?PrincipalState.Deleted:
            user.Enabled?PrincipalState.Active:PrincipalState.Disabled);
        if (group!=null) return new(objectId,group.SecurityEnabled?PrincipalKind.SecurityGroup:PrincipalKind.Microsoft365Group,
            group.DeletedUtc==null?PrincipalState.Active:PrincipalState.Deleted);
        return new(objectId,null,PrincipalState.Missing);
    }
    public async Task<IReadOnlySet<Guid>> SecurityGroupsFor(Guid tenantId, Guid objectId, bool transitive)
        => (await SecurityMembershipFor(tenantId,objectId,transitive)).Groups;
    public async Task<SecurityMembership> SecurityMembershipFor(Guid tenantId, Guid objectId, bool transitive)
    {
        var principal=await Resolve(tenantId,objectId);
        if (!principal.SupportedAssignmentTarget) throw new DirectoryError("Principal unavailable or unsupported.");
        var view=await Read();
        var parents=view.Parents(objectId,transitive).Where(g=>g.SecurityEnabled).OrderBy(g=>g.Id).ToArray();
        var ids=parents.Select(g=>g.Id).ToHashSet();
        // Preserve independent routes as edges without enumerating exponentially many paths.
        var links=parents.SelectMany(g=>view.Members(g).Where(m=>m==objectId || ids.Contains(m))
            .Order().Select(m=>new MembershipEdge(m,g.Id))).ToArray();
        return new(ids,links);
    }
    public async Task<IReadOnlySet<Guid>> GroupsForUser(Guid userId,bool transitive=true)
    {
        var view = await Read();
        if (!view.Users.ContainsKey(userId)) throw new DirectoryError("User unavailable.");
        return view.Parents(userId,transitive).Select(g=>g.Id).ToHashSet();
    }
    static void Require(bool valid,string message)
    {
        if (!valid) throw new DirectoryError(message);
    }
    static void Validate(GroupInput input)
    {
        Require(!string.IsNullOrWhiteSpace(input.Name) && input.Name.Length<=256 &&
            input.Name.Trim()==input.Name && !input.Name.Any(char.IsControl),"Enter a group name without leading or trailing spaces (up to 256 characters).");
        Require(input.Description?.Length is null or <=1024,"Shorten the description to 1024 characters.");
    }
    sealed class Audit(Guid tenant,DateTime now)
    {
        readonly Guid correlation=Guid.NewGuid();
        public List<DirectoryEvent> Events { get; }=[];
        public void Record(DirectoryGroup group,string activity,string field)
        {
            group.Version=Guid.NewGuid();
            Events.Add(new(){TenantId=tenant,TargetId=group.Id,IsGroup=true,TimestampUtc=now,
                CorrelationId=correlation,Activity=activity,ModifiedProperties=field});
        }
    }
    static void Add(GroupDirectory view,DirectoryGroup group,Guid[] ids,bool owner,Audit log)
    {
        Require(owner || !group.Dynamic,"Dynamic membership is managed by the rule.");
        Require(ids.Distinct().Count()==ids.Length,"Duplicate selection.");
        Require(!owner || group.Links.Count(l=>l.Owner)+ids.Length<=100,"A group can have up to 100 owners.");
        var links = new List<GroupLink>();
        foreach (var id in ids)
        {
            Require(!group.Links.Any(l=>l.Owner==owner && l.Principal==id),"The relationship already exists.");
            bool user = view.Users.ContainsKey(id);
            if (!user)
            {
                var child = view.Find(id);
                Require(!owner && group.SecurityEnabled && child.SecurityEnabled,"Only users are eligible here.");
                Require(id!=group.Id && !view.Reaches(child,group.Id),"Circular group membership is not allowed.");
            }
            links.Add(new(){TenantId=group.TenantId,GroupId=group.Id,UserId=user?id:null,ChildId=user?null:id,Owner=owner});
        }
        group.Links.AddRange(links);
        if (ids.Length>0) log.Record(group,owner?"Add owner":"Add member",owner?"Owners":"Members");
    }
    public async Task<DirectoryGroup> Create(GroupInput input,Guid revision)
    {
        boundary?.RequireTrainingOperator();
        var view = await Checked(revision);
        Validate(input);
        Require(input.Type is "Security" or "Microsoft 365","Choose a supported group type.");
        Require(input.Membership is "Assigned" or "Dynamic User","Choose Assigned or Dynamic User.");
        var group = new DirectoryGroup {TenantId=view.Tenant.Id,Name=input.Name!,Description=input.Description,
            Type=input.Type,CreatedUtc=Now,Nickname=input.Type=="Security"?Guid.NewGuid().ToString("N"):input.Nickname??""};
        if (group.MailEnabled)
        {
            Require(Regex.IsMatch(group.Nickname,@"\A[A-Za-z0-9_+-]+(?:\.[A-Za-z0-9_+-]+)*\z",RegexOptions.NonBacktracking)
                && group.Nickname.Length<=64,"Use a training alias of 1–64 letters, digits, _, + or - with optional internal periods.");
            Require(!view.Active.Any(g=>g.Nickname.Equals(group.Nickname,StringComparison.OrdinalIgnoreCase)),"Group email address already in use.");
        }
        if (input.Membership=="Dynamic User")
        {
            _ = new MembershipRule(input.Rule);
            group.Rule=input.Rule;
            Require(input.Members.Length==0,"Dynamic membership cannot have manual members.");
        }
        else Require(string.IsNullOrWhiteSpace(input.Rule),"Assigned groups cannot have a rule.");
        var log = new Audit(group.TenantId,Now);
        log.Record(group,"Create group","Group name, Group type, Membership type");
        Add(view,group,input.Owners,true,log);
        if (!group.Dynamic) Add(view,group,input.Members,false,log);
        store.Add(group);
        await directory.Commit(view.Tenant,log.Events);
        return group;
    }
    async Task<GroupDirectory> Checked(Guid revision)
    {
        var view=await Read();
        Require(view.Tenant.Version==revision,"The directory changed. Refresh and try again.");
        return view;
    }
    public async Task Change(Guid id,Guid revision,string action,Guid[] ids,GroupInput input)
    {
        boundary?.RequireTrainingOperator();
        var view=await Checked(revision);
        var g=view.Find(id);
        var log=new Audit(g.TenantId,Now);
        switch(action)
        {
            case "Change membership type":
                Validate(input);
                Require(input.ConfirmConversion,"Confirm the change to existing memberships.");
                Require(input.Membership==(g.Dynamic?"Assigned":"Dynamic User"),"Choose a different supported membership type.");
                if (!g.Dynamic)
                {
                    _=new MembershipRule(input.Rule);
                    g.Links.RemoveAll(l=>!l.Owner);
                    g.Rule=input.Rule;
                }
                else
                {
                    // Retain the effective user set, including a paused snapshot, without duplicating keys.
                    var retained=view.Members(g);
                    g.Links.RemoveAll(l=>!l.Owner && !retained.Contains(l.Principal));
                    if (!g.Paused)
                        foreach(var uid in retained)
                            g.Links.Add(new(){TenantId=g.TenantId,GroupId=id,UserId=uid});
                    g.Rule=null;
                    g.Paused=false;
                }
                log.Record(g,"Change membership type","Membership type, Membership rule, Members");
                if (g.Name!=input.Name || g.Description!=input.Description) goto case "Properties";
                break;
            case "Properties":
                Validate(input);
                g.Name=input.Name!;
                g.Description=input.Description;
                log.Record(g,"Update group","Group name, Description");
                break;
            case "Rule" when g.Dynamic:
                _=new MembershipRule(input.Rule);
                g.Rule=input.Rule;
                log.Record(g,"Update membership rule","Membership rule");
                break;
            case "Pause" when g.Dynamic && !g.Paused:
                foreach(var uid in view.Members(g))
                    g.Links.Add(new(){TenantId=g.TenantId,GroupId=id,UserId=uid});
                g.Paused=true;
                log.Record(g,"Change processing state","Membership rule processing state");
                break;
            case "Resume" when g.Paused:
                g.Links.RemoveAll(l=>!l.Owner);
                g.Paused=false;
                log.Record(g,"Change processing state","Membership rule processing state");
                break;
            case "Add members" or "Add owners" when ids.Length>0:
                Add(view,g,ids,action=="Add owners",log);
                break;
            case "Remove members" or "Remove owners" when ids.Length>0:
                bool owner=action=="Remove owners";
                Require(owner || !g.Dynamic,"Manual changes unavailable.");
                var links=g.Links.Where(l=>l.Owner==owner && ids.Contains(l.Principal)).ToList();
                Require(links.Count==ids.Length && ids.All(x=>owner?view.Owners(g).Contains(x):view.Members(g).Contains(x)),"Invalid selection.");
                foreach(var link in links) g.Links.Remove(link);
                log.Record(g,owner?"Remove owner":"Remove member",owner?"Owners":"Members");
                break;
            default: throw new DirectoryError("Operation unavailable or selection missing.");
        }
        await directory.Commit(view.Tenant,log.Events);
    }
    public async Task Lifecycle(string action,Guid[] ids,Guid revision)
    {
        boundary?.RequireTrainingOperator();
        var view=await Checked(revision);
        var now=Now;
        var log=new Audit(view.Tenant.Id,now);
        var targets=view.Groups.Values.Where(g=>ids.Contains(g.Id)).ToList();
        Require(targets.Count>0 && targets.Count==ids.Length,"Select existing groups.");
        var aliases=view.Active.Select(g=>g.Nickname).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach(var g in targets)
        {
            Require(action=="Delete group" ? g.DeletedUtc==null :
                (action is "Restore group" or "Delete permanently") && g.DeletedUtc!=null,"Invalid group state.");
            if (action=="Restore group")
            {
                Require(g.DeletedUtc!.Value.AddDays(30)>now,"The restoration period has expired.");
                Require(aliases.Add(g.Nickname),"Group email address already in use.");
            }
        }
        foreach(var g in targets)
        {
            if (action=="Delete permanently") store.Remove(g);
            else g.DeletedUtc=action=="Delete group"?now:null;
            log.Record(g,action=="Delete permanently"?"Permanently delete group":action,"Group lifecycle");
        }
        await directory.Commit(view.Tenant,log.Events);
    }
}
