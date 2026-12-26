using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace Design.Kernel;

// Row B6.1 (docs/design/sheets/nervures-fabrication.md, section 6.5): the places of a row of repeated shapes on a flat face, and the
// pieces of each copy between the openings of the face. Each value is exact. The caller rounds one time, at the end.
// A value that misses a limit by 0.000001 mm or less counts as on the limit, because the record of a step holds doubles.
//
// First: the free length from the edge of the face to the first copy. Pitch: from the start of one copy to the start of the next; a row
// of one copy has none.
public sealed record RepeatLayout(int Copies, Rational First, Rational Width, Rational? Pitch)
{
    private static readonly Rational Tolerance = new(1, 1_000_000);

    private static readonly Rational Half = new(1, 2);

    public Rational? Space => Pitch - Width;

    // The first copy is 0.
    public Rational StartOf(int copy) => First + (copy * (Pitch ?? Rational.Zero));

    // The count follows the length of the face. The two ends keep the margin, so the real pitch is near the wish.
    public static RepeatLayout? Spacing(Rational face, Rational margin, Rational width, Rational wish, int mostCopies, out RepeatRefusal? refusal)
    {
        refusal = Refused(face, margin, width, wish);
        if (refusal is not null)
            return null;

        var free = face - (2 * margin) - width;
        var intervals = Floor(((free + Tolerance) / wish) + Half);

        // The wish is larger than the width, so one interval less is always enough: the pitch is then larger than the wish.
        if (intervals > 0 && Touches(free / new Rational(intervals, 1), width))
            intervals--;
        if (intervals >= mostCopies)
        {
            refusal = new RepeatRefusal(RepeatRefusalReason.TooMany);
            return null;
        }

        return Between(face, margin, width, (int)intervals);
    }

    // The count stays, and the pitch follows the length of the face.
    public static RepeatLayout? Count(Rational face, Rational margin, Rational width, int count, int mostCopies, out RepeatRefusal? refusal)
    {
        refusal = Refused(count, mostCopies) ?? Refused(face, margin, width, wish: null);
        if (refusal is not null)
            return null;

        var free = face - (2 * margin) - width;
        if (count > 1 && free / (count - 1) is var pitch && Touches(pitch, width))
        {
            // The largest number of intervals whose pitch is larger than the width.
            var fits = -Floor(-free / (width + Tolerance)) - 1;
            refusal = new RepeatRefusal(RepeatRefusalReason.NoRoom, Pitch: pitch, Fits: fits > 0 ? (int)fits + 1 : 1);
            return null;
        }

        return Between(face, margin, width, count - 1);
    }

    // The count and the pitch stay, and the row is in the middle of the face.
    public static RepeatLayout? Fixed(Rational face, Rational margin, Rational width, Rational pitch, int count, int mostCopies, out RepeatRefusal? refusal)
    {
        refusal = Refused(count, mostCopies) ?? Refused(face, margin, width, pitch);
        if (refusal is not null)
            return null;

        var (needs, has) = (((count - 1) * pitch) + width, face - (2 * margin));
        if (needs > has + Tolerance)
        {
            refusal = new RepeatRefusal(RepeatRefusalReason.NoRoom, needs, has);
            return null;
        }

        return new RepeatLayout(count, (face - needs) * Half, width, count > 1 ? pitch : null);
    }

