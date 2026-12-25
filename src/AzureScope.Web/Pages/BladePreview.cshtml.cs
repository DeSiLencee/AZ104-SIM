using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages;

public sealed class BladePreviewModel(IWebHostEnvironment environment) : PageModel
{
    public bool IsSettings { get; private set; }

    public IActionResult OnGet(string? section)
    {
        if (!environment.IsDevelopment())
            return NotFound();
        IsSettings = section == "settings";
        return Page();
    }
}
