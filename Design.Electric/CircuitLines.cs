using Design.Values;

namespace Design.Electric;

// Together: the lowest voltage when each motor can be blocked. Alone: the lowest voltage with the worst single motor, when the line is not good
// with all of them. Highest: the highest voltage, with the checked motor still.
public readonly record struct VoltageLine(Verdict Word, LoadVoltage Together, LoadVoltage? Alone, LoadVoltage Highest);

// Careful: the sum of the loads whose current can go through the conductor, each one with no loss before it. Together: the solved current with
// each motor blocked, the full battery and the low resistances. Null: a voltage falls, so the current is not known.
public readonly record struct CurrentLine(Verdict Word, double? Careful, double? Together);

// The words of the loads and of the conductors of one circuit (docs/design/sheets/electronique.md, sections 4.5 and 4.6). "Good": the line
// passes with all motors blocked and the worst side of each number. "Refused": one blocked motor alone fails, also with the best side of each
// number that nobody knows. Between the two it depends, and the motion can decide.
public sealed class CircuitLines(CircuitRange range)
{
    private readonly CircuitExtremes extremes = new(range);
    private readonly double?[] mostAmps = new double?[range.Loads.Count];
    private readonly Dictionary<(int Load, int Motor), double> leastAmps = [];
    private readonly bool[][] loops = new bool[range.Loads.Count][];

    // The full battery and the low resistances give the largest currents.
    private readonly Circuit full = new(range.Nets,
        [.. range.Conductors.Select(wire => new Conductor(wire.A, wire.B, wire.LowOhm))],
        [.. range.Sources.Select(source => new Source(source.Plus, source.Minus, source.HighVolts, source.LowOhm))],
        [.. range.Loads.Select(load => load.Most)]);
    private CircuitSolution? together;

    // Needed and accepted are the lowest and the highest voltage that the load permits.
    public VoltageLine Voltage(int load, double needed, double accepted)
    {
        // The motors to look at one by one: the checked load when it is a motor, or each motor.
        var isMotor = range.Loads[load].CanBlock;
        int[] motors = isMotor ? [load] : [.. Motors().DefaultIfEmpty(CircuitExtremes.NoMotor)];
        var worst = extremes.Voltage(load, true, true, CircuitExtremes.AllMotors);
        var low = Word(worst, motors.Select(motor => extremes.Voltage(load, false, true, motor)), needed, double.MaxValue);
        LoadVoltage? alone = low == Verdict.Good ? null : motors.Select(motor => extremes.Voltage(load, true, true, motor)).MinBy(one => one.Volts ?? double.MinValue);

        // A motor that stands still gets the highest voltage. Another motor can raise it through a common minus.
        var highest = extremes.Voltage(load, false, false, CircuitExtremes.AllMotors, isMotor);
        var high = Word(highest, Motors().Where(motor => motor != load).Append(CircuitExtremes.NoMotor).Select(motor => extremes.Voltage(load, true, false, motor, isMotor)), double.MinValue, accepted);
        return new(Verdicts.Worst([low, high]), worst, alone, highest);
    }

    public CurrentLine Current(int conductor, double limit)
    {
        double? careful = 0;
        List<int> through = [];
        for (var i = 0; i < range.Loads.Count; i++)
        {
            if (!(loops[i] ??= CircuitGraph.InALoopWithASource(full with { Loads = [range.Loads[i].Most] }).Conductors)[conductor])
                continue;
            through.Add(i);
            careful += mostAmps[i] ??= MostAmps(i);
        }
        together ??= CircuitSolver.Solve(full);
        double? solved = together.ConductorAmps[conductor] is { } amps ? Math.Abs(amps) : null;
        if (careful is { } most && CircuitChecks.AtMost(most, limit))
            return new(Verdict.Good, careful, solved);

        // Without the conductor, a load that has no loop left sent its whole current through it.
        var cut = full with { Conductors = [.. full.Conductors.Where((_, i) => i != conductor)] };
        var whole = through.Where(i => !CircuitGraph.InALoopWithASource(cut with { Loads = [range.Loads[i].Most] }).Loads[0]).ToArray();
        var refused = Motors().Append(CircuitExtremes.NoMotor)
            .Any(motor => !CircuitChecks.AtMost(whole.Where(i => i == motor || !range.Loads[i].CanBlock).Sum(i => LeastAmps(i, motor)), limit));
        return new(refused ? Verdict.Refused : careful is null ? Verdict.NotVerified : Verdict.Depends, careful, solved);
    }

    private static Verdict Word(LoadVoltage worst, IEnumerable<LoadVoltage> best, double lowest, double highest)
    {
        Verdict Of(LoadVoltage one) => CircuitChecks.Voltage(one.State, one.Volts, lowest, highest);
        var word = Of(worst);
        return word == Verdict.Good ? word : best.Any(one => Of(one) == Verdict.Refused) ? Verdict.Refused : word == Verdict.Refused ? Verdict.Depends : word;
    }

    private IEnumerable<int> Motors() => Enumerable.Range(0, range.Loads.Count).Where(i => range.Loads[i].CanBlock);

    // Not less than the largest current of a load. A resistance takes less than its own current at the voltage that is there without it.
    private double? MostAmps(int load)
    {
        var most = range.Loads[load].Most;
        return most.Kind switch
        {
            LoadKind.Amps => most.Amount,
            LoadKind.Watts => most.Amount / extremes.Voltage(load, true, true, CircuitExtremes.AllMotors).Volts,
            _ => extremes.Voltage(load, false, false, CircuitExtremes.AllMotors, true).Volts / most.Amount,
        };
    }

    // The current that the load takes also with the best side of each number that nobody knows. 0 when it has no voltage.
    private double LeastAmps(int load, int motor)
    {
        if (leastAmps.TryGetValue((load, motor), out var amps))
            return amps;
        var least = range.Loads[load].Least;
        var isOhm = least.Kind == LoadKind.Ohm;
        amps = least.Kind == LoadKind.Amps ? least.Amount
            : extremes.Voltage(load, isOhm, !isOhm, motor).Volts is not { } volts ? 0
            : isOhm ? Math.Max(0, (volts - least.BackVolts) / least.Amount) : least.Amount / volts;
        return leastAmps[(load, motor)] = amps;
    }
}
