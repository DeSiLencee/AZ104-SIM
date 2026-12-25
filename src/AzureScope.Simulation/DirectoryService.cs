using AzureScope.Core.Identity;
using System.Globalization;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace AzureScope.Simulation.Identity;

public sealed class UserInput
{
    public string? LocalName { get; set; }
    public string? Domain { get; set; }
    public string? Nickname { get; set; }
    public string? DisplayName { get; set; }
    public string? ExternalEmail { get; set; }
    public bool Derive { get; set; } = true;
    public bool Enabled { get; set; } = true;
    public bool RequireChange { get; set; } = true;
    public Guid? ManagerId { get; set; }
    public UserProfile Profile { get; set; } = new();

    public static UserInput From(DirectoryUser u) => new()
    {
        LocalName = u.Upn.Split('@')[0], Domain = u.Upn.Split('@')[1], DisplayName = u.DisplayName,
        Nickname = u.Nickname, Derive = false, Enabled = u.Enabled, ManagerId = u.ManagerId,
        ExternalEmail = u.ExternalEmail, Profile = u.Profile, RequireChange = u.RequireChange
    };
}

public sealed class DirectoryService(IDirectoryStore store, TimeProvider clock, AzureScope.Core.Management.IExecutionBoundary? boundary = null)
{
    public DateTime Now => clock.GetUtcNow().UtcDateTime;
    public static readonly IReadOnlyDictionary<string,string> Locations = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
        .Select(c => new RegionInfo(c.Name)).Where(r => r.TwoLetterISORegionName.Length == 2)
        .DistinctBy(r => r.TwoLetterISORegionName).OrderBy(r => r.EnglishName)
        .ToDictionary(r => r.TwoLetterISORegionName, r => r.EnglishName);

    public Task<TenantProfile> Tenant() => store.Tenant();
    public async Task<List<DirectoryUser>> Users() => await store.Users((await Tenant()).Id);
    public async Task<List<DirectoryEvent>> Events(Guid? target = null) => await store.Events((await Tenant()).Id, target);

