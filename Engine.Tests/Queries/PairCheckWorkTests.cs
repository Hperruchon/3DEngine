using Engine.Core.Queries;
using Engine.Kernel;

namespace Engine.Tests.Queries;

// ADR-0206 (phase K24, TASK-0493; the answer "Join tiles + box tree" of the owner of 2026-11-30): the three parts of the pair
// check of bodies with holes, on solids of the owned kernel with no native library. A plate of 40 by 40 by 10 has four holes of
// radius 6; a pin of radius 5 stands in one hole, 1 mm from its wall. The points of each circle are exact (a Pythagorean triple
// times a scale), so each value is exact.
public sealed class PairCheckWorkTests
{
    private static readonly Guid Plate = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000024");
    private static readonly Guid Pin = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000024");

    private static readonly (int X, int Y)[] Circle = [(5, 0), (4, 3), (3, 4), (0, 5), (-3, 4), (-4, 3), (-5, 0), (-4, -3), (-3, -4), (0, -5), (3, -4), (4, -3)];

    private static KernelSolid Cylinder(Guid feature, Rational radius, Rational height, Rational x, Rational y, Rational z)
        => KernelSolid.Cylinder(feature, [.. Circle.Select(p => (p.X * radius / 5, p.Y * radius / 5))], height).Translate(new Vector3R(x, y, z));

    private static KernelSolid HoledPlate()
    {
        var plate = KernelSolid.Box(Plate, 40, 40, 10);
        foreach (var (x, y) in new[] { (-10, -10), (10, -10), (-10, 10), (10, 10) })
            plate = PlanarBoolean.Subtract(plate, Cylinder(Plate, 6, 20, x, y, 0))!;
        return plate;
    }

    private static List<NearestPoints.Piece> Pieces(KernelSolid solid) => [.. solid.Polygons.Select(polygon => new NearestPoints.Piece(polygon.Vertices))];

    private static (Vector3R Low, Vector3R High) Box(KernelSolid solid)
    {
        var vertices = solid.Polygons.SelectMany(polygon => polygon.Vertices).ToList();
        return (new Vector3R(vertices.Min(v => v.X), vertices.Min(v => v.Y), vertices.Min(v => v.Z)),
            new Vector3R(vertices.Max(v => v.X), vertices.Max(v => v.Y), vertices.Max(v => v.Z)));
    }

    // Item 1: the copy with joined tiles has fewer polygons, the same volume, the same box and the same gap to another body. Each
    // polygon of the copy is convex with no vertex on a straight line between its neighbours, each vertex is a vertex of the
    // solid, and a second join gives the same polygons.
    [Fact]
    public void Joined_Tiles_Keep_The_Surface_And_Have_Fewer_Pieces()
    {
        var plate = HoledPlate();
        var joined = plate.JoinedTiles();

        Assert.True(joined.Polygons.Count < plate.Polygons.Count, $"The join keeps {joined.Polygons.Count} of {plate.Polygons.Count} polygons.");
        Assert.Equal(plate.Volume(), joined.Volume());
        Assert.Equal(Box(plate), Box(joined));
        var vertices = plate.Polygons.SelectMany(polygon => polygon.Vertices).ToHashSet();
        foreach (var polygon in joined.Polygons)
        {
            var n = polygon.Plane.Normal;
            var count = polygon.Vertices.Count;
            Assert.All(polygon.Vertices, vertex => Assert.Contains(vertex, vertices));
            for (var i = 0; i < count; i++)
            {
                var (before, at, after) = (polygon.Vertices[(i + count - 1) % count], polygon.Vertices[i], polygon.Vertices[(i + 1) % count]);
                Assert.True((at - before).Cross(after - at).Dot(n).Sign > 0, "A joined polygon is not strictly convex.");
            }
        }

        var again = plate.JoinedTiles();
        Assert.Equal(joined.Polygons.Select(polygon => string.Join(";", polygon.Vertices)), again.Polygons.Select(polygon => string.Join(";", polygon.Vertices)));

        var pin = Cylinder(Pin, 5, 30, -10, -10, 0);
        Assert.Equal(
            NearestPoints.Nearest(Pieces(plate), Pieces(pin))!.Value.Squared,
            NearestPoints.Nearest(Pieces(joined), Pieces(pin))!.Value.Squared);
    }

