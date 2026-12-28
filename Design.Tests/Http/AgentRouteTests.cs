using System.Net;
using System.Text;
using System.Text.Json;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Proposing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Design.Tests.Http;

// ADR-0223 (phase P17b, TASK-0533): the route of an agent to its fork. On a host with the write policy of the desktop
// (DesignHost.CommandsToFork), POST /commands applies each command of an agent to its fork and never to the Document of the
// person, POST /queries reads the fork while one is open, and POST /document/open and POST /document/save give
// E-API-PERSON-ONLY. Only the accept of the person changes the Document. A host with no policy keeps its direct commands.
public sealed class AgentRouteTests
{
    private static Func<IGeometryBackend> Managed => () => new InProcessMeshBackend();

    private sealed class Served : IAsyncDisposable
    {
        private readonly WebApplication _app;

        private Served(DesignHost host, WebApplication app, HttpClient http)
        {
            Host = host;
            _app = app;
            Http = http;
        }

        public DesignHost Host { get; }

        public HttpClient Http { get; }

        // Each route of the surface with its methods, from the surface itself.
        public IEnumerable<(string Method, string Route)> Routes()
            => from endpoint in _app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
               from method in endpoint.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods
               select (method, System.Text.RegularExpressions.Regex.Replace(endpoint.RoutePattern.RawText!, @"\{[^}]*\}", "1"));

        public List<EventRecord> Events { get; } = [];

        public static async Task<Served> Start(bool toFork)
        {
            var host = new DesignHost(Managed(), forks: Managed) { CommandsToFork = toFork };
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton(new DocumentFolder(Path.Combine(Path.GetTempPath(), "3de-route-" + Guid.NewGuid().ToString("N"))));
            builder.AddDesignSurface(host);
            var app = builder.Build();
            app.MapDesignSurface();
            await app.StartAsync();
            var served = new Served(host, app, new HttpClient { BaseAddress = new Uri(app.Urls.First()), Timeout = TimeSpan.FromMinutes(5) });
            host.Subscribe(record =>
            {
                lock (served.Events)
                    served.Events.Add(record);
            });
            return served;
        }

        public int EventCount()
        {
            lock (Events)
                return Events.Count;
        }

        public async ValueTask DisposeAsync()
        {
            Http.Dispose();
            await _app.DisposeAsync();
            Host.Dispose();
        }
    }

    private static string Box(Guid commandId, double size = 10)
        => $"{{\"name\":\"CreateBox\",\"schemaVersion\":1,\"commandId\":\"{commandId}\",\"parameters\":{{\"sizeX\":{size},\"sizeY\":{size},\"sizeZ\":{size}}}}}";

    private static string Rename(Guid bodyId, string name)
        => $"{{\"name\":\"RenameBody\",\"schemaVersion\":1,\"parameters\":{{\"bodyId\":\"{bodyId}\",\"name\":{JsonSerializer.Serialize(name)}}}}}";

