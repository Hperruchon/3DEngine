using System.Numerics;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// The dimension overlay of the desktop (ADR-0056, TASK-0178) with the library and no GPU: the toggles of the panel take a
// tap and a click and are off at each start, the line of the size shows with the dimensions only, and the strokes of the
// overall box and of the selected body.
[Collection(DearImGui.Collection)]
public class DimensionOverlayTests
{
    private static readonly Vector2 Display = new(1280, 720);

    // ADR-0131 items 1 and 3 (phase R18k, TASK-0360): on this portrait display, with a selected body, "Dimensions" is a segment
    // of the ring and "Hidden too" is a row of the rows under the part; with no selection both are check boxes of the panel.
    // Until TASK-0360 the panel kept the toggles with a selected body on a portrait display.
    private static readonly Vector2 Portrait = new(720, 1280);

    private static readonly LiveBody[] Bodies =
    [
        new(Guid.Parse("11111111-0000-0000-0000-000000000000"), "Box", null, true),
        new(Guid.Parse("22222222-0000-0000-0000-000000000000"), "Box", null, true),
    ];

    private static readonly Guid Selected = Bodies[0].Id;

    // A selection that names no live body: the panel shows, as with no selection.
    private static readonly Guid NoBody = Guid.Empty;

    private const string Size = "Size 1200 x 18 x 370 mm\nThickness 18 mm";

    private static void Step(DesktopUi ui, params InputSample[] frame) => StepWith(ui, Selected, frame);

    private static void StepWith(DesktopUi ui, Guid? selection, params InputSample[] frame)
    {
        ui.Route(frame);
        ui.Frame(1f / 60f, Portrait, Vector2.One, Bodies, selection, size: Size, ringCentre: Portrait / 2f, ringBody: 120f);
    }

    private static DesktopUi Opened(Guid? selection = null)
    {
        var ui = new DesktopUi("http://127.0.0.1:5180", Engine.Contracts.Document.Millimetre);
        StepWith(ui, selection ?? Selected);
        StepWith(ui, selection ?? Selected);
        return ui;
    }

    private static PointerSample Pointer(DeviceKind kind, (double X, double Y) at, PointerPhase phase)
        => new(kind, 1, kind == DeviceKind.Mouse ? 0UL : 3UL, at.X, at.Y, 1,
            kind == DeviceKind.Mouse ? PointerButtons.Left : PointerButtons.None, KeyModifiers.None, phase, 0);

    // ADR-0246 item 8 (phase P25, TASK-0559): on this portrait display "Remove" takes the place of "Dimensions" on the ring, so the
    // net of the views turns the dimensions on and off with a selected body. Until TASK-0559 the segment of the ring did.
    private static void ToggleDimensions(DesktopUi ui, DeviceKind kind)
    {
        ui.OpenViews();
        Step(ui);
        Step(ui);
        Tap(ui, kind, DesktopUi.DimensionsLabel);
        Tap(ui, kind, DesktopUi.ViewsLabel);
        Step(ui);
    }

    private static void Tap(DesktopUi ui, DeviceKind kind, string label, Guid? selection = null)
    {
        var rectangle = ui.ItemRectangle(label) ?? throw new InvalidOperationException($"The window has no control {label}.");
        var at = ((rectangle.X + rectangle.Z) / 2.0, (rectangle.Y + rectangle.W) / 2.0);
        StepWith(ui, selection ?? Selected, Pointer(kind, at, PointerPhase.Down));
        StepWith(ui, selection ?? Selected, Pointer(kind, at, PointerPhase.Up));
        StepWith(ui, selection ?? Selected);
        StepWith(ui, selection ?? Selected);
    }

