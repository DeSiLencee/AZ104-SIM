using AzureScope.Core.Compute;
using AzureScope.Core.Identity;
using AzureScope.Simulation.Iam;
using AzureScope.Simulation.Identity;

namespace AzureScope.Web.Identity;

public sealed class StorageAccess(ICurrentIdentityContext identity, IamService iam, ITrainingIdentityService sessions, IHttpContextAccessor http)
{
    public const string Containers = StorageAccount.ResourceType + "/blobServices/containers";
    public const string Shares = StorageAccount.ResourceType + "/fileServices/shares";
    public const string Blobs = Containers + "/blobs";
    public const string Files = StorageAccount.ResourceType + "/fileServices/fileshares/files";
    public bool Operator => identity.Current.Mode == IdentityMode.TrainingOperator;
    public string Caller => identity.Current.User is {} u ? $"{identity.Current.Name} ({u.Id})" : "Training Operator";

    public void RequireSession()
    {
        if (http.HttpContext is not {} context || !context.Request.Cookies.ContainsKey(IdentitySessionStore.Cookie) ||
            !IdentitySessionMiddleware.IsCurrent(context)) throw Denied();
    }

    public static ResourceAccessError Denied() => new("Access denied", "This storage operation is unavailable with the active training identity.", 403);

    private Access? grants;
    public async Task Load(Guid account, Guid? collection = null)
    {
        RequireSession();
        grants = null;
        if (identity.Current.Mode == IdentityMode.TrainingOperator) return;
        if (identity.Current.Mode != IdentityMode.Preview || identity.Current.User == null) throw Denied();
        var current = await sessions.Resolve(identity.Current.Mode, identity.Current.User.Id);
        if (current.Mode != IdentityMode.Preview || current.TenantId != identity.Current.TenantId) throw Denied();
        grants = await iam.Check(account, identity.Current.User.Id);
        if (grants.Principal.State != PrincipalState.Active || grants.Target.Subscription.TenantId != identity.Current.TenantId ||
            grants.Evaluate(StorageAccount.ResourceType + "/read").Result != Outcome.Granted) throw Denied();
        if (collection is Guid child)
        {
            var scoped = await iam.Check(child, identity.Current.User.Id);
            if (scoped.Target.StorageAccountId != account) throw Denied();
            grants = scoped;
        }
    }

    public bool Can(string target, string verb)
    {
        if (identity.Current.Mode == IdentityMode.TrainingOperator) return true;
        if (grants == null) return false;
        bool Granted(string type, string action) =>
            (grants with { Target = grants.Target with { Kind = "Analysis", Type = type } })
                .Evaluate(type + "/" + action).Result == Outcome.Granted;
        return Granted(target, verb) && (target != Files || Granted(StorageAccount.ResourceType + "/fileServices",
            verb == "read" ? "readFileBackupSemantics/action" : "writeFileBackupSemantics/action"));
    }

    public void Require(string target, string verb)
    {
        if (!Can(target, verb)) throw Denied();
    }
}
