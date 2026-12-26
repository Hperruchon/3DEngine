using Design.Api.Http;
using Design.Contracts;
using Design.Core.Commands;
using Design.Geometry.Manifold;
using Client.Core.Models;
using Client.App;
using Client.Desktop;
using Client.App.Ui;
using Client.Vulkan;

namespace Client.App.Tests;

// ADR-0227 item 5 (phase K32, TASK-0539, the answer Q3 A of 2026-12-10 to item B6 of the review of the phone): a body keeps its
// shown name and its place in the list of the bodies after a Translate. Until TASK-0539 "Box c2b7adc3" became "Solid 344af537"
// and went to the end of the list.
[Collection(DearImGui.Collection)]
public sealed class BodyOriginTests
{
    // An unnamed body shows its number, and the same number after another part is removed and after a new start; a name stays first.
    [Fact]
    public void An_Unnamed_Body_Shows_Its_Number()
    {
        var (box, moved) = (Guid.Parse("33333333-0000-0000-0000-000000000000"), Guid.Parse("44444444-0000-0000-0000-000000000000"));
        Assert.Equal("Part 3", new LiveBody(moved, "Solid", null, true, Origin: new BodyOrigin(box, "Box"), Number: 3).Label);
        Assert.Equal("Plate", new LiveBody(moved, "Solid", "Plate", true, Origin: new BodyOrigin(box, "Box")).Label);
        Assert.Equal("a body", new LiveBody(moved, "Solid", null, true).Label);
    }

    // The moved body takes the place of its origin in the list, after an event and after the first read of a new client, and an
    // Undo gives the place back to the box.
    [VulkanImageFact]
    public async Task A_Moved_Body_Keeps_Its_Place_And_Its_Shown_Name()
    {
        using var host = new DesignHost(new ManifoldGeometryBackend());
        async Task<Guid> Box() => Output(await host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var (first, second, third) = (await Box(), await Box(), await Box());
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null);
        var scene = SessionScene.Create();
        var meshes = new Dictionary<string, GpuMesh>();
        try
        {
            using var bodies = new SessionBodies(new HostedSession(host));
            bodies.Apply(scene, meshes, device);
            var rows = bodies.Live.Select(body => body.Label).ToList();

            var moved = Output(await host.Session.Apply(new TranslateCommand { BodyId = second, Dx = 20, Dy = 0, Dz = 0 }));
            bodies.Apply(scene, meshes, device);
            Assert.Equal([first, moved, third], bodies.Live.Select(body => body.Id));
            Assert.Equal(rows, bodies.Live.Select(body => body.Label));
            Assert.Equal(["Part 1", "Part 2", "Part 3"], rows);

            using (var reopened = new SessionBodies(new HostedSession(host)))
            {
                reopened.Apply(scene, meshes, device);
                Assert.Equal([first, moved, third], reopened.Live.Select(body => body.Id));
            }

            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new UndoCommand())).Status);
            bodies.Apply(scene, meshes, device);
            Assert.Equal([first, second, third], bodies.Live.Select(body => body.Id));
            Assert.Equal(rows, bodies.Live.Select(body => body.Label));

            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new RemoveBodyCommand { BodyId = first })).Status);
            using var later = new SessionBodies(new HostedSession(host));
            later.Apply(scene, meshes, device);
            Assert.Equal(["Part 2", "Part 3"], later.Live.Select(body => body.Label));
        }
        finally
        {
            foreach (var mesh in meshes.Values)
                mesh.Dispose();
        }
    }

    private static Guid Output(CommandResult result)
        => result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : throw new InvalidOperationException("No output bodyId.");
}
