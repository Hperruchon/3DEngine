using Design.Mechanics;

namespace Design.Core.FreeForm;

/// <summary>The mesh of a cage at one level, and the estimate of its distance to the ideal smooth form, in mm.</summary>
/// <param name="Points">The place of each point. A point that no triangle uses is a removed point of the cage.</param>
/// <param name="Triangles">Three indexes for each triangle.</param>
/// <param name="Error">An estimate from tests and not a proof. It is information, and no check says "good" from it.</param>
public sealed record FreeSkin(int Level, IReadOnlyList<Vector3D> Points, IReadOnlyList<int> Triangles, double Error)
{
    private const double Tolerance = 0.01;
    private const long MostTriangles = 100_000;

    /// <summary>The level rule R1 (sheet forme-libre, section 3.2). It never changes, because a replay must give the same mesh.</summary>
    public static FreeSkin ByRuleR1(Cage cage)
    {
        var factor = Factor(cage.Net);
        var levels = new List<CageNet> { cage.Net };
        for (var level = 2; ; level++)
        {
            var error = factor * Deviation(levels, level);
            if (error <= Tolerance || 2L * cage.Net.Corners.Length << (2 * level) > MostTriangles)
                return new(level, Places(levels, level), Triangulated(levels[level]), error);
        }
    }

    // The largest factors that the sheet measured are 1.39, 2.11 and 2.94.
    internal static double Factor(CageNet cage) => cage.MostEdgesAtAPoint switch { <= 4 => 1.5, <= 8 => 2.25, _ => 3 };

    // The limit places of the points of a level. The limit is taken where each crease from 1 to 4 is used up: a point keeps its index.
    internal static Vector3D[] Places(List<CageNet> levels, int level)
    {
        var last = Math.Max(level, levels[0].LargestCrease);
        while (levels.Count <= last)
            levels.Add(levels[^1].Refine());
        return levels[last].Limit()[..levels[level].Points.Length];
    }

    internal static int[] Triangulated(CageNet net) =>
        [.. Enumerable.Range(0, net.Faces).SelectMany(face => (int[])[0, 1, 2, 0, 2, 3], (face, corner) => net.Corners[4 * face + corner])];

    // The largest distance from a limit point of the next level to the triangles of its own face. A point on an edge takes the nearer of its two
    // faces. A point of this level is a corner of its triangles, so its distance is 0. Math.Max keeps a value that is not a number.
    internal static double Deviation(List<CageNet> levels, int level)
    {
        var (next, places) = (Places(levels, level + 1), Places(levels, level));
        var net = levels[level];
        var largest = 0.0;
        for (var e = 0; e < net.Edges.Count; e++)
        {
            var point = next[places.Length + e];
            largest = Math.Max(largest, Math.Min(ToFace(point, net.Edges[e].Left), ToFace(point, net.Edges[e].Right)));
        }
        for (var face = 0; face < net.Faces; face++)
            largest = Math.Max(largest, ToFace(next[places.Length + net.Edges.Count + face], face));
        return Math.Sqrt(largest);

        double ToFace(Vector3D point, int face)
        {
            var (a, b, c, d) = (places[net.Corners[4 * face]], places[net.Corners[4 * face + 1]], places[net.Corners[4 * face + 2]], places[net.Corners[4 * face + 3]]);
            return Math.Min(SquareToTriangle(point, a, b, c), SquareToTriangle(point, a, c, d));
        }
    }

    // The square of the distance. A triangle that is almost a line has no safe normal: its three sides give the distance.
    internal static double SquareToTriangle(Vector3D point, Vector3D a, Vector3D b, Vector3D c)
    {
        var (ab, ac, normal) = (b - a, c - a, (b - a).Cross(c - a));
        var square = normal.Dot(normal);
        if (square > 1e-20 * ab.Dot(ab) * ac.Dot(ac) && ab.Cross(point - a).Dot(normal) >= 0 && (c - b).Cross(point - b).Dot(normal) >= 0
            && (a - c).Cross(point - c).Dot(normal) >= 0)
        {
            var height = (point - a).Dot(normal);
            return height * height / square;
        }
        return Math.Min(SquareToSegment(point, a, b), Math.Min(SquareToSegment(point, b, c), SquareToSegment(point, c, a)));
    }

    private static double SquareToSegment(Vector3D point, Vector3D a, Vector3D b)
    {
        var (along, to) = (b - a, point - a);
        var (part, whole) = (to.Dot(along), along.Dot(along));
        var rest = part <= 0 ? to : part >= whole ? point - b : to - along * (part / whole);
        return rest.Dot(rest);
    }
}