    // The pieces of each copy. A loop is the outline of the face or the outline of a hole in it, in the order and the direction that the
    // caller has: X goes along the row and Y goes from the low end of a copy to its high end. The lengths of the row start at the smallest X.
    //
    // An opening is each place that is inside the convex hull of the outline and not on the face. So a hollow in the outline is an opening
    // too, and the edge of the face is the edge of its hull.
    public IReadOnlyList<RepeatCopy> Pieces(
        IReadOnlyList<IReadOnlyList<(Rational X, Rational Y)>> loops, Rational clearance, Rational marginLow, Rational marginHigh, Rational? least = null)
    {
        ArgumentNullException.ThrowIfNull(loops);
        if (loops.Count == 0 || loops.Any(loop => loop.Count < 3))
            throw new ArgumentException("A face has an outline, and an outline has at least three points.", nameof(loops));
        if (clearance.Sign < 0 || marginLow.Sign < 0 || marginHigh.Sign < 0)
            throw new ArgumentException("A clearance and a margin are not below zero.");

        (Rational X, Rational Y)[] points = [.. loops.SelectMany(loop => loop).Distinct().OrderBy(point => point.X).ThenBy(point => point.Y)];
        var (lower, upper) = (Chain(points, side: 1), Chain(points, side: -1));
        var (left, right) = (points[0].X, points[^1].X);

        // The edges of the hull and of the loops together: a place is in an opening when an odd number of them is below it.
        List<Edge> edges = [];
        foreach (var loop in loops)
            AddEdges(edges, loop, closed: true);
        AddEdges(edges, lower, closed: false);
        AddEdges(edges, upper, closed: false);

        var copies = new RepeatCopy[Copies];
        for (var copy = 0; copy < Copies; copy++)
        {
            var start = left + StartOf(copy);
            var end = start + Width;

            // The two ends of a copy are square, so it stays between the hull at its two sides. A side of the face that rounding turned is
            // not exactly upright, so the last 0.000001 mm of the face is not read.
            var (a, b) = (Clamp(start, left + Tolerance, right - Tolerance), Clamp(end, left + Tolerance, right - Tolerance));
            var low = Max(HeightAt(lower, a), HeightAt(lower, b)) + marginLow;
            var high = Min(HeightAt(upper, a), HeightAt(upper, b)) - marginHigh;

            var blocked = Blocked(edges, start - clearance, end + clearance)
                .Select(part => (Low: part.Low - clearance, High: part.High + clearance))
                .Where(part => part.Low + Tolerance < high && part.High - Tolerance > low)
                .OrderBy(part => part.Low)
                .ToArray();

            List<(Rational From, Rational To)> pieces = [];
            var from = low;
            foreach (var part in blocked)
            {
                Keep(from, part.Low);
                from = Max(from, part.High);
            }

            Keep(from, high);
            copies[copy] = new RepeatCopy(copy, start, pieces, blocked.Length > 0);

            // A piece that is shorter than two widths looks like a dot. The caller of a grid wants dots, and gives a smaller length.
            void Keep(Rational from, Rational to)
            {
                if (to - from + Tolerance >= (least ?? 2 * Width))
                    pieces.Add((from, to));
            }
        }

        return copies;
    }

    private static RepeatLayout Between(Rational face, Rational margin, Rational width, int intervals)
        => intervals == 0
            ? new RepeatLayout(1, (face - width) * Half, width, null)
            : new RepeatLayout(intervals + 1, margin, width, (face - (2 * margin) - width) / intervals);

    private static RepeatRefusal? Refused(int count, int mostCopies)
        => count < 1 ? new RepeatRefusal(RepeatRefusalReason.ValueInvalid)
            : count > mostCopies ? new RepeatRefusal(RepeatRefusalReason.TooMany)
            : null;

    private static RepeatRefusal? Refused(Rational face, Rational margin, Rational width, Rational? wish)
    {
        if (margin.Sign < 0 || width <= Tolerance || (wish is { } pitch && Touches(pitch, width)))
            return new RepeatRefusal(RepeatRefusalReason.ValueInvalid);
        var has = face - (2 * margin);
        return has + Tolerance < width ? new RepeatRefusal(RepeatRefusalReason.NoRoom, width, has) : null;
    }

    private static bool Touches(Rational pitch, Rational width) => pitch <= width + Tolerance;