    // Item 1: two triangles of one face join only when their union is convex. A prism of 1 mm on an L of three squares of 1 mm,
    // as the triangles of a mesh: the fan of the L from its corner (0, 0) gives four triangles on the top face, and the union of
    // the first three turns to the right at the inner corner (1, 1), so it does not join. The booleans of the kernel split a
    // convex piece by a line, so two of their pieces that share a whole edge always give a convex union; a mesh does not.
    [Fact]
    public void Triangles_Of_An_L_Join_Only_To_Convex_Polygons()
    {
        (int X, int Y)[] profile = [(0, 0), (2, 0), (2, 1), (1, 1), (1, 2), (0, 2)];
        var vertices = profile.Select(p => new Vector3R(p.X, p.Y, 0)).Concat(profile.Select(p => new Vector3R(p.X, p.Y, 1))).ToList();
        var triangles = new List<int>();
        for (var i = 1; i < 5; i++)
            triangles.AddRange([0, i + 1, i, 6, 6 + i, 7 + i]);
        for (var i = 0; i < 6; i++)
        {
            var j = (i + 1) % 6;
            triangles.AddRange([i, j, 6 + j, i, 6 + j, 6 + i]);
        }

        var prism = KernelSolid.Mesh(Plate, "mesh", vertices, triangles);
        var joined = prism.JoinedTiles();

        Assert.Equal((Rational)3, prism.Volume());
        Assert.Equal(prism.Volume(), joined.Volume());
        Assert.Equal(20, prism.Polygons.Count);
        Assert.InRange(joined.Polygons.Count, 10, 12);
        foreach (var polygon in joined.Polygons)
        {
            var n = polygon.Plane.Normal;
            var count = polygon.Vertices.Count;
            for (var i = 0; i < count; i++)
            {
                var (before, at, after) = (polygon.Vertices[(i + count - 1) % count], polygon.Vertices[i], polygon.Vertices[(i + 1) % count]);
                Assert.True((at - before).Cross(after - at).Dot(n).Sign > 0, "A joined polygon is not strictly convex.");
            }
        }
    }

    // Item 2: the search on the trees gives the pair of the loop over each piece of a, then each piece of b, that the search had
    // until TASK-0493: the least square of the distance, and of those the first pair in the order of a, then of b. The scenes: a
    // pin in a hole, a pin above the plate, and two boxes on one edge (many pairs at the distance zero).
    [Fact]
    public void The_Tree_Gives_The_Pair_Of_The_Loop_Over_Each_Pair_Of_Pieces()
    {
        var plate = HoledPlate().JoinedTiles();
        (KernelSolid A, KernelSolid B)[] scenes =
        [
            (plate, Cylinder(Pin, 5, 30, -10, -10, 0)),
            (Cylinder(Pin, 5, 30, 10, 10, 0), plate),
            (plate, Cylinder(Pin, 5, 4, 3, 2, 9)),
            (KernelSolid.Box(Plate, 10, 10, 10), KernelSolid.Box(Pin, 10, 10, 10).Translate(new Vector3R(10, 10, 0))),
        ];

        foreach (var (a, b) in scenes)
        {
            var (pa, pb) = (Pieces(a), Pieces(b));
            NearestPoints.Pair? loop = null;
            for (var i = 0; i < pa.Count; i++)
            {
                for (var j = 0; j < pb.Count; j++)
                {
                    var pair = NearestPoints.Between(pa[i], pb[j]);
                    if (loop is not { } known || pair.Squared < known.Squared)
                        loop = pair;
                }
            }

            var work = new NearestPoints.WorkCount(long.MaxValue);
            var tree = NearestPoints.Nearest(new NearestPoints.Tree(pa), new NearestPoints.Tree(pb), work, default);
            Assert.Equal(loop, tree);
            Assert.True(work.Used > 0 && work.Used < (long)pa.Count * pb.Count * 9, $"The search counted {work.Used} tests.");

            // Item 3: a limit of one test less than the work stops the search.
            var short1 = new NearestPoints.WorkCount(work.Used - 1);
            Assert.Null(NearestPoints.Nearest(new NearestPoints.Tree(pa), new NearestPoints.Tree(pb), short1, default));
            Assert.True(short1.Over);
        }
    }

    // Item 3: a boolean with a count of its splits gives the result of the boolean with no count while it ends under the count,
    // and throws SplitLimitException at the split past the count. The limit is cleared after the boolean.
    [Fact]
    public void A_Boolean_With_A_Count_Stops_At_The_Split_Past_The_Count()
    {
        var plate = HoledPlate().JoinedTiles();
        var pin = Cylinder(Pin, 7, 30, -10, -10, 0);
        var free = PlanarBoolean.Intersect(plate, pin)!;

        var all = new SplitCount(long.MaxValue);
        Assert.Equal(free.Volume(), PlanarBoolean.Intersect(plate, pin, all, default)!.Volume());
        Assert.True(all.Used > 0);

        var exact = new SplitCount(all.Used);
        Assert.Equal(free.Volume(), PlanarBoolean.Intersect(plate, pin, exact, default)!.Volume());
        Assert.Equal(all.Used, exact.Used);

        var less = new SplitCount(all.Used - 1);
        Assert.Throws<SplitLimitException>(() => PlanarBoolean.Intersect(plate, pin, less, default));
        Assert.Equal(all.Used, less.Used);
        Assert.Equal(free.Volume(), PlanarBoolean.Intersect(plate, pin)!.Volume());

        var none = new SplitCount(0);
        Assert.Throws<SplitLimitException>(() => PlanarBoolean.Subtract(plate, pin, none, default));
        Assert.Equal(PlanarBoolean.Subtract(plate, pin)!.Volume(), PlanarBoolean.Subtract(plate, pin, new SplitCount(long.MaxValue), default)!.Volume());
    }
}
