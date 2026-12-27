using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Design.Tests.Http;

public class CommandsEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public CommandsEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PostCommands_With_ExpectedDocumentVersion_Mismatch_Returns_200_And_Rejected_E_CMD_VERSION_STALE()
    {
        var factory = _factory.WithWebHostBuilder(_ => { });
        var client = factory.CreateClient();

        // First call lands at Version 1.
        var first = await client.PostAsJsonAsync("/commands", new
        {
            name = "NoOp",
            schemaVersion = 1,
            parameters = new { echo = "first" },
        });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        // Second call claims it expects Version 0 — stale by one.
        var second = await client.PostAsJsonAsync("/commands", new
        {
            name = "NoOp",
            schemaVersion = 1,
            parameters = new { echo = "second" },
            expectedDocumentVersion = 0,
        });

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var body = await ReadJsonAsync(second);
        Assert.Equal("Rejected", body.GetProperty("status").GetString());
        Assert.Equal("E-CMD-VERSION-STALE", body.GetProperty("error").GetProperty("code").GetString());
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(text).RootElement.Clone();
    }
}
