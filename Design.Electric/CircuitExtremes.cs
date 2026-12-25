namespace Design.Electric;

// Which motors take a current. Each other load always takes one.
internal enum Motors
{
    // Each motor can be blocked or still.
    Free,

    // One motor is blocked and the others are still. With no number of a motor, each one is still.
    One,
}

// The lowest and the highest voltage of a load, and the lowest current of a conductor, over each choice of the numbers inside their sides
// (docs/design/sheets/electronique.md, section 4.5).
//
// When one number changes alone, a voltage goes only up or only down. So its lowest and its highest value are at a choice of sides. In an
// ordered island (CircuitPaths) the side of each number is known, and one circuit gives the answer. In another island, two numbers can need each
// other: this class tries each choice, and gives "not settled" when they are too many.
//
// A load of constant power takes less current when its voltage goes up, so it has no such direction. For the other loads, it is a current between
// its power over its highest voltage and its power over its lowest one. The lowest voltages of these loads follow from each other, and the search
// repeats until they stay. No circuit inside the sides goes below them: when its powers go up slowly from 0, it cannot cross such a limit.
internal sealed class CircuitExtremes
{
    private const int MostChoices = 1024;
    private const int MostSweeps = 60;
    private const double SettledPart = 1e-11;

    private readonly CircuitRange range;
    private readonly CircuitPaths paths;
    private readonly CircuitState[] states;
    private readonly Dictionary<(Motors, int, int), (CircuitState State, double[] Volts)> lowest = [];
    private readonly Dictionary<(Motors, int, int), double[]> highest = [];
    private readonly Dictionary<int, bool> ordered = [];

    public CircuitExtremes(CircuitRange range)
    {
        if (range.Loads.Any(load => load.Least with { Amount = 0 } != load.Most with { Amount = 0 }))
            throw new ArgumentException("The two sides of a load differ in more than their amount.");
        // Exchanged sides would give the best answer in place of the worst one. A larger resistance takes less current.
        if (range.Conductors.Any(wire => !(wire.LowOhm <= wire.HighOhm))
            || range.Sources.Any(source => !(source.LowVolts <= source.HighVolts && source.LowOhm <= source.HighOhm && source.LowLimitAmps <= source.HighLimitAmps))
            || range.Loads.Any(load => load.Most.Kind == LoadKind.Ohm ? !(load.Most.Amount <= load.Least.Amount) : !(load.Least.Amount <= load.Most.Amount)))
            throw new ArgumentException("The low side of a number is above its high side, or a side is not a number.");
        this.range = range;
        Circuit all = new(range.Nets, [.. range.Conductors.Select(wire => new Conductor(wire.A, wire.B, wire.LowOhm))],
            [.. range.Sources.Select(source => new Source(source.Plus, source.Minus, source.HighVolts, source.LowOhm))], [.. range.Loads.Select(load => load.Most)]);
        paths = new(all, CircuitGraph.InALoopWithASource(all).Loads);
        states = [.. CircuitSolver.Solve(all).Loads];
    }

    // If each number has one direction in the island of the conductor. No current goes backwards then.
    public bool HasOrder(int conductor) => IsOrdered(paths.IslandOfElement[conductor]);

    // The worst side of each number: empty batteries for the lowest voltage, full ones for the highest one. "Still": the load takes no current.
    public LoadVoltage Lowest(int load, Motors motors, int motor = -1, bool still = false) => Voltage(load, true, motors, motor, still, false);

    public LoadVoltage Highest(int load, Motors motors, int motor = -1, bool still = false) => Voltage(load, false, motors, motor, still, false);

    // The best side of each number that nobody knows, for a proof that the load fails. The one battery of the load is not such a number: it is full,
    // then empty. So the proof can use the end of it that is bad for the load.
    public LoadVoltage HighestWithEmptyBattery(int load, Motors motors, int motor = -1) => Voltage(load, false, motors, motor, false, true);

    public LoadVoltage LowestWithFullBattery(int load, Motors motors, int motor, bool still) => Voltage(load, true, motors, motor, still, true);

    // A current that goes through the conductor for certain when its battery is full. 0: there is no proof of a current.
    public double LeastAmps(int conductor, int motor) => LeastAmps(conductor, Motors.One, motor, true, null);

    // The lowest current of the conductor while the load "fault" is a short circuit. Each motor can be blocked or still, the battery can be empty, and
    // another load keeps its current also when its voltage falls.
    public double LeastAmpsOfFault(int conductor, int fault) => LeastAmps(conductor, Motors.Free, -1, false, fault);

