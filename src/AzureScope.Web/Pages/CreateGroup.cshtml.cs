using AzureScope.Core.Management;
using AzureScope.Simulation.Management;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using AzureScope.Web.Identity;

namespace AzureScope.Web.Pages;

public sealed class CreateGroupModel(AzureScope.Web.Portal.PortalInventory inventory, ResourceCommands commands) : PageModel
{
    [BindProperty] public Guid SubscriptionId { get; set; }
    [BindProperty] public string? Name { get; set; }
    [BindProperty] public string? Location { get; set; }
    [BindProperty] public List<TagField> Tags { get; set; } = [];
    public IReadOnlyList<Subscription> Subscriptions { get; private set; } = [];
    public string Step { get; private set; } = "Basics";
    public bool Valid { get; private set; }
    public string? Error { get; private set; }

    public async Task OnGetAsync(Guid? subscription)
    {
        Subscriptions = await inventory.Subscriptions();
        SubscriptionId = subscription ?? Subscriptions.FirstOrDefault()?.Id ?? Guid.Empty;
    }

    public async Task<IActionResult> OnPostAsync(string? action, int? remove)
    {
        if (remove.HasValue) action = "Remove tag";
        Subscriptions = await inventory.Subscriptions();
        Step = action is "Tags" or "Add tag" or "Remove tag" ? "Tags" :
            action is "Review + create" or "Create" ? "Review + create" : "Basics";
        if (action == "Add tag" && Tags.Count < 50) Tags.Add(new());
        if (action == "Remove tag" && remove is int index && index >= 0 && index < Tags.Count) Tags.RemoveAt(index);

        if (Step != "Review + create") return Page();

        var input = new GroupRequest(SubscriptionId, Name ?? "", Location ?? "", TagField.Read(Tags));
        if (!ModelState.IsValid)
        {
            Error = "Correct the submitted fields before continuing.";
            return Page();
        }
        if (action == "Create")
        {
            var result = await commands.CreateGroup(input, false);
            if (result.Success)
            {
                TempData["PortalNotification"] = $"Resource group {Name} created.";
                return RedirectToPage("/GroupDetail", new { id = result.GroupId });
            }

            Error = result.Error;
            TempData["PortalNotification"] = $"Resource group creation failed: {Error}";
        }
        else
        {
            Error = (await commands.CreateGroup(input, true)).Error;
            Valid = Error is null;
        }
        return Page();
    }
}

public sealed class TagField
{
    public string? Name { get; set; }
    [System.ComponentModel.DataAnnotations.DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? Value { get; set; }

    public static TagInput[] Read(IEnumerable<TagField> tags) =>
        tags.Where(tag => !string.IsNullOrEmpty(tag.Name) || !string.IsNullOrEmpty(tag.Value))
            .Select(tag => new TagInput(tag.Name ?? "", tag.Value)).ToArray();
}
