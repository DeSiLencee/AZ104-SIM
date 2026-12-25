namespace AzureScope.Core.Management;

public sealed class CustomRole
{
    public Guid Id { get; init; }=Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid SubscriptionId { get; init; }
    public required string NameKey { get; init; }
    public required string Json { get; init; }
    public Guid Version { get; init; }=Guid.NewGuid();
    public DateTime CreatedUtc { get; init; }
    public DateTime ModifiedUtc { get; init; }
    public string ArmId => $"/subscriptions/{SubscriptionId}/providers/Microsoft.Authorization/roleDefinitions/{Id}";

    public static bool Covers(IEnumerable<string> scopes,string target)
    {
        var arm=ArmResourceId.Parse(target);
        if(arm?.SubscriptionId is not Guid sub)return false;
        var subscription="/subscriptions/"+sub;
        var group=arm.ResourceGroupName==null?null:subscription+"/resourceGroups/"+arm.ResourceGroupName;
        return scopes.Any(s=>s.Equals(subscription,StringComparison.OrdinalIgnoreCase) ||
            s.Equals(group,StringComparison.OrdinalIgnoreCase));
    }
}
