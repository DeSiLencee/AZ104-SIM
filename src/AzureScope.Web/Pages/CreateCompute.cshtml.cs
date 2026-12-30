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
    public Dictionary<Guid,string> Pools { get; private set; } = [];
    public bool Vm => Kind == "virtual-machines";
    public bool Storage => Kind == "storage-accounts";
    public string[] Steps => Hosting.IsService(Kind) ? Hosting.Steps(Kind) : Storage ? ["Basics", "Advanced", "Networking", "Data protection", "Security", "Encryption", "Tags", "Review + create"] : Kind == "scale-sets" ? ["Basics", "Disks", "Networking", "Scaling", "Tags", "Review + create"] : Vm ? ["Basics", "Disks", "Networking", "Management", "Monitoring", "Advanced", "Tags", "Review + create"] : ["Basics", "Tags", "Review + create"];
    public string Step { get; private set; } = "Basics";
    public string? Error { get; private set; }
    public IReadOnlyList<ResourceGroup> Groups { get; private set; } = [];
    public IReadOnlyList<Subscription> Subscriptions { get; private set; } = [];
    public List<ComputeResource> Items { get; private set; } = [];
    public List<NetworkResource> Networks { get; private set; } = [];
    async Task Load(string kind)
    {
        if (kind == "scale-sets") Pools = await inventory.Balancers();
        Kind = kind; var catalog = ServiceCatalog.Find(kind)!;
        ViewData["ParentLabel"] = catalog.Name; ViewData["ParentRoute"] = catalog.Route;
        ViewData["Title"] = kind switch
        {
            "storage-accounts" => "Create a storage account",
            _ when Hosting.IsService(kind) => "Create " + Hosting.Types[kind].Label,
            "scale-sets" => "Create a virtual machine scale set",
            "snapshots" => "Create snapshot",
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
        if ((Hosting.IsService(kind) || kind is ("snapshots" or "scale-sets")) && !inventory.Operator) return StatusCode(403);
        if (kind == "storage-accounts")
            Input.Account = new() { BlobDays = 7, ContainerDays = 7, ShareDays = 7 };
        await Load(kind);
        if (inventory.Operator && Guid.TryParse(Request.Query["source"],out var source) &&
            Items.SingleOrDefault(a => a.Id == source) is { } origin)
        {
            Input.Group = origin.GroupId;
            Input.Subscription = origin.Group.SubscriptionId;
            Input.Location = origin.Location;
            if (kind == "app-services" && origin is Hosting { Product: "app-service-plans" } plan)
            {
                Input.Hosting.Plan = plan.Id;
                Input.Hosting.Os = plan.Configuration.Os;
            }
            if (origin is AvailabilitySet && kind == "virtual-machines")
            {
                Input.Set = origin.Id;
                Input.Availability = "Set";
            }
            if (origin is ManagedDisk && kind == "snapshots") Input.Target = source;
            if (origin is DiskSnapshot && kind == "disks") Input.SnapshotId = source;
        }
        if (Input.Subscription == Guid.Empty) Input.Subscription = Subscriptions.FirstOrDefault()?.Id ?? Guid.Empty;
        Input.DeleteOs = true;
        Tags.Add(new());
        return Page();
    }
    public async Task<IActionResult> OnPostAsync(string kind, string? action, int? remove)
    {
        if (!ComputeResource.Supported(kind)) return NotFound();
        if ((Hosting.IsService(kind) || kind is ("snapshots" or "scale-sets")) && !inventory.Operator) return StatusCode(403);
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
