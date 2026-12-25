using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Design.Api.Http;
using Design.Api.Http.WebSockets;
using Design.Contracts;
using Design.Core;
using Design.Core.Proposing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Design.Tests.Http;

// ADR-0242 (phase P23, TASK-0555): the context of the person and the targets of a proposal. The host keeps the last context
// only, gives it at GET /context, takes it at PUT /context and from its window, and puts a copy on the event stream; nothing
// enters the log. A proposal names targets, which the post checks against the Document, and a proposal with targets and no
// command is a question whose accept applies nothing. ADR-0242 names this file in its enforced-by field.
public sealed class PersonContextTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _baseFactory;

    public PersonContextTests(WebApplicationFactory<Program> factory) => _baseFactory = factory;

    private WebApplicationFactory<Program> Fresh(int capacity = Subscriber.DefaultChannelCapacity)
        => _baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton(SubscriberOptions.Default with { ChannelCapacity = capacity }))));

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpClient http, HttpMethod method, string route, string? json = null)
    {
        using var request = new HttpRequestMessage(method, route);
        if (json is not null)
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    private static string Context(string tool, Guid? body = null)
        => $"{{\"selection\":{(body is { } id ? $"{{\"bodyId\":\"{id}\",\"face\":null,\"edge\":null}}" : "null")},\"focus\":null,\"hidden\":[],\"view\":{{\"x\":0,\"y\":0,\"z\":-1}},\"tool\":\"{tool}\",\"proposal\":null}}";

    private static string Code(JsonElement body) => body.GetProperty("error").GetProperty("code").GetString()!;

    private static async Task<Guid> Box(HttpClient http)
    {
        var (status, body) = await Send(http, HttpMethod.Post, "/commands", "{\"name\":\"CreateBox\",\"schemaVersion\":1,\"parameters\":{\"sizeX\":10,\"sizeY\":10,\"sizeZ\":10}}");
        Assert.True(status == HttpStatusCode.OK && body.GetProperty("status").GetString() == "Applied", $"The box gave {status}: {body}");
        return body.GetProperty("outputs").GetProperty("bodyId").GetGuid();
    }

    private static async Task<long> Version(HttpClient http) => (await Send(http, HttpMethod.Get, "/document")).Body.GetProperty("version").GetInt64();

    // Item 1: GET /context gives null before the first message and then the last message only; PUT /context replaces it. Nothing
    // enters the log.
    [Fact]
    public async Task The_Host_Keeps_The_Last_Context_Only_And_The_Log_Does_Not_Change()
    {
        using var factory = Fresh();
        var http = factory.CreateClient();
        var host = factory.Services.GetRequiredService<DesignHost>();

        var (none, empty) = await Send(http, HttpMethod.Get, "/context");
        Assert.Equal(HttpStatusCode.OK, none);
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("context").ValueKind);

        var body = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.OK, (await Send(http, HttpMethod.Put, "/context", Context("Move", body))).Status);
        var (status, put) = await Send(http, HttpMethod.Put, "/context", Context("Turn"));
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("Turn", put.GetProperty("context").GetProperty("tool").GetString());

        var (_, last) = await Send(http, HttpMethod.Get, "/context");
        Assert.Equal("Turn", last.GetProperty("context").GetProperty("tool").GetString());
        Assert.Equal(JsonValueKind.Null, last.GetProperty("context").GetProperty("selection").ValueKind);

        // The window of the host sends through the same call.
        Assert.Null(host.SetContext(new ContextMessage(new SelectionPath(body, null, null), null, [], new ContextVector(1, 0, 0), "Snap", null)));
        Assert.Equal(body, host.Context?.Selection?.BodyId);
        Assert.Equal(0, await Version(http));
        Assert.Empty(await host.Session.Read((document, _) => document.Log.ToList()));
    }

    // Item 1: the host checks the form of a message, and a refused message keeps the last one.
    [Theory]
    [InlineData("{\"selection\":null,\"focus\":null,\"hidden\":[],\"view\":null,\"tool\":null,\"proposal\":null,\"author\":\"agent\"}")]
    [InlineData("{\"selection\":{\"bodyId\":\"00000000-0000-0000-0000-000000000001\",\"face\":{\"featureId\":\"00000000-0000-0000-0000-000000000001\",\"element\":\"+x\",\"itemId\":null,\"side\":1},\"edge\":null},\"focus\":null,\"hidden\":[],\"view\":null,\"tool\":null,\"proposal\":null}")]
    [InlineData("{\"selection\":{\"bodyId\":\"00000000-0000-0000-0000-000000000000\",\"face\":null,\"edge\":null},\"focus\":null,\"hidden\":[],\"view\":null,\"tool\":null,\"proposal\":null}")]
    [InlineData("{\"selection\":null,\"focus\":null,\"hidden\":[],\"view\":{\"x\":0,\"y\":0,\"z\":2},\"tool\":null,\"proposal\":null}")]
    [InlineData("{\"selection\":null,\"focus\":null,\"hidden\":[],\"view\":null,\"tool\":\"Two\\nlines\",\"proposal\":null}")]
    [InlineData("{\"selection\":null,\"focus\":null,\"hidden\":[\"00000000-0000-0000-0000-000000000000\"],\"view\":null,\"tool\":null,\"proposal\":null}")]
    [InlineData("{\"selection\":{\"bodyId\":\"00000000-0000-0000-0000-000000000001\",\"face\":null,\"edge\":{\"first\":{\"featureId\":\"00000000-0000-0000-0000-000000000001\",\"element\":\"+x\",\"itemId\":null},\"second\":{\"featureId\":\"00000000-0000-0000-0000-000000000001\",\"element\":\"+x\",\"itemId\":null}}},\"focus\":null,\"hidden\":[],\"view\":null,\"tool\":null,\"proposal\":null}")]
    [InlineData("{\"selection\":null,")]
    public async Task A_Context_With_A_Bad_Form_Gives_400_And_Keeps_The_Last(string json)
    {
        using var factory = Fresh();
        var http = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await Send(http, HttpMethod.Put, "/context", Context("Kept"))).Status);

        var (status, body) = await Send(http, HttpMethod.Put, "/context", json);
        Assert.True(status == HttpStatusCode.BadRequest, $"The body {json} gave {status}.");
        Assert.Equal(DiagnosticCodes.ApiBadRequest, Code(body));
        Assert.Equal("Kept", (await Send(http, HttpMethod.Get, "/context")).Body.GetProperty("context").GetProperty("tool").GetString());
    }

    // Item 1: the limits of the list of the hidden bodies and of the name of a tool.
    [Fact]
    public void The_Hidden_Bodies_And_The_Tool_Have_Limits()
    {
        var many = Enumerable.Range(0, PersonContext.MostHidden).Select(_ => Guid.NewGuid()).ToList();
        Assert.Null(PersonContext.Refusal(new ContextMessage(null, null, many, null, new string('t', PersonContext.MostTool), null)));
        Assert.NotNull(PersonContext.Refusal(new ContextMessage(null, null, [.. many, Guid.NewGuid()], null, null, null)));
        Assert.NotNull(PersonContext.Refusal(new ContextMessage(null, null, null, null, new string('t', PersonContext.MostTool + 1), null)));
        Assert.NotNull(PersonContext.Refusal(new ContextMessage(null, null, null, null, string.Empty, null)));
    }

    // Item 2: a new subscriber gets the last context after its reset or resume, and no older one; then each new context comes
    // live, with no sequence number.
    [Fact]
    public async Task A_Subscriber_Gets_The_Last_Context_And_Each_New_One()
    {
        using var factory = Fresh();
        var http = factory.CreateClient();
        var host = factory.Services.GetRequiredService<DesignHost>();
        await Box(http);
        await Send(http, HttpMethod.Put, "/context", Context("Old"));
        await Send(http, HttpMethod.Put, "/context", Context("Last"));

        using var reset = await WebSocketTestClient.ConnectAsync(factory);
        await WebSocketTestClient.SendJsonAsync(reset, new { documentId = (Guid?)null, lastSeenSeq = (long?)null });
        Assert.Equal("subscription.reset", (await WebSocketTestClient.ReceiveJsonAsync(reset)).GetProperty("kind").GetString());
        var primed = await WebSocketTestClient.ReceiveJsonAsync(reset);
        Assert.Equal("context", primed.GetProperty("kind").GetString());
        Assert.Equal("Last", primed.GetProperty("context").GetProperty("tool").GetString());
        Assert.False(primed.TryGetProperty("seq", out _));

        using var resume = await WebSocketTestClient.ConnectAsync(factory);
        await WebSocketTestClient.SendJsonAsync(resume, new { documentId = host.Document.DocumentId, lastSeenSeq = 0L });
        Assert.Equal("subscription.resume", (await WebSocketTestClient.ReceiveJsonAsync(resume)).GetProperty("kind").GetString());
        while ((await WebSocketTestClient.ReceiveJsonAsync(resume)) is var frame && frame.GetProperty("kind").GetString() != "context")
            Assert.True(frame.TryGetProperty("seq", out _), $"The frame {frame} before the context is not an event of the replay.");

        await Send(http, HttpMethod.Put, "/context", Context("New"));
        foreach (var socket in new[] { reset, resume })
        {
            var live = await WebSocketTestClient.ReceiveJsonAsync(socket);
            Assert.Equal("context", live.GetProperty("kind").GetString());
            Assert.Equal("New", live.GetProperty("context").GetProperty("tool").GetString());
        }
    }

    // Item 2: a resume keeps a slot of the queue for the context. A replay that fills the queue with the context gives a reset,
    // so the subscriber still gets the context.
    [Fact]
    public async Task A_Resume_With_No_Room_For_The_Context_Gives_A_Reset()
    {
        using var factory = Fresh(capacity: 2);
        var http = factory.CreateClient();
        var host = factory.Services.GetRequiredService<DesignHost>();
        await Send(http, HttpMethod.Post, "/commands", "{\"name\":\"NoOp\",\"schemaVersion\":1,\"parameters\":{\"echo\":\"x\"}}");
        await Send(http, HttpMethod.Put, "/context", Context("Kept"));

        using var socket = await WebSocketTestClient.ConnectAsync(factory);
        await WebSocketTestClient.SendJsonAsync(socket, new { documentId = host.Document.DocumentId, lastSeenSeq = 0L });
        Assert.Equal("subscription.reset", (await WebSocketTestClient.ReceiveJsonAsync(socket)).GetProperty("kind").GetString());
        Assert.Equal("context", (await WebSocketTestClient.ReceiveJsonAsync(socket)).GetProperty("kind").GetString());
    }

    private static async Task<(Guid Body, JsonElement Face, JsonElement Edge)> Faces(HttpClient http)
    {
        var body = await Box(http);
        var (_, faces) = await Send(http, HttpMethod.Post, "/queries", $"{{\"name\":\"GetFaces\",\"schemaVersion\":1,\"parameters\":{{\"bodyId\":\"{body}\"}}}}");
        var result = faces.GetProperty("result");
        return (body, result.GetProperty("faces")[0].GetProperty("reference"), result.GetProperty("edges")[0]);
    }

    private static string Question(string summary, params string[] targets)
        => $"{{\"summary\":\"{summary}\",\"commands\":[],\"targets\":[{string.Join(",", targets)}]}}";

    // Item 3: a target names a live body, and a face and an edge that GetFaces of the body gives now; the post echoes them. A
    // target that the Document does not have, or with a bad form, gives HTTP 400 with its index.
    [Fact]
    public async Task The_Post_Checks_Each_Target_Against_The_Document()
    {
        using var factory = Fresh();
        var http = factory.CreateClient();
        var (body, face, edge) = await Faces(http);
        var other = Guid.NewGuid();
        string Target(Guid id, string? f = null, string? e = null) => $"{{\"bodyId\":\"{id}\",\"face\":{f ?? "null"},\"edge\":{e ?? "null"}}}";
        var swapped = $"{{\"first\":{edge.GetProperty("second").GetRawText()},\"second\":{edge.GetProperty("first").GetRawText()}}}";
        var edgeText = $"{{\"first\":{edge.GetProperty("first").GetRawText()},\"second\":{edge.GetProperty("second").GetRawText()}}}";

        var (status, posted) = await Send(http, HttpMethod.Post, "/proposals", Question("This one?", Target(body), Target(body, face.GetRawText()), Target(body, null, edgeText), Target(body, null, swapped)));
        Assert.True(status == HttpStatusCode.Created, $"The post gave {status}: {posted}");
        var targets = posted.GetProperty("targets");
        Assert.Equal(4, targets.GetArrayLength());
        Assert.Equal(face.GetProperty("element").GetString(), targets[1].GetProperty("face").GetProperty("element").GetString());

        var unknownFace = $"{{\"featureId\":\"{face.GetProperty("featureId").GetGuid()}\",\"element\":\"no-such-face\",\"itemId\":null}}";
        var faceTwice = $"{{\"first\":{face.GetRawText()},\"second\":{unknownFace}}}";
        string[] refused =
        [
            Question("Missing body", Target(body), Target(other)),
            Question("Missing face", Target(body, unknownFace)),
            Question("Missing edge", Target(body, null, faceTwice)),
            Question("Extra member", $"{{\"bodyId\":\"{body}\",\"face\":null,\"edge\":null,\"part\":1}}"),
            Question("Empty body", Target(Guid.Empty)),
            $"{{\"summary\":\"No targets\",\"commands\":[],\"targets\":[]}}",
            Question("Seventeen", [.. Enumerable.Repeat(Target(body), Proposals.MostTargets + 1)]),
        ];
        foreach (var json in refused)
        {
            var (refusal, error) = await Send(http, HttpMethod.Post, "/proposals", json);
            Assert.True(refusal == HttpStatusCode.BadRequest, $"The body {json} gave {refusal}.");
            Assert.Equal(DiagnosticCodes.ApiBadRequest, Code(error));
        }

        var (_, missing) = await Send(http, HttpMethod.Post, "/proposals", refused[0]);
        Assert.Equal(1, missing.GetProperty("error").GetProperty("index").GetInt32());
        Assert.StartsWith("targets[1]: ", missing.GetProperty("error").GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Created, (await Send(http, HttpMethod.Post, "/proposals", Question("Sixteen", [.. Enumerable.Repeat(Target(body), Proposals.MostTargets)]))).Status);
    }

    // Item 4: a proposal with targets and no command is a question. Its accept needs no preview, applies nothing, and closes it
    // as accepted, so an agent reads "yes, this one"; a reject keeps the answer of the person. A proposal with commands keeps its
    // targets too.
    [Fact]
    public async Task The_Accept_Of_A_Question_Applies_Nothing_And_Closes_It()
    {
        using var factory = Fresh();
        var http = factory.CreateClient();
        var host = factory.Services.GetRequiredService<DesignHost>();
        var body = await Box(http);
        var target = $"{{\"bodyId\":\"{body}\",\"face\":null,\"edge\":null}}";
        var version = await Version(http);

        var (_, question) = await Send(http, HttpMethod.Post, "/proposals", Question("Is this the piece?", target));
        var accepted = await host.Proposals.Accept(question.GetProperty("id").GetGuid(), seenVersion: null);
        Assert.Equal(ProposalStates.Accepted, accepted?.State);
        Assert.Empty(accepted!.Results);
        Assert.Equal(version, await Version(http));
        Assert.Equal("accepted", (await Send(http, HttpMethod.Get, $"/proposals/{accepted.Id}")).Body.GetProperty("state").GetString());

        var (_, other) = await Send(http, HttpMethod.Post, "/proposals", Question("Or this one?", target));
        Assert.Equal(ProposalStates.Rejected, host.Proposals.Reject(other.GetProperty("id").GetGuid(), ProposalReasons.WrongTarget)?.State);

        var (status, withCommand) = await Send(http, HttpMethod.Post, "/proposals",
            $"{{\"summary\":\"Remove it\",\"commands\":[{{\"name\":\"NoOp\",\"schemaVersion\":1,\"parameters\":{{\"echo\":\"x\"}}}}],\"targets\":[{target}]}}");
        Assert.Equal(HttpStatusCode.Created, status);
        Assert.Equal(body, withCommand.GetProperty("targets")[0].GetProperty("bodyId").GetGuid());
    }
}
