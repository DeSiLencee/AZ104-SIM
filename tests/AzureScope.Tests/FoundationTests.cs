using AzureScope.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AzureScope.Tests;

public sealed class FoundationTests
{
    [Fact]
    public void DatabasePathIsStableAndOutsideWwwroot()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "AzureScope.sln")))
            root = Directory.GetParent(root)!.FullName;
        var path = DatabasePathResolver.Resolve(Path.Combine(root, "src", "AzureScope.Web"));
        Assert.Equal(Path.Combine(root, "data", "azurescope.db"), path);
        Assert.DoesNotContain("wwwroot", path, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DatabaseCanBeInitialized()
    {
        var path = Path.Combine(Path.GetTempPath(), $"azurescope-{Guid.NewGuid():N}.db");
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        Assert.True(db.Database.EnsureCreated());
        Assert.True(db.Database.CanConnect());
        db.Database.EnsureDeleted();
    }

    [Fact]
    public async Task StartupRegistersSqliteAndBindsToLocalhostByDefault()
    {
        var root = Directory.CreateTempSubdirectory("azurescope-startup-");
        try
        {
            await using var app = Program.CreateApplication(new WebApplicationOptions
            {
                ApplicationName = typeof(Program).Assembly.GetName().Name,
                ContentRootPath = root.FullName,
                WebRootPath = root.FullName
            });
            Assert.Equal("http://localhost:5100", app.Configuration[WebHostDefaults.ServerUrlsKey]);
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(db.Database.IsSqlite());
            Assert.True(db.Database.CanConnect());
            Assert.True(File.Exists(Path.Combine(root.FullName, "data", "azurescope.db")));
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}

public class BindingTests
{
    [Theory]
    [InlineData("urls", "http://*:5100")]
    [InlineData("urls", "http://+:5100")]
    [InlineData("urls", "http://localhost:5100;http://0.0.0.0:80")]
    [InlineData("urls", "http://localhost:5100@external.invalid:80")]
    [InlineData("Kestrel:Endpoints:Other:Url", "http://[::]:5001")]
    [InlineData("Kestrel:Endpoints:Other:Url", "http://192.0.2.1:80")]
    [InlineData("http_ports", "5100")]
    public void UnsafeConfigurationFailsBeforeInitialization(string key, string value)
    {
        using var root = new TemporaryRoot();
        Assert.Throws<InvalidOperationException>(() => Program.CreateApplication(root.Options(key, value)));
        Assert.False(Directory.Exists(Path.Combine(root.PathName, "data")));
    }

    [Theory]
    [InlineData("urls", "http://127.0.0.1:55102")]
    [InlineData("Kestrel:Endpoints:Local:Url", "http://[::1]:55103")]
    public async Task LocalOverrides(string key, string value)
    {
        using var root = new TemporaryRoot();
        await using var app = Program.CreateApplication(root.Options(key, value));
        Assert.Equal(value, app.Configuration["urls"]);
    }

    sealed class TemporaryRoot : IDisposable
    {
        readonly DirectoryInfo root = Directory.CreateTempSubdirectory();
        public string PathName => root.FullName;
        public WebApplicationOptions Options(string key, string value) => new()
        {
            Args = ["--" + key, value], ContentRootPath = PathName, WebRootPath = PathName,
            ApplicationName = typeof(Program).Assembly.GetName().Name
        };
        public void Dispose() => root.Delete(true);
    }
}
