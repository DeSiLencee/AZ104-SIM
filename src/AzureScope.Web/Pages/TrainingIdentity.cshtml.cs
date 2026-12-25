using AzureScope.Core.Identity;
using AzureScope.Simulation.Identity;
using AzureScope.Web.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages;

public sealed class TrainingIdentityModel(ICurrentIdentityContext current, ITrainingIdentityService directory,
    ILogger<TrainingIdentityModel> logger) : PageModel
{
    public TrainingIdentity Current => current.Current;
    public IReadOnlyList<DirectoryUser> Results { get; private set; } = [];
    public DirectoryUser? Selection { get; private set; }
    public string Query { get; private set; } = "";
    public string ReturnPath { get; private set; } = "/";
    public int Index { get; private set; }
    public int Pages { get; private set; }
    public string? Error { get; private set; }
    public string? EntraReturn => ReturnPath.StartsWith("/entra", StringComparison.Ordinal) ? ReturnPath : null;

    public async Task OnGetAsync(string? q, int index, Guid? user, string? returnTo)
    {
        ReturnPath = LocalPath(returnTo);
        Query = q?.Trim() is { Length: <= 256 } search ? search : "";
        var users = (await directory.Users(Current.TenantId)).Where(u => u.DeletedUtc == null).ToArray();
        Selection = users.SingleOrDefault(u => u.Id == user);
        var matching = users.Where(u => u.DisplayName.Contains(Query, StringComparison.OrdinalIgnoreCase) ||
            u.Upn.Contains(Query, StringComparison.OrdinalIgnoreCase) ||
            u.Id.ToString().Contains(Query, StringComparison.OrdinalIgnoreCase)).OrderBy(u => u.DisplayName)
            .ThenBy(u => u.Id).ToArray();
        Pages = Math.Max(1, (matching.Length + 14) / 15);
        Index = Math.Clamp(index, 0, Pages - 1);
        Results = matching.Skip(Index * 15).Take(15).ToArray();
        if (user.HasValue && Selection == null) Error = "The selected directory account is unavailable.";
    }

    public async Task<IActionResult> OnPostAsync(string operation, Guid? user, string? returnTo)
    {
        if (!ModelState.IsValid || Request.Query.Count != 0 || Request.Form.Any(x => x.Value.Count != 1 ||
            x.Key is not ("operation" or "user" or "returnTo" or "__RequestVerificationToken")))
            return BadRequest();

        IdentityMode mode;
        if (operation == "recover" && user == null)
        {
            mode = IdentityMode.TrainingOperator;
        }
        else if (operation == "select" && user != null)
        {
            var selected = await directory.Resolve(IdentityMode.Preview, user);
            if (selected.Mode != IdentityMode.Preview || Current.Mode == IdentityMode.RecoveryRequired)
            {
                logger.LogInformation("Training identity selection rejected ({State})", selected.State);
                await OnGetAsync(null, 0, user, returnTo);
                Error = "This account is unavailable for selection. Check its directory status and recover the session if needed.";
                return Page();
            }
            mode = IdentityMode.Preview;
        }
        else return BadRequest();

        TempData.Clear();
        IdentitySessionMiddleware.Change(HttpContext, HttpContext.RequestServices.GetRequiredService<IdentitySessionStore>(), mode, user);
        logger.LogInformation("Training session switched to {Mode}", mode);
        return LocalRedirect(LocalPath(returnTo));
    }

    private string LocalPath(string? value) =>
        Url.IsLocalUrl(value) && value!.StartsWith('/') && !value.StartsWith("/training-identity", StringComparison.OrdinalIgnoreCase)
            ? value : "/";
}
