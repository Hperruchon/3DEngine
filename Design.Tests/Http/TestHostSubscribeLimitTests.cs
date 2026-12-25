using Design.Api.Http;
using Design.Api.Http.WebSockets;
using Design.Core.Geometry;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Design.Tests.Http;

// Finding T207 of the codebase review of 2026-11-28 (b), answer 11 of 2026-12-20 (TASK-0625, ADR-0005 section 5): a host in the
// environment Development waits for the subscribe frame with no limit, and a host in the environment Production keeps 30 s. The
// factory of the tests gives each of its hosts the environment Development, so a busy runner does not close a valid frame.
public sealed class TestHostSubscribeLimitTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public TestHostSubscribeLimitTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public void A_Host_Of_The_Test_Factory_Has_No_Limit()
        => Assert.Equal(Timeout.InfiniteTimeSpan, _factory.Services.GetRequiredService<SubscriberOptions>().SubscribeTimeout);

    [Theory]
    [InlineData("Production", 30_000)]
    [InlineData("Staging", 30_000)]
    [InlineData("Development", -1)]
    public async Task The_Limit_Follows_The_Environment(string environment, int milliseconds)
    {
        using var host = new DesignHost(new InProcessMeshBackend());
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.AddDesignSurface(host);
        await using var app = builder.Build();

        Assert.Equal(TimeSpan.FromMilliseconds(milliseconds), app.Services.GetRequiredService<SubscriberOptions>().SubscribeTimeout);
        Assert.Equal(TimeSpan.FromSeconds(30), SubscriberOptions.Default.SubscribeTimeout);
    }
}
