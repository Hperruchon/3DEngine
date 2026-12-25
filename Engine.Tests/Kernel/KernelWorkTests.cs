using Engine.Kernel;

namespace Engine.Tests.Kernel;

// TASK-0452 (register entry R-0073): the measures of the work of the kernel, which a test reads in place of a time (ADR-0173
// item 4), the work of a subtract, and the exact volume as a sum in pairs.
public sealed class KernelWorkTests
{
    private static readonly PlaneR Diagonal = new PlaneR(new Vector3R(1, 1, 1), 3).Canonical();

    private static int Side(PlaneR plane, Vector3R p)
        => Bsp.Approximate.Of(plane).Side(plane, p, Bsp.Approximate.Near(p.X), Bsp.Approximate.Near(p.Y), Bsp.Approximate.Near(p.Z));

    // A point on the plane needs the exact sign, and a point far from it does not. The count of another thread does not
    // change the count of this thread.
    [Fact]
    public void The_Count_Of_The_Exact_Signs_Holds_Each_Side_That_The_Filter_Cannot_Decide_On_This_Thread()
    {
        var start = Bsp.ExactSignsOnThisThread;
        Assert.Equal(0, Side(Diagonal, new Vector3R(1, 1, 1)));
        Assert.Equal(1, Bsp.ExactSignsOnThisThread - start);

        Assert.Equal(1, Side(Diagonal, new Vector3R(5, 5, 5)));
        Assert.Equal(-1, Side(Diagonal, new Vector3R(-5, 0, 0)));
        Assert.Equal(1, Bsp.ExactSignsOnThisThread - start);

        var other = 0L;
        var thread = new Thread(() =>
        {
            for (var i = 0; i < 10; i++)
                Side(Diagonal, new Vector3R(3, 0, 0));
            other = Bsp.ExactSignsOnThisThread;
        });
        thread.Start();
        thread.Join();
        Assert.Equal((10L, 1L), (other, Bsp.ExactSignsOnThisThread - start));
    }

    // ADR-0089 item 6: the filter of doubles decides each side above its rounding error, so a point 1e-9 from the plane costs no
    // exact sign, and neither does a point that no double holds, as most split points. An exact sign costs products of large
    // integers, and most sides of a cut are not on the plane.
    [Fact]
    public void A_Point_Near_The_Plane_Needs_No_Exact_Sign()
    {
        var start = Bsp.ExactSignsOnThisThread;

        Assert.Equal((1, -1), (Side(Diagonal, Vector3R.FromDoubles(1, 1, 1 + 1e-9)), Side(Diagonal, Vector3R.FromDoubles(1, 1, 1 - 1e-9))));
        Assert.Equal(-1, Side(Diagonal, new Vector3R(new Rational(1, 3), 1, 1)));

        Assert.Equal(0, Bsp.ExactSignsOnThisThread - start);
    }

    // R-0073: the work of a subtract, as two counts of the kernel on this thread, for a plate of 10 by 10 by 2 less a prism of eight
    // sides. Each bound is 1.5 times the count of today. A second partition of a solid gives more splits, and a filter that does
    // not decide on the turned planes of a partition gives more exact signs.
    [Fact]
    public void The_Work_Of_A_Subtract_Stays_Below_A_Bound()
    {
        var plate = KernelSolid.Box(Guid.NewGuid(), 10, 10, 2);
        var prism = KernelSolid.Cylinder(Guid.NewGuid(), [(3, 1), (1, 3), (-1, 3), (-3, 1), (-3, -1), (-1, -3), (1, -3), (3, -1)], 4);
        var (splits, exactSigns) = (Bsp.SplitsOnThisThread, Bsp.ExactSignsOnThisThread);

        Assert.NotNull(PlanarBoolean.Subtract(plate, prism));

        Assert.InRange(Bsp.SplitsOnThisThread - splits, 1, 314 * 3 / 2);
        Assert.InRange(Bsp.ExactSignsOnThisThread - exactSigns, 1, 256 * 3 / 2);
    }

    // ADR-0089 item 6 (TASK-0289): each walk of the tree has a stack of its own and no recursion, because the tree of a sphere is a
    // chain with one node for each triangle. Here a chain of 700 nodes goes through each walk on a thread with a small stack. A
    // walk that is recursive stops the process with a stack overflow, as the cut of a plate by a sphere did. The first call, on
    // the thread of the test, compiles the code, so the small stack holds the walks only.
    [Fact]
    public void Each_Walk_Of_A_Deep_Tree_Needs_A_Small_Stack_Only()
    {
        var tag = new FaceTag(Guid.NewGuid(), "step");
        KernelPolygon Step(int z) => new([new(0, 0, z), new(1, 0, z), new(0, 1, z)], new PlaneR(new Vector3R(0, 0, 1), z), tag);
        (int Nodes, int Outside, int Inside) Walks(int depth)
        {
            var tree = new Bsp(Enumerable.Range(0, depth).Select(Step));
            var outside = tree.Clip([Step(depth)]).Count;
            tree.ClipTo(new Bsp([Step(-1)]));
            tree.Invert();
            return (tree.AllPolygons().Count, outside, tree.Clip([Step(depth)]).Count);
        }

        Assert.Equal((2, 1, 0), Walks(2));
        var deep = (0, 0, 0);
        Exception? error = null;
        var thread = new Thread(() => error = Record.Exception(() => { deep = Walks(700); }), 128 * 1024);
        thread.Start();
        thread.Join();

        Assert.Null(error);

        Assert.Equal((700, 1, 0), deep);
    }

    // The sum in pairs is the sum in order, for each count of values from 0 to 33, so also for each odd count.
    [Fact]
    public void The_Sum_In_Pairs_Is_The_Sum_In_Order()
    {
        var random = new Random(452);
        for (var count = 0; count <= 33; count++)
        {
            var values = Enumerable.Range(0, count).Select(_ => new Rational(random.Next(-100_000, 100_000), random.Next(1, 100_000))).ToList();
            var inOrder = values.Aggregate(Rational.Zero, (sum, value) => sum + value);

            Assert.Equal(inOrder, KernelSolid.SumInPairs([.. values]));
        }
    }

    // A box less a box that turns by the angle of cos 3/5 and sin 4/5 about z: the split points have denominators that are not
    // powers of two. The volume is the sum in order of the terms of each fan, divided by 6.
    [Fact]
    public void The_Volume_Of_A_Cut_With_Exact_Split_Points_Is_The_Sum_In_Order()
    {
        var (c, s) = (new Rational(3, 5), new Rational(4, 5));
        var tool = KernelSolid.Box(Guid.NewGuid(), 4, 4, 20)
            .Rotate(new Vector3R(c, s, 0), new Vector3R(-s, c, 0), new Vector3R(0, 0, 1))
            .Translate(new Vector3R(new Rational(1, 3), new Rational(2, 7), 0));
        var cut = PlanarBoolean.Subtract(KernelSolid.Box(Guid.NewGuid(), 10, 10, 2), tool)!;

        var inOrder = Rational.Zero;
        foreach (var polygon in cut.Polygons)
        {
            for (var i = 1; i + 1 < polygon.Vertices.Count; i++)
                inOrder += polygon.Vertices[0].Dot(polygon.Vertices[i].Cross(polygon.Vertices[i + 1]));
        }

        Assert.Equal(inOrder / 6, cut.Volume());
        Assert.Equal((Rational)(200 - 32), cut.Volume());
    }
}
