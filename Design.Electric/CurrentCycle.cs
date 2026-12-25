namespace Design.Electric;

// A part of a cycle with one current.
public readonly record struct CurrentPart(double Seconds, double Amps);

// One current for a cycle that repeats (docs/design/sheets/electronique.md, sections 4.8 and 4.10).
public static class CurrentCycle
{
    private const int Halvings = 10;
    private const double SettledPart = 1e-9;
    private const int MostRepeats = 5000;

    // The battery empties with this mean.
    public static double Mean(IReadOnlyCollection<CurrentPart> cycle) => cycle.Sum(part => part.Seconds * part.Amps) / cycle.Sum(part => part.Seconds);

    // The heat of a whole cycle is the one of this constant current. A thin wire follows a long part, so its temperature needs HeatAmps.
    public static double RootMeanSquare(IReadOnlyCollection<CurrentPart> cycle)
        => Math.Sqrt(cycle.Sum(part => part.Seconds * part.Amps * part.Amps) / cycle.Sum(part => part.Seconds));

    // Not less than the constant current that gives the highest temperature of the cycle. TimeConstant says how fast the wire follows the current, in
    // s. After a time t, the part e^(-t / TimeConstant) of a difference is left.
    public static double HeatAmps(IReadOnlyList<CurrentPart> cycle, double timeConstant)
    {
        // The first repeat starts too hot. So each repeat ends too hot, but less, and the hottest place of each one is a limit.
        var start = cycle.Max(part => part.Amps * part.Amps);
        var hottest = start;
        for (var repeat = 0; repeat < MostRepeats; repeat++)
        {
            var (now, most) = (start, 0.0);
            foreach (var part in cycle)
            {
                var goal = part.Amps * part.Amps;
                now = goal + (now - goal) * (now > goal ? MostLeft(part.Seconds / timeConstant) : LeastLeft(part.Seconds / timeConstant));
                most = Math.Max(most, now);
            }
            hottest = Math.Min(hottest, most);
            if (now >= start * (1 - SettledPart))
                break;
            start = now;
        }
        return Math.Sqrt(hottest);
    }

    // Two limits of e^(-x) with products only: (1 + x / n)^-n is above it, and (1 - x / n)^n is below it.
    private static double MostLeft(double x) => 1 / Power(1 + x / (1 << Halvings));

    private static double LeastLeft(double x) => x < 1 << Halvings ? Power(1 - x / (1 << Halvings)) : 0;

    private static double Power(double number)
    {
        for (var i = 0; i < Halvings; i++)
            number *= number;
        return number;
    }
}