    private double LeastAmps(int conductor, Motors motors, int motor, bool isFull, int? fault)
    {
        var island = paths.IslandOfElement[conductor];
        var isOrdered = IsOrdered(island);
        var battery = isFull ? OnlyBattery(island, source => !isOrdered || paths.OnOneWay(range.Conductors.Count + source, conductor)) : null;
        (int, bool)? first = fault is { } one ? (one, false) : null;
        double Amps(Circuit circuit) => CircuitSolver.Solve(circuit, fault is not null) is var solution && solution.Loads.All(state => state == CircuitState.Solved) ? solution.ConductorAmps[conductor] ?? 0 : 0;
        if (LowestOfPowers(island, motors, motor).State != CircuitState.Solved)
            return 0;
        if (isOrdered)
            return Math.Max(0, (paths.IsForward(conductor) ? 1 : -1) * Amps(Build(island, motors, motor, first,
                element => paths.OnOneWay(element, conductor),
                source => source == battery || !paths.OnOneWay(range.Conductors.Count + source, conductor),
                load => !paths.Uses(load, conductor))));
        var (least, most) = (double.MaxValue, double.MinValue);
        var complete = Each(island, motors, motor, first, (circuit, full) =>
        {
            if (battery is { } own && !full(own))
                return;
            var amps = Amps(circuit);
            (least, most) = (Math.Min(least, amps), Math.Max(most, amps));
        });
        // A current that can go the two ways can also be 0.
        return complete && (least > 0 || most < 0) ? Math.Min(Math.Abs(least), Math.Abs(most)) : 0;
    }

    // Not less than the voltage at the pins of a load that takes no current, in the two directions. In an ordered island, each other load lowers the
    // voltage, so no loss counts.
    public double? OpenVolts(int load)
        => IsOrdered(paths.IslandOfLoad[load])
            ? Enumerable.Range(0, range.Sources.Count).Where(i => paths.Uses(load, range.Conductors.Count + i)).Sum(i => range.Sources[i].HighVolts)
            : Highest(load, Motors.Free, still: true).Volts is { } high && Lowest(load, Motors.Free, still: true).Volts is { } low ? Math.Max(high, -low) : null;

    private LoadVoltage Voltage(int load, bool low, Motors motors, int motor, bool still, bool oneBatteryAgainst)
    {
        if (states[load] is CircuitState.NoSource or CircuitState.NoReturn)
            return new(states[load], null);
        var island = paths.IslandOfLoad[load];
        // A lowest voltage, and each search in an island with no order, needs the largest current of the other loads. The order comes first: these
        // currents follow from it.
        var isOrdered = IsOrdered(island);
        if ((low || !isOrdered) && LowestOfPowers(island, motors, motor).State is not CircuitState.Solved and var state)
            return new(low ? state : CircuitState.NotSettled, null);
        return Search(load, low, motors, motor, still, oneBatteryAgainst);
    }

    private LoadVoltage Search(int load, bool low, Motors motors, int motor, bool still, bool oneBatteryAgainst)
    {
        var (island, wires) = (paths.IslandOfLoad[load], range.Conductors.Count);
        var battery = oneBatteryAgainst ? OnlyBattery(island, source => !IsOrdered(island) || paths.Uses(load, wires + source)) : null;
        var pins = range.Loads[load].Most;
        LoadVoltage Of(Circuit circuit)
        {
            var solution = CircuitSolver.Solve(circuit, !still);
            if (!still)
                return new(solution.Loads[0], solution.LoadVolts[0]);
            // The load is not in the circuit, so it is no way back for another one. Its pins have a voltage when the rest holds them together.
            var joined = CircuitGraph.Groups(circuit.Nets, circuit.Conductors.Select(wire => (wire.A, wire.B)).Concat(circuit.Sources.Select(source => (source.Plus, source.Minus)))
                .Concat(circuit.Loads.Where((_, i) => solution.Loads[i] is not (CircuitState.NoSource or CircuitState.NoReturn)).Select(one => (one.Plus, one.Minus))));
            return joined[pins.Plus] == joined[pins.Minus] && solution.Volts[pins.Plus] - solution.Volts[pins.Minus] is { } volts ? new(CircuitState.Solved, volts) : new(CircuitState.Collapse, null);
        }
        if (IsOrdered(island))
            return Of(Build(island, motors, motor, (load, still),
                element => paths.Uses(load, element) == low,
                source => (paths.Uses(load, wires + source) != low) != (source == battery),
                other => low));

        // One answer for each end of the battery, then the end that is bad for the load.
        var ends = new LoadVoltage?[2];
        if (!Each(island, motors, motor, (load, still), (circuit, full) =>
        {
            ref var end = ref ends[battery is { } one && full(one) ? 1 : 0];
            var now = Of(circuit);
            // For the lowest voltage, a choice with no voltage is the lowest one. For the highest voltage, it says nothing beside a choice with one.
            if (end is not { } best || (low ? best.Volts is not null && !(now.Volts >= best.Volts) : now.Volts is not null && !(now.Volts <= best.Volts)))
                end = now;
        }))
            return new(CircuitState.NotSettled, null);
        if (battery is null)
            return ends[0]!.Value;
        return low ? ends[1] ?? ends[0]!.Value : ends[0] ?? ends[1]!.Value;
    }

