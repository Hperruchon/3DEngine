using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.App;
using Client.App.Ui;
using Client.Desktop;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0802 (row P0.289, TASK-1604): the piece that draws the marks of the assembly, with the screw of ScrewMarksTests.
[Collection(DearImGui.Collection)]
public sealed class AssemblyMarksTests
{
    // ADR-0257 item 2: the window draws the lines with the marks of the constraints.
    [Fact]
    public async Task The_Window_Draws_The_Lines_Of_The_Screws()
    {
        var screws = await ScrewMarksTests.Screws(ScrewRecord.ButtonHead);
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var lines = ScrewMarks.Layout(ScrewMarksTests.Seen(), 1280, 720, screws);
        for (var i = 0; i < 3; i++)
        {
            ui.Pieces.AssemblyMarks.ShowScrews(lines);
            ui.Frame(1f / 60f, new Vector2(1280, 720), Vector2.One, [], null, null);
        }

        Assert.True(ui.ConstraintMarksOn);
        Assert.Equal(lines.Count, ui.Pieces.AssemblyMarks.ScrewLinesDrawn);

        // Item 2: the switch "Constraints" hides the lines.
        void Step(params InputSample[] frame)
        {
            ui.Route(frame);
            ui.Pieces.AssemblyMarks.ShowScrews(lines);
            ui.Frame(1f / 60f, new Vector2(1280, 720), Vector2.One, [], null, null);
        }

        ui.OpenViews();
        Step();
        Step();
        var cell = ui.ItemRectangle(WindowUi.ConstraintsItem) ?? throw new InvalidOperationException("No switch Constraints.");
        var at = new Vector2((cell.X + cell.Z) / 2f, (cell.Y + cell.W) / 2f);
        Step(new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0));
        Step(new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Up, 50_000_000));
        Step();
        Assert.False(ui.ConstraintMarksOn);
        Assert.Equal(0, ui.Pieces.AssemblyMarks.ScrewLinesDrawn);
    }

    // TASK-1604: the picture has each line of the screw in its ink, at the middle of the line.
    [VulkanImageFact]
    public async Task The_Picture_Has_The_Lines_Of_The_Screw()
    {
        const uint Width = 1280, Height = 720;
        var lines = ScrewMarks.Layout(ScrewMarksTests.Seen(), Width, Height, await ScrewMarksTests.Screws(ScrewRecord.SocketHead));
        using var host = new DesignHost(new ManifoldGeometryBackend());
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var scene = SessionScene.Create();
        byte[] pixels;
        using (var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true))
        {
            using var target = new OffscreenTarget(device, new VkExtent2D(Width, Height));
            using var renderer = new SceneRenderer(device, target.RenderPass, new HostedSession(host));
            using var panelRenderer = new UiRenderer(device, target.RenderPass);
            var (atlasWidth, atlasHeight, rgba) = ui.FontAtlas();
            ui.SetFontTexture(panelRenderer.CreateTexture(atlasWidth, atlasHeight, rgba));
            renderer.Update(scene, ScrewMarksTests.Seen(), (float)Width / Height);
            var data = UiDrawData.Empty;
            for (var frame = 0; frame < 3; frame++)
            {
                ui.Pieces.AssemblyMarks.ShowScrews(lines);
                data = ui.Frame(1f / 60f, new Vector2(Width, Height), Vector2.One, []);
            }

            pixels = target.Render((commandBuffer, framebuffer, extent) =>
                renderer.Record(commandBuffer, framebuffer, extent, scene, ScrewMarksTests.Seen(), overlay => panelRenderer.Record(overlay, extent, data, 0)));
        }

        var folder = Environment.GetEnvironmentVariable("IMAGE_TEST_OUTPUT") is { Length: > 0 } output ? output : Path.Combine(AppContext.BaseDirectory, "pictures");
        Directory.CreateDirectory(folder);
        Png.Write(Path.Combine(folder, "screw-lines.png"), (int)Width, (int)Height, pixels);

        // The eight long lines along the axis. The ink is 1.5 pixels wide, so the test looks one pixel to each side of the middle.
        var sides = lines.Where(line => Vector2.Distance(line.A, line.B) > 30f).ToList();
        Assert.Equal(8, sides.Count);
        Assert.All(sides, line => Assert.Contains(Enumerable.Range(-1, 3), side =>
        {
            var at = (((int)((line.A.Y + line.B.Y) / 2f) * (int)Width) + (int)((line.A.X + line.B.X) / 2f) + side) * 4;
            return pixels[at] < 120 && pixels[at + 1] > 150 && pixels[at + 2] > 150;
        }));
    }
}