    // Item 2: the toggles are off at each start, a tap and a click change each one, and Hidden too waits for Dimensions.
    // ADR-0131 items 1 and 3 (phase R18k, TASK-0360): with no selection the check boxes of the panel take the tap; with a
    // selected body the segment "Dimensions" of the ring and the row "Hidden too" take it, and the row shows only while the
    // dimensions show. ADR-0174 item 5 (TASK-0419): with no selection the two switches of the net of the views take the tap.
    [Theory]
    [InlineData(DeviceKind.Mouse)]
    [InlineData(DeviceKind.Touch)]
    public void The_Toggles_Are_Off_At_The_Start_And_Take_A_Tap_And_A_Click(DeviceKind kind)
    {
        using var ui = Opened(NoBody);
        // A new window of Dear ImGui takes no tap in its first frame.
        ui.OpenViews();
        StepWith(ui, NoBody);
        StepWith(ui, NoBody);
        Assert.False(ui.ShowDimensions);
        Assert.False(ui.HiddenToo);

        Tap(ui, kind, DesktopUi.HiddenTooLabel, NoBody);
        Assert.False(ui.HiddenToo);
        Tap(ui, kind, DesktopUi.DimensionsLabel, NoBody);
        Assert.True(ui.ShowDimensions);
        Tap(ui, kind, DesktopUi.HiddenTooLabel, NoBody);
        Assert.True(ui.HiddenToo);
        Tap(ui, kind, DesktopUi.HiddenTooLabel, NoBody);
        Assert.False(ui.HiddenToo);
        Tap(ui, kind, DesktopUi.DimensionsLabel, NoBody);
        Assert.False(ui.ShowDimensions);
        Assert.True(ui.ViewsOpen);
        Tap(ui, kind, DesktopUi.ViewsLabel, NoBody);

        Step(ui);
        Step(ui);
        Assert.Null(ui.ItemRectangle(DesktopUi.HiddenTooItem));
        Assert.DoesNotContain(DesktopUi.DimensionsLabel, ui.RingLabels);
        ToggleDimensions(ui, kind);
        Assert.True(ui.ShowDimensions);
        Tap(ui, kind, DesktopUi.HiddenTooItem);
        Assert.True(ui.HiddenToo);
        ToggleDimensions(ui, kind);
        Assert.False(ui.ShowDimensions);
        Assert.Null(ui.ItemRectangle(DesktopUi.HiddenTooItem));
    }

    // Item 2 and ADR-0027 item 6: each toggle is at least 44 pixels high and inside the panel. ADR-0174 item 5 (TASK-0419): inside
    // the net of the views, on the row of "Lines". ADR-0131 item 3 (phase R18k,
    // TASK-0360): with a selected body, the row "Hidden too" is at least 44 pixels high and inside the rows and the display.
    [Fact]
    public void Each_Toggle_Is_At_Least_44_Pixels_High_And_Inside_The_Panel()
    {
        using var ui = Opened(NoBody);
        // A new window of Dear ImGui takes no tap in its first frame.
        ui.OpenViews();
        StepWith(ui, NoBody);
        StepWith(ui, NoBody);
        var lines = ui.ItemRectangle(DesktopUi.LinesItem) ?? throw new InvalidOperationException("The net has no Lines.");
        foreach (var label in new[] { DesktopUi.DimensionsLabel, DesktopUi.HiddenTooLabel })
        {
            var rectangle = ui.ItemRectangle(label) ?? throw new InvalidOperationException($"The panel has no control {label}.");
            Assert.True(rectangle.W - rectangle.Y >= DesktopUi.MinimumControlHeight, $"{label} is {rectangle.W - rectangle.Y} pixels high.");
            Assert.True(rectangle.X >= 0 && rectangle.Z <= Portrait.X && rectangle.Y == lines.Y && rectangle.W == lines.W, $"{label} at {rectangle} is not on the row of Lines {lines} in the display.");
        }

        Tap(ui, DeviceKind.Mouse, DesktopUi.ViewsLabel, NoBody);
        ui.ShowDimensionsOn();
        Step(ui);
        Step(ui);
        var row = ui.ItemRectangle(DesktopUi.HiddenTooItem) ?? throw new InvalidOperationException("The rows have no row Hidden too.");
        var rows = ui.RowsArea ?? throw new InvalidOperationException("No rows.");
        Assert.True(row.W - row.Y >= DesktopUi.MinimumControlHeight, $"The row Hidden too is {row.W - row.Y} pixels high.");
        Assert.True(row.X >= rows.X && row.Z <= rows.Z && row.Y >= rows.Y && row.W <= rows.W, $"The row Hidden too at {row} is not inside the rows {rows}.");
        Assert.True(row.X >= 0 && row.Z <= Portrait.X && row.W <= Portrait.Y, $"The row Hidden too at {row} leaves the display.");
    }

    // Item 6: the line of the size of the selected body shows while the dimensions show, and not before. ADR-0131 item 1
    // (phase R18k, TASK-0360): the line is in the rows, and the segment "Dimensions" of the ring turns the dimensions on.
    [Fact]
    public void The_Size_Of_The_Selected_Body_Shows_With_The_Dimensions_Only()
    {
        using var ui = Opened();
        Assert.Null(ui.ItemRectangle(DesktopUi.SizeLabel));

        ToggleDimensions(ui, DeviceKind.Mouse);

        Assert.NotNull(ui.ItemRectangle(DesktopUi.SizeLabel));
    }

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

