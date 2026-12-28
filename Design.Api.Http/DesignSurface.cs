using Design.Api.Http.Endpoints;
using Design.Api.Http.WebSockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Design.Api.Http;

// The HTTP and WebSocket surface as a library that a host mounts on a document
// session that it owns (ADR-0019 item 3, TASK-0038). design-api-http mounts it in
// its program, and the desktop host mounts it in its own process (TASK-0054).
// Each host uses the same checks, so the rules of TASK-0044, TASK-0051 and
// TASK-0058 hold for each host.
//
// A host calls the parts in this order:
//
//   1. ConfigurationRefusal before the build; a refusal stops the host.
//   2. AddDesignSurface before the build, with the session that the host owns.
//   3. MapDesignSurface after the build.
//   4. BoundAddressRefusal after the start; a refusal stops the host.
public static class DesignSurface
{
    // The limit that the framework gives to the wait of a stop for an open request. The
    // default of the framework is 30 s, and a local client that sent part of a request
    // held the stop of a host for that time (finding E58 of the codebase review of
    // 2026-10-12, TASK-0067). The stop takes longer than this limit: a review agent
    // measured 3.01 s for a request that a slow command held (finding E70 of the review
    // of 2026-10-17), three runs of DesignHostStopTests gave 3.01 s to 3.02 s on
    // 2026-10-27, and DesktopSurfaceTests permits 5 s. The disposal that follows the
    // stop also waits for a command that still runs (DocumentSession.Close, TASK-0079).
    public static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(2);

    // The folder that the setting "Design:<name>" gives, or null. Row P0.286 (ADR-0294 item 4): until this row the group of the
    // settings had the name "Engine", and an old settings file of a person can hold it. The new key wins.
    public static string? FolderSetting(IConfiguration configuration, string name)
        => new[] { "Design", "Engine" }.Select(group => configuration[$"{group}:{name}"]).FirstOrDefault(folder => folder is { Length: > 0 });

    // Before the build. The host composes its session in the given function, and
    // the surface serves it. The function runs one time, when the first service
    // asks for the session.
    public static WebApplicationBuilder AddDesignSurface(this WebApplicationBuilder builder, Func<IServiceProvider, DesignHost> session)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(session);

