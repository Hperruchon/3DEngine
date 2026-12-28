using Design.Api.Http;
using Design.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Design.Tests.Http;

// A host on a free port of 127.0.0.1 with the whole surface, its client and the events that it sent. It frees the host at the end.
internal sealed class ServedHost : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly List<EventRecord> _events = [];

    private ServedHost(DesignHost host, WebApplication app)
    {
        (Host, _app) = (host, app);
        Http = new HttpClient { BaseAddress = new Uri(app.Urls.First()), Timeout = TimeSpan.FromMinutes(5) };
        host.Subscribe(record =>
        {
            lock (_events)
                _events.Add(record);
        });
    }

    public DesignHost Host { get; }

    public HttpClient Http { get; }

    // Each route of the surface with its methods, from the surface itself. The value of a parameter of a route is 1.
    public IEnumerable<(string Method, string Route)> Routes()
        => from endpoint in _app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
           from method in endpoint.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods
           select (method, System.Text.RegularExpressions.Regex.Replace(endpoint.RoutePattern.RawText!, @"\{[^}]*\}", "1"));

    // True when the surface has the route. A parameter of a route takes each text.
    public bool Has(string method, string path)
        => _app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().Any(endpoint => endpoint.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods.Contains(method)
            && System.Text.RegularExpressions.Regex.IsMatch(path, "^" + System.Text.RegularExpressions.Regex.Replace(endpoint.RoutePattern.RawText!, @"\{[^}]*\}", "[^/]+") + "$"));

    public static async Task<ServedHost> Start(DesignHost host)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(new DocumentFolder(Path.Combine(Path.GetTempPath(), "3de-route-" + Guid.NewGuid().ToString("N"))));
        builder.AddDesignSurface(host);
        var app = builder.Build();
        app.MapDesignSurface();
        await app.StartAsync();
        return new ServedHost(host, app);
    }

    public int EventCount()
    {
        lock (_events)
            return _events.Count;
    }

    public async ValueTask DisposeAsync()
    {
        Http.Dispose();
        await _app.DisposeAsync();
        Host.Dispose();
    }
}
