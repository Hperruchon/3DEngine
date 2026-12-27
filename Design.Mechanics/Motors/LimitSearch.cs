namespace Design.Mechanics.Motors;

// The search for a limit by halving (docs/design/sheets/pieces-reliees.md, section 3.11). It needs no division by a mass, so it always comes to its end.
public static class LimitSearch
{
    private const double Error = 1e-9;
    private const int MostDoublings = 40;

    // The smallest number that fits, near the first one, when a larger one fits better. The answer is always a number that fits. Null: none fits.
    public static double? Smallest(double first, Func<double, bool> fits, double error = Error)
    {
        var good = first;
        for (var i = 0; !fits(good); i++, good *= 2)
        {
            if (i == MostDoublings)
                return null;
        }
        var bad = good / 2;
        for (var i = 0; fits(bad); i++, bad /= 2)
        {
            if (i == MostDoublings)
                return bad;
            good = bad;
        }
        while (good - bad > error * good)
        {
            var middle = (good + bad) / 2;
            (good, bad) = fits(middle) ? (middle, bad) : (good, middle);
        }
        return good;
    }

    // The largest number that fits, when a smaller one fits better.
    public static double? Largest(double first, Func<double, bool> fits, double error = Error) => 1 / Smallest(1 / first, number => fits(1 / number), error);

    // The time that the app writes: it goes up to 0.1 s, never down.
    public static double WrittenTime(double seconds) => Math.Ceiling(seconds * 10 * (1 - Error)) / 10;
}