    // The lowest voltage of each load of constant power of one island. The first turn gives each other one no current, and the voltages then
    // only go down.
    private (CircuitState State, double[] Volts) LowestOfPowers(int island, Motors motors, int motor)
    {
        if (lowest.TryGetValue((motors, motor, island), out var known))
            return known;
        var volts = Enumerable.Repeat(double.PositiveInfinity, range.Loads.Count).ToArray();
        var state = CircuitState.NotSettled;
        // The searches below read the voltages that are known until now.
        lowest[(motors, motor, island)] = (CircuitState.Solved, volts);
        highest[(motors, motor, island)] = [.. volts];
        for (var sweep = 0; sweep < MostSweeps && state == CircuitState.NotSettled; sweep++)
        {
            state = CircuitState.Solved;
            foreach (var i in Powers(island, motors, motor))
            {
                var one = Search(i, true, motors, motor, false, false);
                if (one.Volts is not { } number)
                {
                    state = one.State;
                    sweep = MostSweeps;
                    break;
                }
                if (volts[i] - number > SettledPart * number)
                    state = CircuitState.NotSettled;
                volts[i] = Math.Min(volts[i], number);
            }
        }
        highest.Remove((motors, motor, island));
        return lowest[(motors, motor, island)] = (state, volts);
    }

    // Not less than the highest voltage of each load of constant power. Each turn starts from a limit that holds, so each turn gives one that holds.
    private double[] HighestOfPowers(int island, Motors motors, int motor)
    {
        if (highest.TryGetValue((motors, motor, island), out var volts))
            return volts;
        highest[(motors, motor, island)] = volts = [.. Enumerable.Repeat(double.PositiveInfinity, range.Loads.Count)];
        var settled = false;
        for (var sweep = 0; sweep < MostSweeps && !settled; sweep++)
        {
            settled = true;
            foreach (var i in Powers(island, motors, motor))
                if (Search(i, false, motors, motor, false, false).Volts is { } number && volts[i] - number > SettledPart * number)
                    (volts[i], settled) = (number, false);
        }
        return volts;
    }

    // The order of CircuitPaths holds while no current goes backwards. With two sources, a strong one can lift the common minus above the plus of a
    // small one. With one source, a voltage below 0 needs a card that falls, and the word of this card says it.
    private bool IsOrdered(int island)
    {
        if (ordered.TryGetValue(island, out var known))
            return known;
        ordered[island] = paths.IsOrdered(island);
        if (!ordered[island] || Enumerable.Range(range.Conductors.Count, range.Sources.Count).Count(i => paths.IslandOfElement[i] == island) < 2)
            return ordered[island];
        if (LoadsOf(island).Where(i => range.Loads[i].Most.Kind == LoadKind.Ohm).ToArray().All(i => Lowest(i, Motors.Free).Volts >= 0))
            return true;
        foreach (var key in lowest.Keys.Where(key => key.Item3 == island).ToArray())
            lowest.Remove(key);
        foreach (var key in highest.Keys.Where(key => key.Item3 == island).ToArray())
            highest.Remove(key);
        return ordered[island] = false;
    }

    private IEnumerable<int> Powers(int island, Motors motors, int motor)
        => LoadsOf(island).Where(i => range.Loads[i].Most is { Kind: LoadKind.Watts, Amount: > 0 } && Takes(i, motors, motor));

    private IEnumerable<int> LoadsOf(int island)
        => Enumerable.Range(0, range.Loads.Count).Where(i => paths.IslandOfLoad[i] == island && states[i] is not (CircuitState.NoSource or CircuitState.NoReturn));

