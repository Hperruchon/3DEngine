using System.Net;
using System.Text;
using System.Text.Json;
using Engine.Api.Http;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Proposing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Engine.Tests.Http;

// ADR-0223 (phase P17b, TASK-0533): the route of an agent to its fork. On a host with the write policy of the desktop
// (EngineHost.CommandsToFork), POST /commands applies each command of an agent to its fork and never to the Document of the
// person, POST /queries reads the fork while one is open, and POST /document/open and POST /document/save give
// E-API-PERSON-ONLY. Only the accept of the person changes the Document. A host with no policy keeps its direct commands.
public sealed class AgentRouteTests
{
    private static Func<IGeometryBackend> Managed => () => new InProcessMeshBackend();

    private sealed class Served : IAsyncDisposable
    {
        private readonly WebApplication _app;

        private Served(EngineHost host, WebApplication app, HttpClient http)
        {
            Host = host;
            _app = app;
            Http = http;
        }

        public EngineHost Host { get; }

        public HttpClient Http { get; }

        public List<EventRecord> Events { get; } = [];

        public static async Task<Served> Start(bool toFork)
        {
            var host = new EngineHost(Managed(), forks: Managed) { CommandsToFork = toFork };
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton(new DocumentFolder(Path.Combine(Path.GetTempPath(), "3de-route-" + Guid.NewGuid().ToString("N"))));
            builder.AddEngineSurface(host);
            var app = builder.Build();
            app.MapEngineSurface();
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

    private static Task<long> Version(EngineHost host) => host.Session.Read((document, _) => document.Version);

    private static Task<int> Count(EngineHost host) => host.Session.Read((document, _) => document.Bodies.Count);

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

    // Item 1: a host with no policy, as engine-api-http, keeps its direct commands, and a host with no fork cannot set the policy.
    [Fact]
    public async Task A_Host_With_No_Policy_Keeps_Its_Direct_Commands()
    {
        await using var served = await Served.Start(toFork: false);
        await Applied(served, Box(Guid.NewGuid()));
        Assert.Equal(1, await Count(served.Host));
        Assert.Equal(DiagnosticCodes.ApiForkNotFound, Code((await Send(served, HttpMethod.Get, "/fork")).Body));

        Assert.Throws<InvalidOperationException>(() => new EngineHost(Managed()) { CommandsToFork = true });
    }
}
