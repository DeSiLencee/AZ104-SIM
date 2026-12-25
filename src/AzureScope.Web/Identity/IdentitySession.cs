using AzureScope.Simulation.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;

namespace AzureScope.Web.Identity;

internal sealed record SessionIdentity(IdentityMode Mode, Guid? UserId, string Generation, DateTimeOffset Started, DateTimeOffset LastSeen,
    AccountState? Invalidated = null);
internal sealed record IdentityLifetime(TimeSpan Idle, TimeSpan Absolute)
{
    internal static readonly IdentityLifetime Default = new(TimeSpan.FromHours(1), TimeSpan.FromHours(12));
}

internal sealed class IdentitySessionStore(TimeProvider clock, IdentityLifetime lifetime) : IDisposable
{
    internal const string Cookie = "AzureScope.Training";
    private readonly MemoryCache sessions = new(new MemoryCacheOptions { SizeLimit = 2048 });
    private readonly SemaphoreSlim[] locks = Enumerable.Range(0, 128).Select(_ => new SemaphoreSlim(1)).ToArray();

    internal SemaphoreSlim Gate(string ticket) => locks[(uint)ticket.GetHashCode() % (uint)locks.Length];
    internal static string Token() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    internal SessionIdentity? Read(string ticket)
    {
        if (!sessions.TryGetValue<SessionIdentity>(ticket, out var value)) return null;
        var now = clock.GetUtcNow();
        if (now - value!.LastSeen >= lifetime.Idle || now - value.Started >= lifetime.Absolute)
        {
            sessions.Remove(ticket);
            return null;
        }

        value = value with { LastSeen = now };
        Cache(ticket, value);
        return value;
    }

    private void Cache(string ticket, SessionIdentity state) => sessions.Set(ticket, state, new MemoryCacheEntryOptions
    {
        Size = 1,
        SlidingExpiration = lifetime.Idle,
        AbsoluteExpirationRelativeToNow = lifetime.Absolute - (state.LastSeen - state.Started)
    });

    internal SessionIdentity Write(string ticket, IdentityMode mode, Guid? userId, AccountState? reason = null)
    {
        var now = clock.GetUtcNow();
        var state = new SessionIdentity(mode, userId, Token(), now, now, reason);
        Cache(ticket, state);
        return state;
    }
    public void Dispose()
    {
        sessions.Dispose();
        foreach (var gate in locks) gate.Dispose();
    }
}

public sealed class IdentityContext(ITrainingIdentityService directory) : ICurrentIdentityContext
{
    public TrainingIdentity Current { get; private set; } =
        new(IdentityMode.RecoveryRequired, Guid.Empty, "AzureScope", null, AccountState.SessionUnavailable);

    internal async Task Resolve(SessionIdentity session)
    {
        Current = await directory.Resolve(session.Mode, session.UserId);
        if (session.Invalidated is AccountState state) Current = Current with { State = state };
    }
}

internal sealed class IdentitySessionMiddleware(RequestDelegate next, IdentitySessionStore store,
    ILogger<IdentitySessionMiddleware> logger)
{
    internal static readonly object StateKey = new();
    private static readonly object TicketKey = new();

    internal static void Change(HttpContext http, IdentitySessionStore store, IdentityMode mode, Guid? id)
    {
        var ticket = (string)http.Items[TicketKey]!;
        http.Items[StateKey] = store.Write(ticket, mode, id);
    }

    internal static bool IsCurrent(HttpContext http)
    {
        if (http.Items[TicketKey] is not string ticket || http.Items[StateKey] is not SessionIdentity active) return false;
        return http.RequestServices.GetRequiredService<IdentitySessionStore>().Read(ticket)?.Generation == active.Generation;
    }

    public async Task InvokeAsync(HttpContext http, IdentityContext identity, AzureScope.Core.Management.IAssignmentStore snapshots)
    {
        var incoming = http.Request.Cookies[IdentitySessionStore.Cookie];
        var recognizedFormat = incoming is { Length: 64 } && incoming.All(Uri.IsHexDigit);
        var ticket = recognizedFormat ? incoming! : IdentitySessionStore.Token();
        var gate = store.Gate(ticket);
        await gate.WaitAsync(http.RequestAborted);
        try
        {
            var session = recognizedFormat ? store.Read(ticket) : null;
            if (session == null)
            {
                var safe = HttpMethods.IsGet(http.Request.Method) || HttpMethods.IsHead(http.Request.Method);
                var firstVisit = incoming == null && safe;
                session = store.Write(ticket, firstVisit ? IdentityMode.TrainingOperator : IdentityMode.RecoveryRequired, null);
                if (safe && !recognizedFormat)
                    http.Response.Cookies.Append(IdentitySessionStore.Cookie, ticket, new CookieOptions
                    {
                        HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = http.Request.IsHttps,
                        Path = "/", MaxAge = TimeSpan.FromDays(400), IsEssential = true
                    });
            }

            await identity.Resolve(session);
            if (session.Mode == IdentityMode.Preview && identity.Current.Mode == IdentityMode.RecoveryRequired)
            {
                session = store.Write(ticket, IdentityMode.RecoveryRequired, session.UserId, identity.Current.State);
                logger.LogInformation("Training account became unavailable ({State})", identity.Current.State);
            }
            http.Items[StateKey] = session;
            http.Items[TicketKey] = ticket;
            http.Response.Headers.CacheControl = "no-store";
            if (identity.Current.Mode == IdentityMode.Preview && (HttpMethods.IsGet(http.Request.Method) || HttpMethods.IsHead(http.Request.Method)))
                await snapshots.InReadSnapshot(async () => { await next(http); return true; });
            else await next(http);
        }
        finally { gate.Release(); }
    }
}

