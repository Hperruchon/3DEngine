using System.Numerics;
using Client.Core.Input;
using Client.Core.Measuring;
using Client.Core.Models;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// The dimension overlay of the desktop (ADR-0056, TASK-0178) with the library and no GPU: the toggles of the panel take a
// tap and a click and are off at each start, the line of the size shows with the dimensions only, and the strokes of the
// overall box and of the selected body.
[Collection(DearImGui.Collection)]
public class DimensionOverlayTests
{
    private static readonly LiveBody[] Bodies =
    [
        new(Guid.Parse("11111111-0000-0000-0000-000000000000"), "Box", null, true),
        new(Guid.Parse("22222222-0000-0000-0000-000000000000"), "Box", null, true),
    ];

    private const string Size = "Size 1200 x 18 x 370 mm\nThickness 18 mm";

    // Items 4 and 6: the overall box gives three dimensions with the unit, and the selected body gives the same set with its
    // mark. ADR-0125 item 3 (TASK-0352): each one is a measured edge, a unit normal and an offset past the outline of its box.
    [Fact]
    public void A_Box_Gives_Three_Dimensions()
    {
        var camera = new Camera { FarPlane = 20000f };
        ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) overall = ((0, 0, 0), (1200, 1900, 370));
        camera.Frame(overall.Min, overall.Max, 1280f / 720f);
        ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) board = ((0, 480, 0), (1200, 498, 370));

        var strokes = DimensionOverlay.Of(overall, board, camera, 1280, 720, "mm");

        Assert.Equal(
            ["Outside 1200 mm", "Outside 1900 mm", "Outside 370 mm", "Outside 1200 mm", "Outside 18 mm", "Outside 370 mm"],
            strokes.Measures.Select(measured => measured.Text));
        // ADR-0234 item 1 (TASK-0546): for a selected board, the line of its thin axis says "Thickness"; the whole has no thickness.
        Assert.Equal(
            ["Outside 1200 mm", "Outside 1900 mm", "Outside 370 mm", "Outside 1200 mm", "Thickness 18 mm", "Outside 370 mm"],
            DimensionOverlay.Of(overall, board, camera, 1280, 720, "mm", board: true).Measures.Select(measured => measured.Text));
        Assert.Equal(
            [.. Enumerable.Repeat(DimensionOverlay.Mark.Overall, 3), .. Enumerable.Repeat(DimensionOverlay.Mark.Selected, 3)],
            strokes.Measures.Select(measured => measured.Mark));
        Assert.All(strokes.Measures, measured => Assert.True(float.IsFinite(measured.Line.A.X) && float.IsFinite(measured.Line.B.Y)
            && Math.Abs(measured.Line.Normal.Length() - 1f) < 1e-4f && measured.Line.Offset >= EdgeValues.Gap));
        Assert.Empty(DimensionOverlay.Of(null, null, camera, 1280, 720, "mm").Measures);
    }

    private static bool Overlap(Vector4 a, Vector4 b) => a.X < b.Z && a.Z > b.X && a.Y < b.W && a.W > b.Y;
}
