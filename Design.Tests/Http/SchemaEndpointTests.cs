using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Design.Tests.Http;

public class SchemaEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public SchemaEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Schema_Commands_Index_Lists_Registered_Commands()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/schema/commands");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);

        Assert.Equal(JsonValueKind.Array, body.ValueKind);
        var names = body.EnumerateArray()
            .Select(e => e.GetProperty("name").GetString())
            .ToList();
        Assert.Contains("NoOp", names);
        Assert.Contains("CreateBox", names);
        foreach (var entry in body.EnumerateArray())
        {
            Assert.Equal(1, entry.GetProperty("schemaVersion").GetInt32());
        }
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(text).RootElement.Clone();
    }
}
