using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace AzureScope.Web.Identity;

// Notifications belong to one selection. This also discards notices after expiry or process restart.
internal sealed class IdentityTempData(CookieTempDataProvider cookies) : ITempDataProvider
{
    private const string Generation = "AzureScope.NotificationGeneration";

    public IDictionary<string, object> LoadTempData(HttpContext context)
    {
        var data = cookies.LoadTempData(context);
        if (!data.Remove(Generation, out var generation) || !Equals(generation, Current(context))) data.Clear();
        return data;
    }

    public void SaveTempData(HttpContext context, IDictionary<string, object> values)
    {
        if (values.Count != 0 && Current(context) is string generation) values[Generation] = generation;
        cookies.SaveTempData(context, values);
    }

    private static string? Current(HttpContext context) =>
        (context.Items[IdentitySessionMiddleware.StateKey] as SessionIdentity)?.Generation;
}
