using Design.Values;

namespace Design.Electric;

// Together: the lowest voltage when each motor can be blocked. Alone: the lowest voltage with the worst single motor, when the line is not good
// with all of them. Highest: the highest voltage, with the checked motor still.
public readonly record struct VoltageLine(Verdict Word, LoadVoltage Together, LoadVoltage? Alone, LoadVoltage Highest);

// Careful: the sum of the loads whose current can go through the conductor, each one with no loss before it. Together: the solved current with
// each motor blocked, the full battery and the low resistances. Null: a voltage falls, so the current is not known. Careful is also null when
// two loads are in series or two sources are joined.
public readonly record struct CurrentLine(Verdict Word, double? Careful, double? Together);

// The current of one conductor when a fault joins two nets. Lowest is 0 when no current is certain. Highest is null when no limit is known. A fuse at
// the source has the current of the conductor that starts there.
public readonly record struct ShortCircuitAmps(double Lowest, double? Highest);

// The words of the loads and of the conductors of one circuit (docs/design/sheets/electronique.md, sections 4.5 and 4.6). "Good": the line
// passes with all motors blocked and the worst side of each number. "Refused": one blocked motor alone fails, also with the best side of each
// number that nobody knows. Between the two it depends, and the motion can decide.
public sealed class CircuitLines(CircuitRange range)
{
    private readonly CircuitExtremes extremes = new(range);
    private readonly double?[] mostAmps = new double?[range.Loads.Count];
    private readonly (bool Loop, bool[] Conductors)?[] loops = new (bool, bool[])?[range.Loads.Count];
    private (bool[] Loads, bool[] Conductors)? inLoop;
    private bool[]? idle;

    // The full battery and the low resistances give the largest currents.
    private readonly Circuit full = new(range.Nets,
        [.. range.Conductors.Select(wire => new Conductor(wire.A, wire.B, wire.LowOhm))],
        [.. range.Sources.Select(source => new Source(source.Plus, source.Minus, source.HighVolts, source.LowOhm))],
        [.. range.Loads.Select(load => load.Most)]);
    private CircuitSolution? together;
    private double[]? careful;
    private bool hasCareful;

    // If the voltages of the circuit of this conductor are lowest with each high resistance and with each load at its most. It has no loop, and no conductor has currents in two directions.
    public bool HasOrder(int conductor) => extremes.HasOrder(conductor);

    // The current that goes through the conductor for certain while no motor takes a current. 0: there is no proof of a current.
    public double LeastAmpsWithStillMotors(int conductor) => extremes.LeastAmps(conductor, -1);

    // Needed and accepted are the lowest and the highest voltage that the load permits.
    public VoltageLine Voltage(int load, double needed, double accepted)
    {
        // The motors to look at one by one: the checked load when it is a motor, or each motor. -1: no motor is blocked.
        var isMotor = range.Loads[load].CanBlock;
        int[] motors = isMotor ? [load] : [.. MotorsOfTheMachine(), -1];
        var lowest = extremes.Lowest(load, Motors.Free);
        // When the choices are too many, a careful limit can still show that the line passes. It cannot show that it fails.
        if (lowest.State == CircuitState.NotSettled && Careful() is { } limits && CircuitChecks.AtMost(needed, limits[load]))
            lowest = new(CircuitState.Solved, limits[load]);
        var low = Word(lowest, needed, double.MaxValue);
        LoadVoltage? alone = null;
        if (low != Verdict.Good)
        {
            alone = motors.Select(motor => extremes.Lowest(load, Motors.One, motor)).MinBy(one => one.Volts ?? double.MinValue);
            // A voltage that falls with the best side of each number is a proof too.
            low = Failed(low, motors.Any(motor => Word(extremes.HighestWithEmptyBattery(load, Motors.One, motor), needed, double.MaxValue) == Verdict.Refused)
                || lowest.State == CircuitState.NotSettled && CarefulVoltages.HasTwoSides(range) && Word(WithNoOtherLoad(load), needed, double.MaxValue) == Verdict.Refused);
        }

        // A motor that stands still gets the highest voltage. Another motor can raise it through a common minus.
        var highest = extremes.Highest(load, Motors.Free, still: isMotor);
        // Each load is between the two sides of the only source, so none gets more than its open voltage.
        if (highest.State == CircuitState.NotSettled && Careful() is not null)
            highest = new(CircuitState.Solved, range.Sources[0].HighVolts);
        var high = Word(highest, double.MinValue, accepted);
        if (high != Verdict.Good)
            high = Failed(high, MotorsOfTheMachine().Where(motor => motor != load).Append(-1)
                .Any(motor => extremes.LowestWithFullBattery(load, Motors.One, motor, isMotor).Volts is { } volts && !CircuitChecks.AtMost(volts, accepted)));
        return new(Verdicts.Worst([low, high]), lowest, alone, highest);
    }

