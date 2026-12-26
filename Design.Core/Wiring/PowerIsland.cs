using Design.Contracts;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Queries;
using Design.Electric;
using Design.Values;

namespace Design.Core.Wiring;

// A wire in its cable: the resistance of 1 m at 20 °C, its length in metres, and what its heat needs. Null: nobody knows it.
internal sealed record WireRun(WireKind? Kind, SheetNumber OhmPerMetre, double? Metres, int Together, double? InsulationCelsius);

// A conductor between two nodes. LowOhm and HighOhm are its plugs or its link. PerUnknown is what the resistance grows with 1 of the number that nobody knows.
internal sealed record Branch(int A, int B, double LowOhm, double HighOhm, double PerUnknown, WiredPins? Wire, WireRun? Run, InnerLink? Link);

// The solved circuit for one value of the numbers that nobody knows. Heat holds the temperature of the wire of each branch. Null lines: the current through a
// regulator does not settle.
internal sealed record IslandState(CircuitLines? Low, CircuitLines? High, IReadOnlyList<double?> Careful, IReadOnlyList<WireTemperature?> Heat, IReadOnlyList<double> HighOhm);

// The parts that a current joins, as one circuit (ADR-0813 item 9). Each number that nobody knows is 0 or more, and a larger one is worse: so the circuit is
// solved with 0, and the check looks for the largest value that passes.
internal sealed class PowerIsland
{
    // The highest temperature of a wire that touches the plastic of a print. A wire with more heat is not good, and this one gives its resistance then.
    private const double NoHeatCelsius = 57;
    private const double HottestCelsius = 160;
    private const int MostRounds = 60;

    // A number so large that a line which does not move with it does not read it.
    private const double Far = 1e6;

    private readonly ElectricNets _nets;
    private readonly double _air;
    private readonly Dictionary<int, int> _nodes = [];
    private readonly Dictionary<double, IslandState> _states = [];
    private readonly List<(int Load, int Branch)> _throughRegulators = [];
    private readonly Dictionary<PowerSource, int> _inner = [];

