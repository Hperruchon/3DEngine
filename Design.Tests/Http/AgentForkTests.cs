using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Proposing;
using Design.Geometry.Manifold;
using Design.Tests.Assembly;
using Design.Tests.Geometry; // NativeManifoldFact
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Design.Tests.Http;

// ADR-0220 (phase P27, TASK-0529): the fork of an agent. The agent sends normal commands and queries to its fork, the Document of
// the person does not change, a review gives one proposal, and the accept is one step of undo. A commit of the person makes the
// fork apply its commands again, and a command that no longer applies gives failedIndex.
public sealed class AgentForkTests
{

    private static Func<IGeometryBackend> Managed => () => new InProcessMeshBackend();

    private static Func<IGeometryBackend> Native => () => new ManifoldGeometryBackend();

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

        public static async Task<Served> Start(Func<IGeometryBackend>? forks, Func<IGeometryBackend>? backend = null, IAssetSource? assets = null)
        {
            var host = new DesignHost((backend ?? Managed)(), assets: assets, forks: forks);
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton(new DocumentFolder(Path.Combine(Path.GetTempPath(), "3de-fork-" + Guid.NewGuid().ToString("N"))));
            builder.AddDesignSurface(host);
            var app = builder.Build();
            app.MapDesignSurface();
            await app.StartAsync();
            return new Served(host, app, new HttpClient { BaseAddress = new Uri(app.Urls.First()), Timeout = TimeSpan.FromMinutes(5) });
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

    private static string Translate(Guid bodyId, double dx)
        => $"{{\"name\":\"Translate\",\"schemaVersion\":1,\"parameters\":{{\"bodyId\":\"{bodyId}\",\"dx\":{dx},\"dy\":0,\"dz\":0}}}}";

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
        var result = await Ok(served, HttpMethod.Post, "/fork/commands", envelope);
        Assert.True(result.GetProperty("status").GetString() == "Applied", $"The fork gave {result}.");
        return result.GetProperty("outputs").TryGetProperty("bodyId", out var body) ? body.GetGuid() : Guid.Empty;
    }

    private static Task<long> Version(DesignHost host) => host.Session.Read((document, _) => document.Version);

    private static Task<int> Count(DesignHost host) => host.Session.Read((document, _) => document.Bodies.Count);

