using AzureScope.Core.Identity;
using AzureScope.Web.Identity;
using AzureScope.Simulation.Iam;
using Microsoft.AspNetCore.Antiforgery;
using AzureScope.Simulation.Identity;
using AzureScope.Core.Compute;
using AzureScope.Simulation.Compute;
using AzureScope.Core.Networking;
using AzureScope.Simulation.Networking;
using AzureScope.Infrastructure;
using AzureScope.Core.Management;
using AzureScope.Simulation.Management;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var app = Program.CreateApplication(new WebApplicationOptions { Args = args });
app.Run();

public partial class Program
{
    public const string LocalUrl = "http://localhost:5100";

    public static WebApplication CreateApplication(WebApplicationOptions options)
    {
        var builder = WebApplication.CreateBuilder(options);
        LocalBindings.Configure(builder);
        var dbPath = DatabasePathResolver.Resolve(builder.Environment.ContentRootPath);
        var connection = new SqliteConnectionStringBuilder { DataSource = dbPath, ForeignKeys = true };
        builder.Services.AddDbContext<AppDbContext>(dbOptions => dbOptions.UseSqlite(connection.ToString()));
        var lifetime = IdentityLifetime.Default;
        if (builder.Environment.IsEnvironment("IdentityVerification") &&
            int.TryParse(builder.Configuration["IdentityVerificationIdleSeconds"], out var idleSeconds) &&
            idleSeconds is >= 1 and <= 60)
            lifetime = lifetime with { Idle = TimeSpan.FromSeconds(idleSeconds) };
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton(lifetime);
        builder.Services.AddSingleton<IdentitySessionStore>();
        builder.Services.AddSingleton<IAntiforgeryAdditionalDataProvider, IdentityGeneration>();
        builder.Services.AddScoped<ITrainingIdentityService, TrainingIdentityService>();
        builder.Services.AddScoped<IdentityContext>();
        builder.Services.AddScoped<IAuthorizationRequirementResolver, RequirementResolver>();
        builder.Services.AddScoped<IAuthorizationDecisionService, AuthorizationDecisionService>();
        builder.Services.AddScoped<AzureScope.Web.Portal.PortalInventory>();
        builder.Services.AddScoped<ResourceCommands>();
        builder.Services.AddScoped<StorageAccess>();
        builder.Services.AddScoped<StorageObjects>();
        builder.Services.AddScoped<StoragePolicies>();
        builder.Services.AddSingleton(new StorageLimits(builder.Configuration.GetValue<long?>("Storage:AggregateBytes") ?? 256L * 1024 * 1024));
        builder.Services.AddScoped<ExecutionBoundary>();
        builder.Services.AddScoped<IExecutionBoundary>(sp => sp.GetRequiredService<ExecutionBoundary>());
        builder.Services.AddScoped<IResourceVisibilityPlanner, ResourceVisibilityPlanner>();

        builder.Services.AddScoped<ICurrentIdentityContext>(sp => sp.GetRequiredService<IdentityContext>());
        builder.Services.AddRazorPages(pages =>
        {
            pages.Conventions.ConfigureFilter(new Microsoft.AspNetCore.Mvc.ServiceFilterAttribute(typeof(PortalAuthorizationFilter)));
            pages.Conventions.AddPageRoute("/Entra/Groups/Index", "/entra/users/{key:guid}/groups");
            pages.Conventions.AddPageRoute("/Entra/Index", "/entra/overview");
            pages.Conventions.AddPageRoute("/Entra/Users/Index", "/entra/users/deleted");
            pages.Conventions.AddPageRoute("/Entra/Users/Create", "/entra/users/invite");
            pages.Conventions.AddPageRoute("/Entra/Users/Create", "/entra/users/{id:guid}/edit");
        });
        builder.Services.AddSingleton<Microsoft.AspNetCore.Mvc.ViewFeatures.CookieTempDataProvider>();
        builder.Services.AddSingleton<Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataProvider, IdentityTempData>();
        builder.Services.AddScoped<PortalAuthorizationFilter>();
        builder.Services.AddScoped<IManagementStore, ManagementStore>();
        builder.Services.AddScoped<ResourceGroups>();
        builder.Services.AddScoped<INetworkStore, NetworkStore>();
        builder.Services.AddScoped<Networks>();
        builder.Services.AddScoped<IComputeStore, ComputeStore>();
        builder.Services.AddScoped<ComputeService>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<IDirectoryStore, DirectoryStore>();
        builder.Services.AddScoped<DirectoryService>();
        builder.Services.AddScoped<IAssignmentStore, AssignmentStore>();
        builder.Services.AddScoped<AzureScope.Simulation.Iam.IamService>();
        builder.Services.AddScoped<IGroupStore, GroupStore>();
        builder.Services.AddScoped<GroupService>();
        builder.Services.AddScoped<IMembershipResolver>(sp => sp.GetRequiredService<GroupService>());

        var app = builder.Build();
        app.Logger.LogInformation("AzureScope.Web build {BuildId}", typeof(Program).Module.ModuleVersionId);
        using (var scope = app.Services.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (File.Exists(dbPath) && !builder.Configuration.GetValue<bool>("Storage:AllowExistingUpgrade") &&
                database.Database.GetPendingMigrations().Any(x => x is "20261228000100_StorageHistory" or "20261229000100_StorageContinuity" or "20261230000100_StorageRecovery" or "20261231000100_StorageCopies" or "20270101000100_StorageIntervals"))
                throw new InvalidOperationException("Validate StorageHistory, StorageContinuity, StorageRecovery, StorageCopies and StorageIntervals on a disposable copy before enabling Storage:AllowExistingUpgrade for this database.");
            DatabaseInitializer.Initialize(database);
        }

        // Keep error responses independent of the database-backed portal layout.
        app.UseExceptionHandler(handler => handler.Run(async context =>
        {
            if (context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error
                is AzureScope.Core.Networking.NetworkError denied)
            {
                context.Response.StatusCode = 409;
                context.Response.ContentType = "text/plain; charset=utf-8";
                await context.Response.WriteAsync(denied.Message);
                return;
            }
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.WriteAsync("""
                <!doctype html><html lang="en"><title>AzureScope · Error</title>
                <main><h1>Something went wrong</h1>
                <p>Return to the <a href="/">AzureScope home page</a> and try again.</p></main></html>
                """);
        }));
        if (!app.Environment.IsDevelopment()) app.UseHsts();

        app.UseStaticFiles();
        app.UseRouting();
        app.UseMiddleware<IdentitySessionMiddleware>();
        app.MapRazorPages();
        return app;
    }
}