    public PowerIsland(ElectricNets nets, IReadOnlyList<PowerSource> sources, IReadOnlyList<PowerLoad> loads, IReadOnlyList<MotorBridge> bridges, Func<ConnectionRecord, WireRun?> runOf, double air)
    {
        (_nets, Sources, Loads, _air) = (nets, sources, loads, air);
        int Node(PartPin pin)
        {
            var root = nets.OnePin.Root(pin.Index);
            return _nodes.TryGetValue(root, out var node) ? node : _nodes[root] = _nodes.Count;
        }

        var powered = sources.SelectMany(source => new[] { source.Plus, source.Minus }).Concat(bridges.SelectMany(bridge => new[] { bridge.OutA, bridge.OutB }))
            .Select(pin => nets.Net(pin.Index)).ToHashSet();
        List<ElectricInput> missing = [];
        double Known(double? ohm, ElectricInput input)
        {
            if (ohm is null)
                missing.Add(input);
            return ohm ?? 0;
        }

        foreach (var wire in nets.Wired.Where(wire => powered.Contains(nets.Net(wire.A.Index))))
        {
            var (ohm, unknown) = (0.0, 0.0);
            foreach (var end in new[] { wire.A, wire.B })
            {
                if (end.Part.Sheet.Parts.Connectors.FirstOrDefault(connector => connector.Id == end.Pin.ConnectorId) is not { } connector)
                    continue;
                var contact = end.Part.Sheet.OfConnector(connector, connector.ContactOhmMax);
                ohm += Known(contact, end.Part.Sheet.Input("contactOhmMax"));
                unknown += contact is null ? 1 : 0;
            }

            // Two pins that touch, and no sheet of a connector: nobody knows this contact. A wire at a pin with no connector is soldered.
            if (wire.Record.Carrier == ConnectionRecord.Plug && wire.A.Pin.ConnectorId is null && wire.B.Pin.ConnectorId is null)
            {
                missing.Add(new("contactOhmMax", wire.Record.Id));
                unknown += 1;
            }

            var run = wire.Record.Carrier == ConnectionRecord.Plug ? null : runOf(wire.Record);
            if (run is null && wire.Record.Carrier != ConnectionRecord.Plug)
            {
                missing.Add(new("wireSheet", wire.Record.Id));
                unknown += 1;
            }
            else if (run is not null)
            {
                Known(run.OhmPerMetre.High, new("ohmPerMetre20", wire.Record.Id));
                Known(run.Metres, new("length", wire.Record.Id));
            }

            Branches.Add(new(Node(wire.A), Node(wire.B), 0, ohm, unknown, wire, run, null));
        }

        foreach (var link in nets.Links.Where(link => powered.Contains(nets.Net(link.A.Index))))
        {
            var key = link.Part.Kind switch { "switch" => "ohmMax", "fuse" => "ohmCold", _ => null };
            var ohm = link.Link is { Ohm: { } text } ? link.Part.Sheet.OfLink(link.Link, text) : key is null ? null : link.Part.Sheet.Number(key).High;
            Branches.Add(new(Node(link.A), Node(link.B), 0, Known(ohm, link.Part.Sheet.Input(key ?? "ohm")), ohm is null ? 1 : 0, null, null, link));
        }

        foreach (var bridge in bridges)
        {
            var ohm = Known(bridge.HighOhm, bridge.Driver.Sheet.Input("ohmPath"));
            BridgeOf[Branches.Count] = bridge;
            Branches.Add(new(Node(bridge.Plus), Node(bridge.OutA), 0, ohm, bridge.HighOhm is null ? 1 : 0, null, null, null));
            Branches.Add(new(Node(bridge.OutB), Node(bridge.Minus), 0, 0, 0, null, null, null));
        }

        // A conductor with no resistance between a source and its pin has the current of this source only.
        foreach (var source in sources)
        {
            Known(source.HighOhm, source.Part.Sheet.Input("ohmHigh"));
            _inner[source] = _nodes[-1 - _inner.Count] = _nodes.Count;
            SourceBranch[source] = Branches.Count;
            Branches.Add(new(_inner[source], Node(source.Plus), 0, 0, 0, null, null, null));
        }

        foreach (var (load, i) in loads.Select((load, i) => (load, i)))
        {
            Known(load.Kind == LoadKind.Ohm ? 0 : load.Most, load.Part.Sheet.Input(load.Key));
            (_, _) = (Node(load.Plus), Node(load.Minus));
            if (load.Takes is { } pin)
                _throughRegulators.Add((i, SourceBranch.Single(one => one.Key.Plus == pin).Value));
        }

        // One length holds for each wire that has none.
        var lengths = missing.Where(input => input.Key == "length").ToList();
        Missing = [.. missing.Except(lengths), .. lengths.Count > 1 ? [new ElectricInput("length", null)] : lengths];
        NodeOf = Node;
    }

    public IReadOnlyList<PowerSource> Sources { get; }

    public IReadOnlyList<PowerLoad> Loads { get; }

    public List<Branch> Branches { get; } = [];

    public Dictionary<int, MotorBridge> BridgeOf { get; } = [];

    public Dictionary<PowerSource, int> SourceBranch { get; } = [];

    // Each number that nobody knows, one time.
    public IReadOnlyList<ElectricInput> Missing { get; }

    public Func<PartPin, int> NodeOf { get; }

    public int NetOf(PartPin pin) => _nets.Net(pin.Index);

    public bool HasMotor => Loads.Any(load => load.Part.IsMotor);

    // The circuit when each number that nobody knows has this value.
    public IslandState At(double unknown) => _states.TryGetValue(unknown, out var state) ? state : _states[unknown] = Solve(unknown);

    // Margin is 0 or more when the line passes. With one number that nobody knows, the line has the limit of this number. With two, it has their names.
    public Judged Unknown(Judged judged, Func<IslandState, double?> margin)
    {
        if (judged.Word is Verdict.Refused or Verdict.NotVerified || Missing.Count == 0)
            return judged;
        if (margin(At(0)) is { } near && margin(At(Far)) is { } far && Math.Abs(near - far) <= 1e-9 * Math.Max(1, Math.Abs(near)))
            return judged;
        var (word, limit) = MissingNumber.Limit(unknown => margin(At(unknown)), 0);
        return word == Verdict.Good ? judged
            : word == Verdict.Depends && Missing is [var only] ? new(Verdict.Depends, [.. judged.Inputs, only], limit, only)
            : judged.AtMost(Verdict.NotVerified, Missing);
    }