    private bool Takes(int load, Motors motors, int motor) => !range.Loads[load].CanBlock || motors == Motors.Free || load == motor;

    // The battery of a question, when it has one source only and this source is a battery with two ends.
    private int? OnlyBattery(int island, Func<int, bool> counts)
        => Enumerable.Range(0, range.Sources.Count).Where(i => paths.IslandOfElement[range.Conductors.Count + i] == island && counts(i)).Take(2).ToArray() is [var one]
            && range.Sources[one] is { IsBattery: true } battery && battery.LowVolts < battery.HighVolts ? one : null;

    // A circuit with one side of each number. The checked load is the first one. A load with no current is not in the circuit.
    private Circuit Build(int island, Motors motors, int motor, (int Load, bool Still)? asked, Func<int, bool> highOhm, Func<int, bool> highVolts, Func<int, bool> most)
    {
        List<Load> loads = [];
        if (asked is { Still: false } question)
            loads.Add(most(question.Load) ? range.Loads[question.Load].Most : range.Loads[question.Load].Least);
        foreach (var i in LoadsOf(island).Where(i => i != asked?.Load && Takes(i, motors, motor)))
        {
            var isMost = most(i);
            // A motor that can stand still takes no current on its low side.
            if (!isMost && motors == Motors.Free && range.Loads[i].CanBlock)
                continue;
            var one = isMost ? range.Loads[i].Most : range.Loads[i].Least;
            loads.Add(one.Kind != LoadKind.Watts ? one : one with
            {
                Kind = LoadKind.Amps,
                Amount = one.Amount / (isMost ? LowestOfPowers(island, motors, motor).Volts[i] : HighestOfPowers(island, motors, motor)[i]),
            });
        }
        return new(range.Nets,
            [.. range.Conductors.Select((wire, i) => new Conductor(wire.A, wire.B, highOhm(i) ? wire.HighOhm : wire.LowOhm))],
            [.. range.Sources.Select((source, i) => new Source(source.Plus, source.Minus, highVolts(i) ? source.HighVolts : source.LowVolts, highOhm(range.Conductors.Count + i) ? source.HighOhm : source.LowOhm))],
            loads);
    }

    // Gives a circuit for each choice of the sides in one island, and says which sources have their high voltage. False: the choices are too many.
    private bool Each(int island, Motors motors, int motor, (int Load, bool Still)? asked, Action<Circuit, Func<int, bool>> give)
    {
        var wires = range.Conductors.Count;
        var ohms = Enumerable.Range(0, wires + range.Sources.Count).Where(i => paths.IslandOfElement[i] == island && paths.Key(i) is not null
            && (i < wires ? range.Conductors[i].LowOhm < range.Conductors[i].HighOhm : range.Sources[i - wires].LowOhm < range.Sources[i - wires].HighOhm)).GroupBy(paths.Key).ToArray();
        var volts = Enumerable.Range(0, range.Sources.Count).Where(i => paths.IslandOfElement[wires + i] == island && range.Sources[i].LowVolts < range.Sources[i].HighVolts).ToArray();
        var loads = LoadsOf(island).Where(i => Takes(i, motors, motor) && !(i == asked?.Load && asked.Value.Still)
            && (range.Loads[i].Least != range.Loads[i].Most || i != asked?.Load && (motors == Motors.Free && range.Loads[i].CanBlock || range.Loads[i].Most.Kind == LoadKind.Watts))).ToArray();
        var count = ohms.Length + volts.Length + loads.Length;
        if (count >= 31 || 1 << count > MostChoices)
            return false;
        var bits = new Dictionary<(char, int), int>();
        foreach (var (bit, group) in ohms.Index())
            foreach (var element in group)
                bits.Add(('o', element), bit);
        foreach (var (bit, source) in volts.Index())
            bits.Add(('v', source), ohms.Length + bit);
        foreach (var (bit, load) in loads.Index())
            bits.Add(('l', load), ohms.Length + volts.Length + bit);
        for (var choice = 0; choice < 1 << count; choice++)
        {
            var now = choice;
            bool Side(char kind, int i) => bits.TryGetValue((kind, i), out var bit) && (now >> bit & 1) == 1;
            give(Build(island, motors, motor, asked, i => Side('o', i), i => Side('v', i), i => Side('l', i)), i => Side('v', i));
        }
        return true;
    }
}
