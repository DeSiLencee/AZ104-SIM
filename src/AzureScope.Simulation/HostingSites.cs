using System.Text.RegularExpressions;
using AzureScope.Core.Compute;
using AzureScope.Core.Networking;

namespace AzureScope.Simulation.Compute;

public sealed partial class ComputeService
{
    async Task ConfigureSite(Hosting app, HostingState state, string action, HostingInput p)
    {
        var plan = Find<Hosting>(app.ParentId, app);
        if (action is "HostingSlot" or "HostingSchedule" or "HostingBackup" or "HostingIntegration" or "HostingDomain")
            Touch(plan);
        var paid = plan.Configuration.Tier != "Free";
        var standard = plan.Configuration.Tier is "Standard" or "PremiumV3";
        var release = p.Slot ? state.Staging : state.Production;
        switch (action)
        {
            case "HostingStart" when state.Status == "Stopped":
            case "HostingRestart" when state.Status == "Running":
                if (state.Publish == "Container") CheckPull(app, app.RegistryId, state.Image);
                state.Status = "Running";
                state.Result = action[7..] + " succeeded";
                break;
            case "HostingStop" when state.Status == "Running":
                state.Status = "Stopped";
                break;
            case "HostingSettings":
            case "HostingDeploy":
                if (release == null) throw new NetworkError("Create staging first.");
                if (action == "HostingSettings")
                {
                    Check(p.Setting is "Demo" or "Test" or "Live" && p.Connection is "DemoDb" or "TestDb" or "LiveDb" &&
                        p.Sticky is "Production" or "Staging" or "Test", "Choose synthetic settings only.");
                    release = release with { Setting = p.Setting, Connection = p.Connection };
                    if (p.Slot) state.StagingSticky = p.Sticky;
                    else state.ProductionSticky = p.Sticky;
                }
                else
                {
                    Check(Regex.IsMatch(p.Image, @"\A[a-z0-9-]{1,40}:[a-zA-Z0-9._-]{1,30}\z"), "Enter a synthetic release label such as sample:v2.");
                    if (state.Publish == "Container") CheckPull(app, app.RegistryId, p.Image);
                    release = release with { Artifact = p.Image };
                    state.History.Add((p.Slot ? "Staging" : "Production") + " · " + p.Image);
                }
                if (p.Slot) state.Staging = release;
                else
                {
                    state.Production = release;
                    if (state.Publish == "Container") state.Image = release.Artifact;
                }
                break;
            case "HostingSlot":
                Check(standard && state.Staging == null, "Create one staging slot on Standard or PremiumV3.");
                state.Staging = state.Production;
                break;
            case "HostingPreview":
            case "HostingSwap":
                var staging = state.Staging ?? throw new NetworkError("Create staging first.");
                Check(standard && state.Status == "Running", "Use a running app on Standard or PremiumV3.");
                if (action == "HostingPreview")
                {
                    state.Result = $"Preview · Production would receive {staging.Artifact}, {staging.Setting}, {staging.Connection} and retain {state.ProductionSticky}.";
                    break;
                }
                if (state.Publish == "Container") CheckPull(app, app.RegistryId, staging.Artifact);
                state.Staging = state.Production;
                state.Production = staging;
                if (state.Publish == "Container") state.Image = staging.Artifact;
                state.History.Add("Swap · Production · " + staging.Artifact);
                break;
            case "HostingRemoveSlot":
                Check(state.Staging != null, "No staging slot.");
                state.Staging = null;
                state.StagingSticky = "Staging";
                break;
            case "HostingDomain":
                Check(paid && p.Domain != null && Regex.IsMatch(p.Domain, @"\A[a-z][a-z0-9-]{0,30}\.example\.test\z") &&
                    await store.HasPublicRecords(app.Group.SubscriptionId, p.Domain, app.Name + ".azurewebsites.net", "demo-" + app.Id.ToString("N")) &&
                    !Hosted.Any(x => x.Id != app.Id && x.Configuration.Domain == p.Domain), "Use an available subdomain of example.test and match both practice records on Basic or higher.");
                if (state.Domain != p.Domain) state.Bound = false;
                state.Domain = p.Domain!;
                state.Result = "Public CNAME and TXT verified · " + state.Domain;
                break;
            case "HostingBind":
                Check(paid && state.Domain.Length > 0, "Map a verified domain on Basic or higher first.");
                state.Bound = true;
                break;
            case "HostingHttps":
                Check(p.Tls is "1.2" or "1.3", "Choose a supported minimum TLS version.");
                state.Tls = p.Tls;
                state.Https = p.Https;
                break;
            case "HostingIntegration":
                Check(paid || p.Network == null, "Integration requires Basic or higher.");
                Check(p.Restriction is "Allow all" or "Deny all" or "Allow 192.0.2.0/24 only", "Choose a practice inbound rule.");
                SetSubnet(app, p.Network);
                state.Restriction = p.Restriction;
                var trusted = p.Restriction == "Deny all" ? "Denied" : "Allowed";
                var outside = p.Restriction == "Allow all" ? "Allowed" : "Denied";
                state.Result = $"Inbound exercise · 192.0.2.10 {trusted} · 198.51.100.10 {outside}";
                break;
            case "HostingBackup":
            case "HostingSchedule":
                Check(standard, "Use Standard or PremiumV3 for custom backups.");
                var account = Find<StorageAccount>(p.Destination, app);
                Check(account.Settings is { Kind: "StorageV2", Performance: "Standard" }, "Select a Standard general-purpose v2 account.");
                Check(app.DestinationId == null || app.DestinationId == account.Id, "Clear the existing backup history before changing destination.");
                app.DestinationId = account.Id;
                state.Daily = p.Daily;
                if (action == "HostingBackup")
                    state.Backups.Add(new(DateTime.UtcNow, state.Production, state.ProductionSticky));
                break;
            case "HostingRestore":
                Check(standard && app.DestinationId.HasValue && p.Index >= 0 && p.Index < state.Backups.Count, "Choose an existing restore point on Standard or higher.");
                var point = state.Backups[p.Index];
                if (state.Publish == "Container") CheckPull(app, app.RegistryId, point.Production.Artifact);
                state.Production = point.Production;
                state.ProductionSticky = point.Sticky;
                if (state.Publish == "Container") state.Image = state.Production.Artifact;
                state.History.Add("Restore · " + state.Production.Artifact);
                break;
            case "HostingClear":
                state.Backups.Clear();
                state.Daily = false;
                app.DestinationId = null;
                break;
            default: throw new NetworkError("Choose an available Web App operation.");
        }
    }
}
