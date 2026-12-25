using AzureScope.Core.Management;

namespace AzureScope.Web.Portal;

public sealed record SubscriptionFilter(IReadOnlyList<Subscription> Subscriptions, IReadOnlyList<Guid> Selected)
{
    public static async Task<SubscriptionFilter> Load(PortalInventory store, HttpRequest request,
        HttpResponse response, Guid[] supplied, bool explicitFilter)
    {
        var subscriptions = await store.Subscriptions();
        var selected = supplied;
        if (!explicitFilter && selected.Length == 0 && request.Cookies.TryGetValue("azurescope.subscription-filter", out var saved))
            selected = saved.Split(',').Select(value => Guid.TryParse(value, out var id) ? id : Guid.Empty).ToArray();
        selected = subscriptions.Select(s => s.Id).Intersect(selected).ToArray();
        if (explicitFilter)
            response.Cookies.Append("azurescope.subscription-filter", string.Join(",", selected),
                new CookieOptions { MaxAge = TimeSpan.FromDays(365), HttpOnly = true, SameSite = SameSiteMode.Lax });
        return new(subscriptions, selected);
    }
}
