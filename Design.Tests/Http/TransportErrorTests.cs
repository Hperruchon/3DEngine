using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Design.Tests.Http;

public class TransportErrorTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public TransportErrorTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PostCommands_With_Malformed_Json_Returns_400_With_E_API_BAD_REQUEST()
    {
        var client = _factory.CreateClient();
        var content = new StringContent("not-json", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/commands", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("E-API-BAD-REQUEST", body.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task PostCommands_With_Missing_Name_Returns_400_With_E_API_BAD_REQUEST()
    {
        var client = _factory.CreateClient();
        var content = new StringContent(
            "{\"schemaVersion\":1,\"parameters\":{}}",
            Encoding.UTF8,
            "application/json");
        var response = await client.PostAsync("/commands", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("E-API-BAD-REQUEST", body.GetProperty("error").GetProperty("code").GetString());
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(text).RootElement.Clone();
    }
}