    // Finding E269 of the codebase review of 2026-12-18 (b) (TASK-0596): a listener of the host that is slow holds the serial
    // section of the person after the fork queued its replay. Each commit of the person then moves the base of the fork. Until
    // TASK-0596 the replay carried the token of the section, the session refused its read, and the base stayed at the first one.
    [Fact]
    public async Task A_Slow_Listener_Of_The_Host_Does_Not_Keep_The_Fork_On_An_Old_Base()
    {
        await using var served = await Served.Start(Managed);
        await Ok(served, HttpMethod.Post, "/fork", "{}");
        await Applied(served, Box(Guid.NewGuid()));
        using var slow = served.Host.Subscribe(_ => Thread.Sleep(20));

        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(CommandStatus.Applied, (await served.Host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 })).Status);
            await Task.Delay(30);
        }

        var state = await Ok(served, HttpMethod.Get, "/fork");
        Assert.Equal(await Version(served.Host), state.GetProperty("baseVersion").GetInt64());
        Assert.Equal(1, state.GetProperty("commands").GetArrayLength());
    }

    // Items 4 and 5: the commands and the queries of the agent go to its fork, and the Document of the person does not change. The
    // review gives one proposal; while it waits the fork takes queries and no command. A reject gives the commands back.
    [Fact]
    public async Task A_Review_Freezes_The_Fork_And_A_Reject_Gives_It_Back()
    {
        await using var served = await Served.Start(Managed);
        var version = await Version(served.Host);
        await Ok(served, HttpMethod.Post, "/fork", "{}");
        var box = await Applied(served, Box(Guid.NewGuid()));
        await Applied(served, Rename(box, "Agent box"));
        var bodies = await Ok(served, HttpMethod.Post, "/fork/queries", Bodies);
        Assert.Equal(1, bodies.GetProperty("result").GetProperty("bodies").GetArrayLength());
        Assert.Equal(version, await Version(served.Host));
        Assert.Equal(0, await Count(served.Host));

        var proposal = await Ok(served, HttpMethod.Post, "/fork/review", "{\"summary\":\"One box\"}");
        var id = proposal.GetProperty("id").GetGuid();
        Assert.Equal(2, proposal.GetProperty("commands").GetArrayLength());
        Assert.Null(served.Host.Fork!.Count());
        var (frozen, error) = await Send(served, HttpMethod.Post, "/fork/commands", Rename(box, "Later"));
        Assert.Equal(HttpStatusCode.Conflict, frozen);
        Assert.Equal(DiagnosticCodes.ApiForkInReview, Code(error));
        Assert.Equal(DiagnosticCodes.ApiForkInReview, Code((await Send(served, HttpMethod.Post, "/fork/review", "{\"summary\":\"Again\"}")).Body));
        Assert.Equal(1, (await Ok(served, HttpMethod.Post, "/fork/queries", Bodies)).GetProperty("result").GetProperty("bodies").GetArrayLength());
        var state = await Ok(served, HttpMethod.Get, "/fork");
        Assert.Equal(AgentFork.Review, state.GetProperty("state").GetString());
        Assert.Equal(id, state.GetProperty("proposalId").GetGuid());

        Assert.Equal(ProposalStates.Rejected, served.Host.Proposals.Reject(id)!.State);
        state = await Ok(served, HttpMethod.Get, "/fork");
        Assert.Equal(AgentFork.Working, state.GetProperty("state").GetString());
        Assert.Equal(2, state.GetProperty("commands").GetArrayLength());
        Assert.Equal(2, served.Host.Fork.Count());
        await Applied(served, Rename(box, "Second try"));
        Assert.Equal(version, await Version(served.Host));
    }

    // ADR-0220 item 6 (finding T211 of the codebase review of 2026-12-18 (b), TASK-0598): the fork sends no event to a client. A
    // listener of the host counts each event: the commands and the queries of the agent, and the replay of the fork at a commit of
    // the person, add none; the commit of the person adds its own event only, and the accept adds the events of the commands.
    [Fact]
    public async Task The_Fork_Sends_No_Event_To_A_Client_Until_The_Accept()
    {
        await using var served = await Served.Start(Managed);
        var events = new System.Collections.Concurrent.ConcurrentQueue<EventRecord>();
        using var listener = served.Host.Subscribe(events.Enqueue);
        await Ok(served, HttpMethod.Post, "/fork", "{}");
        var box = await Applied(served, Box(Guid.NewGuid()));
        await Applied(served, Rename(box, "Agent box"));
        await Ok(served, HttpMethod.Post, "/fork/queries", Bodies);
        Assert.Empty(events);

        var replays = served.Host.Fork!.Replays;
        Assert.Equal(CommandStatus.Applied, (await served.Host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 })).Status);
        var state = await Ok(served, HttpMethod.Get, "/fork");
        Assert.Equal(await Version(served.Host), state.GetProperty("baseVersion").GetInt64());
        Assert.True(served.Host.Fork.Replays > replays);
        var person = events.Count;
        Assert.True(person > 0, "The commit of the person sent no event.");

        var proposal = await Ok(served, HttpMethod.Post, "/fork/review", "{\"summary\":\"One box\"}");
        Assert.Equal(person, events.Count);
        var id = proposal.GetProperty("id").GetGuid();
        var preview = await served.Host.Proposals.Preview(id) ?? throw new InvalidOperationException("No preview.");
        Assert.Equal(person, events.Count);
        Assert.Equal(ProposalStates.Accepted, (await served.Host.Proposals.Accept(id, preview.DocumentVersion))!.State);
        Assert.True(events.Count > person, "The accept sent no event.");
    }

    // ADR-0220 item 2 (finding E270 of the codebase review of 2026-12-18 (b), TASK-0599): a replay opens its new fork before it closes
    // the old one, so the fork holds two backends while a replay runs and one after it. A factory counts the backends that live.
    [Fact]
    public async Task A_Replay_Holds_Two_Backends_Of_The_Fork_And_Then_One()
    {
        var live = 0;
        var most = 0;
        IGeometryBackend Counted()
        {
            var now = Interlocked.Increment(ref live);
            InterlockedMax(ref most, now);
            return new CountedBackend(new InProcessMeshBackend(), () => Interlocked.Decrement(ref live));
        }

        await using var served = await Served.Start(Counted);
        await Ok(served, HttpMethod.Post, "/fork", "{}");
        await Applied(served, Box(Guid.NewGuid()));
        Assert.Equal((1, 1), (Volatile.Read(ref live), Volatile.Read(ref most)));

        var replays = served.Host.Fork!.Replays;
        Assert.Equal(CommandStatus.Applied, (await served.Host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 })).Status);
        await Ok(served, HttpMethod.Get, "/fork");
        Assert.True(served.Host.Fork.Replays > replays);
        Assert.Equal((1, 2), (Volatile.Read(ref live), Volatile.Read(ref most)));
    }

    // A backend that gives each capability of its inner backend and calls a function when the fork frees it.
    private sealed class CountedBackend(IGeometryBackend inner, Action freed) : IGeometryBackend, IDisposable
    {
        // A release goes to the backend inside.
        public void Release(BodyHandle handle) => inner.Release(handle);

        private int _freed;

        public BackendCapabilities Capabilities => inner.Capabilities;

        public BackendIdentity Identity => inner.Identity;

        public T? TryGet<T>() where T : class => inner.TryGet<T>();

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _freed, 1) == 0)
                freed();
        }
    }

    private static void InterlockedMax(ref int target, int value)
    {
        var current = Volatile.Read(ref target);
        while (value > current)
        {
            var seen = Interlocked.CompareExchange(ref target, value, current);
            if (seen == current)
                return;
            current = seen;
        }
    }

    private static Task<(CommandResult? Result, string? Refusal)> Give(DesignHost host, Command command)
        => host.Fork!.Apply(new ProposedCommand(command.Name, command.SchemaVersion, new Dictionary<string, JsonElement>(), command.CommandId, null), command, default);

    // Items 3 and 5: the accept takes the commands of the agent out of the fork, and the fork works again on the new Document. One
    // Undo of the person takes the whole change back.
    [Fact]
    public async Task An_Accept_Empties_The_Fork_And_Moves_Its_Base()
    {
        using var host = new DesignHost(Managed(), forks: Managed);
        await host.Fork!.Open(default);
        for (var size = 1; size <= 2; size++)
            Assert.Equal(CommandStatus.Applied, (await Give(host, new CreateBoxCommand { SizeX = size, SizeY = 1, SizeZ = 1 })).Result!.Status);
        var version = await Version(host);

        var (proposal, _) = await host.Fork.AskReview("Two boxes", [], default);
        var preview = await host.Proposals.Preview(proposal!.Id);
        Assert.Equal(ProposalStates.Accepted, (await host.Proposals.Accept(proposal.Id, preview!.DocumentVersion))!.State);

        var state = await host.Fork.State(default);
        Assert.Equal((AgentFork.Working, version + 2, version + 2), (state!.State, state.BaseVersion, state.Version));
        Assert.Empty(state.Commands);
        Assert.Empty(state.Dropped);
        Assert.Null(state.FailedIndex);

        await host.Session.Apply(new UndoCommand());
        Assert.Equal(0, await Count(host));
    }

    // Item 4: the fork takes 256 commands and refuses the next one with 409. The review takes them all, although a proposal of the
    // route /proposals has at most 16. The commands make no geometry, and only the last one goes through the route, so the test is
    // quick.
    [Fact]
    public async Task The_Fork_Refuses_The_Command_After_The_Limit()
    {
        await using var served = await Served.Start(Managed);
        await Ok(served, HttpMethod.Post, "/fork", "{}");
        for (var i = 0; i < 256; i++)
            Assert.Null((await Give(served.Host, new NoOpCommand { Echo = "" })).Refusal);

        var (status, body) = await Send(served, HttpMethod.Post, "/fork/commands", Box(Guid.NewGuid()));
        Assert.Equal((HttpStatusCode.Conflict, DiagnosticCodes.ApiForkFull), (status, Code(body)));
        Assert.Equal(256, served.Host.Fork!.Count());

        var (proposal, _) = await served.Host.Fork.AskReview("All the commands", [], default);
        Assert.Equal(256, proposal?.Commands.Count);
    }

    // Item 3: a commit of the person that consumes a body of a command of the agent cuts the list there: failedIndex and
    // failedCode name the command, and dropped holds it with each later command. The commands before it stay.
    [NativeManifoldFact]
    public async Task A_Command_That_No_Longer_Applies_Gives_FailedIndex()
    {
        await using var served = await Served.Start(Native, Native);
        var first = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var second = BookcaseCase.Output(await BookcaseCase.Applied(served.Host.Session, new CreateBoxCommand { SizeX = 5, SizeY = 5, SizeZ = 5 }));
        await Ok(served, HttpMethod.Post, "/fork", "{}");
        var own = await Applied(served, Box(Guid.NewGuid()));
        await Applied(served, Translate(second, 30));
        await Applied(served, Rename(own, "Agent box"));

        await BookcaseCase.Applied(served.Host.Session, new SubtractCommand { MinuendBodyId = first, SubtrahendBodyId = second });
        var state = await Ok(served, HttpMethod.Get, "/fork");
        Assert.Equal(1, state.GetProperty("failedIndex").GetInt32());
        Assert.False(string.IsNullOrEmpty(state.GetProperty("failedCode").GetString()));
        Assert.Equal(1, state.GetProperty("commands").GetArrayLength());
        Assert.Equal(new[] { "Translate", "RenameBody" }, state.GetProperty("dropped").EnumerateArray().Select(command => command.GetProperty("name").GetString()).ToArray());
        Assert.Equal(1, served.Host.Fork!.Count());

        // The next command of the agent clears the cut.
        await Applied(served, Rename(own, "Agent box"));
        state = await Ok(served, HttpMethod.Get, "/fork");
        Assert.Equal(JsonValueKind.Null, state.GetProperty("failedIndex").ValueKind);
        Assert.Equal(0, state.GetProperty("dropped").GetArrayLength());
    }
}
