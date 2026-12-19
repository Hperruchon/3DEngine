using Engine.Kernel;

namespace Engine.Tests.Queries;

// Finding E268 of the codebase review of 2026-12-06 (TASK-0608): the join of the tiles of ADR-0206 item 1 read each vertex of a
// union to test it, so a fan of triangles in one plane cost time in the square of its triangles. The join now reads the turns at
// the two ends of the shared edge only, when both polygons are strict. The test keeps the earlier join, which reads each vertex,
// as the reference, and compares the polygons of the two joins, vertex for vertex and in order, on five solids.
public sealed class JoinedTilesTurnTests
{
    private static readonly Guid Feature = Guid.Parse("cccccccc-0000-0000-0000-000000000268");

    // The earlier join of TASK-0493, on the vertices of the polygons, with the test of each vertex.
    private static List<List<Vector3R>> Reference(KernelSolid solid)
    {
        var groups = new List<List<List<Vector3R>?>>();
        var normals = new List<Vector3R>();
        var byPlane = new Dictionary<PlaneR, int>();
        foreach (var polygon in solid.Polygons)
        {
            var key = polygon.Plane.Canonical();
            if (!byPlane.TryGetValue(key, out var index))
            {
                byPlane[key] = index = groups.Count;
                groups.Add([]);
                normals.Add(polygon.Plane.Normal);
            }

            groups[index].Add([.. polygon.Vertices]);
        }

        var result = new List<List<Vector3R>>();
        for (var g = 0; g < groups.Count; g++)
        {
            var group = groups[g];
            var normal = normals[g];
            var i = 0;
            while (i < group.Count)
            {
                if (group[i] is not { } p || Partner(group, p, i, normal) is not { } found)
                {
                    i++;
                    continue;
                }

                var (low, high) = i < found.Other ? (i, found.Other) : (found.Other, i);
                group[low] = found.Vertices;
                group[high] = null;
                i = low;
            }

            result.AddRange(group.OfType<List<Vector3R>>());
        }

        return result;
    }

    private static (int Other, List<Vector3R> Vertices)? Partner(List<List<Vector3R>?> group, List<Vector3R> pv, int index, Vector3R normal)
    {
        for (var v = 0; v < pv.Count; v++)
        {
            var (a, b) = (pv[v], pv[(v + 1) % pv.Count]);
            var other = -1;
            for (var o = 0; o < group.Count && other < 0; o++)
            {
                if (o == index || group[o] is not { } candidate)
                    continue;
                for (var e = 0; e < candidate.Count; e++)
                {
                    if (candidate[e] == b && candidate[(e + 1) % candidate.Count] == a)
                    {
                        other = o;
                        break;
                    }
                }
            }

            if (other < 0)
                continue;
            var qv = group[other]!;
            var k = 0;
            while (qv[k] != b || qv[(k + 1) % qv.Count] != a)
                k++;
            var union = new List<Vector3R>(pv.Count + qv.Count - 2);
            for (var m = 0; m < pv.Count; m++)
                union.Add(pv[(v + 1 + m) % pv.Count]);
            for (var m = 2; m < qv.Count; m++)
                union.Add(qv[(k + m) % qv.Count]);
            if (Convex(union, normal) is { } vertices)
                return (other, vertices);
        }

        return null;
    }

    private static List<Vector3R>? Convex(List<Vector3R> vertices, Vector3R normal)
    {
        var kept = new List<Vector3R>(vertices.Count);
        for (var i = 0; i < vertices.Count; i++)
        {
            var (before, at, after) = (vertices[(i + vertices.Count - 1) % vertices.Count], vertices[i], vertices[(i + 1) % vertices.Count]);
            var turn = (at - before).Cross(after - at).Dot(normal).Sign;
            if (turn < 0)
                return null;
            if (turn == 0)
            {
                if ((at - before).Dot(after - at).Sign <= 0)
                    return null;
                continue;
            }

            kept.Add(at);
        }

        return kept.Count >= 3 ? kept : null;
    }

    private static List<string> Text(IEnumerable<IReadOnlyList<Vector3R>> polygons) => [.. polygons.Select(polygon => string.Join(";", polygon))];

