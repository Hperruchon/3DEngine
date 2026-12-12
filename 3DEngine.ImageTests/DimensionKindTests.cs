using System.Numerics;
using Engine.Contracts;
using ThreeDEngine.Core.Measuring;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Desktop;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.ImageTests;

// ADR-0234 (phase R40, TASK-0546): each dimension of the window says its kind. The window takes the bodies for the gaps of the
// selected body, draws a line for each gap, and puts its kind and its value on its plate. ADR-0234 names this file in its
// enforced-by field.
//
// The scene is the bookcase of GapsTests: two sides of 18 x 300 x 800 and three shelves of 564 x 300 x 18, with the z axis up.
[Collection(DearImGui.Collection)]
public sealed class DimensionKindTests
{
    private static readonly Vector2 Display = new(1280, 720);

    private static readonly LiveBody Left = new(Guid.Parse("89000000-0000-0000-0000-000000000001"), "Box", "Left", true);
    private static readonly LiveBody Right = new(Guid.Parse("89000000-0000-0000-0000-000000000002"), "Box", "Right", true);
    private static readonly LiveBody Low = new(Guid.Parse("89000000-0000-0000-0000-000000000003"), "Box", "Low", true);
    private static readonly LiveBody Middle = new(Guid.Parse("89000000-0000-0000-0000-000000000004"), "Box", "Middle", true);
    private static readonly LiveBody High = new(Guid.Parse("89000000-0000-0000-0000-000000000005"), "Box", "High", true);

