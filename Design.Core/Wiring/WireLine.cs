using Design.Core.Queries;

namespace Design.Core.Wiring;

// One corner of a wire: Point is its place in the list of the points. Turn is in radians, 0 for a straight wire. Start is the distance from the corner to each end of the arc.
internal readonly record struct WireBend(int Point, double Turn, double Start, double Arc);

// The line of a wire: straight parts, with an arc of one radius at each corner (ADR-0834 item 4, sheet 4.12).
internal sealed class WireLine
{
    // The lengths have rounded numbers, so a corner that has exactly its room is not refused.
    private const double Rounding = 1e-9;
    private const double CutStep = 5;

    private readonly IReadOnlyList<(double X, double Y, double Z)> _points;

    private WireLine(IReadOnlyList<(double X, double Y, double Z)> points, IReadOnlyList<WireBend> bends, double length) => (_points, Bends, Length) = (points, bends, length);

    public IReadOnlyList<WireBend> Bends { get; }

    public double Length { get; }

    // The line, or the point with no room for its arc. Two points at the same place have no direction, so they have no room.
    public static (WireLine? Line, int NoRoom) Of(IReadOnlyList<(double X, double Y, double Z)> points, double radius)
    {
        List<WireBend> bends = [];
        double length = 0, before = 0;
        for (var i = 1; i < points.Count; i++)
        {
            var into = Minus(points[i], points[i - 1]);
            var part = Size(into);
            double start = 0;
            if (part == 0)
                return (null, i);
            if (i < points.Count - 1)
            {
                var way = Minus(points[i + 1], points[i]);
                var (cross, dot) = (Size(Cross(into, way)), Dot(into, way));
                if (Size(way) == 0 || (cross == 0 && dot < 0))
                    return (null, i);
                var cosine = Math.Min(1, dot / (part * Size(way)));
                var turn = MeasureCurve.Angle(dot, cross);
                // sqrt((1 - c) / (1 + c)) is sin / (1 + c): this form keeps its digits for a small turn.
                start = radius * (cross / (part * Size(way))) / (1 + cosine);
                bends.Add(new(i, turn, start, radius * turn));
                length += radius * turn;
            }

            // The arc at each end of the straight part takes a piece of it. A turn of nearly 180 degrees gives no number.
            var left = part - before - start;
            if (!(left >= -Rounding * (1 + part)))
                return (null, start > 0 ? i : i - 1);
            length += left;
            before = start;
        }

        return (new(points, bends, length), -1);
    }

    // The length of the wire from the roll: the slack at each end, then the next 5 mm. An exact step adds nothing.
    public static double ToCut(double length, double slack) => Math.Ceiling(((length + (2 * slack)) / CutStep) - Rounding) * CutStep;

    private static (double X, double Y, double Z) Minus((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static double Size((double X, double Y, double Z) a) => Math.Sqrt(Dot(a, a));
}
