namespace AzureScope.Core.Compute;

public sealed class Hosting : ComputeResource
{
    // Family limits name reuse in the legacy SQLite schema. ResourceKind selects the CLR type.
    public Hosting() : base("set") { }
    public static readonly Dictionary<string, (string Label, string Provider, string[] Menu)> Types = new()
    {
        ["container-registries"] = ("Container registry", "Microsoft.ContainerRegistry/registries", ["Repositories", "Access keys"]),
        ["container-instances"] = ("Container instance", "Microsoft.ContainerInstance/containerGroups", ["Containers", "Networking"]),
        ["container-apps"] = ("Container App", "Microsoft.App/containerApps", ["Containers", "Ingress", "Revisions and replicas", "Scale"]),
        ["app-service-plans"] = ("App Service plan", "Microsoft.Web/serverfarms", ["Apps", "Scale up (App Service plan)", "Scale out (App Service plan)"]),
        ["app-services"] = ("Web App", "Microsoft.Web/sites", ["Deployment Center", "Environment variables", "Deployment slots", "Custom domains", "Certificates", "Configuration", "Networking", "Backups"])
    };
    public static bool IsService(string id) => Types.ContainsKey(id);
    public static string[] Steps(string id) => id switch
    {
        "container-instances" => ["Basics", "Networking", "Advanced", "Tags", "Review + create"],
        "container-apps" => ["Basics", "Container", "Ingress", "Tags", "Review + create"],
        _ => ["Basics", "Tags", "Review + create"]
    };
    public string Product { get; set; } = "";
    public override string Service => Product;
    public override string Type => Types[Product].Label;
    public override string Provider => Types[Product].Provider;
    public string[] Menu => Types[Product].Menu;
    public Guid? HostingSubnet { get; set; }
    public Guid? RegistryId { get; set; }
    public Guid? DestinationId { get; set; }
    public HostingState Configuration { get; set; } = new();
}

public record Release(string Artifact, string Setting, string Connection, Guid? Registry);
public record RecoveryPoint(DateTime Created, Release Production, string Sticky);
public record HostingState
{
    public string Tier { get; set; } = "Basic";
    public string Os { get; set; } = "Linux";
    public int Capacity { get; set; } = 1;
    public bool Admin { get; set; }
    public List<string> Images { get; set; } = [];
    public string Status { get; set; } = "Running";
    public string Result { get; set; } = "";
    public string Access { get; set; } = "Public";
    public string Image { get; set; } = "sample:v1";
    public int Cpu { get; set; } = 1;
    public int Memory { get; set; } = 2;
    public string Environment { get; set; } = "";
    public string Label { get; set; } = "";
    public string Restart { get; set; } = "Always";
    public int Port { get; set; } = 80;
    public string Ingress { get; set; } = "External";
    public bool Multiple { get; set; }
    public int Traffic { get; set; } = 100;
    public List<string> Revisions { get; set; } = [];
    public int Minimum { get; set; } = 1;
    public int Maximum { get; set; } = 3;
    public int Threshold { get; set; } = 10;
    public bool Automatic { get; set; }
    public string Publish { get; set; } = "Code";
    public string Runtime { get; set; } = ".NET 10";
    public Release Production { get; set; } = new("Initial", "Demo", "DemoDb", null);
    public Release? Staging { get; set; }
    public string ProductionSticky { get; set; } = "Production";
    public string StagingSticky { get; set; } = "Staging";
    public List<string> History { get; set; } = [];
    public string Domain { get; set; } = "";
    public bool Bound { get; set; }
    public string Tls { get; set; } = "1.2";
    public bool Https { get; set; }
    public string Restriction { get; set; } = "Allow all";
    public bool Daily { get; set; }
    public List<RecoveryPoint> Backups { get; set; } = [];
}
