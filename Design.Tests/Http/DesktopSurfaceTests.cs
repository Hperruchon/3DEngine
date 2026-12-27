using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Queries;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Design.Tests.Http;

// ADR-0019, the hybrid topology: a host owns a document session, mounts the HTTP
// and WebSocket surface on it, and an agent works live on that session. This test
// is the host, in the steps of the desktop host (TASK-0054): it composes the
// session, mounts the surface library on a real Kestrel at 127.0.0.1, and also
// sends typed calls to the same session. TASK-0038 made the surface a library;
// before it, only the program design-api-http could serve the surface.
[Collection("real host")]
public class DesktopSurfaceTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task A_Command_Over_Http_Changes_The_Session_That_The_Host_Owns()
    {
        var host = new DesignHost(new InProcessMeshBackend());
        await using var app = await StartSurface(host);
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        using var limit = new CancellationTokenSource(Limit);
        var commandId = Guid.NewGuid();

        using var response = await http.PostAsJsonAsync("/commands", new
        {
            name = "CreateBox",
            schemaVersion = 1,
            commandId,
            parameters = new { sizeX = 1.0, sizeY = 2.0, sizeZ = 3.0 },
        }, limit.Token);
        response.EnsureSuccessStatusCode();

        // A typed query of the host on the same session reads the body.
        var box = await host.Session.Query<object>(new GetBoundingBoxQuery { BodyId = commandId }, limit.Token);
        Assert.Null(box.Error);
        Assert.Equal(2.0, ((Aabb)box.Result!).MaxY - ((Aabb)box.Result!).MinY, 9);
    }

    // The steps of a host that mounts the surface, in the order of DesignSurface. A test
    // can give the host another stop limit after the surface.
    private static async Task<WebApplication> StartSurface(DesignHost host, TimeSpan? stopLimit = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        Assert.Null(DesignSurface.ConfigurationRefusal(builder.Configuration));

        builder.AddDesignSurface(_ => host);
        if (stopLimit is { } stopAfter)
            builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = stopAfter);
        var app = builder.Build();
        app.MapDesignSurface();
        await app.StartAsync();

        Assert.Null(app.BoundAddressRefusal());
        return app;
    }
}