    // The largest voltage between two minus pins: the current of each conductor on the way, times its resistance. Null: nobody knows it.
    public double? Rise(IslandState state, PartPin a, PartPin b)
    {
        if (!_nodes.TryGetValue(_nets.OnePin.Root(a.Index), out var from) || !_nodes.TryGetValue(_nets.OnePin.Root(b.Index), out var to))
            return null;
        Dictionary<int, double?> volts = new() { [from] = 0 };
        Queue<int> next = new([from]);
        while (next.TryDequeue(out var node))
        {
            for (var i = 0; i < Branches.Count; i++)
            {
                var other = Branches[i].A == node ? Branches[i].B : Branches[i].B == node ? Branches[i].A : node;
                if (volts.TryAdd(other, volts[node] + state.Careful[i] * state.HighOhm[i]))
                    next.Enqueue(other);
            }
        }

        return volts.GetValueOrDefault(to);
    }

    private IslandState Solve(double unknown)
    {
        var heat = new WireTemperature?[Branches.Count];
        var taken = new double[Loads.Count];
        for (var round = 0; round < MostRounds; round++)
        {
            double[] ohms = [.. Branches.Select((branch, i) => Ohm(branch, heat[i], unknown, round == 0))];
            var lines = Lines(ohms, taken, unknown, still: false);
            double?[] careful = [.. Branches.Select((_, i) => lines.Current(i, double.MaxValue).Careful)];
            var changes = false;
            foreach (var (load, branch) in _throughRegulators)
            {
                if (careful[branch] is not { } amps)
                    return new(null, null, careful, heat, ohms);
                changes |= Math.Abs(amps - taken[load]) > 1e-9 * Math.Max(1, amps);
                taken[load] = Math.Max(taken[load], amps);
            }

            WireTemperature?[] next = [.. Branches.Select((branch, i) => Heat(branch.Run, careful[i], _air))];
            changes |= round == 0 || next.Where((one, i) => Math.Abs(Celsius(one) - Celsius(heat[i])) > 0.001).Any();
            heat = next;
            if (!changes)
                return new(lines, Lines(ohms, taken, unknown, still: true), careful, heat, ohms);
        }

        return new(null, null, new double?[Branches.Count], heat, new double[Branches.Count]);
    }

    // The current of a branch when each motor stands still and each other part takes the least that its sheet gives. Null: a voltage falls.
    public double? LeastAmps(int branch)
    {
        var state = At(0);
        Circuit circuit = new(_nodes.Count, [.. Branches.Select((one, i) => new Conductor(one.A, one.B, state.HighOhm[i]))],
            [.. Sources.Select(source => new Source(_inner[source], NodeOf(source.Minus), source.Volts.Low!.Value, source.HighOhm ?? 0))],
            [.. Loads.Where(load => !load.Part.IsMotor && load.Takes is null).Select(load => new Load(NodeOf(load.Plus), NodeOf(load.Minus), load.Kind, load.Least))]);
        return CircuitSolver.Solve(circuit).ConductorAmps[branch] is { } amps ? Math.Abs(amps) : null;
    }

    // The circuit for motors that turn: what the motors take comes later. Careful: each wire is hot, and each other part takes its most. If not, each wire and each other part
    // takes its least, and a supply has its highest voltage. Charge is the state of the batteries: 0 is empty, and 1 is full.
    public Circuit ForMotion(bool careful, double charge)
    {
        var state = At(0);
        double Amount(PowerLoad load, int i) => load.Part.IsMotor ? 0
            : !careful ? (load.Takes is null ? load.Least : 0)
            : load.Factor * (_throughRegulators.Where(one => one.Load == i).Select(one => state.Careful[one.Branch]).FirstOrDefault() ?? load.Most ?? 0);
        double Volts(PowerSource source) => source.Part.Kind == "battery" ? source.Volts.Low!.Value + charge * (source.Volts.High!.Value - source.Volts.Low.Value)
            : careful ? source.Volts.Low!.Value : source.Volts.High!.Value;
        return new(_nodes.Count, [.. Branches.Select((branch, i) => new Conductor(branch.A, branch.B, careful ? state.HighOhm[i] : LowOhm(branch, state.HighOhm[i])))],
            [.. Sources.Select(source => new Source(_inner[source], NodeOf(source.Minus), Volts(source), careful ? HighSide(Math.Max(source.LowOhm, source.HighOhm ?? 0)) : LowSide(source.LowOhm)))],
            [.. Loads.Select((load, i) => new Load(NodeOf(load.Plus), NodeOf(load.Minus), load.Part.IsMotor ? LoadKind.Amps : load.Kind, Amount(load, i)))]);
    }

