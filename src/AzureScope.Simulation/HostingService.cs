using System.Text.RegularExpressions;
using AzureScope.Core.Compute;
using AzureScope.Core.Management;
using AzureScope.Core.Networking;

namespace AzureScope.Simulation.Compute;

public sealed partial class ComputeService
{
    IEnumerable<Hosting> Hosted => items.OfType<Hosting>();

    Hosting CreateHosting(string service, ResourceGroup group, ComputeInput input)
    {
        var p = input.Hosting;
        var resource = new Hosting { Product = service };
        var state = resource.Configuration;
        var name = input.Name ?? "";
        var pattern = service switch
        {
            "container-registries" => @"\A[a-zA-Z0-9]{5,50}\z",
            "container-apps" => @"\A[a-z](?!.*--)[a-z0-9-]{0,30}[a-z0-9]\z",
            "container-instances" => @"\A[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\z",
            _ => @"\A[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,58}[a-zA-Z0-9])?\z"
        };
        Check(Regex.IsMatch(name, pattern), service == "container-registries"
            ? "Registry names require 5–50 alphanumeric characters."
            : "Check name length and characters. Use lowercase letters and digits for these profiles.");
        if (service == "container-apps")
            Check(!Hosted.Any(x => x.Product == service && x.Location == input.Location &&
                x.Configuration.Environment == p.Environment && x.Name == name), "App name in use in this environment.");
        if (service is "container-registries" or "app-services")
            Check(!Hosted.Any(x => x.Product == service && x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)), "Name unavailable in AzureScope.");
        Add(resource, group, name, input.Location, 0);
        switch (service)
        {
            case "container-registries":
                Check(p.Tier is "Basic" or "Standard" or "Premium", "Choose a registry SKU.");
                state.Tier = p.Tier;
                break;
            case "container-instances":
                ContainerSize(state, p, false);
                SetImage(resource, state, p);
                ContainerNetwork(resource, state, p);
                break;
            case "container-apps":
                Check(Regex.IsMatch(p.Environment ?? "", @"\A[a-z][a-z0-9-]{0,29}\z"), "Enter a practice Container Apps environment name.");
                state.Environment = p.Environment!;
                ContainerSize(state, p, true);
                SetImage(resource, state, p);
                Ingress(state, p);
                break;
            case "app-service-plans":
                Check(p.Os is "Linux" or "Windows", "Select Linux or Windows.");
                state.Os = p.Os;
                PlanSize(resource, state, p.Tier, p.Capacity);
                break;
            case "app-services":
                var creatingPlan = !string.IsNullOrWhiteSpace(p.NewPlan);
                Check(p.Plan.HasValue != creatingPlan, "Choose an existing plan or enter a new plan name.");
                var plan = p.Plan.HasValue ? Find<Hosting>(p.Plan, resource) :
                    CreateHosting("app-service-plans", group, new ComputeInput
                    {
                        Name = p.NewPlan!, Location = input.Location, Hosting = p
                    });
                Check(plan.Product == "app-service-plans" && plan.Configuration.Os == p.Os, "Choose an App Service plan matching the operating system.");
                Check(p.Publish is "Code" or "Container", "Choose Code or Container.");
                if (p.Plan.HasValue) Touch(plan);
                resource.ParentId = plan.Id;
                state.Os = p.Os;
                state.Publish = p.Publish;
                if (p.Publish == "Container")
                {
                    Check(p.Os == "Linux" && plan.Configuration.Tier != "Free", "This profile supports Linux containers on paid plans.");
                    SetImage(resource, state, p);
                }
                else
                {
                    Check(p.Runtime is ".NET 10" or "Node 22" || p.Runtime == "Python 3.13" && p.Os == "Linux", "Choose a compatible runtime.");
                    state.Runtime = p.Runtime;
                }
                state.Production = state.Production with { Artifact = p.Publish == "Code" ? "Initial" : p.Image, Registry = resource.RegistryId };
                state.History.Add("Production · " + state.Production.Artifact);
                break;
        }
        return resource;
    }

    void CheckPull(Hosting owner, Guid? registryId, string image)
    {
        Check(image.Length <= 200 && Regex.IsMatch(image, @"\A[a-z0-9]+(?:[./_-][a-z0-9]+)*:[A-Za-z0-9_][A-Za-z0-9_.-]{0,63}\z"), "Use repository:tag, for example sample:v1.");
        if (registryId == null)
        {
            Check(image.StartsWith("sample:", StringComparison.Ordinal), "Choose the sample repository for public exercises or select a practice registry.");
            return;
        }
        var registry = Find<Hosting>(registryId, owner);
        Check(registry.Product == "container-registries" && registry.Configuration.Images.Contains(image), "Push this image tag to the selected registry first.");
        Check(registry.Configuration.Admin || registry.Configuration.Access is "AcrPull" or "AcrPush", "Enable admin access or grant the practice identity AcrPull.");
    }

    void SetImage(Hosting owner, HostingState state, HostingInput p)
    {
        CheckPull(owner, p.Registry, p.Image);
        if (p.Registry.HasValue) Touch(Find<Hosting>(p.Registry, owner));
        owner.RegistryId = p.Registry;
        state.Image = p.Image;
        if (owner.Product != "container-instances") state.Access = p.Registry == null ? "Public" : "Private";
    }

    static void ContainerSize(HostingState state, HostingInput p, bool app)
    {
        Check(p.Cpu is 1 or 2 && (app ? p.Memory == 2 * p.Cpu : p.Memory is >= 1 and <= 8),
            "Choose 1 or 2 cores. Use 2 GiB per core for this Container Apps profile or 1–8 GiB for ACI.");
        Check(p.Label is null or "" or "Demo" or "Test" || app && p.Label == "secretref:demo", "Use a synthetic environment value.");
        state.Cpu = p.Cpu;
        state.Memory = p.Memory;
        state.Label = p.Label ?? "";
    }

    void SetSubnet(Hosting resource, Guid? id)
    {
        if (id.HasValue)
        {
            var network = Vnet(id);
            CheckNetwork(resource, network);
            var subnet = network.Subnets.Single(s => s.Id == id);
            Check(new Cidr(subnet.Prefix).Prefix <= (resource.Product == "app-services" ? 28 : 29),
                "Choose a /28 or larger app integration subnet or a /29 or larger container subnet.");
            Check(!Hosted.Any(x => x.Id != resource.Id && x.HostingSubnet == id &&
                (resource.Product == "container-instances" || resource.ParentId != x.ParentId)),
                "Use a dedicated subnet for each plan or container group in this lab.");
            Check(subnet.Name is not ("GatewaySubnet" or "AzureBastionSubnet" or "AzureFirewallSubnet") &&
                !items.OfType<Nic>().Any(n => n.SubnetId == id) &&
                !items.OfType<VmScaleSet>().Any(s => s.ModelSubnetId == id) &&
                !Hosted.Any(x => x.HostingSubnet == id && x.Product != resource.Product),
                "Choose a dedicated workload subnet.");
        }
        resource.HostingSubnet = id;
    }

    void ContainerNetwork(Hosting resource, HostingState state, HostingInput p)
    {
        Check(p.Access is "Public" or "Private" && p.Restart is "Always" or "OnFailure" or "Never" && p.Port is >= 1 and <= 65535, "Check network, restart policy and port.");
        if (p.Access == "Private")
            Check(p.Network.HasValue && string.IsNullOrEmpty(p.Environment), "Private groups need a subnet and an empty DNS label.");
        else if (!string.IsNullOrEmpty(p.Environment))
            Check(Regex.IsMatch(p.Environment ?? "", @"\A[a-z][a-z0-9-]{1,60}[a-z0-9]\z") &&
                !Hosted.Any(x => x.Id != resource.Id && x.Product == resource.Product && x.Location == resource.Location && x.Configuration.Environment == p.Environment),
                "Choose an available regional DNS label using lowercase letters, digits and internal hyphens.");
        Check(p.Access != "Public" || p.Network == null, "Clear the private subnet for public groups.");
        SetSubnet(resource, p.Network);
        state.Access = p.Access;
        state.Environment = p.Environment ?? "";
        state.Restart = p.Restart;
        state.Port = p.Port;
    }

    static void Ingress(HostingState state, HostingInput p)
    {
        Check(p.Ingress is "Internal" or "External" && p.Port is >= 1 and <= 65535, "Choose ingress and a valid target port.");
        state.Port = p.Port;
        state.Ingress = p.Ingress;
        state.Revisions.Add($"{state.Image} · {state.Cpu} CPU / {state.Memory} GiB · MODE={state.Label}");
        state.Traffic = 100;
    }

    void PlanSize(Hosting plan, HostingState state, string tier, int capacity)
    {
        int limit = tier switch { "Free" => 1, "Basic" => 3, "Standard" => 10, "PremiumV3" => 30, _ => 0 };
        Check(capacity >= 1 && capacity <= limit, "Check the tier and instance limit (Free 1, Basic 3, Standard 10, PremiumV3 30).");
        Check(!state.Automatic || state.Maximum <= limit, "Reduce the autoscale maximum before changing tiers.");
        if (tier is "Free" or "Basic")
        {
            Check(!state.Automatic, "Disable autoscale first.");
            foreach (var site in Hosted.Where(x => x.ParentId == plan.Id))
            {
                var app = site.Configuration;
                Check(app.Staging == null && site.DestinationId == null, "Remove deployment slots and custom backups first.");
                Check(tier != "Free" || site.HostingSubnet == null && app.Domain == "" && app.Publish == "Code", "Free conflicts with a hosted app feature.");
            }
        }
        state.Tier = tier;
        state.Capacity = capacity;
    }

    async Task ConfigureHosting(Hosting r, string action, HostingInput p)
    {
        // Replace the entire converted value for EF tracking and discard rejected edits.
        var state = r.Configuration with { Images = [..r.Configuration.Images], Revisions = [..r.Configuration.Revisions],
            History = [..r.Configuration.History], Backups = [..r.Configuration.Backups], Result = "" };
        switch (r.Product)
        {
            case "container-registries":
                Registry(r, state, action, p);
                break;
            case "container-instances":
                switch (action)
                {
                    case "HostingStop" when state.Status == "Running": state.Status = "Stopped"; break;
                    case "HostingStart" when state.Status == "Stopped":
                    case "HostingRestart" when state.Status == "Running":
                        CheckPull(r, r.RegistryId, state.Image);
                        state.Status = "Running";
                        state.Result = "Provisioning succeeded · " + action[7..];
                        break;
                    case "HostingResize":
                        CheckPull(r, r.RegistryId, state.Image);
                        ContainerSize(state, p, false);
                        state.Result = "Container group redeployed";
                        state.Status = "Running";
                        break;
                    case "HostingNetwork":
                        Check(state.Restart == p.Restart && state.Access == p.Access && r.HostingSubnet == p.Network &&
                            state.Environment == (p.Environment ?? ""), "Recreate the group to change restart policy or network placement.");
                        ContainerNetwork(r, state, p);
                        break;
                    default: throw new NetworkError("Check the container group state.");
                }
                break;
            case "container-apps":
                switch (action)
                {
                    case "HostingRevision":
                        ContainerSize(state, p, true);
                        Check(p.Registry == r.RegistryId, "Keep the same registry for this revision exercise.");
                        SetImage(r, state, p);
                        state.Revisions.Add($"{state.Image} · {state.Cpu} CPU / {state.Memory} GiB · MODE={state.Label}");
                        state.Traffic = 100;
                        break;
                    case "HostingIngress":
                        Check(p.Ingress is "Internal" or "External" && p.Port is >= 1 and <= 65535, "Check ingress and target port.");
                        state.Ingress = p.Ingress;
                        state.Port = p.Port;
                        break;
                    case "HostingTraffic":
                        Check(p.Traffic is >= 0 and <= 100 && (p.Traffic == 100 || p.Multiple && state.Revisions.Count >= 2), "Split traffic in multiple mode with at least two revisions.");
                        state.Result = $"Latest revision {p.Traffic}% · Previous revision {100 - p.Traffic}%";
                        state.Multiple = p.Multiple;
                        state.Traffic = p.Traffic;
                        break;
                    case "HostingHttp":
                        Check(p.Minimum >= 0 && p.Maximum >= 1 && p.Minimum <= p.Maximum && p.Maximum <= 30 &&
                            p.Threshold is >= 1 and <= 1000 && p.Demand is >= 0 and <= 100000, "Check replica bounds, HTTP threshold and synthetic demand.");
                        state.Minimum = p.Minimum;
                        state.Maximum = p.Maximum;
                        state.Threshold = p.Threshold;
                        state.Capacity = Math.Clamp((p.Demand + p.Threshold - 1) / p.Threshold, p.Minimum, p.Maximum);
                        state.Result = $"HTTP exercise · {p.Demand} requests at {p.Threshold} per replica → {state.Capacity} replicas";
                        break;
                    default: throw new NetworkError("Choose a Container App operation.");
                }
                break;
            case "app-service-plans":
                if (action == "HostingTier") PlanSize(r, state, p.Tier, state.Capacity);
                else
                {
                    Check(action == "HostingCapacity", "Choose scale up or scale out.");
                    Check(!p.Automatic || state.Tier is "Standard" or "PremiumV3", "Autoscale requires Standard or PremiumV3.");
                    if (p.Automatic)
                    {
                        Check(p.Minimum >= 1 && p.Minimum <= p.Maximum && p.Maximum <= (state.Tier == "Standard" ? 10 : 30) &&
                            p.Demand is >= 0 and <= 100, "Check autoscale bounds and CPU percentage.");
                        state.Minimum = p.Minimum;
                        state.Maximum = p.Maximum;
                        p.Capacity = Math.Clamp(state.Capacity + (p.Demand > 70 ? 1 : p.Demand < 30 ? -1 : 0), p.Minimum, p.Maximum);
                    }
                    state.Result = p.Automatic ? $"Synthetic CPU {p.Demand}% → {p.Capacity} instances" : $"Manual capacity · {p.Capacity} instances";
                    state.Automatic = p.Automatic;
                    PlanSize(r, state, state.Tier, p.Capacity);
                }
                break;
            case "app-services":
                await ConfigureSite(r, state, action, p);
                break;
        }
        r.Configuration = state;
    }

    void Registry(Hosting r, HostingState state, string action, HostingInput p)
    {
        if (action == "HostingAccess")
        {
            Check(p.Access is "Public" or "AcrPull" or "AcrPush", "Choose a supported role.");
            state.Access = p.Access;
            state.Admin = p.Admin;
            return;
        }
        Check(action is "HostingPush" or "HostingPull" or "HostingUntag" or "HostingDeleteImage", "Choose a repository action.");
        Check(state.Admin || state.Access == "AcrPush" || action == "HostingPull" && state.Access == "AcrPull",
            "Registry management alone grants no image access in this exercise. Assign AcrPush or AcrPull. Delete requires the admin exercise.");
        Check(state.Admin || action is "HostingPush" or "HostingPull", "Enable the simulated admin for deletion.");
        Check(p.Image.Length <= 200 && Regex.IsMatch(p.Image, @"\A[a-z0-9]+(?:[./_-][a-z0-9]+)*:[A-Za-z0-9_][A-Za-z0-9_.-]{0,63}\z"), "Use repository:tag.");
        if (action == "HostingPush")
        {
            if (!state.Images.Contains(p.Image)) state.Images.Add(p.Image);
        }
        else
        {
            Check(state.Images.Contains(p.Image), "Tag unavailable.");
            if (action is "HostingDeleteImage" or "HostingUntag")
            {
                var repository = p.Image.Split(':')[0];
                bool Match(string tag) => action == "HostingUntag" ? tag == p.Image : tag.Split(':')[0] == repository;
                Check(!Hosted.Any(x => x.RegistryId == r.Id && (Match(x.Configuration.Image) ||
                    x.Configuration.Staging is { } slot && Match(slot.Artifact) ||
                    x.Configuration.Backups.Any(b => Match(b.Production.Artifact)))), "A workload references this image.");
                state.Images.RemoveAll(tag => Match(tag));
            }
        }
        state.Result = action[7..] + " succeeded · " + p.Image;
    }
}
