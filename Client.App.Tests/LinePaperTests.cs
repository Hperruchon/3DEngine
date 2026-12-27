using System.Numerics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;
using Client.Desktop;
using Client.App.Ui;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0166 (phase R30a, TASK-0406): the lines of the sheet in a flat view of the window, and the switch "Lines" in the net of
// the views and on the key L. ADR-0166 names this file in its enforced-by field. The tests with no GPU check the frame, the
// strokes, the dashes, the read off the frame thread and the switch; the picture checks the paper, the ink and the dashes.
[Collection(DearImGui.Collection)]
public sealed class LinePaperTests
{
    private const uint Width = 1280;
    private const uint Height = 720;

    private static readonly LiveBody Body = new(Guid.Parse("7b000000-0000-0000-0000-000000000001"), "Plate", "Extrude", true);

    private static void Frame(AppWindow ui, Vector2 display, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [Body], null, new DocumentLine("plate", null));
    }

    // The plate of 2026-11-17: 60 x 40 x 10 from a sketch on XY, with a through-hole of radius 8 at (20, 20).
    private static async Task<Guid> Plate(DesignHost host)
    {
        async Task<Guid> Applied(Command command, string output)
        {
            var result = await host.Session.Apply(command);
            Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
            return result.Outputs.TryGet<Guid>(output, out var id) ? id : throw new InvalidOperationException($"No output {output}.");
        }

        var sketch = await Applied(new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        var points = new List<Guid>();
        foreach (var (x, y) in new[] { (0.0, 0.0), (60.0, 0.0), (60.0, 40.0), (0.0, 40.0) })
            points.Add(await Applied(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId"));
        for (var i = 0; i < 4; i++)
            await Applied(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % 4] }, "lineId");
        var plate = await Applied(new ExtrudeCommand { SketchId = sketch, Distance = 10 }, "bodyId");
        var tool = await Applied(new CreateCylinderCommand { Radius = 8, Height = 20 }, "bodyId");
        tool = await Applied(new TranslateCommand { BodyId = tool, Dx = 20, Dy = 20, Dz = 5 }, "bodyId");
        return await Applied(new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = tool }, "bodyId");
    }

    // Criterion C1 of the design file: the front view of the plate with "Lines" on. The paper is light where the shaded plate
    // was, each visible line is ink, and each wall of the hole is a dashed line of ink and paper. With "Lines" off, the same
    // place shows the shaded plate, not the paper.
    [VulkanImageFact]
    public async Task The_Front_View_Of_The_Plate_Shows_The_Lines_Of_The_Sheet()
    {
        var messagesBefore = GraphicsDevice.ValidationMessageCount;
        using var host = new DesignHost(new ManifoldGeometryBackend());
        await Plate(host);
        var display = new Vector2(Width, Height);
        using var ui = new AppWindow(Document.Millimetre);
        var scene = SessionScene.Create();
        var camera = scene.Cameras[0];
        byte[] lined, shaded;
        IReadOnlyList<ViewLines.Stroke> strokes;

        using (var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true))
        {
            using var target = new OffscreenTarget(device, new VkExtent2D(Width, Height));
            using var renderer = new SceneRenderer(device, target.RenderPass, new HostedSession(host));
            using var panelRenderer = new UiRenderer(device, target.RenderPass);
            var (atlasWidth, atlasHeight, rgba) = ui.FontAtlas();
            ui.SetFontTexture(panelRenderer.CreateTexture(atlasWidth, atlasHeight, rgba));
            renderer.Update(scene, camera, (float)Width / Height);
            for (var frame = 0; frame < 2; frame++)
                ui.Frame(1f / 60f, display, Vector2.One, renderer.LiveBodies);
            camera.ShowFlat(FlatView.Front);
            var box = renderer.Bounds ?? throw new InvalidOperationException("No bounds.");
            camera.Frame(box.Min, box.Max, (float)Width / Height, ui.FreePart());
            renderer.Update(scene, camera, (float)Width / Height);

            var frameOf = ViewLines.FrameOf(camera)!;
            var read = await host.Session.Query<ViewLinesInfo>(ViewLines.Query(frameOf));
            strokes = ViewLines.Of(read.Result!, camera, Width, Height);

            byte[] Picture(IReadOnlyList<ViewLines.Stroke>? lines)
            {
                ui.Pieces.LinePaper.Show(lines);
                var data = ui.Frame(1f / 60f, display, Vector2.One, renderer.LiveBodies);
                return target.Render((commandBuffer, framebuffer, frameExtent) =>
                    renderer.Record(commandBuffer, framebuffer, frameExtent, scene, camera,
                        overlay => panelRenderer.Record(overlay, frameExtent, data, 0), null));
            }

            lined = Picture(strokes);
            shaded = Picture(null);
        }

        var picture = Save(lined, "flat-view-lines.png");
        Save(shaded, "flat-view-shaded.png");
        Assert.True(GraphicsDevice.ValidationMessageCount == messagesBefore,
            $"The validation layer gave {GraphicsDevice.ValidationMessageCount - messagesBefore} messages.");

        Vector2 Pixel((double X, double Y, double Z) point)
            => (SketchOverlay.Segment(camera, Width, Height, point, point) ?? throw new InvalidOperationException("No pixel.")).A;
        (byte R, byte G, byte B) At(byte[] pixels, Vector2 p)
        {
            var index = (((int)MathF.Round(p.Y) * (int)Width) + (int)MathF.Round(p.X)) * 4;
            return (pixels[index], pixels[index + 1], pixels[index + 2]);
        }

        static bool Near((byte R, byte G, byte B) a, uint abgr)
            => Math.Abs(a.R - (int)(abgr & 0xFF)) <= 24 && Math.Abs(a.G - (int)((abgr >> 8) & 0xFF)) <= 24 && Math.Abs(a.B - (int)((abgr >> 16) & 0xFF)) <= 24;

        // Six lines: four visible lines of the plate and the two hidden walls of the hole; and the axis of the hole (finding
        // E220, TASK-0410).
        Assert.Equal(4, strokes.Count(stroke => stroke.Visible && !stroke.Centre));
        Assert.Equal(2, strokes.Count(stroke => !stroke.Visible));
        Assert.Equal(1, strokes.Count(stroke => stroke.Centre));

        // The plate fills 0.9 of the free part on its tighter side (ADR-0166 item 4).
        var (left, right) = (Pixel((0, 0, 5)), Pixel((60, 0, 5)));
        var free = ui.FreePart();
        var freeWidth = (free.X1 - free.X0) / 2 * Width;
        Assert.True(right.X - left.X > 0.85 * freeWidth, $"The picture {picture}: the plate is {right.X - left.X} pixels wide in a free part of {freeWidth}.");

        // Inside the plate, away from each line: paper with the lines, the shaded plate without them.
        var inside = Pixel((44, 0, 5));
        Assert.True(Near(At(lined, inside), Theme.Paper), $"The picture {picture}: {At(lined, inside)} at {inside} is not the paper.");
        Assert.False(Near(At(shaded, inside), Theme.Paper), $"The shaded picture: {At(shaded, inside)} at {inside} is the paper.");

        // The bottom edge and the left edge are ink, solid along their middle part.
        foreach (var (from, to) in new[] { ((10.0, 0.0, 0.0), (50.0, 0.0, 0.0)), ((0.0, 0.0, 2.0), (0.0, 0.0, 8.0)) })
        {
            var (a, b) = (Pixel(from), Pixel(to));
            for (var t = 0f; t <= 1f; t += 0.05f)
            {
                var p = Vector2.Lerp(a, b, t);
                Assert.True(Darkest(lined, p) is var ink && Near(ink, Theme.Ink), $"The picture {picture}: the visible line at {p} is {ink}.");
            }
        }

        // Each wall of the hole is dashed: along it, some pixels are dark and some are paper. A line of 1 pixel between two
        // pixels gives each of them about half of the ink, so a dark pixel is darker than the middle of the ink and the paper.
        // A wall is vertical, so the darkest pixel is taken across it only: a block of 3 by 3 made each dash 2 pixels longer
        // and each gap of 4 pixels 2 pixels shorter, and the count of the paper depended on the place of the dashes. ADR-0174
        // (TASK-0419) gave the plate a larger frame, and that count fell to 32 of 168 at x = 12.
        foreach (var x in new[] { 12.0, 28.0 })
        {
            var (a, b) = (Pixel((x, 0, 0.5)), Pixel((x, 0, 9.5)));
            var samples = Enumerable.Range(0, (int)Vector2.Distance(a, b)).Select(i => Vector2.Lerp(a, b, i / Vector2.Distance(a, b))).ToList();
            var ink = samples.Count(p => DarkestAcross(lined, p) is var c && c.R + c.G + c.B < 550);
            var paper = samples.Count(p => Near(DarkestAcross(lined, p), Theme.Paper));
            Assert.True(ink > samples.Count / 4 && paper > samples.Count / 5, $"The picture {picture}: the wall at x = {x} has {ink} ink and {paper} paper of {samples.Count}.");
        }

        // Finding E220 (TASK-0410): the axis of the hole at x = 20 is a chain past the plate: ink and paper along it, and ink
        // 2 mm under the bottom edge.
        var (axisLow, axisHigh) = (Pixel((20, 0, 0.5)), Pixel((20, 0, 9.5)));
        var axis = Enumerable.Range(0, (int)Vector2.Distance(axisLow, axisHigh)).Select(i => Vector2.Lerp(axisLow, axisHigh, i / Vector2.Distance(axisLow, axisHigh))).ToList();
        var axisInk = axis.Count(p => Darkest(lined, p) is var c && c.R + c.G + c.B < 550);
        var axisPaper = axis.Count(p => Near(Darkest(lined, p), Theme.Paper));
        Assert.True(axisInk > axis.Count / 2 && axisPaper > 0, $"The picture {picture}: the axis has {axisInk} ink and {axisPaper} paper of {axis.Count}.");
        Assert.True(Enumerable.Range(1, 4).Any(i => Darkest(lined, Pixel((20, 0, -0.5 * i))) is var c && c.R + c.G + c.B < 550), $"The picture {picture}: the axis does not go past the bottom edge.");

        // The darkest pixel within one pixel across, so a line of 1 pixel between two pixels is found.
        // The darkest of a pixel and its left and right neighbours.
        (byte R, byte G, byte B) DarkestAcross(byte[] pixels, Vector2 p)
            => new[] { -1, 0, 1 }.Select(dx => At(pixels, p + new Vector2(dx, 0))).MinBy(c => c.R + c.G + c.B);

        (byte R, byte G, byte B) Darkest(byte[] pixels, Vector2 p)
        {
            var best = At(pixels, p);
            for (var dx = -1; dx <= 1; dx++)
            {
                for (var dy = -1; dy <= 1; dy++)
                {
                    var c = At(pixels, p + new Vector2(dx, dy));
                    if (c.R + c.G + c.B < best.R + best.G + best.B)
                        best = c;
                }
            }

            return best;
        }
    }

    private static string Save(byte[] pixels, string name)
    {
        var folder = Environment.GetEnvironmentVariable("IMAGE_TEST_OUTPUT") is { Length: > 0 } output
            ? output
            : Path.Combine(AppContext.BaseDirectory, "pictures");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        Png.Write(path, (int)Width, (int)Height, pixels);
        return path;
    }
}