    // The heights that an opening takes between two places of the row. Between two neighbour corners no edge starts, ends or crosses another
    // one, so the edges there are in one order, and each second gap between them is an opening. Rounding makes parts that are not wider or
    // not higher than 0.000001 mm: they are no opening.
    private static IEnumerable<(Rational Low, Rational High)> Blocked(IReadOnlyList<Edge> edges, Rational from, Rational to)
    {
        Edge[] near = [.. edges.Where(edge => edge.Left.X < to && edge.Right.X > from)];
        Rational[] places = [.. near.SelectMany(edge => new[] { edge.Left.X, edge.Right.X }).Where(x => x > from && x < to).Append(from).Append(to).Distinct().Order()];
        for (var i = 0; i + 1 < places.Length; i++)
        {
            var (a, b) = (places[i], places[i + 1]);
            if (b - a <= Tolerance)
                continue;
            (Rational A, Rational B)[] heights =
                [.. near.Where(edge => edge.Left.X <= a && edge.Right.X >= b).Select(edge => (A: edge.HeightAt(a), B: edge.HeightAt(b))).OrderBy(edge => edge.A + edge.B)];
            for (var j = 0; j + 1 < heights.Length; j += 2)
            {
                var (below, above) = (heights[j], heights[j + 1]);
                if (above.A - below.A > Tolerance || above.B - below.B > Tolerance)
                    yield return (Min(below.A, below.B), Max(above.A, above.B));
            }
        }
    }

    // One side of the convex hull, from the smallest X to the largest one. Side 1 is the low side and side -1 is the high side.
    private static List<(Rational X, Rational Y)> Chain(IReadOnlyList<(Rational X, Rational Y)> points, int side)
    {
        List<(Rational X, Rational Y)> chain = [];
        foreach (var point in points)
        {
            while (chain.Count > 1 && Turn(chain[^2], chain[^1], point) * side <= 0)
                chain.RemoveAt(chain.Count - 1);
            chain.Add(point);
        }

        return chain;

        static int Turn((Rational X, Rational Y) a, (Rational X, Rational Y) b, (Rational X, Rational Y) c)
            => (((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X))).Sign;
    }

    private static Rational HeightAt(IReadOnlyList<(Rational X, Rational Y)> chain, Rational x)
    {
        var next = 1;
        while (chain[next].X < x)
            next++;
        return new Edge(chain[next - 1], chain[next]).HeightAt(x);
    }

    // An upright edge takes no height between two places of the row, so it is left out.
    private static void AddEdges(List<Edge> edges, IReadOnlyList<(Rational X, Rational Y)> points, bool closed)
    {
        for (var i = closed ? 0 : 1; i < points.Count; i++)
        {
            var (a, b) = (points[i == 0 ? points.Count - 1 : i - 1], points[i]);
            if (a.X != b.X)
                edges.Add(a.X < b.X ? new Edge(a, b) : new Edge(b, a));
        }
    }

    private static BigInteger Floor(Rational value)
    {
        var quotient = BigInteger.DivRem(value.Numerator, value.Denominator, out var rest);
        return rest.Sign < 0 ? quotient - 1 : quotient;
    }

    private static Rational Min(Rational a, Rational b) => a < b ? a : b;

    private static Rational Max(Rational a, Rational b) => a > b ? a : b;

    private static Rational Clamp(Rational value, Rational low, Rational high) => Max(low, Min(high, value));

    private readonly record struct Edge((Rational X, Rational Y) Left, (Rational X, Rational Y) Right)
    {
        public Rational HeightAt(Rational x) => Left.Y + ((x - Left.X) * (Right.Y - Left.Y) / (Right.X - Left.X));
    }
}

// One copy of a row. Start is on the axis of the loops. The pieces go from the low end to the high end. A copy with no piece is left out. For a
// copy with a piece, IsCut says that an opening takes a part of it. A sloped edge of the face makes a copy short and does not cut it.
public sealed record RepeatCopy(int Number, Rational Start, IReadOnlyList<(Rational From, Rational To)> Pieces, bool IsCut);

public enum RepeatRefusalReason
{
    // A size is zero or less, or the wish is not larger than the width.
    ValueInvalid,

    // The usable length is too short.
    NoRoom,

    TooMany,
}

// Needs and Has are the length that the row needs and the usable length. In the count mode the copies would touch: Pitch is the pitch that they
// would have, and Fits is the largest number of copies that do not touch.
public sealed record RepeatRefusal(RepeatRefusalReason Reason, Rational? Needs = null, Rational? Has = null, Rational? Pitch = null, int? Fits = null);
