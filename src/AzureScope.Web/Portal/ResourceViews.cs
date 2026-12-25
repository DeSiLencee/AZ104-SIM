namespace AzureScope.Web.Portal;

public sealed record ResourceRow(string Id, IReadOnlyList<string> Cells, string? Route = null, string? SearchText = null, string? Symbol = null);
public sealed record ResourceListView(IReadOnlyList<string> Columns, IReadOnlyList<string> Filters,
    IReadOnlyList<ResourceRow> Rows, string EmptyMessage, string? CreateRoute = null, int PageSize = 25, SubscriptionFilter? Scope = null);
public sealed record BladeLink(string Label, string Route, bool Active = false);
public sealed record BladeGroup(string Label, IReadOnlyList<BladeLink> Links);
public sealed record ResourceBladeView(string Title, string ResourceType, IReadOnlyList<BladeGroup> Groups,
    IReadOnlyList<BladeLink> Commands, string DetailTitle, string Detail, bool FilterNavigation = true,
    string? ContentPartial = null,string? Symbol=null);
