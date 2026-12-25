using Design.Core.Drawing;
using Design.Kernel;

namespace Design.Tests.Drawing;

// ADR-0169 items 2 and 3 (phase R30h), and finding E222 of the codebase review of 2026-11-18 (b) (TASK-0445): the frame of a
// section of a parent of another length than 1, and the cut of a section by a plane (ADR-0057 item 10). PlaneCutTests holds
// the part that stays, the cap and the exact split points. SheetSectionTests holds the lines and the hatch on the paper.
public sealed class SectionCutTests
{
    private static readonly Guid View = Guid.Parse("5ec710aa-0000-0000-0000-000000000000");

    private static Vector3R V(long x, long y, long z) => new(x, y, z);

    // ADR-0169 item 2: a parent with the right (3, 4, 0) and the up (0, 0, 5) has the length 5. The right and the up of each
    // section of it have the length 5 too, so a section keeps the scale of its parent.
    [Fact]
    public void A_Section_Has_The_Length_Of_Its_Parent_In_Each_Look()
    {
        var (right, up, across) = (V(3, 4, 0), V(0, 0, 5), V(-4, 3, 0));
        var parent = new ViewFrame(right, up, V(4, -3, 0));

        Assert.Equal(new ViewFrame(across, up, right), SectionCut.Frame(parent, "left"));
        Assert.Equal(new ViewFrame(-across, up, -right), SectionCut.Frame(parent, "right"));
        Assert.Equal(new ViewFrame(right, across, up), SectionCut.Frame(parent, "down"));
        Assert.Equal(new ViewFrame(right, -across, -up), SectionCut.Frame(parent, "up"));
    }

    // ADR-0057 item 10: the point of a cut plane can be far from the solid. The cut of a box of 20 at z = 3 through the point
    // (100, 0, 3) is closed by its cap.
    [Fact]
    public void A_Cut_Through_A_Point_Far_From_The_Solid_Is_Closed()
    {
        var cut = SectionCut.Apply(KernelSolid.Box(Guid.NewGuid(), 20, 20, 20), V(100, 0, 3), ViewFrame.Of(StandardView.Top), View)!;

        Assert.True(Brep.Of(cut).Valid);
        Assert.Equal((Rational)(20 * 20 * 13), cut.Volume());
    }

    // ADR-0057 item 10: two opposite edges on the plane cancel also where one lies on a part of the other. The subtract of a square
    // hole leaves the top face of the plate in pieces, and each side of the plate stays whole. A cut on that face changes nothing,
    // and it has no cap.
    [Fact]
    public void A_Cut_On_A_Face_In_Pieces_Has_No_Cap()
    {
        var plate = PlanarBoolean.Subtract(KernelSolid.Box(Guid.NewGuid(), 10, 10, 2), KernelSolid.Box(Guid.NewGuid(), 4, 4, 4))!;

        var cut = SectionCut.Apply(plate, V(0, 0, 1), ViewFrame.Of(StandardView.Top), View)!;

        Assert.Equal(plate.Polygons, cut.Polygons);
    }

    // ADR-0057 item 10: two edges on one line with a gap between them give two walls of the cap. A slot of 4 cuts a plate of 10 by 4
    // by 2 into two pieces. The faces of the slot go first, so the walls of one piece do not bound the other one.
    [Fact]
    public void A_Cut_Of_Two_Pieces_With_A_Gap_Is_Closed()
    {
        var pieces = PlanarBoolean.Subtract(KernelSolid.Box(Guid.NewGuid(), 10, 4, 2), KernelSolid.Box(Guid.NewGuid(), 4, 6, 4))!;

        var cut = SectionCut.Apply(new KernelSolid([.. pieces.Polygons.Reverse()]), V(0, 0, 0), ViewFrame.Of(StandardView.Top), View)!;

        Assert.True(Brep.Of(cut).Valid);
        Assert.Equal((Rational)(2 * 3 * 4), cut.Volume());
    }

    // Finding E222: a cut splits each polygon of the solid one time, and it makes no partition of the solid. The measure is the
    // count of the splits on this thread, and not a time (ADR-0173 item 4). The subtract of a square hole leaves the top face of
    // the plate in pieces, and the plane y = 4 beside the hole cuts more than one of them. The pieces on one line give one edge
    // of the cap, so the cap has four walls: 10 splits for the tree of the walls, and 4 splits for the square of the cap.
    [Fact]
    public void A_Cut_Splits_Each_Polygon_One_Time_And_Its_Cap_Has_Few_Walls()
    {
        var plate = PlanarBoolean.Subtract(KernelSolid.Box(Guid.NewGuid(), 10, 10, 2), KernelSolid.Box(Guid.NewGuid(), 4, 4, 4))!;
        var start = Bsp.SplitsOnThisThread;

        var cut = SectionCut.Apply(plate, V(0, 4, 0), ViewFrame.Of(StandardView.Back), View)!;

        Assert.Equal(plate.Polygons.Count + 14, Bsp.SplitsOnThisThread - start);
        Assert.Single(cut.Polygons, polygon => polygon.Tag == SectionCut.Tag(View));
    }
}
