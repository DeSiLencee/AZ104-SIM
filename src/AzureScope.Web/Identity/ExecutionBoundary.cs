using AzureScope.Core.Management;
using AzureScope.Simulation.Identity;

namespace AzureScope.Web.Identity;

public sealed class ExecutionBoundary(ICurrentIdentityContext identity, IHttpContextAccessor http) : IExecutionBoundary
{
    private bool executing;
    internal async Task<T> ExecuteApproved<T>(Func<Task<T>> operation)
    {
        executing = true;
        try { return await operation(); }
        finally { executing = false; }
    }

    public void RequireResourceCommand()
    {
        if (!executing) RequireTrainingOperator();
    }

    public void RequireTrainingOperator()
    {
        if (http.HttpContext != null && identity.Current.Mode != IdentityMode.TrainingOperator)
            throw new ResourceAccessError("Training Operator required", "This operation requires a verified command or Training Operator.", 403);
    }
}
