using Design.Values;

namespace Design.Making;

// What gives the word of a part on a plate.
public enum PlateReason
{
    None,
    TooHigh,
    TooLarge,
    ClosedCorner,
    Turned,
    NoTurnFound,
}

// ADR-0615 items 2 to 4 (row B7.4, TASK-1224; docs/design/sheets/nervures-fabrication.md, section 7.6): the plate of a printer, in mm, with the corner that
// no part can use. A corner with a side of 0 closes nothing. The word is about the size of the part only: no border around the part is counted.
public sealed record PrinterPlate(double X, double Y, double Z, double CornerX, double CornerY)
{
    private const int Turns = 128;

    // The word of a part. Outline has the points of the part on the plate, seen from the top. Length and Width are its sides when it stands straight.
    public (Verdict Word, PlateReason Reason, double Length, double Width) Word(IEnumerable<(double X, double Y)> outline, double height)
    {
        var hull = Hull(outline);
        var (length, width, rectangle) = Straight(hull);
        (Verdict Word, PlateReason Reason, double Length, double Width) Answer(Verdict word, PlateReason reason, (double P, double Q)? sides = null)
            => sides is { } box ? (word, reason, Math.Max(box.P, box.Q), Math.Min(box.P, box.Q)) : (word, reason, length, width);

        if (!Holds(height, Z))
            return Answer(Verdict.Refused, PlateReason.TooHigh);
        if (Clear(length, width))
            return Answer(Verdict.Good, PlateReason.None);

        // A part that is no rectangle can also stand as it was drawn.
        var drawn = Box(hull, 1, 0);
        if (!rectangle && Clear(drawn.P, drawn.Q))
            return Answer(Verdict.Good, PlateReason.None, drawn);
        if (Enters(length, width))
            return Answer(Verdict.Depends, PlateReason.ClosedCorner);
        if (!rectangle && Enters(drawn.P, drawn.Q))
            return Answer(Verdict.Depends, PlateReason.ClosedCorner, drawn);

        var (a, b) = (Math.Max(X, Y), Math.Min(X, Y));
        if (rectangle)
            return width <= b + FitTable.OnLimit && Holds(NeededSide(length, width, a), b) ? Answer(Verdict.Depends, PlateReason.Turned) : Answer(Verdict.Refused, PlateReason.TooLarge);

        // Two proofs for each outline: no plate holds a part that is longer than its diagonal, or whose least width is above its short side.
        if (!Holds(Longest(hull), Math.Sqrt((a * a) + (b * b))) || !Holds(LeastWidth(hull), b))
            return Answer(Verdict.Refused, PlateReason.TooLarge);
        for (var i = 1; i < Turns; i++)
        {
            var t = (double)i / Turns;
            var turned = Box(hull, (1 - (t * t)) / (1 + (t * t)), 2 * t / (1 + (t * t)));
            if (Enters(turned.P, turned.Q))
                return Answer(Verdict.Depends, PlateReason.Turned);
        }

        return Answer(Verdict.Depends, PlateReason.NoTurnFound);
    }

    // The short side that a plate with the long side a needs, when a rectangle p x q with p above a stands at an angle on it.
    public static double NeededSide(double p, double q, double a)
        => ((2 * p * q * a) + (((p * p) - (q * q)) * Math.Sqrt((p * p) + (q * q) - (a * a)))) / ((p * p) + (q * q));

    private static bool Holds(double size, double limit) => size <= limit + FitTable.OnLimit;

    // Straight on the plate in one of the two directions, with the closed corner and without it.
    private bool Clear(double p, double q) => ClearOf(p, q) || ClearOf(q, p);

    private bool ClearOf(double x, double y) => (Holds(x, X - CornerX) && Holds(y, Y)) || (Holds(x, X) && Holds(y, Y - CornerY));

    private bool Enters(double p, double q) => (Holds(p, X) && Holds(q, Y)) || (Holds(q, X) && Holds(p, Y));

