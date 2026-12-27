using Design.Values;

namespace Design.Electric;

// Two clamps in one plane at right angles to the axis of their joint, with the axis at the origin. The wire leaves the first clamp in the direction First
// and arrives at the second one in the direction Last. Lengths in mm, angles in radians.
public readonly record struct PlaneClamps(double X, double Y, double First, double LastX, double LastY, double Last)
{
    public PlaneClamps Turned(double angle)
    {
        var (sine, cosine) = SineCosine.Of(angle);
        return this with { LastX = (LastX * cosine) - (LastY * sine), LastY = (LastX * sine) + (LastY * cosine), Last = Last + angle };
    }

    public double Distance => Math.Sqrt(((LastX - X) * (LastX - X)) + ((LastY - Y) * (LastY - Y)));
}

// The word on the bend, and the part of the travel that it is about: one pose for "refused", the part with no proof for "depends". Radius: the largest
// radius of the arcs, in the worst of nine poses of that part ("good": in the middle). Zero: no shape.
public readonly record struct WireBend(Verdict Word, double From, double To, double Radius);

// The best shape of arcs between two clamps (section 4.15): a straight, an arc, a straight or a third arc, an arc and a straight, with one radius and two
// equal end parts. The middle one of three arcs can turn by more than half a turn (ADR-0863). The natural shape of the wire bends at most two times more
// than the best one, so a best radius of two times the limit is enough.
public static class WireArcs
{
    private const double NaturalFactor = 2;
    private const double FullTurn = 2 * Math.PI;
    private const double Same = 1e-9;

    // The arc at each end turns to the left (1) or to the right (-1). Three arcs: the middle one turns to the other side, by at most half a turn or by more.
    private readonly record struct Kind(int First, int Last, bool IsThree, bool IsWide = false);

    private static readonly Kind[] Kinds = [new(1, 1, false), new(-1, -1, false), new(1, -1, false), new(-1, 1, false), new(1, 1, true), new(-1, -1, true),
        new(1, 1, true, true), new(-1, -1, true, true)];

    // From: the turn of the first arc. To: the turn of the last arc. Span and Toward: from the center of the first arc to the one of the last arc.
    private readonly record struct Shape(double Length, double From, double To, double Span, double Toward, double LastCenterToAxis);

    // The largest radius of a shape with this length. Zero: no shape. A radius above a hundred lengths is a straight wire.
    private static double BestRadius(PlaneClamps clamps, double length)
    {
        // The arcs turn at least by the angle between the clamps, so this angle limits the radius.
        var (high, step) = (length / Math.Max(0.01, Math.Abs(Signed(clamps.Last - clamps.First))), 1.05);
        if (Fits(high))
            return high;
        for (var radius = high / step; radius > length / 1000; radius /= step)
        {
            // Shapes with no end part can fit in a very small range of the radius: look at the radius between two steps that gives them the length.
            var good = Array.ConvertAll(Kinds, Edge).Where(edge => edge > 0 && Fits(edge)).Append(Fits(radius) ? radius : 0).Max();
            if (good == 0)
                continue;
            var bad = radius * step;
            for (var i = 0; i < 50; i++)
            {
                var middle = (good + bad) / 2;
                (good, bad) = Fits(middle) ? (middle, bad) : (good, middle);
            }

            return good;

            double Edge(Kind kind)
            {
                var (low, high) = (radius, radius * step);
                var isLong = IsLong(low);
                if (isLong == IsLong(high))
                    return 0;
                for (var i = 0; i < 50; i++)
                {
                    var middle = (low + high) / 2;
                    (low, high) = IsLong(middle) == isLong ? (middle, high) : (low, middle);
                }

                return low;

                bool IsLong(double radius) => Of(clamps, kind, radius, 0)?.Length > length;
            }
        }

        return 0;

        bool Fits(double radius) => Array.Exists(Kinds, kind => EndPart(clamps, kind, radius, length) is not null);
    }

    // The shortest path that never bends below the radius, for two clamps at least four radii apart (Dubins, 1957).
    private static double Shortest(PlaneClamps clamps, double radius)
        => Kinds.Where(kind => !kind.IsThree).Min(kind => Of(clamps, kind, radius, 0)?.Length ?? double.PositiveInfinity);