    public CurrentLine Current(int conductor, double limit)
    {
        double? careful = 0;
        together ??= CircuitSolver.Solve(full);
        inLoop ??= CircuitGraph.InALoopWithASource(full);
        idle ??= CircuitGraph.InALoopWithASource(full with { Loads = [] }).Conductors;
        for (var i = 0; i < range.Loads.Count; i++)
        {
            var (alone, conductors) = loops[i] ??= Alone(i);
            // A load in series with another one has a loop only when the two are on, and the sum of each one alone does not see its current.
            if (!alone && inLoop.Value.Loads[i])
                careful = null;
            if (conductors[conductor])
                careful += mostAmps[i] ??= MostAmps(i);
        }
        // Two joined sources send a current through this conductor with no load.
        if (idle[conductor])
            careful = null;
        double? solved = together.ConductorAmps[conductor] is { } amps ? Math.Abs(amps) : null;
        if (careful is { } most && CircuitChecks.AtMost(most, limit))
            return new(Verdict.Good, careful, solved);
        var refused = MotorsOfTheMachine().Append(-1).Any(motor => !CircuitChecks.AtMost(extremes.LeastAmps(conductor, motor), limit));
        return new(refused ? Verdict.Refused : careful is null ? Verdict.NotVerified : Verdict.Depends, careful, solved);
    }

    // The resistance of the place where two nets touch, for the lowest current.
    private const double TouchOhm = 1e-9;

    // The nets a and b touch, or two wires touch before them. "Along" gives the conductors on which this place can be: the wires of the cable that ends
    // at a and b. The highest current then has none of their resistance. The lowest one has the empty battery, the high resistances and each load
    // that takes voltage from the fault.
    public ShortCircuitAmps ShortCircuit(int conductor, int a, int b, params int[] along)
    {
        Circuit Fault(params Conductor[] added) => full with { Conductors = [.. full.Conductors.Select((wire, i) => along.Contains(i) ? wire with { Ohm = 0 } : wire), .. added], Loads = [] };
        Conductor touch = new(a, b, 0);
        var fault = Fault(touch);
        var joined = CircuitGraph.Groups(range.Nets, fault.Conductors.Select(wire => (wire.A, wire.B)).Concat(fault.Sources.Select(source => (source.Plus, source.Minus))));
        var sides = CircuitGraph.Groups(range.Nets, range.Conductors.Select(wire => (wire.A, wire.B)));
        bool IsHere(int net) => joined[net] == joined[range.Conductors[conductor].A];
        var sources = Enumerable.Range(0, range.Sources.Count).Where(i => IsHere(range.Sources[i].Plus)).ToArray();
        bool IsBetween(Load load, SourceRange source) => sides[load.Plus] == sides[source.Plus] && sides[load.Minus] == sides[source.Minus];
        // A motor that turns gives its current back into the fault. Each other load only takes current, as a resistance does. So no conductor of any
        // circuit has more than all sources in a short circuit at their own pins, and these motors.
        double Back(Load load) => load.Kind == LoadKind.Ohm ? load.BackVolts / load.Amount : 0;
        double? Limited(double? amps, SourceRange source) => amps is null && double.IsInfinity(source.HighLimitAmps) ? null : Math.Min(amps ?? double.PositiveInfinity, source.HighLimitAmps);
        var turning = range.Loads.Sum(load => Back(load.Most));
        // The limits below hold for one source, with each load from its plus side to its minus side. Two motors in series, a load beside a wire and a
        // second source have the wide limit.
        if (sources is not [var only] || full.Loads.Any(load => (IsHere(load.Plus) || IsHere(load.Minus)) && !IsBetween(load, range.Sources[only])))
        {
            double? all = turning;
            foreach (var one in range.Sources)
                all += Limited(one.LowOhm > 0 ? one.HighVolts / one.LowOhm : null, one);
            return new(0, all);
        }
        var source = range.Sources[only];
        double? SourceAmps(Circuit circuit) => Limited(CircuitSolver.Solve(circuit).SourceAmps[only], source);

        // Two limits for the highest current. First: the fault, and each load that can use the conductor then. A constant power takes more current
        // while its voltage falls, so this sum has no limit with one.
        var isInFault = CircuitGraph.InALoopWithASource(fault).Conductors[conductor];
        // The voltages of motors that turn can add to the one of the source.
        var top = source.HighVolts + range.Loads.Sum(load => load.Most.BackVolts);
        double? Most(Load load) => load.Kind switch { LoadKind.Ohm => top / load.Amount, LoadKind.Amps => load.Amount, _ => null };
        var sum = isInFault ? SourceAmps(fault) : 0;
        foreach (var load in full.Loads)
            if (CircuitGraph.InALoopWithASource(fault with { Loads = [load] }).Conductors[conductor])
                sum += Most(load);
        // Second: what is behind the conductor takes at most the current of a short circuit from its far end to the other side of the source.
        var isOneSide = sides[a] == sides[b];
        var near = CircuitGraph.Groups(range.Nets, range.Conductors.Where((_, i) => i != conductor).Select(wire => (wire.A, wire.B)).Concat(isOneSide ? [(a, b)] : []));
        var (first, second) = (range.Conductors[conductor].A, range.Conductors[conductor].B);
        double? Behind(int far) => sides[far] == sides[source.Plus] || sides[far] == sides[source.Minus]
            ? SourceAmps(Fault([new(far, sides[far] == sides[source.Plus] ? source.Minus : source.Plus, 0), .. isOneSide ? [touch] : Array.Empty<Conductor>()])) : null;
        bool IsNear(int net) => near[net] == near[source.Plus] || near[net] == near[source.Minus];
        var behind = IsNear(first) == IsNear(second) ? Behind(first) is { } x && Behind(second) is { } y ? Math.Max(x, y) : null : Behind(IsNear(first) ? second : first);
        if (behind is not { } narrow)
            return new(0, Limited(sum, source) + turning);

        // A resistance beside the conductor can send its current back into the fault, when the fault pulls the plus side below a minus that is lifted.
        var cut = full with { Conductors = [.. full.Conductors.Where((_, i) => i != conductor)] };
        var beside = Enumerable.Range(0, range.Loads.Count).Where(i => CircuitGraph.InALoopWithASource(cut with { Loads = [range.Loads[i].Most] }).Loads[0]).ToHashSet();
        var wide = narrow + turning + beside.Select(i => range.Loads[i].Most).Where(load => load.Kind == LoadKind.Ohm).Sum(load => top / load.Amount);

        // Each load can be on or still while the nets touch. A constant power can fall here. When its whole current goes through the conductor, this
        // current has the limit of what is behind.
        LoadRange touching = new(new(a, b, LoadKind.Ohm, TouchOhm));
        CircuitExtremes extremesOfFault = new(range with
        {
            Conductors = [.. range.Conductors.Select((wire, i) => along.Contains(i) ? wire with { LowOhm = 0 } : wire)],
            Loads = [touching, .. range.Loads.Select((load, i) => load.Most.Kind == LoadKind.Watts && !beside.Contains(i)
                ? new LoadRange(load.Most with { Kind = LoadKind.Amps, Amount = wide }, true) : load with { CanBlock = true })],
        });
        // The order does not know a fault in the middle of a cable.
        var hasOrder = extremesOfFault.HasOrder(conductor);
        var limit = hasOrder && along.Length == 0 ? narrow : wide;
        var lowest = isInFault && (hasOrder || along.Length == 0) ? extremesOfFault.LeastAmpsOfFault(conductor, 0) : 0;
        // A supply lowers its voltage at a limit. When its sheet gives none, no current is certain. What the loads beside the conductor can take of the
        // limit is not certain for the fault.
        var certain = source.IsBattery || !double.IsInfinity(source.LowLimitAmps) ? source.LowLimitAmps : 0;
        if (!double.IsInfinity(certain))
        {
            double? rest = certain;
            foreach (var i in beside)
                rest -= Most(range.Loads[i].Most);
            lowest = hasOrder && rest is { } amps ? Math.Min(lowest, Math.Max(0, amps)) : 0;
        }
        return new(lowest, Limited(sum is { } total ? Math.Min(total, limit) : limit, source) + (double.IsInfinity(source.HighLimitAmps) ? 0 : turning));
    }

