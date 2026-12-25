using Design.Core.Queries;
using Design.Kernel;

namespace Design.Tests.Queries;

// ADR-0206 (phase K24, TASK-0493): the search of the nearest pair of pieces on two trees of boxes.
public sealed class NearestTreeTests
{
    // Item 2: the tree of boxes gives the answer of the loop over each pair of pieces: the least distance, and at the same
    // distance the first pair in the order of the pieces. The pieces are segments along one axis at places of a fixed sequence.
    // The first set has even coordinates and the second set odd ones, so no two segments cross. The second set is before the
    // first set on the axis, or after it, or among it. Before and after, the ends of the boxes decide which pairs the search
    // reads; among it, many distances are the same. The tree of 16 pieces has four full leaves.
    [Fact]
    public void The_Tree_Gives_The_Answer_Of_The_Loop_Over_Each_Pair()
    {
        var seed = 1L;
        long Next(int limit) => (seed = ((seed * 1103515245) + 12345) % 2147483648) / 65536 % limit;
        NearestPoints.Piece Segment(int along, long start)
        {
            long Place(int axis) => (2 * Next(axis == along ? 100 : 3)) + (axis == along ? start : start & 1);
            var from = new Vector3R(Place(0), Place(1), Place(2));
            var length = 2 * (Next(50) + 1);
            return new([from, from + new Vector3R(along == 0 ? length : 0, along == 1 ? length : 0, along == 2 ? length : 0)]);
        }

        for (var round = 0; round < 45; round++)
        {
            var (along, start) = (round % 3, (400 * ((round / 3 % 3) - 1)) + 1);
            var a = Enumerable.Range(0, 16).Select(_ => Segment(along, 0)).ToList();
            var b = Enumerable.Range(0, 16).Select(_ => Segment(along, start)).ToList();
            var pairs = a.SelectMany(p => b.Select(q => NearestPoints.Between(p, q))).ToList();
            var least = pairs.Min(pair => pair.Squared);
            Assert.Equal(pairs.First(pair => pair.Squared == least), NearestPoints.Nearest(a, b));
        }
    }

    // Items 2 and 3: a far piece costs few tests, so the search of the nearest pair of the lamp stays below the limit of the work
    // of one check. The pieces are two rows of 64 segments on one line, and only the ends of the two rows are near. The search makes
    // 48 tests; it makes 96 when it compares each piece of two near leaves.
    [Fact]
    public void Two_Rows_Of_Pieces_Need_Few_Tests()
    {
        static NearestPoints.Tree Row(int start) => new([.. Enumerable.Range(0, 64).Select(i => new NearestPoints.Piece([new(start + (2 * i), 0, 0), new(start + (2 * i) + 1, 0, 0)]))]);
        var work = new NearestPoints.WorkCount(1_000_000);

        Assert.Equal((Rational)9, NearestPoints.Nearest(Row(0), Row(130), work, default)!.Value.Squared);

        Assert.True(work.Used < 60, $"The search made {work.Used} tests.");
    }

    // Item 3: the 21 pairs of the lamp need about 92,000 tests in one check, so a lower limit refuses that design.
    [Fact]
    public void The_Limit_Of_Work_Is_Above_The_Need_Of_The_Lamp()
        => Assert.InRange(CheckInterferenceQueryHandler.WorkLimit, 92_000, long.MaxValue);
}