        builder.Services.AddSingleton(session);
        return AddSurface(builder);
    }

    // Phase R14b (ADR-0061 item 9, TASK-0194): before the build, for a session that the host made and owns. The container
    // does not dispose an instance that it did not make, so the session outlives the surface, and the host disposes it.
    public static WebApplicationBuilder AddDesignSurface(this WebApplicationBuilder builder, DesignHost session)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(session);

        builder.Services.AddSingleton(session);
        return AddSurface(builder);
    }

    private static WebApplicationBuilder AddSurface(WebApplicationBuilder builder)
    {
        // The default of the framework reloads Kestrel:Endpoints when a
        // configuration file changes, and starts each new endpoint with no check
        // (finding E41 of the review of 2026-10-09). This loader does not reload.
        builder.WebHost.ConfigureKestrel((context, options) =>
            options.Configure(context.Configuration.GetSection("Kestrel"), reloadOnChange: false));

        builder.Services.Configure<Microsoft.Extensions.Hosting.HostOptions>(options => options.ShutdownTimeout = ShutdownTimeout);

        builder.Services.AddSingleton(services => services.GetRequiredService<DesignHost>().Broadcaster);
        // Finding T207 of the codebase review of 2026-11-28 (b), answer 11 of 2026-12-20 (TASK-0625, ADR-0005 section 5): a host
        // in the environment Development has no limit for the subscribe frame. The factory of the tests gives each host that
        // environment, and a runner that held the threads of the pool for more than the limit gave a valid frame the close 1007
        // (main run 46113600404). A program runs in the environment Production unless its person sets another, so it keeps 30 s.
        builder.Services.AddSingleton(services => services.GetRequiredService<Microsoft.Extensions.Hosting.IHostEnvironment>().EnvironmentName == Microsoft.Extensions.Hosting.Environments.Development
            ? SubscriberOptions.Default with { SubscribeTimeout = Timeout.InfiniteTimeSpan }
            : SubscriberOptions.Default);

        // ADR-0030 item 2: a host that registered its own folder keeps it.
        builder.Services.TryAddSingleton(services => new DocumentFolder(
            FolderSetting(services.GetRequiredService<IConfiguration>(), "DocumentFolder") ?? DocumentFolder.Default));
        // ADR-0044 item 4: the store of the assets of the account, or the folder of the setting
        // Design:AssetFolder. A host registers its own store before AddDesignSurface.
        builder.Services.TryAddSingleton(services => new Design.Core.Assets.AssetStore(
            FolderSetting(services.GetRequiredService<IConfiguration>(), "AssetFolder") ?? Design.Core.Assets.AssetStore.Default));

        // The Host header must name a loopback host. Without this filter a page
        // that resolves a name to 127.0.0.1 can post a command from a browser. The
        // host filtering middleware of the framework runs first in the pipeline
        // and answers 400 (TASK-0044).
        //
        // Finding E24 of the codebase review of 2026-10-04 (R-0033, TASK-0321): the filter reads the list of the
        // container, as the Origin check does, so the two checks have one source. Until TASK-0321 the filter read
        // SubscriberOptions.Default, and a replaced instance changed the Origin check only.
        builder.Services.AddOptions<HostFilteringOptions>().Configure<SubscriberOptions>((options, subscriber) =>
        {
            options.AllowedHosts = [.. subscriber.PermittedOriginHosts];
        });

        return builder;
    }

    // After the build: the middleware and each endpoint of the surface.
    public static WebApplication MapDesignSurface(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseHostFiltering();
        app.UseWebSockets();

        // Each request with an Origin header that does not name a permitted host gets
        // 403, on each route and each method (TASK-1759; until then only a WebSocket
        // upgrade, TASK-0044). A browser sends the header with each POST, PUT and
        // DELETE; a script or an agent with no header passes. The list of permitted
        // hosts lives in SubscriberOptions, so a test and the desktop host can change it.
        // A browser sends no Origin with a plain GET, as the one of an image. It then says
        // in Sec-Fetch-Site that the page is of another site, and that gets 403 also.
        app.Use(async (context, next) =>
        {
            // Several headers become one text with commas, which OriginIsPermitted refuses.
            var origin = context.Request.Headers.Origin;
            var permitted = context.RequestServices.GetRequiredService<SubscriberOptions>().PermittedOriginHosts;
            var refused = origin.Count > 0
                ? !OriginIsPermitted(origin.ToString(), permitted)
                : string.Equals(context.Request.Headers["Sec-Fetch-Site"].ToString(), "cross-site", StringComparison.OrdinalIgnoreCase);
            if (refused)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            await next(context);
        });

        app.MapPost("/commands", CommandsEndpoint.Handle);
        app.MapPost("/queries", QueriesEndpoint.Handle);

        app.MapGet("/schema/commands", SchemaCommandsEndpoint.Index);
        app.MapGet("/schema/commands/{name}@{version:int}", SchemaCommandsEndpoint.Item);
        app.MapGet("/schema/queries", SchemaQueriesEndpoint.Index);
        app.MapGet("/schema/queries/{name}@{version:int}", SchemaQueriesEndpoint.Item);
        app.MapGet("/schema/events", SchemaEventsEndpoint.Handle);
        app.MapGet("/schema/diagnostics", SchemaDiagnosticsEndpoint.Handle);
        app.MapGet("/schema/backend", SchemaBackendEndpoint.Handle);

        app.MapGet("/events", EventsEndpoint.Handle);

        // ADR-0242 items 1 and 2 (phase P23, TASK-0555): the context of the person.
        app.MapGet("/context", ContextEndpoint.Get);
        app.MapPut("/context", ContextEndpoint.Put);
        // Row B16.12 (TASK-1763): the picture of the 3D view, which the window draws.
        app.MapGet("/picture", PictureEndpoint.Get);

        // ADR-0030 item 4.
        app.MapGet("/document", DocumentEndpoint.Get);
        app.MapPost("/document/save", DocumentEndpoint.Save);
        app.MapPost("/document/open", DocumentEndpoint.Open);

        // ADR-0044 item 4.
        app.MapPut("/assets", AssetsEndpoint.Put);
        app.MapGet("/assets/{name}", AssetsEndpoint.Get);

        // ADR-0048 item 4: the live bodies as one STL file.
        app.MapGet("/export/stl", ExportEndpoint.Stl);

        // ADR-0070 item 4: the live bodies as one STEP file.
        app.MapGet("/export/step", ExportEndpoint.Step);

        // ADR-0159 item 7: one sheet as one SVG file.
        app.MapGet("/export/svg", ExportEndpoint.Svg);
        // ADR-0160 item 8: one sheet as one DXF file.
        app.MapGet("/export/dxf", ExportEndpoint.Dxf);
        // ADR-0161 item 8: one sheet as one PDF file.
        app.MapGet("/export/pdf", ExportEndpoint.Pdf);
        // ADR-0817: the files to make the parts, as one ZIP file.
        app.MapGet("/export/make", ExportEndpoint.Make);
        // ADR-0211 item 6: the joints of the part as one URDF file.
        app.MapGet("/export/urdf", ExportEndpoint.Urdf);

        // ADR-0092 item 2 (TASK-0326): the proposals of an agent. No route accepts or rejects a proposal.
        app.MapPost("/proposals", ProposalsEndpoint.Post);
        app.MapGet("/proposals", ProposalsEndpoint.List);
        app.MapGet("/proposals/{id}", ProposalsEndpoint.Get);
        app.MapDelete("/proposals/{id}", ProposalsEndpoint.Withdraw);
        // ADR-0185 item 3 (TASK-0456): the preview of a proposal on a fork of the Document.
        app.MapGet("/proposals/{id}/preview", ProposalsEndpoint.Preview);

        // ADR-0220 item 1 (phase P27, TASK-0529): the fork of an agent.
        app.MapPost("/fork", AgentForkEndpoint.Open);
        app.MapGet("/fork", AgentForkEndpoint.Get);
        app.MapDelete("/fork", AgentForkEndpoint.Close);
        app.MapPost("/fork/commands", AgentForkEndpoint.Command);
        app.MapPost("/fork/queries", AgentForkEndpoint.Query);
        app.MapPost("/fork/review", AgentForkEndpoint.Review);

        // ADR-0605 item 8 (row B2.2, TASK-1206): the long calculations.
        app.MapPost("/runs", RunsEndpoint.Start);
        app.MapGet("/runs/{id}", RunsEndpoint.Get);
        app.MapDelete("/runs/{id}", RunsEndpoint.Stop);

        return app;
    }

    // After the start: null when each address that the server bound is a
    // loopback address, or the message of the refusal. This check covers a
    // source of an address that ConfigurationRefusal does not know; a foreign
    // address from such a source is bound until the host stops (TASK-0051).
    public static string? BoundAddressRefusal(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var bound = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses;
        return LoopbackRefusal(bound is null ? null : string.Join(';', bound));
    }

    // Null when each address in the list is a loopback address, or when the list
    // is absent and the framework default applies. Otherwise the message that the
    // host prints before it stops.
    public static string? LoopbackRefusal(string? urls)
    {
        if (string.IsNullOrWhiteSpace(urls))
            return null;

        foreach (var url in urls.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            // The parser of Kestrel itself, so that this check and the bind read
            // the same host. System.Uri read "http://evil@localhost:5000" as
            // localhost, and Kestrel read the host "evil@localhost" and bound each
            // interface (finding E40 of the review of 2026-10-09, TASK-0058).
            if (TryParseBindingAddress(url, out var address) && !address.IsUnixPipe && IsLoopbackHost(address.Host))
                continue;

            return $"The surface binds to a loopback address only, and '{url}' is not one. "
                + "Use http://127.0.0.1:<port> or http://localhost:<port>. See docs/limits.md, "
                + "section \"The rules of construction\", and ADR-0019 section 5.";
        }

        return null;
    }

    // Before the build: null when each address that the configuration gives to
    // Kestrel is a loopback address. The keys are "urls" (from --urls,
    // ASPNETCORE_URLS or DOTNET_URLS), each Kestrel:Endpoints:<name>:Url, and
    // "http_ports" and "https_ports" (from ASPNETCORE_HTTP_PORTS and
    // ASPNETCORE_HTTPS_PORTS). A port key binds each interface, so a value in it
    // is always refused. TASK-0044 checked "urls" only (finding E23 of the review
    // of 2026-10-04, TASK-0051).
    public static string? ConfigurationRefusal(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        foreach (var key in new[] { "http_ports", "https_ports" })
        {
            if (!string.IsNullOrWhiteSpace(configuration[key]))
                return $"The surface binds to a loopback address only, and the setting '{key}' "
                    + $"(from ASPNETCORE_{key.ToUpperInvariant()}, DOTNET_{key.ToUpperInvariant()} or --{key}) binds each interface. Remove it, and "
                    + "give a loopback address such as http://127.0.0.1:<port>. See ADR-0019 section 5.";
        }

        var endpoints = configuration.GetSection("Kestrel:Endpoints").GetChildren().Select(endpoint => endpoint["Url"]);
        var urls = new[] { configuration["urls"] }.Concat(endpoints).Where(url => !string.IsNullOrWhiteSpace(url));
        return LoopbackRefusal(string.Join(';', urls));
    }

    // An Origin header names a permitted host, compared without case. The value
    // "null", which a sandboxed page sends, is not an address and is refused. An
    // origin has no path, user or fragment, so a second origin after a "/" or a "#" is refused also.
    internal static bool OriginIsPermitted(string origin, IReadOnlyList<string> permittedHosts)
        => Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && uri.PathAndQuery.Length <= 1 && uri.Fragment.Length == 0 && uri.UserInfo.Length == 0
        && permittedHosts.Any(host => string.Equals(host, uri.Host, StringComparison.OrdinalIgnoreCase));

    private static bool TryParseBindingAddress(string url, out BindingAddress address)
    {
        try
        {
            address = BindingAddress.Parse(url);
            return true;
        }
        catch (FormatException)
        {
            address = null!;
            return false;
        }
    }

    // A host in brackets is one pair around an IPv6 address. A host with no
    // brackets is localhost or an IPv4 address. Kestrel reads each other form as a
    // host name and binds each interface. The check removed each bracket at the
    // two ends before it read the address, so it passed "[127.0.0.1]" and
    // "[[::1]]" (finding E48 of the review of 2026-10-11, TASK-0062).
    //
    // Finding E24 of the codebase review of 2026-10-04 (R-0033, TASK-0321): the guard accepts only the three
    // names that the Host filter accepts by default (SubscriberOptions.PermittedOriginHosts). Until TASK-0321 it
    // accepted each loopback address, for example 127.0.0.2, and the Host filter then refused each request. A
    // comparison of the full text also refuses each form of E48.
    private static bool IsLoopbackHost(string host)
        => string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
        || string.Equals(host, "127.0.0.1", StringComparison.Ordinal)
        || string.Equals(host, "[::1]", StringComparison.Ordinal);
}
