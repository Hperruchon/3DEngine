using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Geometry;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Design.Tests.Http;

// Finding E66 of the codebase review of 2026-10-17 (TASK-0079): the stop of a host
// ends its wait for an open request after about 3 s, and the disposal of the app then
// freed the backend while a command still ran in it. A review agent saw the command
// commit after the disposal. With Manifold, native memory can be freed under a
// running native call. The session now closes, and the disposal waits for the serial
// section before the backend goes.
[Collection("real host")]
public class DesignHostStopTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    // The steps of DesktopSurface.Dispose. The stop of the server does not free the backend, and the disposal closes the session,
    // waits for the running command, and then frees the backend. No request is open, so the stop ends at once:
    // DesktopSurfaceTests holds the limit of a stop with an open request.
    [Fact]
    public async Task A_Stop_And_A_Disposal_Free_The_Backend_Only_After_The_Running_Command_Ends()
    {
        var backend = new SlowBackend();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.AddDesignSurface(_ => new DesignHost(backend));
        var app = builder.Build();
        app.MapDesignSurface();
        await app.StartAsync();
        var session = app.Services.GetRequiredService<DesignHost>().Session;
        var command = Task.Run(() => session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 }));
        Assert.True(backend.Entered.Wait(Limit), "The command did not reach the backend.");

        var disposal = Task.Run(async () =>
        {
            await app.StopAsync();
            await app.DisposeAsync();
        });
        // This wait can only let a fault pass, never fail a correct host (ADR-0173 item 4).
        await Task.WhenAny(disposal, Task.Delay(200));
        var (ended, calls) = (disposal.IsCompleted, backend.Calls.Count);
        backend.Release.Set();
        await disposal.WaitAsync(Limit);

        Assert.Equal(["CreateBox ended", "Disposed"], backend.Calls);
        Assert.Equal((false, 0), (ended, calls));
        Assert.Equal(CommandStatus.Applied, (await command).Status);
    }

    [Fact]
    public async Task A_Closed_Session_Refuses_Each_Later_Call()
    {
        var host = new DesignHost(new InProcessMeshBackend());
        host.Dispose();

        var box = new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 };
        var command = await Assert.ThrowsAsync<InvalidOperationException>(() => host.Session.Apply(box));
        Assert.Contains("closed", command.Message, StringComparison.Ordinal);
        await Assert.ThrowsAsync<InvalidOperationException>(() => host.Session.Read((document, _) => document.Version));
    }

    // A backend whose CreateBox waits until the test releases it, and that records
    // the end of the call and its own disposal in their order.
    private sealed class SlowBackend : IGeometryBackend, IMeshOps, IDisposable
    {
        // This test backend keeps each solid until the end of its test. The property Release is the gate of
        // CreateBox, so the method has the name of the interface.
        void IGeometryBackend.Release(BodyHandle handle)
        {
        }

        private readonly object _lock = new();

        public ManualResetEventSlim Entered { get; } = new();

        public ManualResetEventSlim Release { get; } = new();

        public List<string> Calls { get; } = [];

        public BackendIdentity Identity { get; } = new("test", "1");

        public BackendCapabilities Capabilities => BackendCapabilities.Mesh;

        public T? TryGet<T>() where T : class => this as T;

        public void CreateBox(BodyHandle handle, BoxParameters parameters)
        {
            Entered.Set();
            Release.Wait(Limit);
            lock (_lock) Calls.Add("CreateBox ended");
        }

        public void Dispose()
        {
            lock (_lock) Calls.Add("Disposed");
        }
    }
}