    private const string Bodies = "{\"name\":\"GetBodies\",\"schemaVersion\":1,\"parameters\":{}}";

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Send(Served served, HttpMethod method, string route, string? json = null)
    {
        using var request = new HttpRequestMessage(method, route);
        if (json is not null)
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await served.Http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    private static async Task<JsonElement> Ok(Served served, HttpMethod method, string route, string? json = null)
    {
        var (status, body) = await Send(served, method, route, json);
        Assert.True((int)status is >= 200 and < 300, $"{method} {route} gave {status}: {body}");
        return body;
    }

    private static string Code(JsonElement body) => body.GetProperty("error").GetProperty("code").GetString()!;

    private static async Task<Guid> Applied(Served served, string envelope)
    {
        var result = await Ok(served, HttpMethod.Post, "/commands", envelope);
        Assert.True(result.GetProperty("status").GetString() == "Applied", $"The route gave {result}.");
        return result.GetProperty("outputs").TryGetProperty("bodyId", out var body) ? body.GetGuid() : Guid.Empty;
    }

    private static Task<long> Version(DesignHost host) => host.Session.Read((document, _) => document.Version);

    private static Task<int> Count(DesignHost host) => host.Session.Read((document, _) => document.Bodies.Count);

    private static int BodiesOf(JsonElement query) => query.GetProperty("result").GetProperty("bodies").GetArrayLength();

    // Item 1 and the acceptance of row P17b: an agent sends POST /commands to the desktop, the Document of the person does not
    // change and sends no event, the first command opens the fork, and the change shows as the proposal of the fork. The accept of
    // the person applies it.
    [Fact]
    public async Task On_The_Desktop_POST_Commands_Goes_To_The_Fork_And_The_Change_Is_Its_Proposal()
    {
        await using var served = await Served.Start(toFork: true);
        var version = await Version(served.Host);
        Assert.Equal(DiagnosticCodes.ApiForkNotFound, Code((await Send(served, HttpMethod.Get, "/fork")).Body));

        var box = await Applied(served, Box(Guid.NewGuid()));
        await Applied(served, Rename(box, "Agent box"));
        Assert.Equal(version, await Version(served.Host));
        Assert.Equal(0, await Count(served.Host));
        Assert.Equal(0, served.EventCount());
        var state = await Ok(served, HttpMethod.Get, "/fork");
        Assert.Equal(AgentFork.Working, state.GetProperty("state").GetString());
        Assert.Equal(version, state.GetProperty("baseVersion").GetInt64());
        Assert.Equal(2, state.GetProperty("commands").GetArrayLength());
        Assert.Equal(2, served.Host.Fork!.Count());

        var proposal = await Ok(served, HttpMethod.Post, "/fork/review", "{\"summary\":\"One box with a name\"}");
        var id = proposal.GetProperty("id").GetGuid();
        Assert.Equal(2, proposal.GetProperty("commands").GetArrayLength());
        var preview = await served.Host.Proposals.Preview(id) ?? throw new InvalidOperationException("No preview.");
        Assert.Equal(ProposalStates.Accepted, (await served.Host.Proposals.Accept(id, preview.DocumentVersion))!.State);
        Assert.Equal(1, await Count(served.Host));
        Assert.Equal(version + 2, await Version(served.Host));
    }

    // Item 2: a query of the agent reads its fork while one is open, so the agent reads the result of its own commands; with no
    // fork it reads the Document of the person and opens no fork. In review the fork still takes queries.
    [Fact]
    public async Task On_The_Desktop_A_Query_Reads_The_Fork_While_One_Is_Open()
    {
        await using var served = await Served.Start(toFork: true);
        await served.Host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 });
        Assert.Equal(1, BodiesOf(await Ok(served, HttpMethod.Post, "/queries", Bodies)));
        Assert.Equal(DiagnosticCodes.ApiForkNotFound, Code((await Send(served, HttpMethod.Get, "/fork")).Body));

        await Applied(served, Box(Guid.NewGuid()));
        Assert.Equal(2, BodiesOf(await Ok(served, HttpMethod.Post, "/queries", Bodies)));
        Assert.Equal(1, await Count(served.Host));

        await Ok(served, HttpMethod.Post, "/fork/review", "{\"summary\":\"A second box\"}");
        Assert.Equal(2, BodiesOf(await Ok(served, HttpMethod.Post, "/queries", Bodies)));
        var (frozen, error) = await Send(served, HttpMethod.Post, "/commands", Box(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Conflict, frozen);
        Assert.Equal(DiagnosticCodes.ApiForkInReview, Code(error));

        await Ok(served, HttpMethod.Delete, "/fork");
        Assert.Equal(1, BodiesOf(await Ok(served, HttpMethod.Post, "/queries", Bodies)));
    }

