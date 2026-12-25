using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;
using Client.App.Ui;
using Client.Desktop;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0257 (row R51, TASK-0573): the window draws each screw of GetScrews as lines. ADR-0257 names this file in its enforced-by
// field. The scene: a plate of 40 x 40 x 10 about the origin with a hole of 5.5 on the z axis and a screw M5 x 16 on its face +z.
[Collection(DearImGui.Collection)]
public sealed class ScrewMarksTests
{
    private static async Task<CommandResult> Applied(Design.Core.DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key = "bodyId")
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<ScrewsInfo> Screws(string head)
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var session = host.Session;
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 40, SizeZ = 10 }));
        var holed = Output(await Applied(session, new HoleCommand { BodyId = plate, FeatureId = plate, Element = "+z", X = 0, Y = 0, Z = 5, Diameter = 5.5 }));
        await Applied(session, new AddScrewCommand { BodyId = holed, HoleFeatureId = holed, HoleElement = "wall", SeatFeatureId = plate, SeatElement = "+z", Size = "M5", Length = 16, Head = head });
        return await ScrewMarks.Read(session) ?? throw new InvalidOperationException("No screws.");
    }

    private static Camera Seen()
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 25, FarPlane = 5000f };
        camera.Frame((-20, -20, -12), (20, 20, 12), 1280f / 720f);
        return camera;
    }

    // Item 1: each part of a screw is two circles of 24 lines and four lines along the axis, so a screw has 104 lines, in the
    // window. A screw with no place has no lines.
    [Theory]
    [InlineData(ScrewRecord.SocketHead)]
    [InlineData(ScrewRecord.Countersunk)]
    public async Task A_Screw_Is_Two_Cylinders_Of_Lines(string head)
    {
        var screws = await Screws(head);
        var lines = ScrewMarks.Layout(Seen(), 1280, 720, screws);
        Assert.Equal(2 * ((2 * ScrewMarks.Sides) + 4), lines.Count);
        Assert.All(lines.SelectMany(line => new[] { line.A, line.B }), point =>
            Assert.True(point.X >= 0 && point.X <= 1280 && point.Y >= 0 && point.Y <= 720, $"The point {point} is outside the window."));

        // The tip is the lowest point of the screw on the screen: z = 5 - 16 = -11 is under each other point of the screw.
        static float Lowest(IReadOnlyList<(Vector2 A, Vector2 B)> lines) => lines.Max(line => Math.Max(line.A.Y, line.B.Y));
        var tip = Lowest(lines);
        var shorter = Lowest(ScrewMarks.Layout(Seen(), 1280, 720, new ScrewsInfo([screws.Screws[0] with { Length = 8 }])));
        Assert.True(tip > shorter + 10f, $"The tip of 16 at {tip} is not under the tip of 8 at {shorter}.");

        Assert.Empty(ScrewMarks.Layout(Seen(), 1280, 720, new ScrewsInfo([screws.Screws[0] with { Frame = null, Fault = "gone" }])));
    }

    // Items 2 and 3: the window draws the lines with the marks of the constraints, and a read runs one time for each key.
    [Fact]
    public async Task The_Window_Draws_The_Lines_Of_The_Screws()
    {
        var screws = await Screws(ScrewRecord.ButtonHead);
        using var ui = new WindowUi("http://127.0.0.1:5180", Document.Millimetre);
        var lines = ScrewMarks.Layout(Seen(), 1280, 720, screws);
        for (var i = 0; i < 3; i++)
        {
            ui.ShowScrews(lines);
            ui.Frame(1f / 60f, new Vector2(1280, 720), Vector2.One, [], null, null);
        }

        Assert.True(ui.ConstraintMarksOn);
        Assert.Equal(lines.Count, ui.ScrewLinesDrawn);

        // Item 2: the switch "Constraints" hides the lines.
        void Step(params InputSample[] frame)
        {
            ui.Route(frame);
            ui.ShowScrews(lines);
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
        Assert.Equal(0, ui.ScrewLinesDrawn);

        var cache = new ScrewsCache();
        var source = new TaskCompletionSource<ScrewsInfo?>();
        Assert.Null(cache.Read("1:4", () => source.Task));
        Assert.Null(cache.Read("1:4", () => throw new InvalidOperationException("A second read of one key.")));
        source.SetResult(screws);
        Assert.Same(screws, cache.Read("1:4", () => throw new InvalidOperationException("A second read of one key.")));
        Assert.Same(screws, cache.Read("1:5", () => Task.FromResult<ScrewsInfo?>(null)));
        Assert.Equal(2, cache.Computed);
    }

    // TASK-1604: the picture has each line of the screw in its ink, at the middle of the line.
    [VulkanImageFact]
    public async Task The_Picture_Has_The_Lines_Of_The_Screw()
    {
        const uint Width = 1280, Height = 720;
        var lines = ScrewMarks.Layout(Seen(), Width, Height, await Screws(ScrewRecord.SocketHead));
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
            renderer.Update(scene, Seen(), (float)Width / Height);
            var data = UiDrawData.Empty;
            for (var frame = 0; frame < 3; frame++)
            {
                ui.ShowScrews(lines);
                data = ui.Frame(1f / 60f, new Vector2(Width, Height), Vector2.One, []);
            }

            pixels = target.Render((commandBuffer, framebuffer, extent) =>
                renderer.Record(commandBuffer, framebuffer, extent, scene, Seen(), overlay => panelRenderer.Record(overlay, extent, data, 0)));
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