    // The bend of a wire while its last clamp turns from one angle to the other one. "Good" needs a proof at each angle. "Refused" needs one real pose.
    public static WireBend Bend(PlaneClamps start, double from, double to, double length, double radius)
    {
        if (MovingWire.Unproved(from, to, (middle, half) => HoldsAround(start, middle, half, NaturalFactor * radius, length)) is not { } doubt)
            return new(Verdict.Good, from, to, BestRadius(start.Turned((from + to) / 2), length));
        var steps = (int)Math.Ceiling((to - from) * 180 / Math.PI);
        for (var step = 0; step <= steps; step++)
        {
            var angle = step == steps ? to : from + ((to - from) * step / steps);
            var pose = start.Turned(angle);
            if (pose.Distance >= 4 * radius && length * (1 + Same) < Shortest(pose, radius))
                return new(Verdict.Refused, angle, angle, BestRadius(pose, length));
        }

        return new(Verdict.Depends, doubt.From, doubt.To,
            Enumerable.Range(0, 9).Min(i => BestRadius(start.Turned(doubt.From + ((doubt.To - doubt.From) * i / 8)), length)));
    }

    // True: at each angle from middle - half to middle + half, a shape with this radius or a larger one has this length. The length of the shape changes at most by "most"
    // when the clamp turns, and at least by "slope" for each mm of the end parts, so an end part with the correct length is always there (ADR-0414).
    private static bool HoldsAround(PlaneClamps start, double middle, double half, double least, double length)
    {
        var clamps = start.Turned(middle);
        for (var radius = least; radius < length; radius *= 1.2)
        {
            foreach (var kind in Kinds)
            {
                if (EndPart(clamps, kind, radius, length) is not { } end || Of(clamps, kind, radius, end) is not { } shape)
                    continue;
                for (var (change, i) = (end, 0); i < 12; change /= 2, i++)
                {
                    if (Holds(clamps, kind, shape, radius, half, change, end))
                        return true;
                }
            }
        }

        return false;
    }

    private static bool Holds(PlaneClamps clamps, Kind kind, Shape shape, double radius, double half, double change, double end)
    {
        // The movement of one center against the other one, and the change of the direction between them.
        var reach = shape.LastCenterToAxis + change;
        var move = (reach * half) + (2 * change);
        if (move >= shape.Span)
            return false;
        var turn = PlaneAngle.OfSine(move / shape.Span);
        var (most, slope, side) = ((reach + radius) * half, 0.0, turn);
        if (kind.IsThree)
        {
            var (low, now, high) = ((shape.Span - move) / (4 * radius), shape.Span / (4 * radius), (shape.Span + move) / (4 * radius));
            if (high >= 1 || (kind.IsWide && low < 0.5))
                return false;
            side += PlaneAngle.OfSine(high) - PlaneAngle.OfSine(now);
            var (first, last) = (Math.Abs(Signed(shape.Toward - clamps.First)) + turn, Math.Abs(Signed(clamps.Last - shape.Toward)) + turn + half);
            if (first > Math.PI || last > Math.PI)
                return false;
            var sum = SineCosine.Of(first).Cosine + SineCosine.Of(last).Cosine;
            // A wide middle arc grows with the end parts, and a small one shrinks.
            slope = kind.IsWide ? 2 + (sum / Math.Sqrt(1 - (sum < 0 ? high * high : low * low))) : (sum / Math.Sqrt(1 - (low * low))) - 2;
            most = (radius * half) + (reach * half / Math.Sqrt(1 - (high * high)));
        }
        else if (kind.First != kind.Last)
        {
            if (shape.Span - move <= 2 * radius)
                return false;
            side += PlaneAngle.OfSine(2 * radius / (shape.Span - move)) - PlaneAngle.OfSine(2 * radius / shape.Span);
        }

        if (shape.From < side || shape.From + side > Math.PI || shape.To < side + half || shape.To + side + half > Math.PI)
            return false;
        if (!kind.IsThree)
            slope = 2 - SineCosine.Of(shape.From - side).Cosine - SineCosine.Of(shape.To - side - half).Cosine;
        return slope > 0 && slope * change >= most
            && IsApart(clamps, kind, shape, radius, end, ((reach + radius + end + change) * half) + change + (radius * ((5 * side) + half)), (4 * side) + half);
    }

