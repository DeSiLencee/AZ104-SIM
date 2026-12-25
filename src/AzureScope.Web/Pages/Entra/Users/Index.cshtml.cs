using AzureScope.Core.Identity;
using AzureScope.Simulation.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages.Entra.Users;

public class IndexModel(DirectoryService directory) : PageModel
{
    public async Task<IActionResult> OnPostAsync(string operation, string[] selected, bool detail)
    {
        var path = operation is "Restore user" or "Permanently delete" ? "/entra/users/deleted" : "/entra/users";
        var versions = new Dictionary<Guid, Guid>();
        foreach (var key in selected)
        {
            var pair = key.Split(':');
            if (pair.Length != 2 || !Guid.TryParse(pair[0], out var id) ||
                !Guid.TryParse(pair[1], out var version) || !versions.TryAdd(id, version)) return BadRequest();
        }
        try
        {
            await directory.Apply(operation, versions);
            TempData["Notice"] = $"{operation} completed for {versions.Count} user(s). Simulation only.";
            if (detail && versions.Count == 1 && operation != "Delete user" && path == "/entra/users")
                path += "/" + versions.Keys.Single();
        }
        catch (DirectoryError error) { TempData["Notice"] = error.Message; }
        return LocalRedirect(path);
    }
}
