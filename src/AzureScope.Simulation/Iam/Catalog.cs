using AzureScope.Core.Management;
using System.Text.Json;

namespace AzureScope.Simulation.Iam;

public sealed record RoleDefinition(string Category,string Url,JsonElement Definition,Guid? Version=null)
{
    public Guid Id => Definition.GetProperty("name").GetGuid();
    public string Name => Definition.GetProperty("roleName").GetString()!;
    public string Description => Definition.GetProperty("description").GetString()!;
    public bool Custom=>Version.HasValue;
    public string[] Scopes=>Definition.GetProperty("assignableScopes").Deserialize<string[]>()!;
    public bool Available(string target)=>!Custom || CustomRole.Covers(Scopes,target);
    public bool Visible(AssignmentScope scope)=>Available(scope.ArmId) || (scope.Kind=="Subscription" &&
        ArmResourceId.Parse(Definition.GetProperty("id").GetString()!)?.SubscriptionId==scope.Id);
    public bool Privileged => Category=="Privileged";
    public bool Delegation => Name is "Owner" or "Role Based Access Control Administrator" or "User Access Administrator";
    public bool StorageCondition => Name is "Storage Blob Data Contributor" or "Storage Blob Data Reader";
}
public static class Catalog
{
    public const string Version="2026-12-23";
    public static readonly IReadOnlyList<RoleDefinition> Roles=Load();
    static IReadOnlyList<RoleDefinition> Load()
    {
        using var stream=typeof(Catalog).Assembly.GetManifestResourceStream("AzureRoles")!;
        var entries=JsonSerializer.Deserialize<RoleDefinition[]>(stream,new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        return Array.AsReadOnly(entries);
    }
}