    // True: the wire does not cross itself, also when each point moves by at most "move" and the turn between two points changes by at most "turn".
    // A loop of a smooth line turns by at least half a turn, so only two parts with this turn between them can cross (ADR-0863).
    private static bool IsApart(PlaneClamps clamps, Kind kind, Shape shape, double radius, double end, double move, double turn)
    {
        const double Step = Math.PI / 36;
        var middle = shape.Length - (2 * end) - (radius * (shape.From + shape.To));
        var total = shape.From + shape.To + (kind.IsThree ? middle / radius : 0);
        if (total + turn < Math.PI)
            return true;
        List<(double X, double Y, double Turned)> points = [(clamps.X, clamps.Y, 0)];
        var (direction, turned) = (clamps.First, 0.0);
        Straight(end);
        Arc(shape.From, kind.First);
        if (kind.IsThree)
            Arc(middle / radius, -kind.First);
        else
            Straight(middle);
        Arc(shape.To, kind.Last);
        Straight(end);

        // An arc of one step is at most radius * step² / 8 from its chord.
        var least = 2 * (move + (radius * Step * Step / 8));
        for (var i = 0; i + 1 < points.Count; i++)
        {
            for (var j = points.Count - 2; j > i && points[j + 1].Turned - points[i].Turned + turn >= Math.PI; j--)
            {
                if (Between(points[i], points[i + 1], points[j], points[j + 1]) <= least)
                    return false;
            }
        }

        return true;

        void Straight(double length) => Add(length, 0);

        void Arc(double angle, int side)
        {
            var count = (int)Math.Ceiling(angle / Step);
            for (var i = 0; i < count; i++)
            {
                direction += side * angle / count / 2;
                Add(2 * radius * SineCosine.Of(angle / count / 2).Sine, angle / count);
                direction += side * angle / count / 2;
            }
        }

        void Add(double length, double angle)
        {
            var (sine, cosine) = SineCosine.Of(direction);
            points.Add((points[^1].X + (length * cosine), points[^1].Y + (length * sine), turned += angle));
        }
    }

    // The distance between two straight parts: zero when they cross, else the least one from an end to the other part.
    private static double Between((double X, double Y, double) a, (double X, double Y, double) b, (double X, double Y, double) c, (double X, double Y, double) d)
    {
        return Side(a, b, c) * Side(a, b, d) <= 0 && Side(c, d, a) * Side(c, d, b) <= 0 ? 0 : Math.Min(Math.Min(To(a, c, d), To(b, c, d)), Math.Min(To(c, a, b), To(d, a, b)));

        static double Side((double X, double Y, double) a, (double X, double Y, double) b, (double X, double Y, double) p) => ((b.X - a.X) * (p.Y - a.Y)) - ((b.Y - a.Y) * (p.X - a.X));

        static double To((double X, double Y, double) p, (double X, double Y, double) a, (double X, double Y, double) b)
        {
            var (x, y) = (b.X - a.X, b.Y - a.Y);
            var square = (x * x) + (y * y);
            var at = square == 0 ? 0 : Math.Clamp((((p.X - a.X) * x) + ((p.Y - a.Y) * y)) / square, 0, 1);
            var (dx, dy) = (a.X + (at * x) - p.X, a.Y + (at * y) - p.Y);
            return Math.Sqrt((dx * dx) + (dy * dy));
        }
    }

