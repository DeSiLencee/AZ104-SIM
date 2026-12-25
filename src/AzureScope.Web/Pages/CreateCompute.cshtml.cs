using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Compute;
using AzureScope.Web.Portal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using AzureScope.Web.Identity;

namespace AzureScope.Web.Pages;

public class CreateComputeModel(AzureScope.Web.Portal.PortalInventory inventory, ResourceCommands commands) : PageModel
{
    [BindProperty] public ComputeInput Input { get; set; } = new();
    [BindProperty] public List<TagField> Tags { get; set; } = [];
    public string Kind { get; private set; } = "";
    public bool Vm => Kind == "virtual-machines";
    public bool Storage => Kind == "storage-accounts";
    public string[] Steps => Storage ? ["Basics", "Advanced", "Networking", "Data protection", "Security", "Encryption", "Tags", "Review + create"] : Vm ? ["Basics", "Disks", "Networking", "Management", "Monitoring", "Advanced", "Tags", "Review + create"] : ["Basics", "Tags", "Review + create"];
    public string Step { get; private set; } = "Basics";
    public string? Error { get; private set; }
    public IReadOnlyList<ResourceGroup> Groups { get; private set; } = [];
    public IReadOnlyList<Subscription> Subscriptions { get; private set; } = [];
    public List<ComputeResource> Items { get; private set; } = [];
    public List<NetworkResource> Networks { get; private set; } = [];
    async Task Load(string kind)
    {
        Kind = kind; var catalog = ServiceCatalog.Find(kind)!;
        ViewData["ParentLabel"] = catalog.Name; ViewData["ParentRoute"] = catalog.Route;
        ViewData["Title"] = kind switch
        {
            "storage-accounts" => "Create a storage account",
            "virtual-machines" => "Create a virtual machine",
            "disks" => "Create a managed disk",
            "network-interfaces" => "Create network interface",
            "availability-sets" => "Create availability set",
            _ => "Create public IP address"
        };
        Groups = await inventory.Groups(); Subscriptions = await inventory.PlacementSubscriptions();
        Items = await inventory.Compute(); Networks = await inventory.Networks();
    }
    public async Task<IActionResult> OnGetAsync(string kind)
    {
        if (!ComputeResource.Supported(kind)) return NotFound();
        if (kind == "storage-accounts")
            Input.Account = new() { BlobDays = 7, ContainerDays = 7, ShareDays = 7 };
        await Load(kind); Input.Subscription = Subscriptions.FirstOrDefault()?.Id ?? Guid.Empty; Input.DeleteOs = true; Tags.Add(new()); return Page();
    }
    public async Task<IActionResult> OnPostAsync(string kind, string? action, int? remove)
    {
        if (!ComputeResource.Supported(kind)) return NotFound();
        await Load(kind);
        if (Vm && Request.Form["Inbound"] == "None")
        {
            Input.Port = 0;
            ModelState.Remove("Input.Port");
        }
        if (remove is int index && index >= 0 && index < Tags.Count) { Tags.RemoveAt(index); action = "Tags"; }
        if (action == "Add tag") { if (Tags.Count < 50) Tags.Add(new()); action = "Tags"; }
        Step = action != null && Steps.Contains(action) ? action : "Review + create";
        if (Step != "Review + create") return Page();
        try
        {
            if (ModelState.Any(e => e.Value?.Errors.Count > 0 && e.Key.StartsWith("Input."))) throw new NetworkError("Check required fields, selections and numeric values.");
            Input.Tags = TagField.Read(Tags).ToList();
            if (Storage)
            {
                if (Input.Account == null) throw new NetworkError("Choose account settings.");
                StorageAccount.ValidateAccountName(Input.Name);
                StoragePolicy.ValidateProtection(Input.Account);
                Input.Account.Firewall = StorageNetworkPolicy.Normalize(Input.Account);
                var group = Groups.SingleOrDefault(g => g.Id == Input.Group && g.SubscriptionId == Input.Subscription)
                    ?? throw new NetworkError("Select an available resource group on Basics.");
                var payload = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new
                {
                    Caller = HttpContext.RequestServices.GetRequiredService<AzureScope.Simulation.Identity.ICurrentIdentityContext>().Current.User?.Id,
                    Session = (HttpContext.Items[AzureScope.Web.Identity.IdentitySessionMiddleware.StateKey]
                        as AzureScope.Web.Identity.SessionIdentity)?.Generation,
                    Parents = Input.AddSubnets.Select(id => Input.SubnetParents.GetValueOrDefault(id)),
                    Subscriptions = Input.AddSubnets.Select(id => Input.SubnetSubscriptions.GetValueOrDefault(id)),
                    group.Version, Input.Subscription, Input.Group, Input.Location, Input.Name, Input.Account, Input.AddSubnets, Versions = Input.AddSubnets.Select(id => Input.SubnetVersions.GetValueOrDefault(id)), Input.Tags
                });
                var stamp = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(payload));
                if (action == "Create" && TempData["StorageReview"] as string != stamp)
                    throw new NetworkError("The selection changed. Review the account again.");
                if (action == "Create") TempData.Remove("StorageReview");
                else TempData["StorageReview"] = stamp;
            }
            var created = await commands.CreateCompute(kind, Input, action != "Create");
            if (action == "Create") { TempData["PortalNotification"] = "Deployment succeeded. " + created.Name + " created."; return LocalRedirect(created.Route); }
        }
        catch (NetworkError e) { Error = e.Message; if (Storage) TempData.Remove("StorageReview"); }
        return Page();
    }
}
