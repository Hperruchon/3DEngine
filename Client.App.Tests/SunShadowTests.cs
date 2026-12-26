using System.Numerics;
using Client.App.Ui;
using Client.Core.Models;
using Client.Desktop;
using Client.Vulkan;
using Design.Api.Http;
using Design.Contracts;
using Design.Core.Commands;
using Design.Geometry.Manifold;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0838 (row B7.12): the sun and its shadow. A block of 20 mm shows from the top, 5 pixels for each millimetre, with the up of
// the picture on y.
[Collection(DearImGui.Collection)]
public sealed class SunShadowTests
{
    private const int Side = 600, Middle = Side / 2, PixelsPerMm = 5;

    [VulkanImageFact]
    public async Task A_Block_Of_20_With_The_Sun_At_45_Degrees_Has_A_Shadow_Of_20()
    {
        var at45 = SunLight.Work with { Toward = new Vector3(0, 1, 1) };
        var pictures = await Top(at45, at45 with { Force = 0 });
        var (lit, waits) = (pictures[0], pictures[1]);

        // The floor is the same on the two sides of the block, so the side with no shadow gives the colour of the light.
        int Blue(byte[] pixels, int fromMiddle) => pixels[(((((Middle + fromMiddle) * Side) + Middle) * 4) + 2)];
        var half = (Blue(lit, 22 * PixelsPerMm) + Blue(lit, -30 * PixelsPerMm)) / 2;
        var end = Enumerable.Range(11 * PixelsPerMm, 35 * PixelsPerMm).First(row => Blue(lit, row) > half);
        Assert.InRange(end - (10 * PixelsPerMm), (20 * PixelsPerMm) - 2, (20 * PixelsPerMm) + 2);
        Assert.True(Blue(lit, -20 * PixelsPerMm) > Blue(lit, 20 * PixelsPerMm) + 20, "The shadow does not show.");
        // With no force, as on a slow card, no shadow shows.
        Assert.InRange(Blue(waits, 20 * PixelsPerMm) - Blue(waits, -20 * PixelsPerMm), -1, 1);
    }

    [VulkanImageFact]
    public async Task A_Flat_Face_In_The_Sun_Has_The_One_Colour_Of_The_Working_Light()
    {
        foreach (var pixels in await Top(SunLight.Work, SunLight.Work with { Toward = new Vector3(0, 1, 1) }, SunLight.Work with { Toward = new Vector3(0.9f, 0.4f, 0.2f) }))
        {
            for (var row = Middle - (9 * PixelsPerMm); row < Middle + (9 * PixelsPerMm); row++)
            for (var column = Middle - (9 * PixelsPerMm); column < Middle + (9 * PixelsPerMm); column++)
            {
                var at = ((row * Side) + column) * 4;
                Assert.True((pixels[at], pixels[at + 1], pixels[at + 2]) == ((byte)128, (byte)151, (byte)186),
                    $"({column}, {row}) is ({pixels[at]}, {pixels[at + 1]}, {pixels[at + 2]}).");
            }
        }
    }

    // Each step: the time in milliseconds, the state of the view, the measured time of the frame, and the shadow that shows.
    [Theory]
    [InlineData("a fast card", true, "0 1 5 1; 16 2 16 1; 32 3 - 1")]
    [InlineData("a slow card waits for the stop", true, "0 1 17 0; 100 2 - 0; 350 2 - 0; 450 2 - 0.5; 550 2 17 1; 566 3 - 0")]
    [InlineData("a card that is fast again", true, "0 1 17 0; 10 2 9 1")]
    [InlineData("a card with no clock counts as slow", false, "0 1 - 0; 450 1 - 1; 460 2 - 0")]
    [InlineData("three frames over 100 ms end the shadow", true, "0 1 101 0; 1000 1 101 1; 2000 1 101 0; 9000 1 5 0")]
    [InlineData("two frames over 100 ms do not", true, "0 1 101 0; 1000 1 101 1; 2000 1 17 1; 3000 1 101 1")]
    public void The_Shadow_Waits_On_A_Slow_Card(string name, bool canMeasure, string steps)
    {
        long now = 0;
        var pace = new ShadowPace(() => now);
        foreach (var step in steps.Split("; ").Select(step => step.Split(' ')))
        {
            now = long.Parse(step[0], System.Globalization.CultureInfo.InvariantCulture);
            double? frame = step[2] == "-" ? null : double.Parse(step[2], System.Globalization.CultureInfo.InvariantCulture);
            var share = pace.Share(int.Parse(step[1], System.Globalization.CultureInfo.InvariantCulture), frame, canMeasure);
            Assert.True(share == float.Parse(step[3], System.Globalization.CultureInfo.InvariantCulture), $"{name}: {share} at {now} ms.");
        }
    }

    private static async Task<byte[][]> Top(params SunLight[] lights)
    {
        using var host = new DesignHost(new ManifoldGeometryBackend());
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 20 })).Status);
        var messages = GraphicsDevice.ValidationMessageCount;
        var scene = SessionScene.Create();
        var camera = scene.Cameras[0];
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        using var target = new OffscreenTarget(device, new VkExtent2D(Side, Side));
        using var renderer = new SceneRenderer(device, target.RenderPass, new HostedSession(host));
        renderer.Update(scene, camera, 1);
        camera.ShowFlat(FlatView.Top);
        camera.Zoom((double)Middle / PixelsPerMm / camera.HalfHeight);
        var pictures = lights.Select(light =>
        {
            renderer.Light = light;
            return target.Render((commandBuffer, framebuffer, extent) => renderer.Record(commandBuffer, framebuffer, extent, scene, camera));
        }).ToArray();
        Assert.Equal(messages, GraphicsDevice.ValidationMessageCount);
        return pictures;
    }
}