    private double[]? Careful()
    {
        if (!hasCareful && CarefulVoltages.HasTwoSides(range))
            careful = CarefulVoltages.Lowest(range, [.. range.Loads.Select((_, i) => (loops[i] ??= Alone(i)).Conductors)]);
        hasCareful = true;
        return careful;
    }

    // With two sides, each other load only lowers the voltage. So this one is the best, for the empty battery.
    private LoadVoltage WithNoOtherLoad(int load)
    {
        var source = range.Sources[0];
        var solution = CircuitSolver.Solve(full with { Sources = [full.Sources[0] with { Volts = source.IsBattery ? source.LowVolts : source.HighVolts }], Loads = [range.Loads[load].Least] });
        return new(solution.Loads[0], solution.LoadVolts[0]);
    }

    private static Verdict Word(LoadVoltage one, double lowest, double highest) => CircuitChecks.Voltage(one.State, one.Volts, lowest, highest);

    private static Verdict Failed(Verdict word, bool isProven) => isProven ? Verdict.Refused : word == Verdict.Refused ? Verdict.Depends : word;

    private IEnumerable<int> MotorsOfTheMachine() => Enumerable.Range(0, range.Loads.Count).Where(i => range.Loads[i].CanBlock);

    // If a load has a loop with a source when it is the only load, and the conductors of this loop.
    private (bool Loop, bool[] Conductors) Alone(int load)
    {
        var (loads, conductors) = CircuitGraph.InALoopWithASource(full with { Loads = [range.Loads[load].Most] });
        return (loads[0], conductors);
    }

    // Not less than the largest current of a load. A resistance takes less than its own current at the voltage that is there without it. With exchanged
    // pins, the voltage of a motor that turns adds to it.
    private double? MostAmps(int load)
    {
        var most = range.Loads[load].Most;
        if (most.Kind == LoadKind.Amps)
            return most.Amount;
        if (most.Kind == LoadKind.Watts)
            return most.Amount / (extremes.Lowest(load, Motors.Free).Volts ?? Careful()?[load]);
        return (extremes.OpenVolts(load) ?? (Careful() is null ? null : range.Sources[0].HighVolts)) is { } volts ? (volts + most.BackVolts) / most.Amount : null;
    }
}
