using System.Net;

internal static class LocalBindings
{
    public static void Configure(WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        const string message = "AzureScope requires explicit HTTP loopback URLs with a port.";
        if (!string.IsNullOrEmpty(config["http_ports"]) || !string.IsNullOrEmpty(config["https_ports"]))
            throw new InvalidOperationException(message);

        var urls = (config["urls"] ?? Program.LocalUrl).Split(';');
        var endpoints = config.GetSection("Kestrel:Endpoints").GetChildren()
            .Select(e => e["Url"] ?? "").ToArray();
        foreach (var value in urls.Concat(endpoints))
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != "http" ||
                uri.Port < 1 || !value.Equals($"http://{uri.Host}:{uri.Port}", StringComparison.OrdinalIgnoreCase) ||
                !(uri.Host == "localhost" || IPAddress.TryParse(uri.Host, out var ip) && IPAddress.IsLoopback(ip)))
                throw new InvalidOperationException(message);
        }

        // Freeze validated addresses. Never reload endpoints from mutable configuration.
        var selected = endpoints.Length == 0 ? urls : endpoints;
        builder.WebHost.UseUrls(selected);
        builder.WebHost.ConfigureKestrel(server =>
        {
            server.Configure(new ConfigurationBuilder().Build(), reloadOnChange: false);
            foreach (var value in selected)
            {
                var uri = new Uri(value);
                if (uri.Host == "localhost") server.ListenLocalhost(uri.Port);
                else server.Listen(IPAddress.Parse(uri.Host), uri.Port);
            }
        });
    }
}
