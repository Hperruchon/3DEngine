using Design.Kernel;

namespace Design.Core.Exact;

// ADR-0225 (row K33, TASK-0537; G7 A of 2026-12-06): the one global length value of the charter
// ("Tolerance: one global length value"), and each decision of an assembly that reads it. The class of a contact, "parallel",
// "redundant" and the meaning of an intended contact come from this class only, so two checks never disagree. Each step uses
// + - * / and Math.Sqrt only, on exact rationals or on doubles (CLAUDE.md, determinism rules 1 to 4). There is no tolerance on
// an entity (anti-objective 13).
public static class LengthTolerance
{
    // Item 1: the global length value in millimetres. It is the default gap of a contact of CheckTravel.
    public const double Length = 0.01;

    // Item 4: the reference length of a direction is 10,000 mm. Two directions are parallel when two lines along them that start
    // at one point are at most Length apart after this length. So the limit of the sine of their angle is Length / 10,000. It is
    // written as a number, so that it does not depend on the rounding of the quotient of the two doubles.
    public const double Sine = 1e-6;

    private static readonly Rational SquaredLength = Rational.FromDouble(Length) * Rational.FromDouble(Length);

    // Item 2: a gap is a contact when it is at most Length. The test reads the exact square of the gap.
    public static bool IsContactGap(Rational squaredGap) => squaredGap <= SquaredLength;

    // Item 3: an overlap is a contact when its mean thickness, twice its volume divided by the area of its boundary, is at most
    // Length. A layer of thickness t between two faces that touch has the mean thickness t. The volume is exact; the area is
    // the sum of the area of each polygon, the root of the exact square of half its Newell normal, in the order of the polygons.
    public static bool IsContactOverlap(KernelSolid overlap)
    {
        ArgumentNullException.ThrowIfNull(overlap);
        return IsThin(overlap, Length);
    }

    // ADR-0305 item 6: true when the rounding of the numbers of a placement alone explains the overlap of two bodies that touch. The
    // rounding of a place under 1,000 mm is at most 1.2E-13 mm. The limit of the mean thickness is 1E-12 mm, so that a small true overlap beside a
    // large layer still counts: with an area of 1,000,000 mm² the volume is at most 5E-7 mm³, a cube of 0.008 mm, which is under Length.
    public static bool IsRounding(KernelSolid overlap)
    {
        ArgumentNullException.ThrowIfNull(overlap);
        return IsThin(overlap, 1e-12);
    }

    // An area that is too large for a double says nothing, so the overlap counts as a true one.
    private static bool IsThin(KernelSolid overlap, double thickness)
        => Area(overlap) is var area && double.IsFinite(area) && 2 * overlap.Volume().ToDouble() <= thickness * area;

    // Item 3: the area of the boundary of a solid in mm².
    internal static double Area(KernelSolid solid) => Area(solid.Polygons);

    internal static double Area(IEnumerable<KernelPolygon> polygons)
    {
        var area = 0.0;
        foreach (var polygon in polygons)
        {
            var a = polygon.Vertices[0];
            var normal = new Vector3R(Rational.Zero, Rational.Zero, Rational.Zero);
            for (var i = 1; i + 1 < polygon.Vertices.Count; i++)
                normal += (polygon.Vertices[i] - a).Cross(polygon.Vertices[i + 1] - a);
            area += Math.Sqrt(normal.Dot(normal).ToDouble()) / 2;
        }

        return area;
    }

    // Item 4: the relation of two directions.
    public enum Direction
    {
        NotParallel,
        Same,
        Opposite,
    }

    // Item 4: two directions are parallel when the sine of their angle is at most Sine: |a × b|² ≤ Sine² |a|² |b|². The dot
    // product gives the sense. A direction of length zero is parallel to no direction.
    public static Direction Parallel((double X, double Y, double Z) a, (double X, double Y, double Z) b)
    {
        var (aa, bb) = (Dot(a, a), Dot(b, b));
        if (aa == 0 || bb == 0)
            return Direction.NotParallel;
        var cross = ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));
        if (Dot(cross, cross) > Sine * Sine * aa * bb)
            return Direction.NotParallel;
        return Dot(a, b) > 0 ? Direction.Same : Direction.Opposite;
    }

    // Item 5: two lengths are the same when they differ by at most Length.
    public static bool SameLength(double a, double b) => Math.Abs(a - b) <= Length;

    // Item 5: the relation of two planes, each as n · x = c.
    public enum Planes
    {
        NotParallel,
        Redundant,
        Conflict,
    }

    // Item 5: two planes are redundant when their normals are parallel and the planes are the same within Length; with
    // parallel normals and two places they conflict. The place of each plane is its offset c divided by the length of n.
    public static Planes Relation((double X, double Y, double Z) n1, double c1, (double X, double Y, double Z) n2, double c2)
    {
        var sense = Parallel(n1, n2);
        if (sense == Direction.NotParallel)
            return Planes.NotParallel;
        var (d1, d2) = (c1 / Math.Sqrt(Dot(n1, n1)), c2 / Math.Sqrt(Dot(n2, n2)));
        return SameLength(d1, sense == Direction.Same ? d2 : -d2) ? Planes.Redundant : Planes.Conflict;
    }

    // Item 6: an intended contact holds when the class of its pair is Touching.
    public static bool Holds(Queries.PairClass pairClass) => pairClass == Queries.PairClass.Touching;

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
}
