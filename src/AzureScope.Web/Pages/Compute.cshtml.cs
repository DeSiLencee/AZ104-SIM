using Microsoft.AspNetCore.DataProtection;
using AzureScope.Core.Compute;
using AzureScope.Core.Networking;
using AzureScope.Core.Management;
using AzureScope.Simulation.Compute;
using AzureScope.Web.Portal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using AzureScope.Web.Identity;

namespace AzureScope.Web.Pages;

public class ComputeModel(AzureScope.Web.Portal.PortalInventory inventory, AzureScope.Simulation.Identity.ICurrentIdentityContext identity, IComputeStore store, INetworkStore networks, ResourceCommands commands) : PageModel
{
    public ComputeResource Item { get; private set; } = null!;
    public List<ComputeResource> Items { get; private set; } = [];
    public List<NetworkResource> Networks { get; private set; } = [];
    public string Subscription { get; private set; } = "";
    public List<ResourceGroup> Destinations { get; private set; } = [];
    public Dictionary<Guid,string> Pools { get; private set; } = [];
    public string Section { get; private set; } = "";
    public string? Error { get; private set; }
    public ResourceBladeView Blade { get; private set; } = null!;
    public List<ManagementEvent> Events { get; private set; } = [];
    public List<ArmDeployment> Deployments { get; private set; } = [];
    [BindProperty] public ComputeInput Input { get; set; } = new();
    [BindProperty] public List<TagField> Tags { get; set; } = [];
    public string Tab(string title) => Item.Route + "?tab=" + Uri.EscapeDataString(title);
    public async Task<IActionResult> OnGetAsync([FromRoute] Guid id, string tab = "Overview")
    {
        Items = await inventory.Compute();
        var r = Items.SingleOrDefault(x => x.Id == id);
        if (r == null) return NotFound();
        if (r is StorageAccount selected && tab == "Data protection")
        {
            var support = StoragePolicy.Capabilities(selected.Settings);
            var blobs = support.Blobs &&
                await inventory.CanBelow(id, r.Provider + "/blobServices/read");
            var files = support.Files &&
                await inventory.CanBelow(id, r.Provider + "/fileServices/read");
            if (!blobs && !files) return NotFound();
            ViewData["ReadBlobs"] = blobs;
            ViewData["ReadFiles"] = files;
        }
        Item = r;
        if (inventory.Operator && r is VirtualMachine && tab == "Move") Destinations = await inventory.Groups();
        if (r is VmScaleSet) Pools = await inventory.Balancers();
        Networks = await inventory.Networks();
        Subscription = await inventory.SubscriptionLabel(r.Group.SubscriptionId);
        string[] general = ["Overview", "Activity log", "Access control (IAM)", "Tags"];
        string[] settings = r switch
        {
            StorageAccount => ["Redundancy", "Networking", "Encryption", "Data protection", "Configuration", "Properties", "Deployments"],
            VmScaleSet => ["Instances", "Scaling", "Networking", "Properties", "Deployments"],
            Hosting hosted => hosted.Menu,
            DiskSnapshot => ["Properties", "Deployments"],
            VirtualMachine => ["Networking", "Disks", "Configuration", "Move", "Size", "Availability + scaling", "Properties", "Deployments"],
            Nic => ["IP configurations", "Network security group", "Properties", "Effective security rules"],
            ManagedDisk => ["Size + performance", "Properties"],
            AvailabilitySet => ["Virtual machines", "Properties"],
            _ => ["Configuration", "Properties"]
        };
        Section = general.Concat(settings).Append("Delete").Contains(tab) ? tab : "Overview";
        BladeLink Link(string t) => new(t, Tab(t), t == Section);
        List<BladeGroup> navigation = [new("General", general.Select(Link).ToList())];
        if (r is StorageAccount storage) navigation = StorageNavigation.Menu(storage, Section);
        else navigation.Add(new("Settings", settings.Select(Link).ToList()));
        Blade = new(r.Name + " | " + Section, r.Type, navigation,
            Section == "Overview" ? [] : [new("Delete", Tab("Delete")), new("Refresh", Tab(Section))], Section == "Overview" ? "" : Section, "", ContentPartial: "_Compute", Symbol: r.Symbol);
        ViewData["Title"] = r.Name; ViewData["ParentLabel"] = ServiceCatalog.Find(r.Service)!.Name; ViewData["ParentRoute"] = "/services/" + r.Service;
        ViewData["BladeContent"] = this;
        if (Section == "Activity log") Events = (await inventory.Events(r.Group.SubscriptionId, r.Group.Name, null, null, null)).Where(e => e.ResourceId == r.ArmId ||
            (r is StorageAccount && e.ResourceId.StartsWith(r.ArmId + "/", StringComparison.OrdinalIgnoreCase)) ||
            e.ResourceId.StartsWith(r.ArmId + "/providers/Microsoft.Authorization/roleAssignments/", StringComparison.OrdinalIgnoreCase)).ToList();
        if (Section == "Deployments") Deployments = (await inventory.History(r.Group)).Where(d => d.Operations.Any(o => o.TargetId == r.ArmId)).ToList();
        if (r is StorageAccount account && (Request.Method == "GET" || Error == null)) Input.Account = account.Settings with { };
        if (Request.Method == "GET")
        {
            if (identity.Current.Mode == AzureScope.Simulation.Identity.IdentityMode.TrainingOperator) await store.View(id);
            Input.Version = r.Version;
            if (r is Hosting hostedResource) Input.Hosting = HostingInput.From(hostedResource);
            Tags = r.Tags.Select(t => new TagField { Name = t.Name, Value = t.Value }).ToList();
            if (Tags.Count == 0) Tags.Add(new());
            if (r is VirtualMachine machine) Input.EncryptionAtHost = machine.EncryptionAtHost;
            if (r is VmScaleSet set)
            {
                Input.Capacity = Items.Count(i => i.ParentId == set.Id);
                Input.BalancerId = set.BalancerId;
                Input.Minimum = set.Profile.Minimum;
                Input.Maximum = set.Profile.Maximum;
                Input.DefaultCount = set.Profile.Default;
                Input.Low = set.Profile.Low;
                Input.High = set.Profile.High;
                Input.Automatic = set.Profile.Automatic;
            }
            if (r is ManagedDisk d) { Input.GiB = d.GiB; Input.Cache = d.Cache; }
            if (r is Nic n) { Input.Subnet = n.SubnetId; Input.Static = n.Static; Input.Address = n.PrivateIp; Input.Nsg = n.NsgId; Input.Public = n.PublicId; }
        }
        return Page();
    }
    private IDataProtector RuleProtector(Guid account, Guid version) =>
        HttpContext.RequestServices.GetRequiredService<IDataProtectionProvider>().CreateProtector(
            "AzureScope.StorageRule.v2",
            (HttpContext.Items[IdentitySessionMiddleware.StateKey] as SessionIdentity)?.Generation
                ?? throw new NetworkError("Refresh the network rules."), account.ToString(), version.ToString(),
            identity.Current.Mode.ToString(), identity.Current.User?.Id.ToString() ?? "operator");

