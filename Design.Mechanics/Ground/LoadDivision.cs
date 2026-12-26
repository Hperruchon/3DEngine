namespace Design.Mechanics.Ground;

// How a load can go to the places that carry it, on one plane (docs/design/sheets/sol-chocs-marche.md, section 6.9). With more than three places nobody knows the
// real division. A division gives each place a part of the load that is 0 or more. The parts have the sum 1, and their middle is the middle of the load.
internal sealed class LoadDivision
{
    private const int MostChanges = 200;

    private readonly (double X, double Y)[] places;
    private readonly (double X, double Y) middle;
    private readonly int[] first = [];

    public LoadDivision((double X, double Y)[] places, (double X, double Y) middle)
    {
        (this.places, this.middle) = (places, middle);
        var hull = Hull(places);
        Margin = MarginOf(hull);
        if (Margin <= 0)
            return;
        var inside = double.NegativeInfinity;
        for (var i = 1; i + 1 < hull.Length; i++)
            if (PartsOf([hull[0], hull[i], hull[i + 1]], middle) is { } parts && parts.Min() > inside)
                (inside, first) = (parts.Min(), [hull[0], hull[i], hull[i + 1]]);
    }

    // The distance from the middle of the load to the nearest side of the places, in m. Outside of the places, and with places on one line, it is below 0 or 0.
    public double Margin { get; }

    // The largest sum of part x value for each possible division. The search changes one of three places at a time. A flat surface over all the values, read at the
    // middle of the load, is never too small: the search makes it as low as it can, and what is still over it is added. So the answer is right for each search.
    public double Largest(double[] values)
    {
        var used = first.ToArray();
        var least = double.PositiveInfinity;
        for (var change = 0; change < MostChanges; change++)
        {
            var parts = PartsOf(used, middle)!;
            double Flat(double[] at) => at[0] * values[used[0]] + at[1] * values[used[1]] + at[2] * values[used[2]];
            var (over, place) = (0.0, -1);
            for (var i = 0; i < places.Length; i++)
                if (values[i] - Flat(PartsOf(used, places[i])!) is var more && more > over)
                    (over, place) = (more, i);
            least = Math.Min(least, Flat(parts) + over);
            if (place < 0)
                break;

            // The new place takes its part until one of the three has nothing more.
            var takes = PartsOf(used, places[place])!;
            var (step, leaves) = (double.PositiveInfinity, -1);
            for (var i = 0; i < 3; i++)
                if (takes[i] > 1e-9 && Math.Max(0, parts[i]) / takes[i] is var end && end < step)
                    (step, leaves) = (end, i);
            var next = used.ToArray();
            if (leaves < 0)
                break;
            next[leaves] = place;
            if (PartsOf(next, middle) is null)
                break;
            used = next;
        }
        return least;
    }

    // The three parts that put a point in the middle of a triangle of places. Null: the three are on one line.
    private double[]? PartsOf(int[] three, (double X, double Y) point)
    {
        var (a, b, c) = (places[three[0]], places[three[1]], places[three[2]]);
        var whole = Turn(a, b, c);
        return Math.Abs(whole) > 0 ? [Turn(b, c, point) / whole, Turn(c, a, point) / whole, Turn(a, b, point) / whole] : null;
    }

    private static double Turn((double X, double Y) a, (double X, double Y) b, (double X, double Y) c) => (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

    // The places around the outside, counterclockwise.
    internal static int[] Hull((double X, double Y)[] places)
    {
        int[] sorted = [.. Enumerable.Range(0, places.Length).OrderBy(i => places[i].X).ThenBy(i => places[i].Y)];
        List<int> Side(IEnumerable<int> along)
        {
            var side = new List<int>();
            foreach (var i in along)
            {
                while (side.Count > 1 && Turn(places[side[^2]], places[side[^1]], places[i]) <= 0)
                    side.RemoveAt(side.Count - 1);
                side.Add(i);
            }
            side.RemoveAt(side.Count - 1);
            return side;
        }
        return sorted.Length < 2 ? sorted : [.. Side(sorted), .. Side(sorted.Reverse())];
    }

    private double MarginOf(int[] hull)
    {
        var (inside, near) = (hull.Length > 2, double.PositiveInfinity);
        for (var i = 0; i < hull.Length; i++)
        {
            var (a, b) = (places[hull[i]], places[hull[(i + 1) % hull.Length]]);
            var (x, y, toX, toY) = (b.X - a.X, b.Y - a.Y, middle.X - a.X, middle.Y - a.Y);
            var square = x * x + y * y;
            var part = square > 0 ? Math.Clamp((x * toX + y * toY) / square, 0, 1) : 0;
            var (awayX, awayY) = (toX - part * x, toY - part * y);
            near = Math.Min(near, Math.Sqrt(awayX * awayX + awayY * awayY));
            inside &= Turn(a, b, middle) > 0;
        }
        return inside ? near : -near;
    }
}
