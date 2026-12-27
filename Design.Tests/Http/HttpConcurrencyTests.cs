using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text.RegularExpressions;
using Design.Tests.Governance;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Design.Tests.Http;

// TASK-0034: the HTTP host sends commands, queries and the WebSocket handshake
// through one document session.
//
// These tests run on the test server and not on Kestrel. The behaviour that they
// test is the order of the engine and of the broadcaster, and it does not depend
// on the server. Each test builds its own host, so that it starts from an empty
// Document.
public class HttpConcurrencyTests : IClassFixture<WebApplicationFactory<Program>>
{
    // Finding T183 of the codebase review of 2026-11-20 (TASK-0426, Q8 A of the owner, ADR-0173 item 4): no time limit decides a
    // test of this class. A request stops only after a long limit that only stops a test that waits for ever, and the test of a
    // deadlock fails only when no operation ends for 60 s. Until TASK-0426 a request stopped after 10 s, and the test of a
    // deadlock failed when the work took more than 11 s, also with progress (run 44814556105: 73 commands and 48 subscriptions).
    // Finding T185 of the codebase review of 2026-11-21 (TASK-0431): a request stops only after 90 s, after the stall limit, so a
    // deadlock fails with its own text and not as a cancel; 90 s is under the hang limit of 5 minutes of the step "Test".
    private static readonly TimeSpan OperationLimit = TimeSpan.FromSeconds(90);

    private readonly WebApplicationFactory<Program> _baseFactory;

    public HttpConcurrencyTests(WebApplicationFactory<Program> factory)
    {
        _baseFactory = factory;
    }

    // Before the session, a query read the backend while a command changed it, and the host answered with HTTP 500 by chance
    // (TASK-0034). The Document and the backend of the host have no section, so no route reads them: a route calls the session.
    // DocumentSessionConcurrencyTests and DocumentSessionReentryTests hold the section.
    [Fact]
    public void No_Route_Reads_The_Document_Or_The_Backend_Of_The_Host()
    {
        var routes = Directory.GetFiles(RepositoryFiles.Path("Design.Api.Http", "Endpoints"), "*.cs");

        Assert.NotEmpty(routes);
        Assert.DoesNotContain(routes, route => Regex.IsMatch(File.ReadAllText(route), @"\.(Document|Backend)\b"));
    }

    // Finding E9 of the codebase review of 2026-09-30. A subscriber that attached
    // during a commit received a snapshot that did not agree with the ring, and
    // then lost an event or received it two times. Each subscriber here asks for
    // a reset while commands run, and its first live event must carry the seq of
    // the snapshot plus one. Until TASK-0035 the snapshot gave no seq, and the
    // version was the last Seq (ADR-0020).
    [Fact]
    public async Task The_First_Live_Seq_After_A_Reset_Is_The_Snapshot_Seq_Plus_One()
    {
        const int subscriberCount = 100;
        using var factory = _baseFactory.WithWebHostBuilder(_ => { });
        var http = factory.CreateClient();

        using var stop = new CancellationTokenSource();
        var writer = Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
                await PostCreateBox(http, Guid.NewGuid());
        });

        var mismatches = new List<string>();
        try
        {
            for (var i = 0; i < subscriberCount; i++)
            {
                using var cts = new CancellationTokenSource(OperationLimit);
                using var socket = await WebSocketTestClient.ConnectAsync(factory, cts.Token);
                await WebSocketTestClient.SendJsonAsync(socket, new { }, cts.Token);

                var reset = await WebSocketTestClient.ReceiveJsonAsync(socket, cts.Token);
                Assert.Equal("subscription.reset", reset.GetProperty("kind").GetString());
                var seq = reset.GetProperty("snapshot").GetProperty("seq").GetInt64();

                var firstSeq = await FirstLiveSeq(socket, cts.Token);
                if (firstSeq != seq + 1)
                    mismatches.Add($"subscriber {i}: snapshot seq {seq}, first live seq {firstSeq}");

                await CloseAfterTheMeasurement(socket);
            }
        }
        finally
        {
            stop.Cancel();
            await writer;
        }

        Assert.True(mismatches.Count == 0, string.Join("; ", mismatches));
    }

    private static async Task<HttpResponseMessage> PostCreateBox(HttpClient http, Guid commandId)
    {
        using var cts = new CancellationTokenSource(OperationLimit);
        return await http.PostAsJsonAsync("/commands", new
        {
            name = "CreateBox",
            schemaVersion = 1,
            commandId,
            parameters = new { sizeX = 1.0, sizeY = 2.0, sizeZ = 3.0 },
        }, cts.Token);
    }

    // The client stops reading after its measurement while commands continue.
    // On a slow runner its queue of 1,024 events can fill before it closes, and
    // the server then disconnects it as a slow subscriber (ADR-0005 §6), which is
    // correct. A run on one core showed it: the pump ended with lagged=True, and
    // the close of the client found a closed socket. The measurement is complete
    // at this point, so the close is cleanup only (TASK-0045).
    private static async Task CloseAfterTheMeasurement(WebSocket socket)
    {
        try
        {
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
        }
        catch (Exception ex) when (ex is IOException or WebSocketException or ObjectDisposedException)
        {
            // The server closed first.
        }
    }

    // The first message with a seq, so that a heartbeat does not count.
    private static async Task<long> FirstLiveSeq(WebSocket socket, CancellationToken ct)
    {
        while (true)
        {
            var message = await WebSocketTestClient.ReceiveJsonAsync(socket, ct);
            if (message.TryGetProperty("seq", out var seq) && seq.ValueKind == JsonValueKind.Number)
                return seq.GetInt64();
        }
    }
}
