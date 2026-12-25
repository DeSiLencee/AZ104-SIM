using AzureScope.Core.Management;
using AzureScope.Simulation.Compute;
using AzureScope.Simulation.Iam;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AzureScope.Web.Pages;

public sealed class AuthorizationPreviewModel(IamService iam, IAuthorizationDecisionService authorization) : PageModel
{
    public AssignmentScope Target { get; private set; } = null!;
    public AuthorizationResult? Result { get; private set; }
    public static readonly Workflow[] Available = [Workflow.Atomic, Workflow.CreateVm, Workflow.AttachDisk,
        Workflow.DetachDisk, Workflow.ResizeVm, Workflow.AssociateNsg, Workflow.PeerNetworks, Workflow.DeleteGroup, Workflow.DeleteVm];
    public async Task<IActionResult> OnGetAsync([FromRoute] Guid id, Workflow? workflow, string? operation,
        Guid? related, Guid? child, string? name, string? reverse, bool reciprocal)
    {
        try { Target = await iam.Scope(id); }
        catch (IamError) { return NotFound(); }
        if (!ModelState.IsValid || workflow != null && !Available.Contains(workflow.Value)) return BadRequest();
        if (workflow != null)
        {
            var configuration = new ComputeInput
            {
                Name = name ?? "", NetworkName = reverse, Group = id,
                Subscription = Target.Subscription.Id, Subnet = child
            };
            Result = await authorization.Decide(new(workflow.Value, id, operation, related, child, configuration,
                Reciprocal: reciprocal, Name: name, ReverseName: reverse));
        }
        return Page();
    }
}
