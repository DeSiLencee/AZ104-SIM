using AzureScope.Core.Management;
using AzureScope.Simulation.Management;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages;

public sealed class ActivityLogModel(AzureScope.Web.Portal.PortalInventory inventory) : PageModel
{
    public IReadOnlyList<ManagementEvent> Events { get; private set; } = [];
    public IReadOnlyList<Subscription> Subscriptions { get; private set; } = [];
    public static IReadOnlyList<string> Operations { get; } =
        [.. AzureScope.Web.Pages.GovernanceModel.Sections.Concat(["Licenses","Password reset"])
            .SelectMany(section => new[] { "Create","Move","Delete","Assign","Remove","Revoke","Add","Save","Remediate","Evaluate","Register" }
                .Select(operation => $"AzureScope/{section}/{operation}")),
            "Microsoft.Storage/storageAccounts/write", "Microsoft.Storage/storageAccounts/delete", "Microsoft.Storage/storageAccounts/blobServices/write", "Microsoft.Storage/storageAccounts/fileServices/write",
            AzureScope.Simulation.Iam.IamService.DefinitionWrite,AzureScope.Simulation.Iam.IamService.DefinitionDelete,AzureScope.Simulation.Iam.IamService.Write, AzureScope.Simulation.Iam.IamService.Delete, ResourceGroups.Write, ResourceGroups.TagWrite, ResourceGroups.DeleteOperation, .. new[] { "virtualNetworks", "virtualNetworks/subnets", "virtualNetworks/virtualNetworkPeerings", "networkSecurityGroups", "networkSecurityGroups/securityRules","networkInterfaces","publicIPAddresses" }.SelectMany(t => new[] { "Microsoft.Network/" + t + "/write", "Microsoft.Network/" + t + "/delete" }),
            ..new[]{"virtualMachines","disks","availabilitySets"}.SelectMany(t=>new[]{"Microsoft.Compute/"+t+"/write","Microsoft.Compute/"+t+"/delete"}),
            ..new[]{"start","restart","deallocate","powerOff"}.Select(t=>"Microsoft.Compute/virtualMachines/"+t+"/action")];

    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true)] public Guid? Subscription { get; set; }
    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true)] public string? Group { get; set; }
    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true)] public int Days { get; set; } = 7;
    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true)] public string? Operation { get; set; }
    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true)] public string? Status { get; set; }

    public async Task OnGetAsync()
    {
        Subscriptions = await inventory.Subscriptions();
        Days = Days is 1 or 7 or 30 or 0 ? Days : 7;
        Events = await inventory.Events(Subscription, Group, Days > 0 ? DateTime.UtcNow.AddDays(-Days) : null, Operation, Status);
    }
}
