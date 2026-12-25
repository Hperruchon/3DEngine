namespace Design.Electric;

// A limit for the voltage of each load of an island with one source, when the island has a loop and too many choices. On each way from the
// source to a load, a conductor loses at most its high resistance times the sum of the largest currents that can go through it. So no voltage is
// below this limit, and a machine with a margin gets its word. A load needs its two pins on the two sides of the source.
internal static class CarefulVoltages
{
    private const int MostTurns = 60;
    private const double SettledPart = 1e-11;

    // The lowest voltage of each load of the circuit, or null when a load is outside the rule or when a voltage can fall to 0.
    public static double[]? Lowest(CircuitRange range, IReadOnlyList<bool[]> conductorsOfLoad)
    {
        if (range.Sources is not [var source])
            return null;
        var sides = CircuitGraph.Groups(range.Nets, range.Conductors.Select(wire => (wire.A, wire.B)));
        if (sides[source.Plus] == sides[source.Minus]
            || range.Loads.Any(load => sides[load.Most.Plus] != sides[source.Plus] || sides[load.Most.Minus] != sides[source.Minus] || load.Most.BackVolts > 0 || load.Least.BackVolts > 0))
            return null;

        // The loss of the full battery and of the empty one: a blocked motor takes less from the empty one.
        double[] ends = [source.LowVolts, source.HighVolts];
        var volts = Enumerable.Repeat(source.LowVolts, range.Loads.Count).ToArray();
        for (var turn = 0; turn < MostTurns; turn++)
        {
            var next = Enumerable.Repeat(double.MaxValue, volts.Length).ToArray();
            foreach (var end in ends)
            {
                double[] amps = [.. range.Loads.Select((load, i) => load.Most.Kind switch { LoadKind.Ohm => end / load.Most.Amount, LoadKind.Amps => load.Most.Amount, _ => load.Most.Amount / volts[i] })];
                var losses = range.Conductors.Select((wire, k) => wire.HighOhm * amps.Where((_, i) => conductorsOfLoad[i][k]).Sum()).ToArray();
                var (fromPlus, fromMinus) = (LeastLoss(range, losses, source.Plus), LeastLoss(range, losses, source.Minus));
                for (var i = 0; i < next.Length; i++)
                    next[i] = Math.Min(next[i], end - source.HighOhm * amps.Sum() - fromPlus[range.Loads[i].Most.Plus] - fromMinus[range.Loads[i].Most.Minus]);
            }
            if (next.Any(one => !(one > 0)))
                return null;
            if (next.Zip(volts).All(pair => pair.Second - pair.First <= SettledPart * pair.First))
                return next;
            volts = next;
        }
        return null;
    }

    // The way with the least loss from one net to each other one.
    private static double[] LeastLoss(CircuitRange range, double[] losses, int start)
    {
        var loss = Enumerable.Repeat(double.PositiveInfinity, range.Nets).ToArray();
        loss[start] = 0;
        for (var changed = true; changed;)
        {
            changed = false;
            foreach (var (k, wire) in range.Conductors.Index())
                foreach (var (a, b) in new[] { (wire.A, wire.B), (wire.B, wire.A) })
                    if (loss[a] + losses[k] < loss[b])
                        (loss[b], changed) = (loss[a] + losses[k], true);
        }
        return loss;
    }
}