    public static WireTemperature? Heat(WireRun? run, double? amps, double air)
        => run?.Kind is { } kind && amps is { } known ? WireHeat.Temperature(kind, [new(1, known)], run.Together, air, air) : null;

    private static double Celsius(WireTemperature? heat) => heat is { } known ? Math.Min(known.High ?? HottestCelsius, HottestCelsius) : NoHeatCelsius;

    // Below one millionth of an ohm, the numbers of the solver lose their last places. The low side is then 0 and the high side is this one.
    private const double SmallestOhm = 1e-6;

    private static double LowSide(double ohm) => ohm < SmallestOhm ? 0 : ohm;

    private static double HighSide(double ohm) => ohm > 0 ? Math.Max(ohm, SmallestOhm) : ohm;

    private double Ohm(Branch branch, WireTemperature? heat, double unknown, bool isCold)
    {
        var ohm = branch.HighOhm + branch.PerUnknown * unknown;
        if (branch.Run is not { } run)
            return HighSide(ohm);
        double Of(double ohmPerMetre, double metres) => Wire.Ohm(ohmPerMetre, metres, isCold ? _air : Celsius(heat));
        return HighSide(ohm + (run.OhmPerMetre.High, run.Metres) switch
        {
            ({ } perMetre, { } metres) => Of(perMetre, metres),
            ({ } perMetre, null) => Of(perMetre, unknown / 1000),
            (null, { } metres) => Of(unknown, metres),
            _ => unknown,
        });
    }

    private double LowOhm(Branch branch, double high)
        => Math.Min(high, LowSide(branch.LowOhm + (branch.Run is { OhmPerMetre.Low: { } perMetre, Metres: { } metres } ? Wire.Ohm(perMetre, metres, _air) : 0)));

    // Still: each load can take nothing, for the highest voltage of the others.
    private CircuitLines Lines(double[] ohms, double[] taken, double unknown, bool still)
    {
        LoadRange Range(PowerLoad load, int i)
        {
            var most = load.Kind == LoadKind.Ohm ? load.Most!.Value : (load.Takes is null ? load.Most ?? unknown : taken[i]) * load.Factor;
            var least = load.Kind == LoadKind.Ohm ? load.Least : still ? 0 : Math.Min(load.Least, most);
            Load Of(double amount) => new(NodeOf(load.Plus), NodeOf(load.Minus), load.Kind, amount);
            return new(Of(least), Of(most), load.Part.IsMotor);
        }

        return new(new(_nodes.Count, [.. Branches.Select((branch, i) => new ConductorRange(branch.A, branch.B, LowOhm(branch, ohms[i]), ohms[i]))],
            [.. Sources.Select(source => new SourceRange(_inner[source], NodeOf(source.Minus), source.Volts.Low!.Value, source.Volts.High!.Value, LowSide(source.LowOhm),
                HighSide(Math.Max(source.LowOhm, source.HighOhm ?? unknown)), source.Part.Kind == "battery",
                source.Part.Kind == "supply" ? Math.Min(source.LimitAmps ?? source.HighLimitAmps, source.HighLimitAmps) : source.HighLimitAmps, source.HighLimitAmps))],
            [.. Loads.Select(Range)]));
    }

    // The sheet of a wire or of a cable. Null: the connection has no sheet.
    public static WireRun? RunOf(Document document, ConnectionRecord record, IReadOnlyDictionary<Guid, ElectricSheet> sheets)
    {
        if (record.WireSheetId is not { } id || !sheets.TryGetValue(id, out var sheet))
            return null;
        var ohm = sheet.Number("ohmPerMetre20");
        // A thin insulation has less surface, and a thin core has more insulation around it: the low side of each one is the hottest.
        var (area, core, outer) = (sheet.Number("coreMm2").Low, sheet.Number("coreDiameter").Low, sheet.Number("outerDiameter").Low);
        WireKind? kind = ohm.High is { } perMetre && area is { } mm2 && core is { } inside && outer is { } outside ? new(perMetre, mm2, inside, outside) : null;
        var wires = record.CableId is { } cable ? WiringResults.Wires(document, cable).Count : 1;
        return new(kind, ohm, ElectricSheet.Real(record.LengthMillimetres) / 1000, Math.Max(2, wires), sheet.Number("insulationCelsius").Low);
    }
}
