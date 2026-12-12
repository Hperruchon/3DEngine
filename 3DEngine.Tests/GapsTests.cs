using ThreeDEngine.Core.Measuring;

namespace ThreeDEngine.Tests;

// ADR-0234 items 2 to 4 (phase R40, TASK-0546): the openings and the spacings of the selected body from the boxes of the
// bodies. DimensionKindTests, the file of the enforced-by field of ADR-0234, tests the window part.
//
// The scene is a bookcase of 600 x 300 x 800 with the z axis up: a left side and a right side of 18 x 300 x 800, and three
// shelves of 564 x 300 x 18 between them, at the heights 0, 300 and 600.
public class GapsTests
{
    private static readonly Gaps.Box Left = new(Guid.Parse("88000000-0000-0000-0000-000000000001"), (0, 0, 0), (18, 300, 800));
    private static readonly Gaps.Box Right = new(Guid.Parse("88000000-0000-0000-0000-000000000002"), (582, 0, 0), (600, 300, 800));
    private static readonly Gaps.Box Low = Shelf(3, 0);
    private static readonly Gaps.Box Middle = Shelf(4, 300);
    private static readonly Gaps.Box High = Shelf(5, 600);
    private static readonly IReadOnlyList<Gaps.Box> Bookcase = [Left, Right, Low, Middle, High];

    private static Gaps.Box Shelf(int n, double z) => new(Guid.Parse($"88000000-0000-0000-0000-00000000000{n}"), (18, 0, z), (582, 300, z + 18));

    private static void Near((double X, double Y, double Z) expected, (double X, double Y, double Z) actual)
        => Assert.True(Math.Abs(expected.X - actual.X) < 1e-9 && Math.Abs(expected.Y - actual.Y) < 1e-9 && Math.Abs(expected.Z - actual.Z) < 1e-9,
            $"Expected {expected}, got {actual}.");

    // Item 2: the middle shelf has an opening of 282 below and above it; it touches the two sides, so it has no opening to them.
    // Item 3: it is a board, so it has a spacing of 300 to the shelf below and to the shelf above.
    [Fact]
    public void A_Shelf_Has_Two_Openings_And_Two_Spacings()
    {
        var gaps = Gaps.Of(Middle, Bookcase, board: true);
        Assert.Equal(
            [(Dimensions.Kind.Opening, Dimensions.Axis.Z, 282.0, Low.Id), (Dimensions.Kind.Opening, Dimensions.Axis.Z, 282.0, High.Id),
             (Dimensions.Kind.Spacing, Dimensions.Axis.Z, 300.0, Low.Id), (Dimensions.Kind.Spacing, Dimensions.Axis.Z, 300.0, High.Id)],
            gaps.Select(gap => (gap.Kind, gap.Along, gap.Value, gap.Other)));

        // The line of an opening runs between the two faces at the middle of the overlap; the line of a spacing runs between the
        // two lower faces at a quarter of the overlap in x.
        Near((300, 150, 300), gaps[0].From);
        Near((300, 150, 18), gaps[0].To);
        Near((300, 150, 318), gaps[1].From);
        Near((300, 150, 600), gaps[1].To);
        Near((159, 150, 300), gaps[2].From);
        Near((159, 150, 0), gaps[2].To);
        Assert.Equal(300, gaps[3].To.Z - gaps[3].From.Z, 9);
    }

    // Item 2: a side has the inside width of the bookcase as its opening, past the shelves that touch it. Item 3: its spacing is
    // to the other side, the next equal parallel board.
    [Fact]
    public void A_Side_Has_The_Inside_Width_As_Its_Opening()
    {
        var gaps = Gaps.Of(Left, Bookcase, board: true);
        Assert.Equal(
            [(Dimensions.Kind.Opening, Dimensions.Axis.X, 564.0, Right.Id), (Dimensions.Kind.Spacing, Dimensions.Axis.X, 582.0, Right.Id)],
            gaps.Select(gap => (gap.Kind, gap.Along, gap.Value, gap.Other)));
    }

    // Item 3: a body that is not a board has no spacing; a box that does not overlap in the two other axes, and a box that touches,
    // give no opening; a box that is not equal gives no spacing.
    [Fact]
    public void Only_A_Facing_Box_Gives_A_Gap()
    {
        Assert.Equal([Dimensions.Kind.Opening, Dimensions.Kind.Opening], Gaps.Of(Middle, Bookcase, board: false).Select(gap => gap.Kind));
        var aside = new Gaps.Box(Guid.NewGuid(), (700, 0, 300), (900, 300, 318));
        Assert.Empty(Gaps.Of(aside, [new Gaps.Box(Guid.NewGuid(), (700, 400, 0), (900, 700, 18))], board: true));
        var touching = new Gaps.Box(Guid.NewGuid(), (900, 0, 300), (1000, 300, 318));
        Assert.Empty(Gaps.Of(aside, [touching], board: false));
        var thicker = new Gaps.Box(Guid.NewGuid(), (700, 0, 600), (900, 300, 625));
        Assert.Equal([Dimensions.Kind.Opening], Gaps.Of(aside, [thicker], board: true).Select(gap => gap.Kind));
        Assert.Empty(Gaps.Of(Middle, [Middle], board: true));
    }

    // Item 2: the nearest box on a side wins, also when a farther box comes first in the list.
    [Fact]
    public void The_Nearest_Box_On_A_Side_Wins()
    {
        var gaps = Gaps.Of(Low, [High, Middle], board: true);
        Assert.Equal([(282.0, Middle.Id), (300.0, Middle.Id)], gaps.Select(gap => (gap.Value, gap.Other)));
    }

    // Items 2 and 3: a rotation that takes each axis onto an axis is aligned; another rotation is not.
    [Fact]
    public void Only_A_Turn_By_Right_Angles_Is_Aligned()
    {
        var half = Math.Sqrt(0.5);
        Assert.True(Gaps.AxisAligned(1, 0, 0, 0));
        Assert.True(Gaps.AxisAligned(half, 0, 0, half));
        Assert.True(Gaps.AxisAligned(half, 0, half, 0));
        Assert.True(Gaps.AxisAligned(0, 1, 0, 0));
        Assert.False(Gaps.AxisAligned(0.9659258262890683, 0, 0, 0.25881904510252074));
        Assert.Equal(Dimensions.Axis.Z, Gaps.Thin(Middle));
        Assert.Equal(Dimensions.Axis.X, Gaps.Thin(Left));
    }
}
