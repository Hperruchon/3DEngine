namespace Design.Electric;

// The lowest and the highest voltage of a load over each choice of the numbers inside their sides (docs/design/sheets/electronique.md,
// section 4.5). Without a load of constant power, this voltage goes only up or only down when one number changes alone. The direction follows
// from the change that 1 A more at this load gives everywhere: it is the product of two currents for a resistance, and the sign of one for a
// source or another load.
//
// A constant power takes less current when its voltage goes up, so another load can fall at both ends of a number. For the other loads, it
// is then a current from 0 to its power over its own lowest voltage. These lowest voltages follow from each other, and the search repeats until
// they stay. No circuit inside the sides can then go below them: with its powers raised slowly from 0, it cannot cross such a limit.
internal sealed class CircuitExtremes(CircuitRange range)
{
    public const int AllMotors = -2;
    public const int NoMotor = -1;

    private const int MostTurns = 6;
    private const int MostSweeps = 60;
    private const double SettledPart = 1e-11;

    // A current that is 0 in theory comes out near 1e-17 A with one sign or the other. The choice then stays as it was.
    private const double NoDirection = 1e-12;

    private readonly Dictionary<int, (CircuitState State, double[] Volts)> powers = [];

    // The search goes to the lowest or to the highest voltage of the load. The batteries go the way of "emptyBattery": empty for the lowest
    // voltage, full for the highest one. Motors is AllMotors: each one can be blocked or still. NoMotor: each one is still. A number: this one is
    // blocked and the others are still. "Still": the checked load takes no current.
    public LoadVoltage Voltage(int load, bool lowest, bool emptyBattery, int motors, bool still = false)
    {
        if (!powers.TryGetValue(motors, out var known))
            powers.Add(motors, known = LowestOfPowers(motors));
        // With a limit that does not exist, the lowest voltage has no number for the same reason, and the highest one proves nothing.
        return known.State == CircuitState.Solved ? Search(load, lowest, emptyBattery, motors, still, known.Volts)
            : new(lowest == emptyBattery ? known.State : CircuitState.NotSettled, null);
    }

    // The lowest voltage of each load of constant power. The first turn gives each other one no current, and the voltages then only go down.
    private (CircuitState, double[]) LowestOfPowers(int motors)
    {
        var volts = Enumerable.Repeat(double.PositiveInfinity, range.Loads.Count).ToArray();
        var loads = Enumerable.Range(0, volts.Length).Where(i => range.Loads[i].Most is { Kind: LoadKind.Watts, Amount: > 0 } && Takes(i, motors)).ToArray();
        for (var sweep = 0; sweep < MostSweeps; sweep++)
        {
            var settled = true;
            foreach (var i in loads)
            {
                var (state, lower) = Search(i, true, true, motors, false, volts);
                if (state is CircuitState.Collapse or CircuitState.NotSettled)
                    return (state, volts);
                // A load with no source or no way back takes no current from the others.
                if (lower is not { } number)
                    continue;
                settled &= volts[i] - number <= SettledPart * number;
                volts[i] = number;
            }
            if (settled)
                return (CircuitState.Solved, volts);
        }
        return (CircuitState.NotSettled, volts);
    }

    private bool Takes(int load, int motors) => !range.Loads[load].CanBlock || motors == AllMotors || motors == load;

    private LoadVoltage Search(int load, bool lowest, bool emptyBattery, int motors, bool still, double[] powerVolts)
    {
        // True: the high side of a resistance or of a source, and the largest current of a load.
        var ohm = Enumerable.Repeat(lowest, range.Conductors.Count).ToArray();
        var sourceOhm = Enumerable.Repeat(lowest, range.Sources.Count).ToArray();
        var volts = Enumerable.Repeat(!lowest, range.Sources.Count).ToArray();
        var draws = Enumerable.Repeat(lowest, range.Loads.Count).ToArray();
        var others = Enumerable.Range(0, range.Loads.Count).Where(i => i != load && Takes(i, motors)).ToArray();
        var (least, most) = (range.Loads[load].Least, range.Loads[load].Most);
        var own = still ? new Load(most.Plus, most.Minus, LoadKind.Amps, 0) : lowest ? most : least;
        for (var turn = 0; turn < MostTurns; turn++)
        {
            // The checked load is the first one. A load with no current is not in the circuit, so it brings no way back to another one.
            Circuit circuit = new(range.Nets,
                [.. range.Conductors.Select((wire, i) => new Conductor(wire.A, wire.B, ohm[i] ? wire.HighOhm : wire.LowOhm))],
                [.. range.Sources.Select((source, i) => new Source(source.Plus, source.Minus, volts[i] ? source.HighVolts : source.LowVolts, sourceOhm[i] ? source.HighOhm : source.LowOhm))],
                [own, .. others.Where(i => draws[i] || motors == i).Select(i => Other(i, draws[i]))]);
            var (solution, change) = CircuitSolver.Solve(circuit, 0);
            if (change is null)
                return new(solution.Loads[0], null);

            var moved = false;
            // "Falls" is above 0 when the high side makes the voltage fall.
            void Choose(bool[] side, int i, double? falls, bool down)
            {
                if (falls is not { } known || Math.Abs(known) < NoDirection || side[i] == (known > 0 == down))
                    return;
                side[i] = !side[i];
                moved = true;
            }
            for (var i = 0; i < ohm.Length; i++)
                Choose(ohm, i, solution.ConductorAmps[i] * change.ConductorAmps[i], lowest);
            for (var i = 0; i < volts.Length; i++)
            {
                Choose(sourceOhm, i, solution.SourceAmps[i] * change.SourceAmps[i], lowest);
                Choose(volts, i, -change.SourceAmps[i], range.Sources[i].IsBattery ? emptyBattery : lowest);
            }
            foreach (var i in others)
                Choose(draws, i, change.Volts[range.Loads[i].Most.Minus] - change.Volts[range.Loads[i].Most.Plus], lowest);
            if (!moved)
                return new(CircuitState.Solved, solution.LoadVolts[0]);
        }
        return new(CircuitState.NotSettled, null);

        Load Other(int i, bool draws)
        {
            var one = draws ? range.Loads[i].Most : range.Loads[i].Least;
            return one.Kind == LoadKind.Watts ? one with { Kind = LoadKind.Amps, Amount = draws ? one.Amount / powerVolts[i] : 0 } : one;
        }
    }
}
