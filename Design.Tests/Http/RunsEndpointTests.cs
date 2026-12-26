using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Design.Api.Http;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Mechanics;
using Design.Tests.Analysis;
using Design.Tests.Mechanics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Design.Tests.Http;

// ADR-0605 item 8 (row B2.2, TASK-1206): POST, GET and DELETE /runs.
public sealed class RunsEndpointTests : IAsyncLifetime
{
    private const string Question = "{\"query\":\"TestLength\",\"schemaVersion\":1,\"parameters\":{}}";

    private readonly string _folder = Directory.CreateTempSubdirectory("runs-").FullName;
    private readonly LengthCalculation _calculation = new();
    private DesignHost _host = null!;
    private WebApplication _app = null!;
    private HttpClient _http = null!;

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _app.DisposeAsync();
        _host.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private async Task Serve(bool toFork = false, bool isEmpty = false)
    {
        _host = new DesignHost(new InProcessMeshBackend(), new DocumentFileOptions(Path.Combine(_folder, "box.3de")), forks: () => new InProcessMeshBackend()) { CommandsToFork = toFork };
        _host.QueryRegistry.Register(_calculation);
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(new DocumentFolder(_folder));
        builder.AddDesignSurface(_host);
        _app = builder.Build();
        _app.MapDesignSurface();
        await _app.StartAsync();
        _http = _app.GetTestClient();
        if (!isEmpty)
            Assert.Equal(CommandStatus.Applied, (await _host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 })).Status);
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, string? json = null)
    {
        using var request = new HttpRequestMessage(method, route);
        if (json is not null)
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await _http.SendAsync(request);
        return (response.StatusCode, JsonElement.Parse(await response.Content.ReadAsStringAsync()));
    }

    private async Task<JsonElement> Until(string id, string state)
    {
        for (var i = 0; ; i++)
        {
            var (_, run) = await Send(HttpMethod.Get, $"/runs/{id}");
            if (run.GetProperty("state").GetString() == state)
                return run;
            Assert.True(i < 3000, $"The run stays {run}.");
            await Task.Delay(5);
        }
    }

    private static string Code(JsonElement body) => body.GetProperty("error").GetProperty("code").GetString()!;

    [Fact]
    public async Task A_Run_Gives_Its_Result_In_The_Form_Of_The_File()
    {
        await Serve();
        var (status, run) = await Send(HttpMethod.Post, "/runs", Question);
        Assert.Equal(HttpStatusCode.Created, status);
        Assert.Equal(("TestLength", 1), (run.GetProperty("query").GetString(), run.GetProperty("asOfDocumentVersion").GetInt64()));

        var done = await Until(run.GetProperty("id").GetString()!, "done");

        Assert.Equal((true, false, 100.0), (done.GetProperty("saved").GetBoolean(), done.GetProperty("stale").GetBoolean(), done.GetProperty("percent").GetDouble()));
        Assert.Equal(File.ReadAllText(Path.Combine(_folder, "box.3de-results", "test-length.json")), done.GetProperty("result").GetRawText());
        Assert.Equal("good", done.GetProperty("result").GetProperty("verdict").GetString());
    }

    [Fact]
    public async Task A_Delete_Stops_A_Run_And_A_Partial_Answer_Proves_Nothing()
    {
        using var told = new ManualResetEventSlim();
        _calculation.During = (progress, stop) =>
        {
            progress(25, LengthCalculation.Answer([1]));
            told.Set();
            stop.WaitHandle.WaitOne();
            stop.ThrowIfCancellationRequested();
        };
        await Serve();
        var id = (await Send(HttpMethod.Post, "/runs", Question)).Body.GetProperty("id").GetString()!;
        told.Wait();

        var running = await Until(id, "running");
        Assert.Equal((25.0, "not-verified"), (running.GetProperty("percent").GetDouble(), running.GetProperty("partial").GetProperty("verdict").GetString()));
        Assert.Equal(JsonValueKind.Null, running.GetProperty("stale").ValueKind);

        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Delete, $"/runs/{id}")).Status);
        Assert.Equal(JsonValueKind.Null, (await Until(id, "stopped")).GetProperty("result").ValueKind);
        Assert.False(Directory.Exists(Path.Combine(_folder, "box.3de-results")));
    }

    [Theory]
    [InlineData("{\"query\":\"GetBodies\",\"schemaVersion\":1}", 400, "E-RUN-QUERY")]
    [InlineData("{\"query\":\"Absent\",\"schemaVersion\":1}", 400, "E-QRY-UNKNOWN")]
    [InlineData("{\"query\":\"TestLength\"}", 400, "E-API-BAD-REQUEST")]
    [InlineData("{\"schemaVersion\":1}", 400, "E-API-BAD-REQUEST")]
    [InlineData("{\"query\":\"TestLength\",\"schemaVersion\":1,\"other\":1}", 400, "E-API-BAD-REQUEST")]
    [InlineData("{\"query\":\"TestLength\",\"schemaVersion\":1,\"parameters\":{\"other\":1}}", 400, "E-API-BAD-REQUEST")]
    [InlineData("{", 400, "E-API-BAD-REQUEST")]
    public async Task A_Wrong_Start_Gives_Its_Code(string body, int status, string code)
    {
        await Serve();
        var (given, answer) = await Send(HttpMethod.Post, "/runs", body);
        Assert.Equal((status, code), ((int)given, Code(answer)));
    }

    [Fact]
    public async Task An_Identifier_That_No_Run_Has_Is_Not_Found()
    {
        await Serve();
        foreach (var method in new[] { HttpMethod.Get, HttpMethod.Delete })
        {
            foreach (var id in new[] { "x", Guid.NewGuid().ToString() })
            {
                var (status, body) = await Send(method, $"/runs/{id}");
                Assert.Equal((HttpStatusCode.NotFound, "E-RUN-NOT-FOUND"), (status, Code(body)));
            }
        }
    }

    // On the desktop a run reads the fork of the agent while one is open, and the design of the person when none is open.
    [Fact]
    public async Task A_Run_Of_An_Agent_Reads_Its_Fork()
    {
        await Serve(toFork: true);
        await Until((await Send(HttpMethod.Post, "/runs", Question)).Body.GetProperty("id").GetString()!, "done");
        Assert.Equal(HttpStatusCode.Created, (await Send(HttpMethod.Post, "/fork")).Status);

        // The registry of the fork does not have the test calculation, so its refusal shows that the run asked the fork.
        var (status, body) = await Send(HttpMethod.Post, "/runs", Question);
        Assert.Equal((HttpStatusCode.BadRequest, "E-RUN-QUERY"), (status, Code(body)));

        // With the calculation in the fork, no file keeps its result, and the result of the person stays.
        var kept = Path.Combine(_folder, "box.3de-results", "test-length.json");
        File.WriteAllText(kept, "the result of the person");
        var fork = (DocumentSession)typeof(AgentFork).GetField("_session", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_host.Fork)!;
        fork.QueryRegistry.Register(_calculation);
        var done = await Until((await Send(HttpMethod.Post, "/runs", Question)).Body.GetProperty("id").GetString()!, "done");
        Assert.Equal(JsonValueKind.Null, done.GetProperty("saved").ValueKind);
        Assert.Equal("the result of the person", File.ReadAllText(kept));
    }

    // ADR-0815 (row S3.6, TASK-1640): what an agent does with a motor that is too weak. It reads the word of the run, changes the sheet of the motor and asks again.
    [Fact]
    public async Task An_Agent_Finds_A_Weak_Motor()
    {
        await Serve(isEmpty: true);
        var carriage = await CheckMotionTests.Build("0.02", given: new MachineReaderTests.Project(_host.Session, _host.Backend));
        var question = $"{{\"query\":\"CheckMotion\",\"schemaVersion\":1,\"parameters\":{{\"motionId\":\"{carriage.Motion}\"}}}}";
        async Task<JsonElement> Ask()
        {
            var (status, run) = await Send(HttpMethod.Post, "/runs", question);
            Assert.True(status == HttpStatusCode.Created, run.ToString());
            return await Until(run.GetProperty("id").GetString()!, "done");
        }

        static JsonElement MotorOf(JsonElement run) => run.GetProperty("result").GetProperty("lines").EnumerateArray().Single(line => line.GetProperty("name").GetString()!.StartsWith("motor", StringComparison.Ordinal));

        var weak = await Ask();
        Assert.Equal(("refused", "refused"), (weak.GetProperty("verdict").GetString(), MotorOf(weak).GetProperty("verdict").GetString()));

        await carriage.Project.Do(new SetMotorCommand { MotorId = carriage.Motor, JointId = carriage.Slider, SheetId = await carriage.Project.Sheet("component", CheckMotionTests.Motor("0.4", "750", "1/min", "0.2")) });
        var old = (await Send(HttpMethod.Get, $"/runs/{weak.GetProperty("id").GetString()}")).Body;
        Assert.Equal((true, "not-verified"), (old.GetProperty("stale").GetBoolean(), old.GetProperty("verdict").GetString()));

        var strong = await Ask();
        Assert.Equal(("good", true), (strong.GetProperty("verdict").GetString(), strong.GetProperty("saved").GetBoolean()));
        Assert.False(strong.TryGetProperty("changes", out _));

        // ADR-0408 item 4 (row S4.3, TASK-0823): what the other motor changed.
        var (same, compared) = await Send(HttpMethod.Get, $"/runs/{strong.GetProperty("id").GetString()}?against={weak.GetProperty("id").GetString()}");
        Assert.Equal((HttpStatusCode.OK, "good"), (same, compared.GetProperty("verdict").GetString()));
        var changes = compared.GetProperty("changes");
        Assert.Equal(("refused", "good"), (changes.GetProperty("verdictBefore").GetString(), changes.GetProperty("verdictAfter").GetString()));
        var motor = changes.GetProperty("lines").EnumerateArray().Single(line => line.GetProperty("name").GetString() == "motor " + carriage.Motor);
        Assert.Equal((MotionCheck.DoesNotFollow, "good"), (motor.GetProperty("before").GetProperty("reason").GetString(), motor.GetProperty("after").GetProperty("verdict").GetString()));
        var over = motor.GetProperty("numbers").EnumerateArray().Single(number => number.GetProperty("name").GetString()!.StartsWith("first instant", StringComparison.Ordinal));
        Assert.Equal((JsonValueKind.Number, JsonValueKind.Null, JsonValueKind.Null), (over.GetProperty("before").ValueKind, over.GetProperty("after").ValueKind, over.GetProperty("change").ValueKind));
    }

    // ADR-0408 item 4: a comparison needs two results of one query.
    [Fact]
    public async Task Two_Runs_That_Cannot_Be_Compared_Say_Why()
    {
        using var wait = new ManualResetEventSlim();
        await Serve();
        async Task<string> Ask(string question) => (await Send(HttpMethod.Post, "/runs", question)).Body.GetProperty("id").GetString()!;
        var first = await Ask(Question);
        await Until(first, "done");
        async Task Refused(string id, string against, HttpStatusCode status, string code)
        {
            var (given, body) = await Send(HttpMethod.Get, $"/runs/{id}?against={against}");
            Assert.Equal((status, code), (given, Code(body)));
        }

        await Refused(first, "x", HttpStatusCode.NotFound, "E-RUN-NOT-FOUND");
        _calculation.During = (_, stop) => wait.Wait(stop);
        var second = await Ask(Question);
        await Refused(first, second, HttpStatusCode.Conflict, "E-API-RUN-COMPARE");
        await Refused(second, first, HttpStatusCode.Conflict, "E-API-RUN-COMPARE");
        wait.Set();
        await Until(second, "done");
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Get, $"/runs/{second}?against={first}")).Status);

        var body = await _host.Session.Read((view, _) => view.Bodies.First().Handle.Id);
        var motion = await new MachineReaderTests.Project(_host.Session, _host.Backend).Motion([body]);
        var other = await Ask($"{{\"query\":\"CheckMotion\",\"schemaVersion\":1,\"parameters\":{{\"motionId\":\"{motion}\"}}}}");
        await Until(other, "done");
        await Refused(other, first, HttpStatusCode.Conflict, "E-API-RUN-COMPARE");
    }
}