    static string Required(string? value, int max, string field, string label)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > max || text.Any(char.IsControl))
            throw new DirectoryError($"Enter {label} (1–{max} characters).", field);
        return text;
    }
    static bool Email(string value) => MailAddress.TryCreate(value, out var mail) &&
        mail.Address == value && value.Length <= 254 && mail.Host.Contains('.');
    static string GuestAddress(string? value)
    {
        var address = value?.Trim() ?? "";
        if (!Email(address) || !Regex.IsMatch(address, @"\A[A-Za-z0-9._+-]+@[A-Za-z0-9.-]+\z"))
            throw new DirectoryError("Enter a simple training email address such as consultant@example.com.", "ExternalEmail");
        return address;
    }
    static string Principal(UserInput input, string domain)
    {
        if (!string.Equals(input.Domain, domain, StringComparison.OrdinalIgnoreCase))
            throw new DirectoryError("Select the training tenant domain.", "Domain");
        var name = input.LocalName ?? "";
        if (!Regex.IsMatch(name, @"\A[A-Za-z0-9'._!#^~-]{1,64}\z") || name.EndsWith('.') || name.Length + 1 + domain.Length > 113)
            throw new DirectoryError("Enter 1–64 letters, numbers or ' . - _ ! # ^ ~ without a trailing period.", "LocalName");
        return name + "@" + domain;
    }
    static void ValidateProfile(UserProfile p)
    {
        if (p.Email != null && !Email(p.Email)) throw new DirectoryError("Enter a valid email address.", "Profile.Email");
        if (p.UsageLocation != null && !Locations.ContainsKey(p.UsageLocation))
            throw new DirectoryError("Select a usage location.", "Profile.UsageLocation");
        foreach (var field in typeof(UserProfile).GetProperties())
        {
            int max = field.Name switch
            {
                nameof(p.EmployeeId) => 16, nameof(p.PostalCode) => 40, nameof(p.CompanyName) => 64,
                nameof(p.Department) or nameof(p.City) or nameof(p.State) or nameof(p.Country) => 128,
                nameof(p.JobTitle) => 128, nameof(p.GivenName) or nameof(p.Surname) => 64, _ => 256
            };
            if (field.GetValue(p) is string v && (v.Length > max || v.Any(char.IsControl)))
                throw new DirectoryError($"Use up to {max} printable characters.", "Profile." + field.Name);
        }
    }
    static void CheckVersion(Guid actual, Guid expected)
    {
        if (actual != expected) throw new DirectoryError("The directory object changed. Refresh and try again.");
    }
    static void Manager(List<DirectoryUser> users, Guid? manager, Guid? current, Guid? previous)
    {
        var seen = new HashSet<Guid>();
        while (manager is Guid id)
        {
            var person = users.SingleOrDefault(x => x.Id == id && x.DeletedUtc == null);
            if (person == null || current == id || !seen.Add(id) || (!person.Enabled && id != previous && seen.Count == 1))
                throw new DirectoryError("Choose an enabled manager outside this user's reporting chain.", "ManagerId");
            manager = person.ManagerId;
        }
    }
    static void Unique(IEnumerable<DirectoryUser> users, string upn, Guid? except = null)
    {
        if (users.Any(u => u.Id != except && u.DeletedUtc == null && string.Equals(u.Upn, upn, StringComparison.OrdinalIgnoreCase)))
            throw new DirectoryError("This user principal name is already in use.", "LocalName");
    }

    sealed class Changes(Guid tenant, DateTime now)
    {
        readonly Guid correlation = Guid.NewGuid();
        public List<DirectoryEvent> Log { get; } = [];
        public void Record(Guid target, string activity, string? fields = null) => Log.Add(new()
        {
            TenantId = tenant, TimestampUtc = now, TargetId = target, Activity = activity, CorrelationId = correlation,
            ModifiedProperties = fields ?? activity switch
            {
                "Change UPN" => "User principal name",
                "Update tenant properties" => "Display name",
                "Assign manager" or "Remove manager" => "Manager",
                "Disable account" or "Enable account" => "Account enabled",
                "Reset password" => "Require change at next sign-in, Reset time",
                "Simulate redemption" => "External user state",
                "Delete user" or "Restore user" => "Deletion time",
                "Permanently delete" => "Directory object",
                _ => null
            }
        });
    }

    public async Task Rename(string? name, Guid version)
    {
        boundary?.RequireTrainingOperator();
        var tenant = await Tenant();
        CheckVersion(tenant.Version, version);
        tenant.DisplayName = Required(name, 256, "Name", "a directory name");
        var changes = new Changes(tenant.Id, Now);
        changes.Record(tenant.Id, "Update tenant properties");
        await store.Commit(tenant, changes.Log);
    }

    public async Task<DirectoryUser> Save(UserInput input, bool invite = false, Guid? id = null,
        Guid version = default, bool review = false)
    {
        boundary?.RequireTrainingOperator();
        var tenant = await Tenant();
        var all = await store.Users(tenant.Id);
        var now = Now;
        var changes = new Changes(tenant.Id, now);
        DirectoryUser? existing = null;
        if (id != null)
        {
            existing = all.SingleOrDefault(x => x.Id == id && x.DeletedUtc == null)
                ?? throw new DirectoryError("User unavailable.");
            CheckVersion(existing.Version, version);
            invite = existing.Guest;
            if (invite && input.ExternalEmail != existing.ExternalEmail)
                throw new DirectoryError("The invited address cannot be changed.", "ExternalEmail");
        }
        var address = invite ? existing?.ExternalEmail ?? GuestAddress(input.ExternalEmail) : null;
        var upn = address == null ? Principal(input, tenant.Domain) :
            address.Replace('@', '_') + "#EXT#@" + tenant.Domain;
        Unique(all, upn, id);
        string display = invite && string.IsNullOrWhiteSpace(input.DisplayName) && existing == null ?
            address! : Required(input.DisplayName, 256, "DisplayName", "a display name");
        var nick = invite ? address!.Split('@')[0] : input.Derive ? input.LocalName! :
            Required(input.Nickname, 64, "Nickname", "a mail nickname");
        if (nick.Length > 64 || nick.Contains('@') || nick.Any(char.IsWhiteSpace))
            throw new DirectoryError("Use a mail nickname up to 64 characters without spaces or @.", "Nickname");
        if (invite) input.Profile.Email = address;
        ValidateProfile(input.Profile);
        Manager(all, input.ManagerId, id, existing?.ManagerId);
        if (review && existing != null) throw new DirectoryError("Use Save to edit properties.");
        var user = existing ?? new DirectoryUser
        {
            TenantId = tenant.Id, CreatedUtc = now, Upn = upn, Nickname = nick, DisplayName = display,
            Enabled = invite || input.Enabled, ExternalEmail = address, RequireChange = !invite && input.RequireChange
        };
        // Keep only field names. Never snapshot addresses or other profile values.
        var fields = new List<string>();
        if (existing?.DisplayName != display) fields.Add("Display name");
        if (existing?.Nickname != nick) fields.Add("Mail nickname");
        if (existing?.Upn != upn) fields.Add("User principal name");
        if (existing == null) fields.Add(invite ? "External user state" : "Account enabled");
        if (existing?.ManagerId != input.ManagerId) fields.Add("Manager");
        foreach (var field in typeof(UserProfile).GetProperties())
            if (!Equals(field.GetValue(input.Profile), existing == null ? null : field.GetValue(existing.Profile)))
                fields.Add(Regex.Replace(field.Name, "(?<!^)[A-Z]", " $0"));
        if (user.Upn != upn) changes.Record(user.Id, "Change UPN");
        if (user.ManagerId != input.ManagerId)
        {
            if (user.ManagerId != null) changes.Record(user.Id, "Remove manager");
            if (input.ManagerId != null) changes.Record(user.Id, "Assign manager");
        }
        user.ManagerId = input.ManagerId;
        user.Profile = input.Profile;
        user.DisplayName = display;
        user.Upn = upn;
        user.Nickname = nick;
        if (review) return user;
        if (existing == null) store.Add(user);
        user.Version = Guid.NewGuid();
        changes.Record(user.Id, existing != null ? "Update user" : invite ? "Invite external user" : "Create user", string.Join(", ", fields));
        await store.Commit(tenant, changes.Log);
        return user;
    }

    public async Task Apply(string operation, IReadOnlyDictionary<Guid,Guid> selected)
    {
        boundary?.RequireTrainingOperator();
        if (selected.Count == 0) throw new DirectoryError("Select at least one user.");
        var tenant = await Tenant();
        var all = await store.Users(tenant.Id);
        var now = Now;
        var changes = new Changes(tenant.Id, now);
        var targets = all.Where(x => selected.ContainsKey(x.Id)).ToList();
        if (targets.Count != selected.Count) throw new DirectoryError("A selected user no longer exists.");
        // Check all preconditions before changing tracked entities, including conflicts within a restore batch.
        var reserved = all.Where(u => u.DeletedUtc == null).Select(u => u.Upn).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var user in targets)
        {
            CheckVersion(user.Version, selected[user.Id]);
            bool active = user.DeletedUtc == null;
            bool allowed = operation switch
            {
                "Enable account" => active && !user.Enabled,
                "Disable account" => active && user.Enabled,
                "Reset password" => active && !user.Guest && targets.Count == 1,
                "Simulate redemption" => active && user.Guest && user.AcceptedUtc == null && targets.Count == 1,
                "Delete user" => active,
                "Restore user" or "Permanently delete" => !active,
                _ => false
            };
            if (!allowed) throw new DirectoryError("The operation is unavailable for this selection.");
            if (operation != "Restore user") continue;
            if (user.ExpiresUtc <= now) throw new DirectoryError("The 30-day restoration window has expired.");
            if (!reserved.Add(user.Upn)) throw new DirectoryError("This user principal name is already in use.");
        }
        foreach (var user in targets)
        {
            switch (operation)
            {
                case "Enable account": user.Enabled = true; break;
                case "Disable account": user.Enabled = false; break;
                case "Reset password":
                    user.RequireChange = true; user.ResetUtc = now; break;
                case "Simulate redemption":
                    user.AcceptedUtc = now; break;
                case "Delete user":
                    user.DeletedUtc = now;
                    foreach (var report in all.Where(u => u.ManagerId == user.Id || u == user && u.ManagerId != null))
                    {
                        report.ManagerId = null;
                        report.Version = Guid.NewGuid();
                        changes.Record(report.Id, "Remove manager");
                    }
                    break;
                case "Restore user":
                    user.DeletedUtc = null;
                    break;
                case "Permanently delete": store.Remove(user); break;
                default: throw new DirectoryError("The operation is unavailable for this user.");
            }
            user.Version = Guid.NewGuid();
            changes.Record(user.Id, operation);
        }
        await store.Commit(tenant, changes.Log);
    }
}