    private static readonly Dictionary<Guid, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)> Boxes = new()
    {
        [Left.Id] = ((0, 0, 0), (18, 300, 800)),
        [Right.Id] = ((582, 0, 0), (600, 300, 800)),
        [Low.Id] = ((18, 0, 0), (582, 300, 18)),
        [Middle.Id] = ((18, 0, 300), (582, 300, 318)),
        [High.Id] = ((18, 0, 600), (582, 300, 618)),
    };

    private static readonly BodyPlacement Turned = new(0.9659258262890683, 0, 0, 0.25881904510252074, 0, 0, 0);

    private static IReadOnlyList<LiveBody> Bodies(bool lowVisible = true) => [Left, Right, Low with { Visible = lowVisible }, Middle, High];

    private static Camera Seen()
    {
        var camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 20, FarPlane = 50000f };
        camera.Frame((0, 0, 0), (600, 300, 800), Display.X / Display.Y);
        return camera;
    }

    private static (bool Board, IReadOnlyList<Gaps.Gap>? Gaps) GapsOf(Guid selected, IReadOnlyList<LiveBody> bodies, bool hiddenToo = false, Guid? turned = null)
        => DimensionOverlay.GapsOf(selected, Boxes[selected], bodies, id => Boxes[id], id => id == turned ? Turned : BodyPlacement.Identity, hiddenToo);

    // Items 2 and 3: the middle shelf is a board with two openings and two spacings; a hidden shelf gives no gap until "Hidden
    // too" is on, and then the shelf below is nearer again.
    [Fact]
    public void The_Window_Takes_The_Visible_Bodies_For_The_Gaps()
    {
        var (board, gaps) = GapsOf(Middle.Id, Bodies());
        Assert.True(board);
        Assert.Equal([(Dimensions.Kind.Opening, 282.0), (Dimensions.Kind.Opening, 282.0), (Dimensions.Kind.Spacing, 300.0), (Dimensions.Kind.Spacing, 300.0)],
            gaps!.Select(gap => (gap.Kind, gap.Value)));

        var hidden = GapsOf(Middle.Id, Bodies(lowVisible: false)).Gaps!;
        Assert.DoesNotContain(hidden, gap => gap.Other == Low.Id);
        Assert.Contains(GapsOf(Middle.Id, Bodies(lowVisible: false), hiddenToo: true).Gaps!, gap => gap.Other == Low.Id);
    }

    // Item 1: a body turned off the axes has no thickness line and no gap, and no gap goes to it.
    [Fact]
    public void A_Turned_Body_Has_No_Gap()
    {
        Assert.Equal((false, (IReadOnlyList<Gaps.Gap>?)null), GapsOf(Middle.Id, Bodies(), turned: Middle.Id));
        var gaps = GapsOf(Middle.Id, Bodies(), turned: Low.Id).Gaps!;
        Assert.DoesNotContain(gaps, gap => gap.Other == Low.Id);
    }

    // Items 1 to 3: the overlay gives the line of the thin axis of the board as "Thickness", each other line of a box as
    // "Outside", and a line for each gap with the mark Gap between the two faces on the screen.
    [Fact]
    public void Each_Line_Says_Its_Kind()
    {
        var camera = Seen();
        var (board, gaps) = GapsOf(Middle.Id, Bodies());
        var strokes = DimensionOverlay.Of(((0, 0, 0), (600, 300, 800)), Boxes[Middle.Id], camera, Display.X, Display.Y, "mm", board, gaps);
        Assert.Equal(["Outside 600 mm", "Outside 300 mm", "Outside 800 mm", "Outside 564 mm", "Outside 300 mm", "Thickness 18 mm",
            "Opening 282 mm", "Opening 282 mm", "Spacing 300 mm", "Spacing 300 mm"], strokes.Measures.Select(measured => measured.Text));
        var opening = strokes.Measures[6];
        Assert.Equal(DimensionOverlay.Mark.Gap, opening.Mark);
        var from = SketchOverlay.Segment(camera, Display.X, Display.Y, gaps![0].From, gaps[0].From)!.Value.A;
        var to = SketchOverlay.Segment(camera, Display.X, Display.Y, gaps[0].To, gaps[0].To)!.Value.A;
        Assert.True(Vector2.Distance(from, opening.Line.A) < 0.5f && Vector2.Distance(to, opening.Line.B) < 0.5f, $"The line is {opening.Line}, not {from} to {to}.");
        Assert.Equal(0f, opening.Line.Offset);
        Assert.True(MathF.Abs(Vector2.Dot(opening.Line.Normal, Vector2.Normalize(to - from))) < 1e-4f);

        // The plate of a gap is beside its line, up the screen, and at the left of a vertical line, in each direction of the line.
        foreach (var (a, b, normal) in new[] { (new Vector2(0, 0), new Vector2(10, 0), new Vector2(0, -1)), (new Vector2(10, 0), new Vector2(0, 0), new Vector2(0, -1)),
            (new Vector2(0, 0), new Vector2(0, 10), new Vector2(-1, 0)), (new Vector2(0, 10), new Vector2(0, 0), new Vector2(-1, 0)) })
            Assert.Equal(normal, DimensionOverlay.Across(a, b).Normal);
    }

    // Item 1: the plate of a gap is its kind and its value; a plate of the whole has no word
    // "Overall"; a plate of the selected body keeps its name.
    [Fact]
    public void A_Plate_Gives_The_Kind_First()
    {
        var camera = Seen();
        var (board, gaps) = GapsOf(Middle.Id, Bodies());
        var strokes = DimensionOverlay.Of(((0, 0, 0), (600, 300, 800)), Boxes[Middle.Id], camera, Display.X, Display.Y, "mm", board, gaps);
        using var ui = new DesktopUi("http://127.0.0.1:5180", Document.Millimetre);
        for (var frame = 0; frame < 3; frame++)
            ui.Frame(1f / 60f, Display, Vector2.One, Bodies(), Middle.Id, dimensions: strokes);
        var texts = ui.DimensionPlates.Select(plate => plate.Text).ToList();
        Assert.Contains("Outside 600 mm", texts);
        Assert.Contains("Middle · Thickness 18 mm", texts);
        Assert.Equal(2, texts.Count(text => text == "Opening 282 mm"));
        Assert.Equal(2, texts.Count(text => text == "Spacing 300 mm"));
        Assert.DoesNotContain(texts, text => text.Contains("Overall", StringComparison.Ordinal));
        Assert.Equal(4, ui.DimensionPlates.Count(plate => plate.Mark == DimensionOverlay.Mark.Gap));
        Assert.All(ui.DimensionPlates.Where(plate => plate.Mark == DimensionOverlay.Mark.Gap), plate => Assert.Contains(plate.Text.Split(' ')[0], new[] { "Opening", "Spacing" }));
    }
}
