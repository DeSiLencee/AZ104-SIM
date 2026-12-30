using AzureScope.Core.Management;
using AzureScope.Core.Compute;
using AzureScope.Core.Networking;
using AzureScope.Infrastructure;
using AzureScope.Simulation.Identity;
using AzureScope.Simulation.Iam;
using AzureScope.Simulation.Management;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AzureScope.Web.Pages;

public sealed class GovernanceModel(AppDbContext db, GroupService groups, IamService iam,
    IExecutionBoundary boundary) : PageModel
{
    public static readonly string[] Sections = ["Management groups","Policy","Locks","Tags","Cost analysis","Budgets","Advisor"];
    public static readonly string[] Policies = ["Allowed locations","Require tag","Audit tag","Allowed resource types","Inherit tag","Initiative"];
    public static readonly string[] Methods = ["Email","Mobile phone","Microsoft Authenticator"];
    public static readonly string[] Products = ["Microsoft 365 E3","Office 365 E3"];
    public string Area { get; private set; } = "";
    public GovernanceState State { get; private set; } = new();
    public GroupDirectory DirectoryView { get; private set; } = null!;
    public Dictionary<Guid,Candidate> People { get; private set; } = [];
    public Dictionary<Guid,string> Roles { get; private set; } = [];
    public Dictionary<Guid,string> Tree { get; private set; } = [];
    public Dictionary<Guid,string> Scopes { get; private set; } = [];
    public List<Subscription> Subs { get; private set; } = [];
    public List<Asset> Items { get; private set; } = [];
    public Guid Root => DirectoryView.Tenant.Id;
    public Guid Revision => document.Version;
    private GovernanceDocument document = null!;
    private List<ResourceGroup> resourceGroups = [];
    private List<ComputeResource> compute = [];
    private List<NetworkResource> networks = [];
    public string? Feedback { get; private set; }
    public bool Identity => Area is "Licenses" or "Password reset";
    public string Label(Guid id) => Scopes.GetValueOrDefault(id,People.GetValueOrDefault(id)?.Name ?? "Unavailable");
    public string? ParentTag(Asset item,string key) => Items.FirstOrDefault(x => x.Id == item.Group)?.Tag(key);

    private async Task Load(string section)
    {
        boundary.RequireTrainingOperator();
        Area = section;
        DirectoryView = await groups.Read();
        document = await db.Set<GovernanceDocument>().SingleOrDefaultAsync(x => x.Id == Root)
            ?? new GovernanceDocument { Id=Root,Version=Guid.Empty };
        State = document.Read();
        People = await iam.Candidates();
        Subs = await db.Subscriptions.Where(x => x.TenantId == Root && x.State != SubscriptionState.Deleted).ToListAsync();
        if (Identity)
        {
            foreach (var person in People.Values) Scopes[person.Id] = person.Name;
            return;
        }
        Roles = (await iam.Definitions()).Where(r => !r.Custom).ToDictionary(r => r.Id,r => r.Name);
        Tree = new(State.Names) { [Root]="Tenant Root Group" };
        Scopes = new(Tree);
        foreach (var sub in Subs)
        {
            Scopes.Add(sub.Id,sub.Name);
            Items.Add(new(sub.Id,sub.Id,null,sub.Name,"Subscription","",State.Tags.GetValueOrDefault(sub.Id) ?? []));
        }
        var ids = Subs.Select(x => x.Id).ToList();
        resourceGroups = await db.ResourceGroups.Include(x => x.Tags).Where(x => ids.Contains(x.SubscriptionId)).ToListAsync();
        foreach (var g in resourceGroups)
        {
            Scopes.Add(g.Id,Label(g.SubscriptionId)+" / "+g.Name);
            Items.Add(new(g.Id,g.SubscriptionId,null,g.Name,"Resource group",g.Location,
                g.Tags.Select(t => new TagInput(t.Name,t.Value)).ToList()));
        }
        var parents = resourceGroups.Select(g => g.Id).ToList();
        compute = await db.Set<ComputeResource>().Where(x => parents.Contains(x.GroupId)).ToListAsync();
        networks = await db.Set<NetworkResource>().Where(x => parents.Contains(x.GroupId)).ToListAsync();
        foreach (var c in compute) Add(c.Id,c.Group,c.Name,c.Type,c.Location,c.Tags);
        foreach (var n in networks) Add(n.Id,n.Group,n.Name,n.Type,n.Location,n.Tags);
        void Add(Guid id,ResourceGroup group,string name,string type,string location,List<TagInput> tags)
        {
            Scopes.Add(id,Label(group.Id)+" / "+name+" ("+type+")");
            Items.Add(new(id,group.SubscriptionId,group.Id,name,type,location,[..tags]));
        }
    }

    public async Task<IActionResult> OnGetAsync(string section="Management groups")
    {
        if (!Sections.Contains(section) && section is not ("Licenses" or "Password reset")) return NotFound();
        await Load(section);
        Feedback = TempData["Notice"] as string;
        return Page();
    }

    public IEnumerable<Guid> Sources(Guid user) => State.Licenses.Keys.Where(id => id == user ||
        DirectoryView.Active.Any(g => g.Id == id && g.SecurityEnabled && DirectoryView.Members(g).Contains(user)));
    public int Seats(string product) => DirectoryView.Users.Keys.Count(id => Sources(id).Any(s => State.Licenses[s] == product));
    public string Eligibility(Guid id)
    {
        var user = DirectoryView.Users[id];
        if (!user.Enabled || user.Guest) return "Outside enabled member profile";
        if (State.Reset == "None" || State.Reset == "Selected" &&
            !DirectoryView.Active.Any(g => g.Id == State.Selected && DirectoryView.Members(g).Contains(id))) return "Outside scope";
        var effective = Sources(id).Select(x => State.Licenses[x]).Distinct().ToList();
        if (effective.Count == 0) return "License required";
        if (effective.Count > 1 || Seats(effective[0]) > 2) return "Resolve license assignment errors";
        return State.Registered.GetValueOrDefault(id,Array.Empty<string>()).Intersect(State.Methods).Count() >= State.Required
            ? "Eligible" : State.Register ? "Registration required at sign-in" : "Registration required";
    }

    public async Task<IActionResult> OnPostAsync(string section, string command, Guid revision, Guid scope,
        Guid target, Guid role, string? name, string? value, string[]? methods, int count, bool register,
        decimal amount, int actual, int forecast, int months, Guid? exclude, bool confirm, string? notes)
    {
        boundary.RequireTrainingOperator();
        methods ??= [];
        await using var transaction = await db.Database.BeginTransactionAsync();
        await Load(section);
        try
        {
            if (methods.Any(string.IsNullOrWhiteSpace)) throw new NetworkError("Select supported methods.");
            if (!ModelState.IsValid || revision != Revision) throw new NetworkError("Invalid or stale form. Refresh and retry.");
            string Required(string? input) => input?.Trim() is { Length: >0 and <=128 } valid
                ? valid : throw new NetworkError("Enter a value of 1–128 characters.");
            void Require(bool valid)
            {
                if (!valid) throw new NetworkError("Check the scope, dependencies, selections and required values.");
            }
            var item = Items.Find(x => x.Id == scope);
            var sub = Subs.Find(x => x.Id == scope);
            var active = People.GetValueOrDefault(target);
            var message = "Saved";
            if (Subs.Count == 0)
                throw new NetworkError("No supported subscription in this directory.");
            if (item != null && Subs.Any(x => x.Id == item.Subscription && x.State != SubscriptionState.Enabled)
                && section is ("Policy" or "Locks") && command is not "Remove")
                throw new NetworkError("Select an enabled subscription.");
            if (sub is { State: not SubscriptionState.Enabled } && command is not ("Remove" or "Evaluate"))
                throw new NetworkError("Select an enabled subscription.");
            var changed = true;
            switch (section,command)
            {
                case ("Licenses","Assign"):
                    Require(active != null && Products.Contains(value) && !State.Licenses.ContainsKey(target));
                    State.Licenses.Add(target,value!);
                    if (DirectoryView.Users.Keys.Any(u => Sources(u).Select(key => State.Licenses[key]).Distinct().Count() > 1))
                        throw new NetworkError("Conflicting E3 service plans. Remove the conflicting source.");
                    if (Seats(value!) > 2) throw new NetworkError("Insufficient available licenses.");
                    break;
                case ("Licenses","Remove"):
                    Require(State.Licenses.Remove(target));
                    break;
                case ("Password reset","Save"):
                    Require(name is "All" or "None" || name == "Selected" && active?.Type == "Group");
                    Require(count is 1 or 2 && methods.Distinct().Count() >= count && methods.All(Methods.Contains));
                    State.Reset = name!;
                    State.Selected = name == "Selected" ? target : null;
                    State.Methods = methods.Distinct().ToArray();
                    State.Required = count;
                    State.Register = register;
                    break;
                case ("Password reset","Register"):
                    Require(DirectoryView.Users.ContainsKey(target) && methods.All(State.Methods.Contains));
                    State.Registered[target] = methods.Distinct().ToArray();
                    message = Eligibility(target);
                    break;
                case ("Management groups","Create"):
                    Require(Tree.ContainsKey(scope) && !Tree.Values.Contains(Required(name),StringComparer.OrdinalIgnoreCase));
                    var id = Guid.NewGuid();
                    State.Names.Add(id,Required(name));
                    State.Move(id,scope,Root);
                    break;
                case ("Management groups","Move"):
                    Require((sub != null || State.Names.ContainsKey(scope)) && confirm);
                    State.Move(scope,target,Root);
                    break;
                case ("Management groups","Delete"):
                    Require(State.Names.ContainsKey(scope) && !State.Parents.ContainsValue(scope)
                        && !State.Grants.Any(g => g.Scope == scope) && !State.Controls.Any(r => r.Scope == scope));
                    Require(!State.Controls.Any(x => x.Exclusion == scope));
                    State.Parents.Remove(scope);
                    State.Names.Remove(scope);
                    break;
                case ("Management groups","Assign"):
                    Require(Tree.ContainsKey(scope) && active != null && Roles.ContainsKey(role) && confirm);
                    var grant = new AzureScope.Core.Management.Grant(scope,target,active!.Type,role);
                    Require(!State.Grants.Any(g => g.Scope == scope && g.Principal == target && g.Role == role));
                    State.Grants.Add(grant);
                    break;
                case ("Management groups","Revoke"):
                    Require(State.Grants.RemoveAll(g => g.Scope == scope && g.Principal == target && g.Role == role) == 1);
                    break;
                case ("Policy","Assign"):
                case ("Locks","Add"):
                    Require(Scopes.ContainsKey(scope) && (section == "Policy" ? Policies.Contains(name) : item != null && name is ("ReadOnly" or "CanNotDelete")));
                    Require(notes == null || section == "Locks" && notes.Length <= 256);
                    var rule = new Control(scope,name!,Required(value),exclude,notes);
                    if (exclude.HasValue) Require(section == "Policy" && Items.Any(x => x.Id == exclude && exclude != scope && State.Applies(rule with { Exclusion=null },x,Root)));
                    if (name is "Allowed locations" or "Initiative") Require(RegionCatalog.All.Any(x => x.Id.Equals(rule.Parameter,StringComparison.OrdinalIgnoreCase)) || Items.Any(x => x.Location.Length > 0 && x.Location.Equals(rule.Parameter,StringComparison.OrdinalIgnoreCase)));
                    if (name == "Allowed resource types") Require(Items.Any(x => x.Group != null && x.Type == rule.Parameter));
                    Require(!State.Controls.Contains(rule));
                    State.Controls.Add(rule);
                    break;
                case ("Policy","Remove"):
                case ("Locks","Remove"):
                    Require((section == "Policy" ? Policies.Contains(name) : name is "ReadOnly" or "CanNotDelete")
                        && State.Controls.Remove(new(scope,name!,Required(value),exclude,notes)));
                    break;
                case ("Policy","Remediate"):
                    var modify = new Control(scope,"Inherit tag",Required(value),exclude);
                    Require(State.Controls.Contains(modify));
                    var updated = 0;
                    foreach (var asset in Items.Where(x => State.Evaluates(modify,x,Root) && x.Tag(modify.Parameter) == null))
                    {
                        if (ParentTag(asset,modify.Parameter) is not string inherited) continue;
                        Tag(asset,modify.Parameter,inherited,false);
                        if (!State.AppliedTags.TryGetValue(asset.Id,out var provenance))
                            State.AppliedTags[asset.Id] = provenance = [];
                        provenance[modify.Parameter] = inherited;
                        updated++;
                    }
                    message = $"Remediated {updated} resources";
                    break;
                case ("Budgets","Delete"):
                    Require(sub != null && State.Budgets.Remove(scope));
                    break;
                case ("Tags","Save"):
                case ("Tags","Delete"):
                    Require(item != null && Subs.Any(x => x.Id == item.Subscription && x.State == SubscriptionState.Enabled));
                    Tag(item!,Required(name),value ?? "",command == "Delete");
                    break;
                case ("Budgets","Create"):
                    Require(sub != null && amount is >0 and <=1000000000 && months is 1 or 3 or 12 &&
                        actual is >=1 and <=1000 && forecast is >=1 and <=1000 && value is "ops@example.invalid" or "finance@example.invalid");
                    State.Budgets[scope] = new(amount,actual,forecast,value!,months);
                    break;
                case ("Budgets","Evaluate"):
                    Require(sub != null && State.Budgets.ContainsKey(scope));
                    message = GovernanceState.Evaluate(State.Budgets[scope],Resources.Where(x => x.Subscription == scope).Sum(x => x.Cost));
                    changed = false;
                    break;
                default: return BadRequest();
            }
            if (changed)
            {
                if (Revision == Guid.Empty) db.Add(document);
                document.Payload = JsonSerializer.Serialize(State);
                document.Version = Guid.NewGuid();
            }
            var auditSub = item?.Subscription ?? Subs.OrderBy(x => x.TrainingKey).First().Id;
            db.ManagementEvents.Add(new ManagementEvent { SubscriptionId=auditSub, GroupName=item?.Group is Guid g ? Label(g).Split(" / ").Last() : "",
                ResourceId=item?.Id.ToString() ?? Root.ToString(), Operation=$"AzureScope/{section}/{command}",
                Caller="Training Operator", Status="Succeeded", Detail=$"{message} · {Label(scope)} · {Label(target)}" });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Notice"] = message;
        }
        catch (NetworkError error) { TempData["Notice"] = error.Message; }
        catch (DbUpdateException) { TempData["Notice"] = "Conflict. Refresh and try again."; }
        return RedirectToPage(new { section, focus=scope });
    }

    public IEnumerable<Asset> Resources => Items.Where(x => x.Group != null);

    private void Tag(Asset item,string key,string value,bool remove)
    {
        if (State.AppliedTags.TryGetValue(item.Id,out var sources))
            foreach (var old in sources.Keys.Where(k => k.Equals(key,StringComparison.OrdinalIgnoreCase)).ToArray())
                sources.Remove(old);
        if (remove && !item.Tags.Any(t => key.Equals(t.Name,StringComparison.OrdinalIgnoreCase)))
            throw new NetworkError("Select a tag on this scope.");
        var tags = item.Tags.Where(t => !key.Equals(t.Name,StringComparison.OrdinalIgnoreCase)).ToList();
        if (!remove) tags.Add(new(key,value));
        if (item.Group.HasValue && key.Length > 512) throw new NetworkError("Tag name too long.");
        if (ResourceGroups.ValidateTags(tags) is string error) throw new NetworkError(error);
        if (item.Type == "Subscription")
        {
            State.Guard(item,Root,false);
            State.Tags[item.Id] = tags;
        }
        else if (resourceGroups.Find(x => x.Id == item.Id) is {} group)
        {
            var existing = group.Tags.Find(x => x.NameKey == AzureNames.Key(key));
            if (remove && existing != null) group.Tags.Remove(existing);
            if (!remove && existing != null) existing.Value = value;
            if (!remove && existing == null) group.Tags.Add(new() { GroupId=item.Id, NameKey=AzureNames.Key(key), Name=key, Value=value });
            group.Version = Guid.NewGuid();
            group.UpdatedUtc = DateTime.UtcNow;
        }
        else if (compute.Find(x => x.Id == item.Id) is {} resource)
        {
            resource.UpdatedUtc = DateTime.UtcNow;
            resource.Tags = tags;
            resource.Version = Guid.NewGuid();
        }
        else
        {
            var network = networks.Single(x => x.Id == item.Id);
            network.UpdatedUtc = DateTime.UtcNow;
            network.Tags = tags;
            network.Version = Guid.NewGuid();
        }
    }
}
