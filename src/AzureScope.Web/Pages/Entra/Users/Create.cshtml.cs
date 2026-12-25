using AzureScope.Core.Identity;
using AzureScope.Simulation.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages.Entra.Users;

public class CreateModel(DirectoryService directory) : PageModel
{
    [BindProperty] public UserInput Input { get; set; } = new();
    [BindProperty] public Guid Version { get; set; }
    [BindProperty] public bool SendMessage { get; set; }
    [BindProperty] public string? Message { get; set; }
    public bool Editing => Id != null;
    public Guid? Id { get; private set; }
    public bool Invite { get; private set; }
    public DirectoryUser? Preview { get; private set; }
    public int Step { get; private set; }
    public string[] Steps => ["Basics","Properties","Assignments", Invite ? "Review + invite" : "Review + create"];
    public string Cancel => Editing ? "/entra/users/" + Id : "/entra/users";
    public async Task<IActionResult> OnGetAsync([FromRoute] Guid? id)
    {
        Id = id;
        Invite = Request.Path.Value!.TrimEnd('/').EndsWith("/invite", StringComparison.OrdinalIgnoreCase);
        if (Editing)
        {
            var user = (await directory.Users()).SingleOrDefault(x => x.Id == id && x.DeletedUtc == null);
            if (user == null) return NotFound();
            Version = user.Version;
            Invite = user.Guest;
            Input = UserInput.From(user);
        }
        else Input.Domain = (await directory.Tenant()).Domain;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] Guid? id, string action)
    {
        Id = id;
        Invite = Request.Path.Value!.TrimEnd('/').EndsWith("/invite", StringComparison.OrdinalIgnoreCase);
        if (Editing)
        {
            var current = (await directory.Users()).SingleOrDefault(x => x.Id == id && x.DeletedUtc == null);
            if (current == null) return NotFound();
            Invite = current.Guest;
        }
        if (!Editing && int.TryParse(action, out int step) && step is >= 0 and <= 2)
        {
            Step = step;
            return Page();
        }
        try
        {
            if (!ModelState.IsValid) throw new DirectoryError("Check the selected values.");
            if (Message?.Length > 1000) throw new DirectoryError("Shorten the training invitation message.", "Message");
            var result = await directory.Save(Input, Invite, id, Version, !Editing && action != "commit");
            if (!Editing && action != "commit")
            {
                Preview = result;
                Step = 3;
                return Page();
            }
            TempData["Notice"] = Editing ? "User properties saved." : Invite ?
                "Guest created. Invitation simulated only. No email sent." : "User created successfully.";
            return LocalRedirect("/entra/users/" + result.Id);
        }
        catch (DirectoryError e)
        {
            Step = !Editing && e.Field != null && (e.Field.StartsWith("Profile.") || e.Field == "ManagerId") ? 1 : 0;
            ModelState.AddModelError(e.Field == null ? "" : e.Field == "Message" ? "Message" : "Input." + e.Field, e.Message);
            return Page();
        }
    }
}
