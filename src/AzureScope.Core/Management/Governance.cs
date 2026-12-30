using System.Text.Json;
using AzureScope.Core.Networking;

namespace AzureScope.Core.Management;

public sealed class GovernanceDocument
{
    public Guid Id { get; init; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public string Payload { get; set; } = "{}";
    public GovernanceState Read() => JsonSerializer.Deserialize<GovernanceState>(Payload)!;
}

public record Grant(Guid Scope, Guid Principal, string Type, Guid Role)
{
    public Guid Id { get; init; } = Guid.NewGuid();
}
public record Control(Guid Scope, string Kind, string Parameter, Guid? Exclusion = null, string? Notes = null);
public record Budget(decimal Amount, int Actual, int Forecast, string Recipient, int Months);
public record Asset(Guid Id, Guid Subscription, Guid? Group, string Name, string Type, string Location,
    List<TagInput> Tags)
{
    public string? Tag(string key) => Tags.FirstOrDefault(t => t.Name.Equals(key,StringComparison.OrdinalIgnoreCase))?.Value;
    public decimal Cost => Type switch { "Virtual machine" => 60, "Storage account" => 12, _ => 5 };
}
public sealed class GovernanceState
{
    // The tenant ID represents the root. Unplaced subscriptions belong to it.
    public Dictionary<Guid,string> Names { get; set; } = [];
    public Dictionary<Guid,Guid> Parents { get; set; } = [];
    public List<Grant> Grants { get; set; } = [];
    public List<Control> Controls { get; set; } = [];
    public Dictionary<Guid,Dictionary<string,string>> AppliedTags { get; set; } = [];
    public Dictionary<Guid,List<TagInput>> Tags { get; set; } = [];
    public Dictionary<Guid,Budget> Budgets { get; set; } = [];
    public Dictionary<Guid,string> Licenses { get; set; } = [];
    public Guid? Selected { get; set; }
    public string Reset { get; set; } = "None";
    public int Required { get; set; } = 1;
    public string[] Methods { get; set; } = ["Email"];
    public bool Register { get; set; }
    public Dictionary<Guid,string[]> Registered { get; set; } = [];

    public IEnumerable<Guid> Ancestors(Guid id, Guid root)
    {
        var seen = new HashSet<Guid> { id };
        while (id != root)
        {
            id = Parents.GetValueOrDefault(id,root);
            if (!seen.Add(id)) throw new NetworkError("A management group cannot contain itself.");
            yield return id;
        }
    }

    public void Move(Guid id, Guid parent, Guid root)
    {
        if (id == Guid.Empty || id == root || parent != root && !Names.ContainsKey(parent) ||
            id == parent || Ancestors(parent,root).Contains(id))
            throw new NetworkError("Choose a valid parent outside this branch.");
        Parents[id] = parent;
    }

    public bool Applies(Control rule, Asset item, Guid root)
    {
        var path = new List<Guid> { item.Id, item.Subscription };
        if (item.Group is Guid group) path.Add(group);
        path.AddRange(Ancestors(item.Subscription,root));
        return path.Contains(rule.Scope) && !(rule.Exclusion is Guid excluded && path.Contains(excluded));
    }

    public bool Evaluates(Control rule, Asset item, Guid root) =>
        item.Type != "Subscription" && Applies(rule,item,root) &&
        (item.Group.HasValue || rule.Kind is "Require tag" or "Audit tag");

    public static bool Compliant(Control rule, Asset item, string? inherited) => rule.Kind switch
    {
        "Allowed locations" => item.Location.Equals(rule.Parameter,StringComparison.OrdinalIgnoreCase),
        "Require tag" or "Audit tag" => item.Tag(rule.Parameter) != null,
        "Inherit tag" => inherited == null || item.Tag(rule.Parameter) != null,
        "Allowed resource types" => item.Type == rule.Parameter,
        "Initiative" => item.Tag("Environment") != null && item.Location.Equals(rule.Parameter,StringComparison.OrdinalIgnoreCase),
        _ => true
    };

    public void CheckLocks(Asset item, Guid root, bool deleting)
    {
        foreach (var rule in Controls.Where(r => Applies(r,item,root)))
            if (rule.Kind == "ReadOnly" || deleting && rule.Kind == "CanNotDelete")
                throw new NetworkError($"Blocked by {rule.Kind} lock: {rule.Parameter}.");
    }

    public void Guard(Asset item, Guid root, bool deleting)
    {
        CheckLocks(item,root,deleting);
        if (deleting) return;
        foreach (var rule in Controls)
        {
            if (!Evaluates(rule,item,root)) continue;
            if (rule.Kind is ("Allowed locations" or "Require tag" or "Allowed resource types")
                && !Compliant(rule,item,null))
                throw new NetworkError($"Denied by policy: {rule.Kind} ({rule.Parameter}).");
        }
    }

    public static string Evaluate(Budget budget, decimal monthly)
    {
        var actual = monthly * budget.Months;
        var forecast = actual * 1.25m;
        return $"Actual {actual:C} · Forecast {forecast:C} · Actual alert: {actual >= budget.Amount * budget.Actual / 100} · Forecast alert: {forecast >= budget.Amount * budget.Forecast / 100} · {budget.Recipient}";
    }
}
