using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
using Design.Api.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Design.Tests.Http;

public class EventsEndpointWireShapeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _baseFactory;

    public EventsEndpointWireShapeTests(WebApplicationFactory<Program> factory)
    {
        _baseFactory = factory;
    }

    [Fact]
    public async Task Subscription_Reset_After_CreateBox_Has_Bodies_Array_With_Created_Body()
    {
        using var factory = _baseFactory.WithWebHostBuilder(_ => { });
        var http = factory.CreateClient();
        var host = factory.Services.GetRequiredService<DesignHost>();

        // Apply a CreateBox first so the Document has a body in its projection.
        var apply = await http.PostAsJsonAsync("/commands", new
        {
            name = "CreateBox",
            schemaVersion = 1,
            parameters = new { sizeX = 2.0, sizeY = 4.0, sizeZ = 8.0 },
        });
        apply.EnsureSuccessStatusCode();
        var applyBody = JsonDocument.Parse(await apply.Content.ReadAsStringAsync()).RootElement;
        var bodyId = applyBody.GetProperty("outputs").GetProperty("bodyId").GetGuid();

        // Now subscribe with a null cursor → reset with snapshot.
        using var socket = await WebSocketTestClient.ConnectAsync(factory);
        await WebSocketTestClient.SendJsonAsync(socket, new
        {
            documentId = (Guid?)null,
            lastSeenSeq = (long?)null,
        });

        var reset = await WebSocketTestClient.ReceiveJsonAsync(socket);
        Assert.Equal("subscription.reset", reset.GetProperty("kind").GetString());

        var bodies = reset.GetProperty("snapshot").GetProperty("bodies");
        Assert.Equal(JsonValueKind.Array, bodies.ValueKind);
        var entries = bodies.EnumerateArray().ToArray();
        Assert.Single(entries);
        Assert.Equal(bodyId, entries[0].GetProperty("handle").GetGuid());
        Assert.Equal("Box", entries[0].GetProperty("kind").GetString());

        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
    }
}
