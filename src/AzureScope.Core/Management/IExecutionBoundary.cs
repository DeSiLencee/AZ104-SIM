namespace AzureScope.Core.Management;

// Standalone simulation fixtures are trusted. The Web host registers this boundary for every request.
public interface IExecutionBoundary
{
    void RequireResourceCommand();
    void RequireTrainingOperator();
}