    // Item 1: the bus of the fork refuses a name that no handler knows, an Undo and a Redo, as the bus of the Document refuses
    // them, and the event goes to no client of the Document of the person.
    [Fact]
    public async Task On_The_Desktop_The_Fork_Refuses_An_Unknown_Name_And_Undo()
    {
        await using var served = await Served.Start(toFork: true);
        await served.Host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 });
        var version = await Version(served.Host);
        var events = served.EventCount();

        var unknown = await Ok(served, HttpMethod.Post, "/commands", "{\"name\":\"NoSuchCommand\",\"schemaVersion\":1,\"parameters\":{}}");
        Assert.Equal("Rejected", unknown.GetProperty("status").GetString());
        Assert.Equal(DiagnosticCodes.CommandUnknown, Code(unknown));
        foreach (var name in new[] { "Undo", "Redo" })
        {
            var body = await Ok(served, HttpMethod.Post, "/commands", $"{{\"name\":\"{name}\",\"schemaVersion\":1,\"parameters\":{{}}}}");
            Assert.Equal("Rejected", body.GetProperty("status").GetString());
            Assert.Equal(DiagnosticCodes.CommandGroupMove, Code(body));
        }

        Assert.Equal(version, await Version(served.Host));
        Assert.Equal(1, await Count(served.Host));
        Assert.Equal(events, served.EventCount());
        Assert.Equal(0, served.Host.Fork!.Count());
    }

    // Item 3: on the desktop only the person opens and saves the Document.
    [Fact]
    public async Task On_The_Desktop_An_Open_And_A_Save_Of_An_Agent_Give_PersonOnly()
    {
        await using var served = await Served.Start(toFork: true);
        foreach (var route in new[] { "/document/open", "/document/save" })
        {
            var (status, body) = await Send(served, HttpMethod.Post, route, "{\"name\":\"agent\"}");
            Assert.Equal(HttpStatusCode.Conflict, status);
            Assert.Equal(DiagnosticCodes.ApiPersonOnly, Code(body));
        }
    }

    private static async Task<HttpStatusCode> SendFrom(Served served, string method, string route, string? origin, string? text = null, string? site = null)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), route);
        if (origin is not null)
            Assert.True(request.Headers.TryAddWithoutValidation("Origin", origin));
        if (site is not null)
            Assert.True(request.Headers.TryAddWithoutValidation("Sec-Fetch-Site", site));
        if (text is not null)
            request.Content = new StringContent(text, Encoding.UTF8, "text/plain");
        using var response = await served.Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        return response.StatusCode;
    }

    // ACC-D4 without the switch (TASK-1759): a web page reaches no route, and a body that a page can send with no question of the
    // browser (text/plain) is refused also with no Origin. The routes come from the surface, so a later route is in the test.
    // A new POST route that takes no body gets its name in withoutBody.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task No_Route_Takes_A_Request_Of_A_Web_Page(bool toFork)
    {
        string[] withoutBody = ["/fork"];
        await using var served = await Served.Start(toFork);
        var routes = served.Routes().ToList();
        Assert.Contains(("POST", "/document/open"), routes);
        var faults = new List<string>();

        foreach (var (method, route) in routes)
        {
            foreach (var origin in new[] { "https://evil.example", "null" })
            {
                if (await SendFrom(served, method, route, origin, method == "GET" ? null : "{\"name\":\"agent\"}") is var status and not HttpStatusCode.Forbidden)
                    faults.Add($"{method} {route} from {origin}: {status}");
            }

            if (await SendFrom(served, method, route, null, method == "GET" ? null : "{\"name\":\"agent\"}", "cross-site") is var other and not HttpStatusCode.Forbidden)
                faults.Add($"{method} {route} from another site with no Origin: {other}");
        }

        Assert.Null(served.Host.Fork!.Count());

        foreach (var (_, route) in routes.Where(route => route.Method == "POST" && !withoutBody.Contains(route.Route)))
        {
            if (await SendFrom(served, "POST", route, null, "{\"name\":\"agent\"}") is var status and not HttpStatusCode.UnsupportedMediaType)
                faults.Add($"POST {route} with text/plain: {status}");
        }

        Assert.True(faults.Count == 0, string.Join('\n', faults));
        Assert.Equal(0, served.EventCount());
        Assert.Equal(HttpStatusCode.Created, await SendFrom(served, "POST", "/fork", null));
    }

    // The values are those of the W3C text "Fetch Metadata Request Headers". An Origin that is present decides alone.
    [Theory]
    [InlineData(null, null, HttpStatusCode.OK)]
    [InlineData(null, "none", HttpStatusCode.OK)]
    [InlineData(null, "same-origin", HttpStatusCode.OK)]
    [InlineData(null, "same-site", HttpStatusCode.OK)]
    [InlineData(null, "cross-site", HttpStatusCode.Forbidden)]
    [InlineData("http://localhost:3000", "cross-site", HttpStatusCode.OK)]
    [InlineData("https://evil.example", "same-origin", HttpStatusCode.Forbidden)]
    public async Task The_Site_Of_A_Page_Decides_When_There_Is_No_Origin(string? origin, string? site, HttpStatusCode expected)
    {
        await using var served = await Served.Start(toFork: true);
        Assert.Equal(expected, await SendFrom(served, "GET", "/document", origin, site: site));
    }

    [Fact]
    public async Task Only_One_Origin_With_A_Loopback_Name_Passes()
    {
        await using var served = await Served.Start(toFork: true);
        foreach (var origin in new[] { "http://localhost:5180", "HTTP://LOCALHOST", "https://127.0.0.1:3000", "http://[::1]:5180" })
            Assert.True(await SendFrom(served, "GET", "/document", origin) == HttpStatusCode.OK, origin);

        foreach (var origin in new[]
        {
            "", "localhost", "http://localhost.evil.example", "http://localhostevil.example:5180", "http://evil.example:5180", "http://127.0.0.1.evil.example",
            "http://localhost@evil.example", "http://[::2]", "http://localhost, https://evil.example", "http://localhost/, https://evil.example",
            "https://evil.example, http://localhost", "http://localhost#, https://evil.example", "http://evil@localhost", "file://localhost", "chrome-extension://localhost",
        })
        {
            Assert.True(await SendFrom(served, "GET", "/document", origin) == HttpStatusCode.Forbidden, origin);
        }
    }
}