    // Item 6 (Q1 A): the size and the thickness of the selected body for the panel.
    [Fact]
    public void The_Size_Text_Gives_The_Extents_And_The_Thickness()
    {
        Assert.Equal(Size, DimensionOverlay.SizeText(((0, 0, 0), (1200, 18, 370)), null, "mm"));
        Assert.Equal("Size 1200 x 200 x 370 mm\nThickness 18 mm", DimensionOverlay.SizeText(((0, 0, 0), (1200, 200, 370)), -18, "mm"));
    }

    // The camera of the image test of the shelf (DimensionImageTests), with no GPU.
    private static Camera ShelfCamera(((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) shelf)
    {
        var camera = new Camera { YawDegrees = 30, PitchDegrees = 20, Distance = 40 };
        camera.FarPlane = camera.FarPlaneFor(shelf.Min, shelf.Max);
        camera.Frame(shelf.Min, shelf.Max, 1280f / 720f);
        camera.YawDegrees = 35;
        camera.Distance *= 1.3;
        return camera;
    }

    private static bool Overlap(Vector4 a, Vector4 b) => a.X < b.Z && a.Z > b.X && a.Y < b.W && a.W > b.Y;

    // Finding V79 of the codebase review of 2026-11-05 (TASK-0181): with the camera of the image test, the labels of the
    // thin board are near each other. The window places their plates apart and inside the window (ADR-0125, TASK-0352).
    [Fact]
    public void The_Labels_Of_A_Thin_Board_Do_Not_Overlap()
    {
        using var ui = Opened();
        ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) shelf = ((-18, 0, 0), (1200, 1900, 650));
        ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) board = ((0, 280, 18), (1200, 298, 388));
        var strokes = DimensionOverlay.Of(shelf, board, ShelfCamera(shelf), Display.X, Display.Y, "mm");

        ui.Frame(1f / 60f, Display, Vector2.One, Bodies, Selected, dimensions: strokes, size: Size);

        var plates = ui.DimensionPlates;
        Assert.Equal(strokes.Measures.Count, plates.Count);
        for (var i = 0; i < plates.Count; i++)
        {
            var plate = plates[i].Plate;
            Assert.True(plate.X >= 0 && plate.Y >= 0 && plate.Z <= Display.X && plate.W <= Display.Y, $"{plates[i].Text} at {plate} leaves the window.");
            for (var j = 0; j < i; j++)
                Assert.False(Overlap(plate, plates[j].Plate), $"{plates[i].Text} meets {plates[j].Text}.");
        }
    }

    // V79: the placement moves a label that meets an earlier one, and keeps each label inside the window.
    [Fact]
    public void The_Placement_Moves_A_Label_Apart_And_Into_The_Window()
    {
        static Vector2 Size(string _) => new(100, 20);
        DimensionOverlay.Label[] labels =
        [
            new(new Vector2(500, 300), "A", DimensionOverlay.Mark.Overall),
            new(new Vector2(510, 305), "B", DimensionOverlay.Mark.Overall),
            new(new Vector2(1250, 715), "C", DimensionOverlay.Mark.Selected),
            new(new Vector2(-40, -10), "D", DimensionOverlay.Mark.Selected),
        ];

        var placed = DimensionOverlay.Place(labels, Size, Display);

        Assert.Equal(new Vector2(500, 300), placed[0].At);
        Assert.Equal(new Vector2(510, 322), placed[1].At);
        Assert.Equal(new Vector2(1180, 700), placed[2].At);
        Assert.Equal(new Vector2(0, 0), placed[3].At);
    }

    // Finding V80 of the codebase review of 2026-11-05 (TASK-0181): the camera of the review is close to the shelf, so the
    // dimension line of X runs out of the window. Its label is at the middle of the part inside the window.
    // ADR-0125 item 3 (TASK-0352): the measured edge is the part inside the window.
    [Fact]
    public void A_Label_Is_At_The_Middle_Of_The_Part_Of_Its_Line_In_The_Window()
    {
        var camera = new Camera { Target = (600, 0, 650), Distance = 300, YawDegrees = 80, PitchDegrees = 10, FarPlane = 20000f };

        var strokes = DimensionOverlay.Of(((0, 0, 0), (1200, 1900, 650)), null, camera, Display.X, Display.Y, "mm");

        var x = Assert.Single(strokes.Measures, measured => measured.Text == "Outside 1200 mm");
        var middle = (x.Line.A + x.Line.B) / 2f;
        Assert.True(middle.X is >= 0 and <= 1280 && middle.Y is >= 0 and <= 720, $"The middle of the edge of X is at {middle}.");
        Assert.Equal((new Vector2(0, 10), new Vector2(100, 10)), DimensionOverlay.Inside(new Vector2(-100, 10), new Vector2(100, 10), 1280, 720));
        Assert.Null(DimensionOverlay.Inside(new Vector2(-100, -10), new Vector2(-50, -20), 1280, 720));
    }
}