    // A closed mesh of a prism on a convex profile, each cap a fan of triangles from its first vertex, as an STL exporter writes it.
    private static KernelSolid FanPrism(IReadOnlyList<(int X, int Y)> profile)
    {
        var n = profile.Count;
        var vertices = profile.Select(p => new Vector3R(p.X, p.Y, 0)).Concat(profile.Select(p => new Vector3R(p.X, p.Y, 3))).ToList();
        var triangles = new List<int>();
        for (var i = 1; i < n - 1; i++)
            triangles.AddRange([0, i + 1, i, n, n + i, n + i + 1]);
        for (var i = 0; i < n; i++)
        {
            var j = (i + 1) % n;
            triangles.AddRange([i, j, n + j, i, n + j, n + i]);
        }

        return KernelSolid.Mesh(Feature, "mesh", vertices, triangles);
    }

    private static readonly (int X, int Y)[] Circle = [(5, 0), (4, 3), (3, 4), (0, 5), (-3, 4), (-4, 3), (-5, 0), (-4, -3), (-3, -4), (0, -5), (3, -4), (4, -3)];

    public static TheoryData<string> Solids => ["fan of 40", "fan with a straight side", "L of a mesh", "holed plate", "cut extrude"];

    private static KernelSolid Solid(string name)
    {
        switch (name)
        {
            case "fan of 40":
                // The points (x, x * x) for x from -19 to 20 are a convex chain, closed by the edge from x = 20 to x = -19.
                return FanPrism([.. Enumerable.Range(-19, 40).Select(x => (x, x * x))]);
            case "fan with a straight side":
                return FanPrism([(6, 3), (3, 6), (0, 3), (0, 0), (2, 0), (4, 0), (6, 0)]);
            case "L of a mesh":
                return FanPrism([(0, 0), (2, 0), (2, 1), (1, 1), (1, 2), (0, 2)]);
            case "holed plate":
            {
                var plate = KernelSolid.Box(Feature, 40, 40, 10);
                foreach (var (x, y) in new[] { (-10, -10), (10, -10), (-10, 10), (10, 10) })
                    plate = PlanarBoolean.Subtract(plate, KernelSolid.Cylinder(Feature, [.. Circle.Select(p => ((Rational)p.X, (Rational)p.Y))], 20).Translate(new Vector3R(x, y, 0)))!;
                return plate;
            }
            default:
            {
                // A profile with a vertex on a straight line between its neighbours gives a cap that is not strict.
                (int X, int Y)[] square = [(0, 0), (5, 0), (10, 0), (10, 10), (0, 10)];
                var extrude = KernelSolid.Extrude(Feature, [.. square.Select(p => new ProfileVertex(p.X, p.Y, Guid.Empty))],
                    new Vector3R(0, 0, 0), new Vector3R(1, 0, 0), new Vector3R(0, 1, 0), new Vector3R(0, 0, 1), 4);
                return PlanarBoolean.Subtract(extrude, KernelSolid.Box(Feature, 4, 4, 20).Translate(new Vector3R(5, 5, 0)))!;
            }
        }
    }

    [Theory]
    [MemberData(nameof(Solids))]
    public void The_Join_Gives_The_Polygons_Of_The_Test_Of_Each_Vertex(string name)
    {
        var solid = Solid(name);
        var joined = solid.JoinedTiles();
        Assert.True(joined.Polygons.Count < solid.Polygons.Count, $"{name}: the join keeps {joined.Polygons.Count} of {solid.Polygons.Count}.");
        Assert.Equal(Text(Reference(solid)), Text(joined.Polygons.Select(polygon => polygon.Vertices)));
        Assert.Equal(solid.Volume(), joined.Volume());
    }

    // E268 (TASK-0609): the join reads the token of its query at each step, so a cancelled check ends in the join too; with no
    // token, it joins as before.
    [Fact]
    public void A_Cancelled_Token_Ends_The_Join()
    {
        var solid = Solid("fan of 40");
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        Assert.Throws<OperationCanceledException>(() => solid.JoinedTiles(cancel.Token));
        Assert.True(solid.JoinedTiles(CancellationToken.None).Polygons.Count < solid.Polygons.Count);
    }
}
