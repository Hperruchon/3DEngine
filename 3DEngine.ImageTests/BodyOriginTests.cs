using Engine.Api.Http;
using Engine.Contracts;
using Engine.Core.Commands;
using Engine.Geometry.Manifold;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;
using ThreeDEngine.Vulkan;

namespace ThreeDEngine.ImageTests;

// ADR-0227 item 5 (phase K32, TASK-0539, the answer Q3 A of 2026-12-10 to item B6 of the review of the phone): a body keeps its
// shown name and its place in the list of the bodies after a Translate. Until TASK-0539 "Box c2b7adc3" became "Solid 344af537"
// and went to the end of the list.
[Collection(DearImGui.Collection)]
public sealed class BodyOriginTests
{
    // An unnamed body shows the kind and the identifier of its origin; a name stays first.
    [Fact]
    public void An_Unnamed_Body_Shows_The_Kind_And_The_Identifier_Of_Its_Origin()
    {
        var (box, moved) = (Guid.Parse("33333333-0000-0000-0000-000000000000"), Guid.Parse("44444444-0000-0000-0000-000000000000"));
        Assert.Equal("Box  33333333", DesktopUi.RowText(new LiveBody(moved, "Solid", null, true, Origin: new BodyOrigin(box, "Box"))));
        Assert.Equal("Plate", DesktopUi.RowText(new LiveBody(moved, "Solid", "Plate", true, Origin: new BodyOrigin(box, "Box"))));
        Assert.Equal("Solid  44444444", DesktopUi.RowText(new LiveBody(moved, "Solid", null, true)));
    }

    // The moved body takes the place of its origin in the list, after an event and after the first read of a new client, and an
    // Undo gives the place back to the box.
    [VulkanImageFact]
    public async Task A_Moved_Body_Keeps_Its_Place_And_Its_Shown_Name()
    {
        using var host = new EngineHost(new ManifoldGeometryBackend());
        async Task<Guid> Box() => Output(await host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        var (first, second, third) = (await Box(), await Box(), await Box());
        using var device = new GraphicsDevice("3DEngine.ImageTests", enableValidation: true, window: null);
        var scene = SessionScene.Create();
        var meshes = new Dictionary<string, GpuMesh>();
        try
        {
            using var bodies = new SessionBodies(new HostedSession(host));
            bodies.Apply(scene, meshes, device);
            var rows = bodies.Live.Select(DesktopUi.RowText).ToList();

            var moved = Output(await host.Session.Apply(new TranslateCommand { BodyId = second, Dx = 20, Dy = 0, Dz = 0 }));
            bodies.Apply(scene, meshes, device);
            Assert.Equal([first, moved, third], bodies.Live.Select(body => body.Id));
            Assert.Equal(rows, bodies.Live.Select(DesktopUi.RowText));
            Assert.Equal($"Box  {second.ToString()[..8]}", DesktopUi.RowText(bodies.Live[1]));

            using (var reopened = new SessionBodies(new HostedSession(host)))
            {
                reopened.Apply(scene, meshes, device);
                Assert.Equal([first, moved, third], reopened.Live.Select(body => body.Id));
            }

            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new UndoCommand())).Status);
            bodies.Apply(scene, meshes, device);
            Assert.Equal([first, second, third], bodies.Live.Select(body => body.Id));
            Assert.Equal(rows, bodies.Live.Select(DesktopUi.RowText));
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
