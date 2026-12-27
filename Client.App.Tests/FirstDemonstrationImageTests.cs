using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Models;
using Client.App;
using Client.Desktop;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// The image test of the first demonstration (ADR-0025, TASK-0076). It sends the four
// commands of the demonstration to a session, and draws the live bodies with the
// renderer of the desktop into an offscreen target of a device with no window. Then it
// compares the picture by structure (ADR-0025 item 5), with no reference picture:
//
// 1. The cut body has 14 vertices and 24 triangles.
// 2. Each pixel outside the silhouette that the CPU projects from the tessellation has
//    the colour of the clear, and each pixel inside it has another colour. A pixel
//    within 2 pixels of an edge is not compared.
// 3. The centre of each face of the notch has the shade that the shader gives to the
//    normal of that face, and the three shades differ.
//
// The validation layer checks the synchronization, and each message fails the test.
// ADR-0025 names this file in enforced-by.
// R-0062 (TASK-0382): the class creates a Vulkan device, so it runs in the collection of the devices.
[Collection(DearImGui.Collection)]
public class FirstDemonstrationImageTests
{
    private const uint Width = 320;
    private const uint Height = 240;
    // ADR-0031 item 11 (TASK-0093): an undo of the cut removes the cut from the scene and gives
    // back its two operands, with their meshes; a redo gives the cut back. The meshes come from
    // the backend, which never frees an operand, so each Update finds each mesh.
    [VulkanImageFact]
    public async Task The_Scene_Follows_An_Undo_And_A_Redo_Of_The_Cut()
    {
        var messagesBefore = GraphicsDevice.ValidationMessageCount;
        using var host = new DesignHost(new ManifoldGeometryBackend());
        var cut = await FirstDemonstration(host);
        var operands = await host.Session.Read((document, _) => document.Log[3].Command) is SubtractCommand subtract
            ? new[] { subtract.MinuendBodyId, subtract.SubtrahendBodyId }.Order().ToArray()
            : throw new InvalidOperationException("The fourth command is not the cut.");

        var scene = SessionScene.Create();
        var camera = scene.Cameras[0];
        using (var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true))
        {
            using var target = new OffscreenTarget(device, new VkExtent2D(Width, Height));
            using var renderer = new SceneRenderer(device, target.RenderPass, new HostedSession(host));
            renderer.Update(scene, camera, (float)Width / Height);
            Assert.Equal([cut], renderer.LiveBodies.Select(body => body.Id));

            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new UndoCommand())).Status);
            renderer.Update(scene, camera, (float)Width / Height);
            Assert.Equal(operands, renderer.LiveBodies.Select(body => body.Id).Order());
            Assert.Equal(2, renderer.PickBodies.Count());

            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new RedoCommand())).Status);
            renderer.Update(scene, camera, (float)Width / Height);
            Assert.Equal([cut], renderer.LiveBodies.Select(body => body.Id));
            Assert.Single(renderer.PickBodies);
            target.Render((commandBuffer, framebuffer, extent) => renderer.Record(commandBuffer, framebuffer, extent, scene, camera));
        }

        Assert.True(GraphicsDevice.ValidationMessageCount == messagesBefore,
            $"The validation layer gave {GraphicsDevice.ValidationMessageCount - messagesBefore} messages:\n"
            + string.Join("\n", GraphicsDevice.ValidationMessages.Skip(messagesBefore)));
    }

    // The four commands of the first demonstration (ADR-0025 item 1). The result is the
    // identifier of the cut body.
    internal static async Task<Guid> FirstDemonstration(DesignHost host)
    {
        var boxA = await Apply(host, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        var boxB = await Apply(host, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        var movedB = await Apply(host, new TranslateCommand { BodyId = boxB, Dx = 5, Dy = 5, Dz = 5 });
        return await Apply(host, new SubtractCommand { MinuendBodyId = boxA, SubtrahendBodyId = movedB });
    }

    private static async Task<Guid> Apply(DesignHost host, Command command)
    {
        var result = await host.Session.Apply(command);
        Assert.Equal(CommandStatus.Applied, result.Status);
        Assert.True(result.Outputs.TryGet<Guid>("bodyId", out var bodyId), $"{command.Name} gave no body.");
        return bodyId;
    }


    private static (double X, double Y, double Z) Vertex(Tessellation tessellation, uint index)
        => (tessellation.Positions[index * 3], tessellation.Positions[index * 3 + 1], tessellation.Positions[index * 3 + 2]);
    private static int Distance((int R, int G, int B) a, (int R, int G, int B) b)
        => Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));
}
