namespace AzureScope.Core.Management;

public enum WriteResult { Saved, Conflict, Duplicate, Dependency }

public interface IManagementStore
{
    Task<IReadOnlyList<Subscription>> Subscriptions();
    Task<Subscription?> Subscription(Guid id);
    Task EnsureTrainingSubscription(bool secondary);
    Task<IReadOnlyList<ResourceGroup>> Groups(IReadOnlyList<Guid>? subscriptions = null);
    Task<ResourceGroup?> Group(Guid id);
    Task<bool> GroupNameExists(Guid subscription, string key);
    Task<bool> HasDependencies(Guid group);
    void Add(ResourceGroup group);
    void Delete(ResourceGroup group);
    void AddEvent(ManagementEvent entry);
    Task<WriteResult> Save();
    Task<IReadOnlyList<ManagementEvent>> Events(Guid? subscription, string? group, DateTime? since,
        string? operation, string? status);
    Task RecordView(Guid group);
    Task<IReadOnlyList<RecentGroup>> Recent();
}
