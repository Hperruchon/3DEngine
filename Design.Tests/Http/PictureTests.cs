using System.Net;
using System.Text.Json;
using Design.Api.Http;
using Design.Core.Geometry;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Design.Tests.Http;

// Row B16.12 (TASK-1763), case ACC-P2: the answers of GET /picture. A test plays the window: it says that it draws and answers after "a frame".
public sealed class PictureTests
{
    private static readonly byte[] File = [1, 2, 3];

    private static async Task With(TimeSpan limit, Func<DesignHost, Func<string, Task<(HttpStatusCode Status, string? Code, byte[] Body)>>, Task> check)
    {
        using var host = new DesignHost(new InProcessMeshBackend(), forks: () => new InProcessMeshBackend()) { Pictures = new Pictures(limit) };
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.AddDesignSurface(host);
        await using var app = builder.Build();
        app.MapDesignSurface();
        await app.StartAsync();
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
        await check(host, async query =>
        {
            using var answer = await http.GetAsync("/picture" + query);
            var body = await answer.Content.ReadAsByteArrayAsync();
            var refused = answer.Content.Headers.ContentType?.MediaType != "image/png";
            return (answer.StatusCode, refused ? JsonDocument.Parse(body).RootElement.GetProperty("error").GetProperty("code").GetString() : null, body);
        });
    }

    [Fact]
    public Task A_Host_With_No_Window_Refuses_And_A_Bad_Question_Is_Refused_First() => With(TimeSpan.FromSeconds(5), async (_, get) =>
    {
        Assert.Equal((HttpStatusCode.NotImplemented, "E-API-NOT-SUPPORTED"), Short(await get("")));
        foreach (var bad in new[] { "width=255", "width=1601", "height=191", "height=1201", "width=", "width=8e2", "view=back", "view=1", "view=front,top", "size=3", "width=300&width=400" })
            Assert.Equal((HttpStatusCode.BadRequest, "E-API-BAD-REQUEST"), Short(await get("?" + bad)));
    });

    [Fact]
    public Task The_Window_Answers_One_Request_For_Each_Frame() => With(TimeSpan.FromSeconds(5), async (host, get) =>
    {
        host.Pictures.Begin();
        Assert.Equal((HttpStatusCode.NotFound, "E-API-PROPOSAL-NOT-FOUND"), Short(await get($"?proposal={Guid.NewGuid()}")));

        var asked = new List<PictureRequest>();
        Task<(HttpStatusCode, string?, byte[])>[] both = [get("?view=front&width=256&height=1200"), get("?view=front&width=256&height=1200")];
        while (asked.Count < 2)
        {
            var before = asked.Count;
            host.Pictures.Answer(request =>
            {
                asked.Add(request);
                return File;
            });
            Assert.InRange(asked.Count - before, 0, 1);
            await Task.Delay(1);
        }

        foreach (var (status, _, body) in await Task.WhenAll(both))
        {
            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(File, body);
        }

        Assert.All(asked, request => Assert.Equal(new PictureRequest(PictureView.Front, 256, 1200, null), request));
    });

    [Fact]
    public Task A_Blocked_Window_Is_Late_And_Its_Request_Is_Not_Drawn_Later() => With(TimeSpan.FromMilliseconds(50), async (host, get) =>
    {
        host.Pictures.Begin();
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "E-API-PICTURE-LATE"), Short(await get("")));
        host.Pictures.Answer(_ => throw new InvalidOperationException("A request that nobody waits for was drawn."));
        host.Pictures.End();
        Assert.Equal((HttpStatusCode.NotImplemented, "E-API-NOT-SUPPORTED"), Short(await get("")));
    });

    [Fact]
    public Task The_Window_Closes_While_A_Request_Waits() => With(TimeSpan.FromSeconds(5), async (host, get) =>
    {
        host.Pictures.Begin();
        var waits = get("");
        while (!waits.IsCompleted)
        {
            host.Pictures.End();
            await Task.Delay(1);
        }

        // The request came before the close or after it: it never waits for the limit.
        Assert.Contains(Short(await waits), new[] { (HttpStatusCode.ServiceUnavailable, (string?)"E-API-HOST-STOPPED"), (HttpStatusCode.NotImplemented, "E-API-NOT-SUPPORTED") });
    });

    private static (HttpStatusCode, string?) Short((HttpStatusCode Status, string? Code, byte[] Body) answer) => (answer.Status, answer.Code);
}