    // The sides of the outline in a frame that is turned by the angle with this cosine and this sine.
    private static (double P, double Q) Box(IReadOnlyList<(double X, double Y)> hull, double c, double s)
    {
        double lowP = double.MaxValue, highP = double.MinValue, lowQ = double.MaxValue, highQ = double.MinValue;
        foreach (var (x, y) in hull)
        {
            var (p, q) = ((c * x) + (s * y), (c * y) - (s * x));
            (lowP, highP, lowQ, highQ) = (Math.Min(lowP, p), Math.Max(highP, p), Math.Min(lowQ, q), Math.Max(highQ, q));
        }

        return (highP - lowP, highQ - lowQ);
    }

    // The least rectangle around the outline: it has a side along an edge of the hull. Rectangle is true when the outline is this rectangle.
    private static (double Length, double Width, bool Rectangle) Straight(IReadOnlyList<(double X, double Y)> hull)
    {
        var (sides, best) = (Box(hull, 1, 0), (C: 1.0, S: 0.0));
        foreach (var (c, s) in Edges(hull))
        {
            var box = Box(hull, c, s);
            if (box.P * box.Q < sides.P * sides.Q)
                (sides, best) = (box, (c, s));
        }

        var points = hull.Select(point => (P: (best.C * point.X) + (best.S * point.Y), Q: (best.C * point.Y) - (best.S * point.X))).ToList();
        var (lowP, lowQ) = (points.Min(point => point.P), points.Min(point => point.Q));
        var rectangle = new[] { (0.0, 0.0), (sides.P, 0.0), (0.0, sides.Q), (sides.P, sides.Q) }.All(corner => points.Any(point =>
            Math.Abs(point.P - lowP - corner.Item1) <= FitTable.OnLimit && Math.Abs(point.Q - lowQ - corner.Item2) <= FitTable.OnLimit));
        return (Math.Max(sides.P, sides.Q), Math.Min(sides.P, sides.Q), rectangle);
    }

    private static double LeastWidth(IReadOnlyList<(double X, double Y)> hull) => Edges(hull).Min(edge => Box(hull, edge.C, edge.S).Q);

    private static double Longest(IReadOnlyList<(double X, double Y)> hull)
    {
        var most = 0.0;
        for (var i = 0; i < hull.Count; i++)
        {
            for (var k = i + 1; k < hull.Count; k++)
            {
                var (dx, dy) = (hull[k].X - hull[i].X, hull[k].Y - hull[i].Y);
                most = Math.Max(most, (dx * dx) + (dy * dy));
            }
        }

        return Math.Sqrt(most);
    }

    // The direction of each edge. An edge at the size of the rounding has no direction.
    private static IEnumerable<(double C, double S)> Edges(IReadOnlyList<(double X, double Y)> hull)
    {
        for (var i = 0; i < hull.Count; i++)
        {
            var (from, to) = (hull[i], hull[(i + 1) % hull.Count]);
            var (dx, dy) = (to.X - from.X, to.Y - from.Y);
            var length = Math.Sqrt((dx * dx) + (dy * dy));
            if (length > FitTable.OnLimit)
                yield return (dx / length, dy / length);
        }
    }

    // The convex outline of the points, counter-clockwise: first the lower side, and then the upper one.
    private static List<(double X, double Y)> Hull(IEnumerable<(double X, double Y)> outline)
    {
        var points = outline.Distinct().OrderBy(point => point.X).ThenBy(point => point.Y).ToList();
        if (points.Count < 2)
            return points;
        var hull = new List<(double X, double Y)>();
        foreach (var side in new[] { points, Enumerable.Reverse(points) })
        {
            var start = hull.Count;
            foreach (var point in side)
            {
                while (hull.Count >= start + 2 && Left(hull[^2], hull[^1], point) <= 0)
                    hull.RemoveAt(hull.Count - 1);
                hull.Add(point);
            }

            hull.RemoveAt(hull.Count - 1);
        }

        return hull;
    }

    private static double Left((double X, double Y) a, (double X, double Y) b, (double X, double Y) c) => ((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X));
}
