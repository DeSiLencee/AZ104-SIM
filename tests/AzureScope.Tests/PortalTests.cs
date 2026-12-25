using System.Net;
using AzureScope.Web.Portal;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AzureScope.Tests;

[Collection("Portal host")]

public sealed class PortalTests : IClassFixture<PortalHost>
{
    private readonly HttpClient _client;

    [Fact]
    public async Task ExceptionResponseExcludesInternalDetails()
    {
        using var response = await _client.GetAsync("/test-only-error");
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Something went wrong", body);
        Assert.DoesNotContain("private-test-detail", body);
        Assert.DoesNotContain("InvalidOperationException", body);
    }

    [Fact]
    public async Task DirectoryWritesRequireAntiforgeryAndFormsExcludeCredentials()
    {
        foreach (var path in new[]{"/entra/overview","/entra/users","/entra/users/create","/entra/users/invite","/entra/groups","/entra/groups/create","/entra/groups/deleted"})
        {
            var html = await _client.GetStringAsync(path);
            Assert.DoesNotContain("type=\"password\"",html,StringComparison.OrdinalIgnoreCase);
            using var response = await _client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string,string>()));
            Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
        }
    }

    [Fact]
    public async Task AssignmentWritesRequireAntiforgery()
    {
        using var response = await _client.PostAsync("/iam/"+Guid.NewGuid(),
            new FormUrlEncodedContent(new Dictionary<string,string>{{"operation","remove"},{"arm","/subscriptions/test"}}));
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
    }

    [Fact]
    public async Task CustomRoleWritesRequireAntiforgery()
    {
        foreach(var operation in new[]{"save","delete","validate","parse"})
        {
            using var response = await _client.PostAsync("/custom-roles/"+Guid.NewGuid(),
                new FormUrlEncodedContent(new Dictionary<string,string>{{"operation",operation},{"document","{}"}}));
            Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
        }
    }

    public PortalTests(PortalHost host) => _client = host.Client;

    [Fact]
    public async Task CatalogSymbolsResolveAndMarketplaceShowsSupportedAndUnavailableProducts()
    {
        var sprite = System.Xml.Linq.XDocument.Parse(await _client.GetStringAsync("/icons/portal.svg"));
        var symbols = sprite.Root!.Elements().Select(element => (string?)element.Attribute("id")).ToHashSet();
        Assert.All(ServiceCatalog.All, service => Assert.Contains(service.Symbol, symbols));
        var html = await _client.GetStringAsync("/create");
        Assert.Contains("Search services and marketplace", html);
        Assert.Contains("href=\"/resource-groups/create\"", html);
        Assert.Contains("Create unavailable", html);
        Assert.DoesNotContain("simulator-strip", html);
    }

    [Theory]
    [InlineData("virtual-networks", "/network/create/vnet")]
    [InlineData("network-security-groups", "/network/create/nsg")]
    [InlineData("virtual-machines", "/compute/create/virtual-machines")]
    [InlineData("network-interfaces", "/compute/create/network-interfaces")]
    [InlineData("public-ip-addresses", "/compute/create/public-ip-addresses")]
    [InlineData("disks", "/compute/create/disks")]
    [InlineData("availability-sets", "/compute/create/availability-sets")]
    public async Task ImplementedServiceRendersResourceListAndCreateLink(string id, string create)
    {
        var service = Assert.Single(ServiceCatalog.All, s => s.Id == id);
        var html = await _client.GetStringAsync(service.Route);
        Assert.DoesNotContain("simulation is not available yet", html);
        Assert.Contains("data-resource-list", html);
        Assert.Contains($"href=\"{create}\"", html);
        Assert.Contains($"href=\"{create}\"", await _client.GetStringAsync("/create"));
    }

    [Fact]
    public void CatalogHasUniqueIdsAndConsistentLinks()
    {
        Assert.Equal(43, ServiceCatalog.All.Count);
        Assert.Equal(ServiceCatalog.All.Count, ServiceCatalog.All.Select(s => s.Id).Distinct().Count());
        Assert.All(ServiceCatalog.HomeServices, id => Assert.NotNull(ServiceCatalog.Find(id)));
        Assert.All(ServiceCatalog.All, service =>
        {
            Assert.NotEmpty(service.Aliases);
            Assert.Contains(service.Icon, new[] { "grid", "identity", "compute", "storage", "network", "monitor", "plus", "shield", "help" });
            Assert.StartsWith("https://learn.microsoft.com/", service.Documentation);
            Assert.Equal(service.Id is "entra" or "subscriptions" or "resource-groups" or "all-resources" or "virtual-networks" or "network-security-groups" or "virtual-machines" or "disks" or "public-ip-addresses" or "network-interfaces" or "availability-sets" or "storage-accounts",
                service.Status == Availability.Available);
        });
    }

    [Fact]
    public async Task HomeHasOrderedSectionsAndIndependentResourceViews()
    {
        var html = await _client.GetStringAsync("/");
        var headings = new[] { "services-heading", "resources-heading", "navigate-heading", "tools-heading" };
        var positions = headings.Select(id => html.IndexOf($"id=\"{id}\"", StringComparison.Ordinal)).ToArray();
        Assert.All(positions, position => Assert.True(position >= 0));
        Assert.Equal(positions.Order(), positions);
        Assert.Contains("aria-controls=\"recent-resources\"", html);
        Assert.Contains("aria-controls=\"favorite-resources\"", html);
        Assert.Contains("No resources have been viewed recently", html);
        Assert.Contains("View all resources", html);
        Assert.All(ServiceCatalog.TrainingFavorites, id => Assert.NotNull(ServiceCatalog.Find(id)));
    }

    [Fact]
    public async Task HomeRendersShellAndNoRecentResources()
    {
        var html = await _client.GetStringAsync("/");
        Assert.Contains("Unofficial educational simulator", html);
        Assert.Contains("Search resources, services, and docs", html);
        Assert.Contains("No recent resources.", html);
        Assert.Contains("/js/portal.js", html);
        Assert.DoesNotContain("<script src=\"https:", html);
    }

    [Fact]
    public async Task AllServicesLinksToEveryRegisteredDestination()
    {
        var html = await _client.GetStringAsync("/all-services");
        foreach (var service in ServiceCatalog.All)
        {
            Assert.Contains(service.Route, html);
            var landing = await _client.GetStringAsync(service.Route);
            Assert.Contains(service.Status switch
            {
                Availability.Unsupported => "not supported by the simulator",
                Availability.Available when service.Id == "entra" => "Microsoft Entra admin center",
                Availability.Available => "Filter items",
                _ => "simulation is not available yet"
            }, landing);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/services/unknown")).StatusCode);
    }

    [Fact]
    public async Task SupportedCreationAndNoPublicPreview()
    {
        Assert.Contains("/network/create/vnet", await _client.GetStringAsync("/create"));
        Assert.Contains("No dashboard tiles", await _client.GetStringAsync("/dashboard"));
        Assert.Contains("No resources to display.", await _client.GetStringAsync("/services/all-resources"));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/development/blade-preview")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/data/azurescope.db")).StatusCode);
    }

    [Fact]
    public async Task SubmissionWithoutAntiforgeryTokenIsRejected()
    {
        using var request = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["action"] = "Create", ["Name"] = "should-not-exist", ["Location"] = "eastus"
        });
        using var response = await _client.PostAsync("/resource-groups/create", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("should-not-exist", await _client.GetStringAsync("/services/resource-groups"));
    }
}

public sealed class PortalHost : IAsyncLifetime
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("azurescope-portal-");
    private WebApplication? _app;
    internal IServiceProvider Services => _app!.Services;
    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "AzureScope.sln")))
            directory = directory.Parent ?? throw new InvalidOperationException("Solution root not found.");
        _app = Program.CreateApplication(new WebApplicationOptions
        {
            ApplicationName = typeof(Program).Assembly.GetName().Name,
            EnvironmentName = "Production",
            ContentRootPath = _root.FullName,
            WebRootPath = Path.Combine(directory.FullName, "src", "AzureScope.Web", "wwwroot")
        });
        _app.MapGet("/test-only-error", () => Task.FromException(new InvalidOperationException("private-test-detail")));
        _app.Urls.Clear();
        _app.Urls.Add("http://127.0.0.1:0");
        await _app.StartAsync();
        Client = new HttpClient { BaseAddress = new Uri(_app.Urls.Single()) };
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (_app is not null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
        _root.Delete(recursive: true);
    }
}
