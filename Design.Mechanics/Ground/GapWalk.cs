namespace Design.Mechanics.Ground;

// The search of the instant when a point comes to its plane between two instants (docs/design/sheets/sol-chocs-marche.md, section 6.4). When the acceleration of
// a gap is at most A, the gap is at least the straight line between its two ends, less A x (t - a) x (b - t) / 2. A part of the way is clear when this is above
// the plane for each point. If not, the walk looks at its middle, and then at its two halves. Nothing is between two looks that the walk did not see.
//
// limits   A for each point, in m/s2.
// arrived  a gap that is not further below 0 than this is not in the plane, in m.
// at       the gap of each point at a time, in m. Infinity: a point that is not looked at.
public sealed class GapWalk(double[] limits, double arrived, Func<double, double[]> at)
{
    public const int MostTests = 4096;

    public int Tests { get; private set; }

    // An instant when a point is in its plane. Null: there is none, or there are too many tests (IsOver).
    public double? In(double start, double[] first, double end, double[] last)
    {
        if (IsOver || IsClear(first, last, end - start))
            return null;
        var middle = start + (end - start) / 2;
        if (!(middle > start && middle < end) || ++Tests > MostTests)
        {
            Tests = MostTests + 1;
            return null;
        }
        var gaps = at(middle);
        return gaps.Any(gap => !(gap > 0)) ? middle : In(start, first, middle, gaps) ?? In(middle, gaps, end, last);
    }

    public bool IsOver => Tests > MostTests;

    private bool IsClear(double[] first, double[] last, double time)
    {
        for (var i = 0; i < first.Length; i++)
        {
            if (double.IsPositiveInfinity(first[i]))
                continue;

            // The lowest place of the curve is before the first end, after the last one, or between them.
            var (bend, move) = (limits[i] * time * time / 2, last[i] - first[i]);
            var part = bend > 0 ? Math.Clamp((1 - move / bend) / 2, 0, 1) : 0;
            if (!(Math.Min(last[i], first[i] + part * move - bend * part * (1 - part)) > -arrived))
                return false;
        }
        return true;
    }
}
