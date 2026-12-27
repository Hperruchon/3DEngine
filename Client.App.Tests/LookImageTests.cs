using Design.Api.Http;
using Design.Contracts;
using Design.Core.Commands;
using Design.Geometry.Manifold;
using Client.App;
using Client.Core.Models;
using Client.Desktop;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// Case COL-5 (row B18.2, TASK-1735): the picture shows the own colour of a part, and the usual colour without a look.
[Collection(DearImGui.Collection)]
public sealed class LookImageTests
{
    private const uint Size = 200;

    [VulkanImageFact]
    public async Task A_Part_Draws_With_Its_Own_Colour()
    {
        var messagesBefore = GraphicsDevice.ValidationMessageCount;
        using var host = new DesignHost(new ManifoldGeometryBackend());
        var box = await host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        Assert.True(box.Outputs.TryGet<Guid>("bodyId", out var body));
        var scene = SessionScene.Create();
        var camera = scene.Cameras[0];
        camera.ShowFlat(FlatView.Top); // the face in the sun: no shade changes its light
        camera.Distance = 40;

        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        using var target = new OffscreenTarget(device, new VkExtent2D(Size, Size));
        using var renderer = new SceneRenderer(device, target.RenderPass, new HostedSession(host));
        var usual = Draw();
        await Look("#4f7fe8");
        var own = Draw();
        await Look("#ffa040");
        var shown = Draw();
        await Look(null);
        var back = Draw();
        await Look("#4f7fe8");
        Draw(selected: body);
        renderer.SelectedSolid = true; // the card « Couleur » is open
        var chosen = Draw(selected: body);
        renderer.SelectedSolid = false;
        renderer.Section = new SectionCut((0, 0, 0), (0, 0, 1));
        Draw(selected: body);

        AssertNear((128, 151, 186), usual);
        AssertNear((72, 116, 211), own);
        AssertNear((72, 116, 211), chosen);
        // #dd800e of COL-6 with the light 0.9115145 of COL-5.
        AssertNear((201, 117, 13), shown);
        Assert.Equal(usual, back);
        Assert.True(GraphicsDevice.ValidationMessageCount == messagesBefore,
            string.Join("\n", GraphicsDevice.ValidationMessages.Skip(messagesBefore)));

        async Task Look(string? colour)
            => Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new SetBodyLookCommand { BodyId = body, Colour = colour })).Status);

        // The pixel in the middle of the picture: the face to the camera covers it.
        (int R, int G, int B) Draw(Guid? selected = null)
        {
            renderer.Update(scene, camera, 1f);
            var pixels = target.Render((commandBuffer, framebuffer, extent) => renderer.Record(commandBuffer, framebuffer, extent, scene, camera, selected: selected));
            var at = (int)((Size / 2 * Size) + (Size / 2)) * 4;
            return (pixels[at], pixels[at + 1], pixels[at + 2]);
        }
    }

    private static void AssertNear((int R, int G, int B) expected, (int R, int G, int B) actual)
        => Assert.True(Math.Abs(expected.R - actual.R) <= 1 && Math.Abs(expected.G - actual.G) <= 1 && Math.Abs(expected.B - actual.B) <= 1,
            $"expected {expected}, drawn {actual}");
}
