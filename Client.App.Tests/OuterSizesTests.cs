using System.Numerics;
using Design.Core.Queries;
using Client.Core.Models;
using Client.App;
using Client.App.Ui;
using Client.Vulkan;

namespace Client.App.Tests;

// ADR-0125 (phase R20c, TASK-0352): each dimension says what it measures, on a plate outside the outline of its box, and no
// plate goes under the status line, the ring or the history arc. The scene is the niche of the UX test of 2026-11-10: a
// panel "Cote gauche" of 18 by 400 by 800 at the left of a whole of 3400 by 400 by 2350, with the z axis up, at 1280 by 720.
// ADR-0125 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class OuterSizesTests
{
    private static readonly Vector2 Display = new(1280, 720);

    private static readonly LiveBody Panel = new(Guid.Parse("72000000-0000-0000-0000-000000000001"), "Extrude", "Cote gauche", true);
    private static readonly LiveBody Unnamed = new(Guid.Parse("72000000-0000-0000-0000-000000000002"), "Box", null, true);
    private static readonly Guid Sketch = Guid.Parse("72000000-0000-0000-0000-000000000003");

    private static readonly ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) Whole = ((0, 0, 0), (3400, 400, 2350));
    private static readonly ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) Board = ((1300, 0, 700), (1318, 400, 1500));

    private static readonly IReadOnlyList<HistoryStep> Steps =
    [
        new(Panel.Id, "Extrude", "Cote gauche", GetFeaturesQueryHandler.Correct, null, HistoryTap.SelectBody),
        new(Sketch, "CreateSketch", "Profile on XZ", GetFeaturesQueryHandler.Correct, null, HistoryTap.EditSketch, MadeFrom: true),
    ];

    private static Camera Camera()
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 20, FarPlane = 50000f };
        camera.Frame(Whole.Min, Whole.Max, Display.X / Display.Y);
        return camera;
    }

    private static Vector2? Pixel(Camera camera, (double X, double Y, double Z) point)
        => SketchOverlay.Segment(camera, Display.X, Display.Y, point, point)?.A;

    private static Vector2 Centre(Camera camera, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) box)
        => Pixel(camera, ((box.Min.X + box.Max.X) / 2, (box.Min.Y + box.Max.Y) / 2, (box.Min.Z + box.Max.Z) / 2))!.Value;

    // The frame of the window with the dimensions on, the panel selected, its ring and its history arc.
    private static (AppWindow Ui, DimensionOverlay.Strokes Strokes, Camera Camera) Shown(LiveBody selected, Vector2? display = null)
    {
        var size = display ?? Display;
        var camera = Camera();
        // ADR-0234 item 1 (TASK-0546): the side is a board, so the line of its thin axis says "Thickness".
        var strokes = DimensionOverlay.Of(Whole, Board, camera, size.X, size.Y, "mm", board: true);
        var ui = new AppWindow(Design.Contracts.Document.Millimetre);
        ui.Pieces.PartFold.Open = true;
        LiveBody[] bodies = [selected, new(Guid.Parse("72000000-0000-0000-0000-000000000009"), "Extrude", "Fond", true)];
        for (var frame = 0; frame < 3; frame++)
            ui.Frame(1f / 60f, size, Vector2.One, bodies, selected.Id, dimensions: strokes, history: Steps);
        return (ui, strokes, camera);
    }

    private static bool Overlap(Vector4 a, Vector4 b) => a.X < b.Z && a.Z > b.X && a.Y < b.W && a.W > b.Y;

    // Items 1 and 2: a plate of the selected body gives its name, or the words of a part with no number; each has the
    // colour of its box. ADR-0234 item 1 (TASK-0546): each value says its kind first, and a plate of the whole has no word
    // "Overall"; the line of the thin axis of a board says "Thickness".
    [Fact]
    public void Each_Plate_Names_What_It_Measures()
    {
        using var named = Shown(Panel).Ui;
        Assert.Equal(
            ["Outside 3400 mm", "Outside 400 mm", "Outside 2350 mm", "Cote gauche · Thickness 18 mm", "Cote gauche · Outside 400 mm", "Cote gauche · Outside 800 mm"],
            named.Pieces.OuterSizes.Plates.Select(plate => plate.Text));

        using var unnamed = Shown(Unnamed).Ui;
        Assert.Equal(
            ["Outside 3400 mm", "Outside 400 mm", "Outside 2350 mm", "a part · Thickness 18 mm", "a part · Outside 400 mm", "a part · Outside 800 mm"],
            unnamed.Pieces.OuterSizes.Plates.Select(plate => plate.Text));
    }
}