    // The length of the two equal end parts that gives the shape its length, or null.
    private static double? EndPart(PlaneClamps clamps, Kind kind, double radius, double length)
    {
        // The center of the last arc from the one of the first arc, and its change for one mm of the end parts.
        var (x, y) = Between(clamps, kind, radius, 0);
        var ((firstSine, firstCosine), (lastSine, lastCosine)) = (SineCosine.Of(clamps.First), SineCosine.Of(clamps.Last));
        var (dx, dy) = (-firstCosine - lastCosine, -firstSine - lastSine);
        var (square, along) = ((dx * dx) + (dy * dy), (x * dx) + (y * dy));
        var nearest = square > Same ? -along / square : 0;
        if (kind.IsThree && square > Same)
        {
            // The middle arc reaches from one center to the other one in one range of the end parts. In it, the length of the shape falls and then rises, or, with a
            // wide middle arc, rises and then falls. It turns where the middle arc changes by 2 mm for one mm of the end parts.
            var least = Math.Max(0, (x * x) + (y * y) - (square * nearest * nearest));
            var room = (16 * radius * radius) - least;
            if (room < 0)
                return null;
            var (reach, four) = (Math.Sqrt(room / square), 4 - square);
            var turning = (2 * radius * radius * (four + Math.Sqrt((four * four) + (square * least / (radius * radius))))) - least;
            var (first, last) = (Math.Max(0, nearest - reach), Math.Min(length / 2, nearest + reach));
            if (first > last)
                return null;
            var at = Math.Clamp(nearest + ((kind.IsWide ? 1 : -1) * Math.Sqrt(Math.Max(0, turning) / square)), first, last);
            return Halve(first, at, kind.IsWide) ?? Halve(at, last, !kind.IsWide);
        }

        var space = kind.IsThree || kind.First == kind.Last ? 0 : (4 * radius * radius) - (x * x) - (y * y) + (square * nearest * nearest);
        if (square <= Same || space <= 0)
            return Halve(0, length / 2, true);

        // Two arcs to different sides have no straight between them when their centers are too near.
        var gap = Math.Sqrt(space / square);
        return (nearest > gap ? Halve(0, Math.Min(nearest - gap, length / 2), true) : null) ?? Halve(Math.Max(0, nearest + gap), length / 2, true);

        double? Halve(double low, double high, bool isRising)
        {
            if (high < low)
                return null;
            for (var i = IsLong(low) == IsLong(high) ? 50 : 0; i < 50; i++)
            {
                var middle = (low + high) / 2;
                (low, high) = IsLong(middle) == isRising ? (low, middle) : (middle, high);
            }

            // With less than two radii between the end centers, the wire crosses itself in a wide middle arc.
            foreach (var end in new[] { low, high })
            {
                if (Of(clamps, kind, radius, end) is { From: >= 0 and <= Math.PI + Same, To: >= 0 and <= Math.PI + Same } found && !(kind.IsWide && found.Span < 2 * radius)
                    && Math.Abs(found.Length - length) <= Same * length)
                    return end;
            }

            return null;
        }

        bool IsLong(double end) => Of(clamps, kind, radius, end) is not { } shape || shape.Length > length;
    }

    private static (double X, double Y) Between(PlaneClamps clamps, Kind kind, double radius, double end)
    {
        var (x, y) = LastCenter(clamps, kind, radius, end);
        var (sine, cosine) = SineCosine.Of(clamps.First);
        return (x - clamps.X - (end * cosine) + (kind.First * radius * sine), y - clamps.Y - (end * sine) - (kind.First * radius * cosine));
    }

    private static (double X, double Y) LastCenter(PlaneClamps clamps, Kind kind, double radius, double end)
    {
        var (sine, cosine) = SineCosine.Of(clamps.Last);
        return (clamps.LastX - (end * cosine) - (kind.Last * radius * sine), clamps.LastY - (end * sine) + (kind.Last * radius * cosine));
    }

    private static Shape? Of(PlaneClamps clamps, Kind kind, double radius, double end)
    {
        var (x, y) = Between(clamps, kind, radius, end);
        var (centerX, centerY) = LastCenter(clamps, kind, radius, end);
        var (span, toward) = (Math.Sqrt((x * x) + (y * y)), x == 0 && y == 0 ? 0 : PlaneAngle.Of(x, y));
        var (straight, from, to) = (span, kind.First * (toward - clamps.First), kind.Last * (clamps.Last - toward));
        if (kind.IsThree)
        {
            if (span > 4 * radius * (1 + Same))
                return null;
            var half = PlaneAngle.OfSine(Math.Min(1, span / (4 * radius)));
            half = kind.IsWide ? Math.PI - half : half;
            // A turn below zero is no shape. It stays below zero, so the length has no jump while the end parts change.
            (straight, from, to) = (2 * half * radius, Flat(Signed(from) + half), Flat(Signed(to) + half));
        }
        else if (kind.First != kind.Last)
        {
            if (span < 2 * radius)
                return null;
            var lean = PlaneAngle.OfSine(2 * radius / span);
            (straight, from, to) = (Math.Sqrt((span * span) - (4 * radius * radius)), from + lean, to + lean);
        }

        if (!kind.IsThree)
            (from, to) = (Turn(from), Turn(to));
        return new((2 * end) + straight + (radius * (from + to)), from, to, span, toward, Math.Sqrt((centerX * centerX) + (centerY * centerY)));
    }

    private static double Turn(double angle)
    {
        var turn = angle - (FullTurn * Math.Floor(angle / FullTurn));
        return turn > FullTurn - Same ? 0 : turn;
    }

    private static double Flat(double turn) => Math.Abs(turn) < Same ? 0 : turn;

    private static double Signed(double angle) => angle - (FullTurn * Math.Round(angle / FullTurn));
}