internal sealed class IdentityGeneration : IAntiforgeryAdditionalDataProvider
{
    public string GetAdditionalData(HttpContext context) =>
        (context.Items[IdentitySessionMiddleware.StateKey] as SessionIdentity)?.Generation ?? "";
    public bool ValidateAdditionalData(HttpContext context, string additionalData) =>
        additionalData.Length > 0 && string.Equals(GetAdditionalData(context), additionalData, StringComparison.Ordinal);
}

internal sealed class PortalAuthorizationFilter(ICurrentIdentityContext identity, AzureScope.Web.Portal.PortalInventory inventory) : IAsyncPageFilter
{
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;
    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        var page = context.ActionDescriptor.ViewEnginePath;
        var safe = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);
        if (identity.Current.Mode == IdentityMode.TrainingOperator || page == "/TrainingIdentity")
        {
            await next();
            return;
        }

        var method = context.HandlerMethod?.MethodInfo.Name;
        var allowed = safe ? page is "/Index" or "/Dashboard" or "/AllServices" or "/Service" or "/CreateResource"
            or "/ResourceGroupsList" or "/Subscriptions" or "/GroupDetail" or "/SubscriptionDetail" or "/Compute"
            or "/StoragePolicies" or "/StorageBrowser" or "/Network" or "/ActivityLog" or "/CreateGroup" or "/CreateNetwork" or "/CreateCompute" or "/Iam"
            or "/CustomRoles" or "/AuthorizationPreview" or "/Traffic" :
            HttpMethods.IsPost(request.Method) && (page, method) switch
            {
                ("/GroupDetail", "OnPostDeleteAsync" or "OnPostTagsAsync") => true,
                ("/StoragePolicies" or "/StorageBrowser" or "/Traffic" or "/Compute" or "/Network" or "/Iam" or "/CustomRoles" or "/CreateGroup" or "/CreateCompute" or "/CreateNetwork", "OnPostAsync") => true,
                _ => false
            };
        if (identity.Current.Mode == IdentityMode.RecoveryRequired && page != "/Index")
        {
            context.Result = safe ? new RedirectResult("/training-identity") :
                Failure(new("Recovery required", "Recover the training account before continuing.", 403));
            return;
        }
        if (!allowed)
        {
            context.Result = Failure(new("Training Operator required",
                "This simulator workflow requires Training Operator. Open the training account to continue.", 403));
            return;
        }

        if (safe && page is "/Iam" or "/CustomRoles" or "/AuthorizationPreview")
        {
            if (!Guid.TryParse(context.RouteData.Values["id"]?.ToString(), out var id) || !await inventory.Read(id))
            { context.Result = new NotFoundResult(); return; }
            if (page == "/Iam" && (!await inventory.Can(id, "Microsoft.Authorization/roleAssignments/write") ||
                !await inventory.Can(id, "Microsoft.Authorization/roleDefinitions/read")) ||
                page == "/CustomRoles" && (!await inventory.Can(id, "Microsoft.Authorization/roleDefinitions/write") ||
                !await inventory.Can(id, "Microsoft.Authorization/roleDefinitions/read")))
            { context.Result = Failure(new("AuthorizationFailed", "The active identity cannot open this IAM workflow at the requested scope.", 403)); return; }
            if (page == "/AuthorizationPreview" && context.HandlerArguments.TryGetValue("workflow", out var value) && value is AzureScope.Simulation.Iam.Workflow workflow &&
                workflow is not (AzureScope.Simulation.Iam.Workflow.Atomic or AzureScope.Simulation.Iam.Workflow.ResizeVm or AzureScope.Simulation.Iam.Workflow.DeleteGroup))
            { context.Result = Failure(ResourceAccessError.Limited()); return; }
        }
        var executed = await next();
        if (executed.Result is NotFoundResult)
            executed.Result = Failure(new("Resource unavailable", "The resource could not be opened with this identity.", 404));
        if (executed.Exception is ResourceAccessError error)
        {
            executed.ExceptionHandled = true;
            executed.Result = Failure(error);
        }
    }

    private static IActionResult Failure(ResourceAccessError error)
    {
        var encode = System.Text.Encodings.Web.HtmlEncoder.Default;
        return new ContentResult
        {
            StatusCode = error.Status, ContentType = "text/html; charset=utf-8",
            Content = $"""
                <!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
                <title>{encode.Encode(error.Code)} | AzureScope</title><link rel="stylesheet" href="/css/site.css"><script src="/js/theme.js"></script>
                <main><h1>{encode.Encode(error.Code)}</h1><p>{encode.Encode(error.Message)}</p>
                <p>Correlation ID · {error.Correlation}</p><p><a href="/">Home</a> · <a href="/training-identity">Open training account</a></p></main></html>
                """
        };
    }
}
