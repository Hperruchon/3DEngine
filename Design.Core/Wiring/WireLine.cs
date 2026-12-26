using Design.Core.Queries;

namespace Design.Core.Wiring;

// One corner of a wire: Point is its place in the list of the points. Turn is in radians, 0 for a straight wire. Start is the distance from the corner to each end of the arc.
internal readonly record struct WireBend(int Point, double Turn, double Start, double Arc);

// A piece of the line as straight parts: one straight part, or an arc that is cut in parts of at most 11.25 degrees.
internal sealed record WireStretch(IReadOnlyList<(double X, double Y, double Z)> Points, bool IsArc);

// The line of a wire: straight parts, with an arc of one radius at each corner (ADR-0834 item 4, sheet 4.12).
internal sealed class WireLine
{
    // The lengths have rounded numbers, so a corner that has exactly its room is not refused.
    private const double Rounding = 1e-9;
    private const double CutStep = 5;

    // Below this turn the corner is nearer to its arc than an eighth of a millionth of the radius, and the centre of the arc has no digits.
    private const double SmallTurn = 1e-3;
    private const double ArcPart = Math.PI / 16;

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

    // The line in its order. A corner that is on the straight line between its two neighbours, but for the rounding, has no arc. A straight part with no length is not there.
    public IReadOnlyList<WireStretch> Stretches()
    {
        List<WireStretch> line = [];
        var from = _points[0];
        foreach (var bend in Bends.Where(bend => bend.Turn * Far(_points[bend.Point - 1], _points[bend.Point]) > Rounding))
        {
            var corner = _points[bend.Point];
            var (start, end) = (Toward(corner, _points[bend.Point - 1], bend.Start), Toward(corner, _points[bend.Point + 1], bend.Start));
            if (Far(from, start) > Rounding)
                line.Add(new([from, start], false));
            // An arc with nearly no length is its corner.
            var isPoint = bend.Start <= Rounding;
            if (!isPoint)
                line.Add(new(Cut(start, corner, end, bend), true));
            from = isPoint ? start : end;
        }

        if (Far(from, _points[^1]) > Rounding || line.Count == 0)
            line.Add(new([from, _points[^1]], false));
        return line;
    }

    // The middle direction of two directions with one length needs a square root only, so each step cuts the parts in two halves.
    private static IReadOnlyList<(double X, double Y, double Z)> Cut((double X, double Y, double Z) start, (double X, double Y, double Z) corner, (double X, double Y, double Z) end, WireBend bend)
    {
        if (bend.Turn < SmallTurn)
            return [start, corner, end];
        // The centre is on the line from the corner through the middle of the two ends: its distance from the middle is to the half chord as the half chord is to the distance of the corner.
        var middle = Between(start, end, 0.5);
        var (rise, half) = (Far(corner, middle), Far(start, end) / 2);
        var centre = Between(corner, middle, 1 + (half * half / (rise * rise)));
        var radius = bend.Arc / bend.Turn;
        List<(double X, double Y, double Z)> points = [start, Toward(centre, corner, radius), end];
        for (var turn = bend.Turn / 2; turn > ArcPart * (1 + Rounding); turn /= 2)
            points = [.. points.Zip(points.Skip(1), (a, b) => new[] { a, Toward(centre, Between(a, b, 0.5), radius) }).SelectMany(two => two), end];
        return points;
    }

    public static double Far((double X, double Y, double Z) a, (double X, double Y, double Z) b) => Size(Minus(a, b));

    public static (double X, double Y, double Z) Between((double X, double Y, double Z) a, (double X, double Y, double Z) b, double part)
        => (a.X + ((b.X - a.X) * part), a.Y + ((b.Y - a.Y) * part), a.Z + ((b.Z - a.Z) * part));

    private static (double X, double Y, double Z) Toward((double X, double Y, double Z) from, (double X, double Y, double Z) to, double length) => Between(from, to, length / Far(from, to));

    private static (double X, double Y, double Z) Minus((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static double Size((double X, double Y, double Z) a) => Math.Sqrt(Dot(a, a));
}
