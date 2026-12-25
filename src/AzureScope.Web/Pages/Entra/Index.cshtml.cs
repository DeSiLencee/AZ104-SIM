using AzureScope.Core.Identity;
using AzureScope.Simulation.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages.Entra;

public class IndexModel(DirectoryService service) : PageModel
{
    public async Task<IActionResult> OnPostAsync(string? name, Guid version)
    {
        try { await service.Rename(name, version); }
        catch (DirectoryError e) { ModelState.AddModelError("", e.Message); return Page(); }
        TempData["Notice"] = "Tenant properties saved.";
        return LocalRedirect("/entra/overview");
    }
}