    public string ProtectionToken(StorageAccount account) =>
        RuleProtector(account.Id, account.Version).CreateProtector("Protection").Protect("Save");

    private void ValidateProtectionForm(Guid id, IFormCollection form)
    {
        const string prefix = "Input.Account.";
        string[] fields = ["ShareDays", "BlobDays", "ContainerDays", "ImmutableVersions",
            "Versioning", "ChangeFeed", "RestoreDays", "ChangeFeedDays"];
        var allowed = fields.Select(field => prefix + field).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var key in form.Keys)
        {
            if (!key.StartsWith("Input", StringComparison.OrdinalIgnoreCase) || key == "Input.Version") continue;
            var values = form[key];
            bool flag = key.Equals(prefix + "Versioning", StringComparison.OrdinalIgnoreCase) ||
                key.Equals(prefix + "ChangeFeed", StringComparison.OrdinalIgnoreCase);
            if (!allowed.Contains(key) || !(values.Count == 1 ||
                flag && values.Count == 2 && values[0] == "true" && values[1] == "false"))
                throw new NetworkError("Submit only the displayed Data protection settings.");
        }
        try
        {
            if (form["ProtectionToken"].Count != 1 || form["Input.Version"].Count != 1 ||
                RuleProtector(id, Input.Version).CreateProtector("Protection")
                    .Unprotect(form["ProtectionToken"].ToString()) != "Save")
                throw new NetworkError("Refresh Data protection before saving.");
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            throw new NetworkError("Refresh Data protection before saving.");
        }
    }

    public string RemovalToken(StorageAccount account, Guid subnet) =>
        RuleProtector(account.Id, account.Version).Protect(subnet.ToString());

    private async Task ReadRemovals(StorageAccount account, IFormCollection form)
    {
        // The account write command still authorizes the change and checks current membership.
        if (Input.RemoveSubnets.Count != 0) throw new NetworkError("Refresh the network rules.");
        if (!form.ContainsKey("RemoveRule")) return;
        var readable = await inventory.StorageParents();
        var protector = RuleProtector(account.Id, Input.Version);
        foreach (var token in form["RemoveRule"])
        {
            try
            {
                if (string.IsNullOrWhiteSpace(token) || token.Length > 1024 ||
                    !Guid.TryParse(protector.Unprotect(token), out var subnet) ||
                    !readable.ContainsKey(subnet) || !account.NetworkRules.Any(rule => rule.SubnetId == subnet))
                    throw new NetworkError("Refresh the network rules.");
                Input.RemoveSubnets.Add(subnet);
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                throw new NetworkError("Refresh the network rules.");
            }
        }
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] Guid id, string tab, string action, int? remove)
    {
        if (remove.HasValue || action == "Add tag")
        {
            if (remove is int i && i >= 0 && i < Tags.Count) Tags.RemoveAt(i);
            if (action == "Add tag" && Tags.Count < 50) Tags.Add(new());
            return await OnGetAsync(id, "Tags");
        }
        bool verifiedProtection = false;
        try
        {
            if (action != "Protect" && ModelState.Any(e => e.Key.StartsWith("Input.") && e.Value?.Errors.Count > 0)) throw new NetworkError("Check the selected fields and numeric values.");
            Input.Tags = TagField.Read(Tags).ToList();
            var r = (await inventory.Compute()).SingleOrDefault(x => x.Id == id);
            if (action == "Protect")
            {
                var form = await Request.ReadFormAsync();
                ValidateProtectionForm(id, form);
                bool Has(string field) => form.ContainsKey("Input.Account." + field);
                var files = Has("ShareDays");
                var blobs = Has("ImmutableVersions");
                if (r is not StorageAccount targetAccount || Input.Version != targetAccount.Version)
                    throw new NetworkError("Resource changed. Refresh and retry.");
                var capabilities = StoragePolicy.Capabilities(targetAccount.Settings);
                if (files && !capabilities.Files || blobs && !capabilities.Blobs ||
                    !capabilities.Restore && Has("RestoreDays") ||
                    !blobs && (Has("BlobDays") || Has("ContainerDays")) ||
                    (!blobs || !capabilities.Tracking) &&
                        (Has("Versioning") || Has("ChangeFeed") || Has("ChangeFeedDays") || Has("RestoreDays")))
                    throw new NetworkError("Submit only supported service settings.");
                if (tab != "Data protection" || Input.Account == null || (!files && !blobs) ||
                    (blobs && (!Has("BlobDays") || !Has("ContainerDays"))) ||
                    (blobs && r is StorageAccount storage && !storage.Settings.Hns &&
                        (!Has("ChangeFeed") || !Has("Versioning") || capabilities.Restore && !Has("RestoreDays") || !Has("ChangeFeedDays"))))
                    throw new NetworkError("Open Data protection and submit the complete service settings.");
                Input.ProtectionScope = files && blobs ? ProtectionScope.Both :
                    files ? ProtectionScope.Files : ProtectionScope.Blobs;
                verifiedProtection = true;
                if (ModelState.Any(e => e.Key.StartsWith("Input.") && e.Value?.Errors.Count > 0))
                    throw new NetworkError("Check the selected fields and numeric values.");
            }
            if (action == "Networking")
            {
                var form = await Request.ReadFormAsync();
                const string prefix = "Input.Account.";
                string[] required = ["PublicAccess", "Routing", "Firewall.DefaultAction", "Firewall.IpRules"];
                string[] flags = ["Firewall.AzureServices", "Firewall.Logging", "Firewall.Metrics",
                    "Firewall.PublishMicrosoft", "Firewall.PublishInternet"];
                var allowed = required.Concat(flags).Append("Performance").ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (tab != "Networking" || Input.Account == null ||
                    (r is StorageAccount stored && form.ContainsKey(prefix + "Performance") &&
                        form[prefix + "Performance"].ToString() != stored.Settings.Performance) ||
                    required.Any(key => form[prefix + key].Count != 1) ||
                    flags.Any(key =>
                    {
                        var values = form[prefix + key];
                        return values.Count switch
                        {
                            1 => !bool.TryParse(values[0], out _),
                            2 => values[0] != "true" || values[1] != "false",
                            _ => true
                        };
                    }) ||
                    form.Keys.Any(key => key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                        !allowed.Contains(key[prefix.Length..])))
                    throw new NetworkError("Open Networking and submit the full firewall configuration.");
            }
            if (action == "Networking" && r is StorageAccount target)
                await ReadRemovals(target, await Request.ReadFormAsync());
            if (r is Hosting && !inventory.Operator) return StatusCode(403);
            if (action is "Caching" or "Move" or "HostEncryption" or "SwapOs" or "Scale" or "Rules" or "Pool" or "Evaluate" &&
                (!inventory.Operator || r == null)) return StatusCode(403);
            await commands.ApplyCompute(id, action, Input);
            TempData["PortalNotification"] = r == null ? "Operation succeeded." : $"{r.Name} · {action} succeeded.";
            if (r == null) return LocalRedirect("/services/all-resources");
            if (action == "Delete") return LocalRedirect("/services/" + r.Service);
            return RedirectToPage("/Compute", new { id, tab });
        }
        catch (NetworkError e)
        {
            networks.Reset(); Error = e.Message;
            if (action == "Protect")
            {
                if (!verifiedProtection || (await inventory.Compute()).SingleOrDefault(x => x.Id == id) is not StorageAccount saved ||
                    Input.Version != saved.Version) return StatusCode(409, "Reopen Data protection before saving.");
                var proposed = Input.Account;
                var blobWrite = Input.ProtectionScope != ProtectionScope.Files &&
                    await inventory.CanBelow(id, saved.Provider + "/blobServices/read") &&
                    await inventory.CanBelow(id, saved.Provider + "/blobServices/write");
                var fileWrite = Input.ProtectionScope != ProtectionScope.Blobs &&
                    await inventory.CanBelow(id, saved.Provider + "/fileServices/read") &&
                    await inventory.CanBelow(id, saved.Provider + "/fileServices/write");
                var original = saved.Settings;
                Input.Account = original with
                {
                    ShareDays = fileWrite ? proposed.ShareDays : original.ShareDays,
                    BlobDays = blobWrite ? proposed.BlobDays : original.BlobDays,
                    ContainerDays = blobWrite ? proposed.ContainerDays : original.ContainerDays,
                    Versioning = blobWrite ? proposed.Versioning : original.Versioning,
                    ChangeFeed = blobWrite ? proposed.ChangeFeed : original.ChangeFeed,
                    ChangeFeedDays = blobWrite ? proposed.ChangeFeedDays : original.ChangeFeedDays,
                    RestoreDays = blobWrite ? proposed.RestoreDays : original.RestoreDays
                };
                foreach (var key in ModelState.Keys.ToArray())
                    if (key == "Input.Account.ImmutableVersions" ||
                        (key == "Input.Account.ShareDays" ? !fileWrite : !blobWrite)) ModelState.Remove(key);
            }
            return await OnGetAsync(id, tab);
        }
    }
}
