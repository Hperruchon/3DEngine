using Design.Core.Queries;
using Design.Electric;
using Design.Values;

namespace Design.Core.Wiring;

// A solved circuit, and what keeps a word that uses it from "good".
internal sealed record SolvedIsland(PowerIsland Island, Func<Judged, Judged> Capped);

// The words of the power: the sources, the voltages, the currents and the heat (docs/design/sheets/electronique.md, sections 4.1 and 4.5 to 4.10).
// A word is never good when a number, a part or a return path is not known.
internal sealed class PowerCheck
{
    // What a wire touches: the plastic of a print, for a long time and at the most. A wire with a weaker insulation has its own limit.
    public const double PrintKeeps = ClosedBoxHeat.PlaKeeps;
    public const double PrintBends = ClosedBoxHeat.PlaBends;

    private readonly ElectricNets _nets;
    private readonly PowerParts _parts;
    private readonly ElectricLines _lines;
    private readonly Func<Design.Contracts.Wiring.ConnectionRecord, WireRun?> _runOf;
    private readonly IReadOnlyDictionary<Guid, ElectricSheet> _wireSheets;
    private readonly double _air;
    private readonly double? _wantedMinutes;
    private readonly HashSet<int> _opaque;

    public PowerCheck(ElectricNets nets, ElectricLines lines, Func<Design.Contracts.Wiring.ConnectionRecord, WireRun?> runOf, IReadOnlyDictionary<Guid, ElectricSheet> wireSheets, double air, double? wantedMinutes)
    {
        (_nets, _parts, _lines, _runOf, _wireSheets, _air, _wantedMinutes) = (nets, new(nets), lines, runOf, wireSheets, air, wantedMinutes);
        _opaque = [.. _parts.Opaque.SelectMany(part => nets.PinsOf(part)).Where(pin => nets.ConnectedPins.Contains(pin.Index)).Select(pin => nets.Net(pin.Index))];
    }

    // The solved circuits, for the levels of the signals.
    public List<SolvedIsland> Islands { get; } = [];

    public PowerParts Parts => _parts;

    public double Air => _air;

    public double? WantedMinutes => _wantedMinutes;

    // The circuits only, with no line: a motion asks other questions than the blocked motors.
    public IReadOnlyList<SolvedIsland> Circuits()
    {
        if (Islands.Count == 0)
            Check(false);
        return Islands;
    }

    public bool IsOpaque(int net) => _opaque.Contains(net);

    public void Check() => Check(true);

    private void Check(bool withLines)
    {
        foreach (var part in _parts.Opaque.Distinct())
            _lines.OfPart("not-calculated", Verdict.NotVerified, part, null, new(null, Situation: "no-model"));
        foreach (var source in _parts.Sources)
        {
            _lines.OfPart("source-voltage", source.Volts.High is { } volts ? CircuitChecks.SourceVoltage(volts) : Verdict.NotVerified, source.Part, source.Plus,
                new("V", source.Volts.High, High: CircuitChecks.MostSourceVolts), NoVolts(source));
        }

        var joined = new PinSets(_nets.Pins.Count);
        foreach (var pin in _nets.Pins)
            joined.Join(pin.Index, _nets.Net(pin.Index));
        foreach (var (a, b) in _parts.Sources.Select(source => (source.Plus, source.Minus)).Concat(_parts.Loads.Select(load => (load.Plus, load.Minus)))
            .Concat(_parts.Bridges.SelectMany(bridge => new[] { (bridge.Plus, bridge.Minus), (bridge.OutA, bridge.Minus), (bridge.OutB, bridge.Minus) })))
            joined.Join(a.Index, b.Index);
        foreach (var island in _nets.Pins.GroupBy(pin => joined.Root(pin.Index)))
        {
            bool IsHere(PartPin pin) => joined.Root(pin.Index) == island.Key;
            Island([.. _parts.Sources.Where(source => IsHere(source.Plus))], [.. _parts.Loads.Where(load => IsHere(load.Plus))], [.. _parts.Bridges.Where(bridge => IsHere(bridge.Plus))],
                island.Any(pin => _opaque.Contains(pin.Index)), withLines);
        }
    }

    private static IEnumerable<ElectricInput> NoVolts(PowerSource source)
    {
        var (low, high) = source.Part.Kind switch
        {
            "battery" => ("voltsEmpty", "voltsFull"),
            "supply" => ("voltsLow", "voltsHigh"),
            "regulator" => ("voltsOutLow", "voltsOutHigh"),
            _ => ("voltsMin", "voltsMax"),
        };
        if (source.Volts.Low is null)
            yield return source.Part.Sheet.Input(low);
        if (source.Volts.High is null)
            yield return source.Part.Sheet.Input(high);
    }

    private void Island(List<PowerSource> sources, List<PowerLoad> loads, List<MotorBridge> bridges, bool isOpaque, bool withLines)
    {
        var fits = Sources(sources);
        foreach (var load in loads.Where(load => !load.IsSecond && load.Bridge is null))
            fits &= Sides(sources, load);
        if (sources.Count == 0)
            return;
        if (!fits || sources.Any(source => source.Volts is not { Low: not null, High: not null }))
        {
            _lines.OfPart("not-calculated", Verdict.NotVerified, sources[0].Part, null, new(null, Situation: fits ? "no-voltage" : "wrong-circuit"), sources.SelectMany(NoVolts));
            return;
        }

        var island = new PowerIsland(_nets, sources, loads, bridges, _runOf, _air);
        var state = island.At(0);
        if (state.Low is null)
        {
            _lines.OfPart("not-calculated", Verdict.NotVerified, sources[0].Part, null, new(null, Situation: "regulator"));
            return;
        }

        IslandCheck words = new(this, island, state, isOpaque);
        if (withLines)
            words.Check();
        Islands.Add(new(island, words.Capped));
    }

    // The nets of the sources: no short circuit, no two sources on one plus net, and no chain of sources that the check has no words for.
    private bool Sources(List<PowerSource> sources)
    {
        var fits = true;
        var loops = new PinSets(_nets.Pins.Count);
        var alone = CircuitChecks.PlusNets(new(_nets.Pins.Count, [], [.. sources.Select(source => new Source(_nets.Net(source.Plus.Index), _nets.Net(source.Minus.Index), 0, 0))], []));
        foreach (var source in sources)
        {
            var (plus, minus) = (_nets.Net(source.Plus.Index), _nets.Net(source.Minus.Index));
            var isShort = plus == minus;
            _lines.OfPart("short-circuit", isShort ? Verdict.Refused : IsOpaque(plus) || IsOpaque(minus) ? Verdict.NotVerified : Verdict.Good, source.Part, source.Plus);
            var others = sources.Where(other => !ReferenceEquals(other, source) && _nets.Net(other.Plus.Index) == plus).ToList();
            var isFirst = others.All(other => sources.IndexOf(other) > sources.IndexOf(source));
            var isLoop = !isShort && !loops.Join(plus, minus) && others.Count == 0;
            if (alone[sources.IndexOf(source)] == Verdict.Refused && isFirst || isLoop)
                _lines.OfPart("two-sources", Verdict.Refused, source.Part, source.Plus, new("A", others.Count > 0 ? Between([source, .. others]) : null), others.Select(other => new ElectricInput("voltage", other.Part.Id)));
            var isChain = !isShort && sources.Any(other => !ReferenceEquals(other, source) && _nets.Net(other.Minus.Index) == plus);
            if (isChain)
                _lines.OfPart("not-calculated", Verdict.NotVerified, source.Part, source.Plus, new(null, Situation: "sources-in-series"));
            fits &= !isShort && !isLoop && !isChain && others.Count == 0;
        }

        return fits;
    }

    // The largest current from one source into another one, or null when nobody knows a voltage or a resistance.
    private double? Between(List<PowerSource> sources)
    {
        List<double?> amps = [];
        foreach (var one in sources)
        {
            foreach (var other in sources.Where(other => !ReferenceEquals(other, one) && _nets.Net(other.Minus.Index) == _nets.Net(one.Minus.Index)))
                amps.Add(one.LowOhm + other.LowOhm is > 0 and var ohm ? (one.Volts.High - other.Volts.Low) / ohm : null);
        }

        return amps.Count == 0 || amps.Contains(null) ? null : amps.Max();
    }

    // The two sides of a part: each on its own side of one source.
    private bool Sides(List<PowerSource> sources, PowerLoad load)
    {
        var (plus, minus) = (_nets.Net(load.Plus.Index), _nets.Net(load.Minus.Index));
        var isUnknown = IsOpaque(plus) || IsOpaque(minus);
        var feeds = sources.Where(source => _nets.Net(source.Plus.Index) == plus).ToList();
        if (sources.FirstOrDefault(source => _nets.Net(source.Plus.Index) == minus && _nets.Net(source.Minus.Index) == plus) is { } other)
            return Wrong("reversed", Verdict.Refused, new("V", -other.Volts.High));
        if (feeds.Count == 0)
            return Wrong("not-powered", isUnknown ? Verdict.NotVerified : Verdict.Refused, default);
        if (feeds.Any(source => _nets.Net(source.Minus.Index) == minus))
            return true;
        var isInChain = feeds.Any(source => sources.Any(one => _nets.Net(one.Plus.Index) == _nets.Net(source.Minus.Index)));
        return Wrong("no-return", isUnknown || isInChain ? Verdict.NotVerified : Verdict.Refused, default);

        bool Wrong(string kind, Verdict word, LineNumbers numbers)
        {
            _lines.OfPart(kind, word, load.Part, kind == "no-return" ? load.Minus : load.Plus, numbers);
            return false;
        }
    }

    // The words of one solved circuit.
    private sealed class IslandCheck(PowerCheck check, PowerIsland island, IslandState state, bool isOpaque)
    {
        private readonly Dictionary<int, Judged> _voltages = [];
        private readonly Dictionary<int, (VoltageLine Low, VoltageLine High)> _solved = [];
        private readonly HashSet<int> _started = [];

        // What keeps each line of this circuit from "good": a thing that the check has no number for, a supposed number, and a wire whose heat nobody knows.
        private readonly ElectricInput[] _doubts = [.. check._parts.Doubts.Where(doubt => island.Sources.Any(source => source.Plus == doubt.Pin) || island.Loads.Any(load => load.Plus == doubt.Pin)).Select(doubt => doubt.Input)];
        private readonly ElectricSheet[] _sheets = [.. check._nets.Parts.Where(part => island.Loads.Any(load => ReferenceEquals(load.Part, part)) || island.Sources.Any(source => ReferenceEquals(source.Part, part))
                || island.Branches.Any(branch => ReferenceEquals(branch.Link?.Part, part) || ReferenceEquals(branch.Wire?.A.Part, part) || ReferenceEquals(branch.Wire?.B.Part, part)))
            .Select(part => part.Sheet).Concat(island.Branches.Select(branch => branch.Wire?.Record.WireSheetId).OfType<Guid>().Distinct().Select(id => check._wireSheets[id]))];
        private readonly ElectricInput[] _noHeat = [.. island.Branches.Where((branch, i) => branch.Run is not null && state.Heat[i] is null).Select(branch => new ElectricInput("wireHeat", branch.Wire!.Record.Id))];

        public void Check()
        {
            for (var i = 0; i < island.Loads.Count; i++)
            {
                if (!island.Loads[i].IsSecond)
                    VoltageLine(i);
            }

            for (var i = 0; i < island.Branches.Count; i++)
                Conductor(i, island.Branches[i]);
            foreach (var source in island.Sources)
            {
                Current(island.SourceBranch[source], source.LimitAmps, source.LimitAmps is null ? [source.Part.Sheet.Input(source.LimitKey)] : [],
                    (word, numbers, inputs) => check._lines.OfPart("current", word, source.Part, source.Plus, numbers, inputs));
                Protection(source);
                if (source.Part.Kind == "battery" && check._wantedMinutes is { } wanted)
                    Time(source, wanted);
            }

            PinCurrents();
            for (var i = 0; i < island.Loads.Count; i++)
                RegulatorHeat(i, island.Loads[i]);
            // A card with its two values takes its power at the lowest voltage that it gets, or one of the two values is false.
            foreach (var part in island.Loads.Where((load, i) => load is { Kind: LoadKind.Amps, IsSecond: false, Part.Kind: not "regulator" } && load.Part.Sheet.Number("watts").High is { } watts
                         && !(watts <= load.Most * Solved(i).Low.Together.Volts * 1.001)).Select(load => load.Part).Distinct())
                check._lines.OfPart("values-disagree", Verdict.NotVerified, part, null, default, [part.Sheet.Input("amps"), part.Sheet.Input("watts")]);
            foreach (var motor in island.Loads.Where(load => load.Part.IsMotor))
                check._lines.OfPart("motion", Verdict.NotVerified, motor.Part);
        }

        // The limit of one pin, and the limit of all the outputs of a part together. More than one wire at a pin gives at most the sum of their currents.
        private void PinCurrents()
        {
            var wires = island.Branches.Select((branch, i) => (branch.Wire, i)).Where(one => one.Wire is not null).ToList();
            List<int> At(PartPin pin) => [.. wires.Where(one => one.Wire!.A == pin || one.Wire.B == pin).Select(one => one.i)];
            var pins = check._nets.Pins.Where(pin => pin.Pin.Role is "plus" or "minus" or "plusOut" or "motorOut").Select(pin => (Pin: pin, Wires: At(pin))).Where(one => one.Wires.Count > 0).ToList();
            foreach (var (pin, at) in pins.Where(one => one.Pin.Pin.AmpsMax is not null && island.Sources.All(source => source.Plus != one.Pin || source.LimitKey != ElectricSheet.OfPin(one.Pin.Pin))))
                Limit(pin, at, [pin.Part.Sheet.OfPin(pin.Pin, pin.Pin.AmpsMax)], at.Count > 1 ? pin : null, null);
            foreach (var group in pins.Where(one => one.Pin.Pin is { Role: "plusOut", AmpsMaxAll: not null }).GroupBy(one => one.Pin.Part))
            {
                // An output with no limit of its own can stand on another regulator of the card, so the sum is only the most.
                var other = pins.Select(one => one.Pin).FirstOrDefault(pin => ReferenceEquals(pin.Part, group.Key) && pin.Pin is { Role: "plusOut", AmpsMaxAll: null });
                var through = group.Where(one => check._parts.GivesOn(one.Pin)).ToList();
                Limit(group.First().Pin, [.. island.Sources.Where(source => source.IsOutput && ReferenceEquals(source.Part, group.Key)).Select(source => island.SourceBranch[source]), .. through.SelectMany(one => one.Wires)],
                    [.. group.Select(one => group.Key.Sheet.OfPin(one.Pin.Pin, one.Pin.Pin.AmpsMaxAll))], other ?? (through.Count > 0 ? group.First().Pin : null), "all-outputs");
            }

            void Limit(PartPin pin, IReadOnlyList<int> branches, IReadOnlyList<double?> limits, PartPin? most, string? situation)
            {
                ElectricInput input = new(ElectricSheet.OfPin(pin.Pin), pin.Part.Id);
                Current(branches, limits.Contains(null) ? null : limits.Min(), limits.Contains(null) ? [input] : [],
                    (word, numbers, inputs) => check._lines.OfPart("current", word, pin.Part, pin, numbers with { Situation = situation }, inputs), most is null ? null : new(ElectricSheet.OfPin(most.Pin), most.Part.Id));
            }
        }

        // A linear regulator turns the voltage that it takes away into heat. Its sheet does not say if it holds this heat.
        private void RegulatorHeat(int i, PowerLoad load)
        {
            if (load is not { Takes: { } output, IsSecond: false, Kind: LoadKind.Amps, Part.Kind: "regulator" } || island.Sources.FirstOrDefault(one => one.Plus == output) is not { } source)
                return;
            var volts = Solved(i).High.Highest.Volts;
            check._lines.OfPart("regulator-heat", Verdict.NotVerified, load.Part, null,
                new("mW", 1000 * ((volts - source.Volts.Low) * state.Careful[island.SourceBranch[source]] + volts * load.Part.Sheet.Number("ownAmps").High)));
        }

        private void VoltageLine(int i)
        {
            var load = island.Loads[i];
            var word = Voltage(i);
            var (low, high) = Solved(i);
            var isHigh = low.Word == Verdict.Good && high.Word != Verdict.Good;
            check._lines.OfPart("voltage", word.Word, load.Part, load.Plus, new("V", isHigh ? high.Highest.Volts : low.Together.Volts, load.Needed, load.Accepted,
                isHigh ? "full-source" : island.HasMotor ? "all-blocked" : "all-on") { Limit = word.Limit, LimitOf = word.LimitOf }, word.Inputs);
        }

        private (VoltageLine Low, VoltageLine High) Solved(int i) => _solved.TryGetValue(i, out var known) ? known
            : _solved[i] = (state.Low!.Voltage(i, island.Loads[i].Needed ?? 0, double.MaxValue), state.High!.Voltage(i, 0, island.Loads[i].Accepted ?? double.MaxValue));

        // The word of the voltage of a load. A part behind a regulator gets no better word than the input of the regulator.
        private Judged Voltage(int i)
        {
            if (_voltages.TryGetValue(i, out var known))
                return known;
            var load = island.Loads[i];
            if (!_started.Add(i))
                return new(Verdict.NotVerified, [new("voltage", load.Part.Id)]);
            var word = Verdicts.Worst([Solved(i).Low.Word, Solved(i).High.Word]);
            var judged = island.Unknown(new(word, []), at =>
            {
                var low = at.Low?.Voltage(i, 0, double.MaxValue).Together.Volts - (load.Needed ?? 0);
                var high = load.Accepted is { } accepted ? accepted - at.High?.Voltage(i, 0, double.MaxValue).Highest.Volts : low;
                return low is { } one && high is { } two ? Math.Min(one, two) + 1e-12 * (load.Needed ?? 0) : null;
            }).AtMost(Verdict.NotVerified, load.NoLimit);
            var plus = check._nets.Net((load.Bridge?.Plus ?? load.Plus).Index);
            foreach (var input in island.Loads.Select((one, at) => (one, at)).Where(one => one.one.Takes is { } pin && check._nets.Net(pin.Index) == plus && !one.one.IsSecond))
            {
                var before = Voltage(input.at).Word;
                if (before != Verdict.Good)
                    judged = judged.AtMost(before == Verdict.Depends ? Verdict.Depends : Verdict.NotVerified, [new("voltage", input.one.Part.Id)]);
            }

            return _voltages[i] = Capped(judged);
        }

        public Judged Capped(Judged judged)
        {
            if (isOpaque)
                return new(Verdict.NotVerified, [.. judged.Inputs, .. check._parts.Opaque.Select(part => new ElectricInput("model", part.Id))]);
            return judged.AtMost(Verdict.NotVerified, _doubts).AtMost(Verdict.Depends, _sheets.SelectMany(sheet => sheet.Supposed)).AtMost(Verdict.Depends, _noHeat);
        }

        private void Conductor(int i, Branch branch)
        {
            if (branch.Wire is { } wire)
            {
                var ends = new[] { wire.A, wire.B }.Select(end => (Sheet: end.Part.Sheet, Connector: end.Part.Sheet.Parts.Connectors.FirstOrDefault(connector => connector.Id == end.Pin.ConnectorId)))
                    .Where(end => end.Connector is not null).Select(end => (end.Sheet, Amps: end.Sheet.OfConnector(end.Connector!, end.Connector!.ContactAmpMax))).ToList();
                var isPlug = wire.Record.Carrier == Design.Contracts.Wiring.ConnectionRecord.Plug;
                if (ends.Count > 0 || isPlug)
                    Current(i, ends.Count == 0 ? null : ends.Min(end => end.Amps),
                        ends.Count == 0 ? [new("contactAmpMax", wire.Record.Id)] : ends.Where(end => end.Amps is null).Select(end => end.Sheet.Input("contactAmpMax")),
                        (word, numbers, inputs) => check._lines.OfWire("current", word, wire.Record.Id, numbers, inputs));
                if (!isPlug)
                    HeatLine(i, branch, wire);
            }
            else if (branch.Link is { } link)
            {
                var part = link.Part;
                if (part.Kind is "fuse")
                {
                    FuseLine(i, part);
                }
                else
                {
                    var key = part.Kind == "switch" && link.Link?.AmpMax is null ? "ampMax" : link.Link is { } one ? ElectricSheet.OfLink(one) : "ampMax";
                    var limit = key == "ampMax" ? part.Sheet.Number(key).Low : part.Sheet.OfLink(link.Link!, link.Link!.AmpMax);
                    Current(i, limit, limit is null ? [part.Sheet.Input(key)] : [], (word, numbers, inputs) => check._lines.OfPart("current", word, part, link.A, numbers, inputs));
                }

                if (part.Kind is "fuse" or "switch")
                    PartVoltage(part);
                if (part.Kind == "switch")
                    LowCurrent(i, part);
            }
            else if (island.BridgeOf.TryGetValue(i, out var bridge))
            {
                Current(i, bridge.LimitAmps, bridge.LimitAmps is null ? [bridge.Driver.Sheet.Input("ampsLong")] : [],
                    (word, numbers, inputs) => check._lines.OfPart("current", word, bridge.Driver, bridge.OutA, numbers, inputs));
            }
        }

        private void Current(int branch, double? limit, IEnumerable<ElectricInput> missing, Action<Verdict, LineNumbers, IReadOnlyList<ElectricInput>> add) => Current([branch], limit, missing, add, null);

        // Most: the sum of the branches is only the most that the current can be, so a sum above the limit proves nothing.
        private void Current(IReadOnlyList<int> branches, double? limit, IEnumerable<ElectricInput> missing, Action<Verdict, LineNumbers, IReadOnlyList<ElectricInput>> add, ElectricInput? most)
        {
            var top = limit ?? double.MaxValue;
            var each = branches.Select(branch => state.Low!.Current(branch, top)).ToList();
            var (careful, together) = (Sum(each.Select(one => one.Careful)), Sum(each.Select(one => one.Together)));
            var sum = careful is { } worst && CircuitChecks.AtMost(worst, top) ? Verdict.Good
                : most is null && branches.Count > 1 && Sum(branches.Select(island.LeastAmps)) is { } sure && !CircuitChecks.AtMost(sure, top) ? Verdict.Refused : island.HasMotor ? Verdict.Depends : Verdict.NotVerified;
            Judged judged = new(each is [var line] ? line.Word : sum, []);
            if (most is not null && judged.Word != Verdict.Good)
                judged = new(Verdict.NotVerified, [most]);
            // A resistance that nobody knows can hold a blocked motor below the limit.
            if (judged.Word == Verdict.Refused && island.HasMotor && island.Missing.Count > 0)
                judged = new(Verdict.NotVerified, island.Missing);
            judged = Capped(island.Unknown(judged, at => limit - Sum(branches.Select(branch => at.Careful[branch]))).AtMost(Verdict.NotVerified, missing));
            add(judged.Word, new("A", careful ?? together, High: limit) { Limit = judged.Limit, LimitOf = judged.LimitOf }, judged.Inputs);

            static double? Sum(IEnumerable<double?> amps) => amps.Aggregate((double?)0, (all, one) => all + Math.Abs(one ?? double.NaN)) is { } sum && !double.IsNaN(sum) ? sum : null;
        }

        // A blocked motor is not a long current, so its heat is never refused before the motion is known.
        private void HeatLine(int i, Branch branch, WiredPins wire)
        {
            var id = wire.Record.Id;
            if (branch.Run is not { Kind: not null } run || run.InsulationCelsius is not { } insulation)
            {
                check._lines.OfWire("wire-heat", Verdict.NotVerified, id, new("C"), [branch.Run is null ? new("wireSheet", id) : new("wireHeat", id)]);
                return;
            }

            var (permitted, damage) = (Math.Min(insulation, PrintKeeps), Math.Min(insulation, PrintBends));
            var word = WireHeat.Word(state.Heat[i], permitted, damage);
            if (word == Verdict.Refused)
            {
                var solved = PowerIsland.Heat(run, state.Low!.Current(i, double.MaxValue).Together, check._air);
                word = island.HasMotor ? Verdict.Depends : WireHeat.Word(solved, permitted, damage) == Verdict.Refused ? Verdict.Refused : Verdict.NotVerified;
            }

            var judged = Capped(island.Unknown(new(word, state.Heat[i] is null ? [new("wireHeat", id)] : []), at => permitted - at.Heat[i]?.High));
            check._lines.OfWire("wire-heat", judged.Word, id, new("C", state.Heat[i]?.High, High: permitted) { Limit = judged.Limit, LimitOf = judged.LimitOf }, judged.Inputs);
        }

        private void FuseLine(int i, ElectricPart part)
        {
            var models = part.Sheet.FuseModels();
            if (models is null || state.Careful[i] is not { } careful)
            {
                check._lines.OfPart("fuse-current", Verdict.NotVerified, part, null, new("A"), models is null ? [part.Sheet.Input("amps")] : []);
                return;
            }

            Verdict Word(double current) => FuseCheck.NormalCurrent(models, current, check._air);
            var word = Word(careful);
            // The machine is at rest with its power on before it moves. A second source or a number that nobody knows can lower this current.
            var still = island is { HasMotor: true, Sources.Count: 1, Missing.Count: 0 } ? state.Low!.LeastAmpsWithStillMotors(i) : 0;
            var opensAtRest = Word(still) == Verdict.Refused;
            if (word == Verdict.Refused && !opensAtRest)
                word = island.HasMotor ? Verdict.Depends : state.Low!.Current(i, double.MaxValue).Together is { } solved && Word(Math.Abs(solved)) == Verdict.Refused ? Verdict.Refused : Verdict.NotVerified;
            var judged = Capped(island.Unknown(new(word, []), at => at.Careful[i] is { } one ? Word(one) >= word ? 1 : -1 : null));
            opensAtRest &= judged.Word == Verdict.Refused;
            check._lines.OfPart("fuse-current", judged.Word, part, null, new("A", opensAtRest ? still : careful, High: models[0].Amps, Situation: opensAtRest ? "motors-still" : null) { Limit = judged.Limit, LimitOf = judged.LimitOf }, judged.Inputs);
        }

        // The highest voltage of the sources of the circuit is across an open switch or an open fuse.
        private void PartVoltage(ElectricPart part)
        {
            var volts = island.Sources.Max(source => source.Volts.High!.Value);
            var limit = part.Sheet.Number("voltsMax").Low;
            var judged = Capped(limit is { } most ? new(CircuitChecks.AtMost(volts, most) ? Verdict.Good : Verdict.Refused, []) : new(Verdict.NotVerified, [part.Sheet.Input("voltsMax")]));
            check._lines.OfPart("part-voltage", judged.Word, part, null, new("V", volts, High: limit), judged.Inputs);
        }

        // Below its smallest current, a contact does not stay clean.
        private void LowCurrent(int i, ElectricPart part)
        {
            var least = part.Sheet.Number("ampMin").High;
            var amps = island.LeastAmps(i);
            var judged = Capped(least is not { } limit ? new(Verdict.NotVerified, [part.Sheet.Input("ampMin")])
                : new(amps is { } known && CircuitChecks.AtMost(limit, known) ? Verdict.Good : Verdict.Depends, []));
            check._lines.OfPart("switch-low-current", judged.Word, part, null, new("A", amps, Low: least), judged.Inputs);
        }

        // Without a fuse, the wires must hold the largest current of the source. With one, FuseWires compares it with each wire.
        private bool _hasFuseWires;

        private void Protection(PowerSource source)
        {
            if (source.IsOutput)
                return;
            var sheet = source.Part.Sheet;
            var isBattery = source.Part.Kind == "battery";
            double? ohm = isBattery && source.LowOhm > 0 ? source.LowOhm : null;
            double? most = isBattery || double.IsInfinity(source.HighLimitAmps) ? null : source.HighLimitAmps;
            var full = source.Volts.High!.Value;
            var numbers = new LineNumbers("A", most ?? full / ohm);
            if (ohm is null && most is null)
            {
                check._lines.OfPart("protection", Verdict.NotVerified, source.Part, source.Plus, numbers, [sheet.Input(isBattery ? "ohmLow" : "ampsLimitMax")]);
                return;
            }

            if (FuseCheck.IsNeeded(full, ohm, most))
            {
                var before = new PinSets(check._nets.Pins.Count);
                foreach (var pin in check._nets.Pins)
                    before.Join(pin.Index, check._nets.OnePin.Root(pin.Index));
                foreach (var wire in check._nets.Wired)
                    before.Join(wire.A.Index, wire.B.Index);
                foreach (var link in check._nets.Links.Where(link => link.Part.Kind != "fuse"))
                    before.Join(link.A.Index, link.B.Index);
                var hasNone = island.Loads.Any(load => before.Root((load.Bridge?.Plus ?? load.Plus).Index) == before.Root(source.Plus.Index));
                if (hasNone || state.Low is null)
                {
                    check._lines.OfPart("protection", hasNone ? Verdict.Refused : Verdict.NotVerified, source.Part, source.Plus, numbers with { Situation = hasNone ? "no-fuse" : "fuse-far" });
                    return;
                }

                FuseWires fuses = new(island, state, source, check._air);
                var (place, near) = fuses.AtSource();
                place = Capped(place);
                check._lines.OfPart("protection", place.Word, source.Part, source.Plus, near, place.Inputs);
                // One line for each wire, also when the group has two sources.
                var isDone = _hasFuseWires;
                _hasFuseWires = true;
                foreach (var (wire, behind, amps) in isDone ? [] : fuses.Wires())
                {
                    var late = Capped(behind);
                    check._lines.OfWire("wire-fuse", late.Word, wire.Id, amps, late.Inputs);
                }

                return;
            }

            // Each wire of the circuit holds the largest current of the source for a long time.
            var words = island.Branches.Where(branch => branch.Wire is { } wire && wire.Record.Carrier != Design.Contracts.Wiring.ConnectionRecord.Plug).Select(branch => branch.Run is { InsulationCelsius: { } insulation } run
                ? WireHeat.Word(PowerIsland.Heat(run, numbers.Value, check._air), Math.Min(insulation, PrintKeeps), Math.Min(insulation, PrintBends)) : Verdict.NotVerified).ToList();
            var word = words.Count == 0 ? Verdict.Good : Verdicts.Worst(words);
            var judged = Capped(new(word == Verdict.Refused ? Verdict.Depends : word, word == Verdict.Good ? [] : [new("fuse", null)]));
            check._lines.OfPart("protection", judged.Word, source.Part, source.Plus, numbers with { Situation = "wires" }, judged.Inputs);
        }

        // A motor takes its current when it moves, so the time waits for the motion.
        private void Time(PowerSource source, double wanted)
        {
            var sheet = source.Part.Sheet;
            var (capacity, amps) = (sheet.Number("capacityAh").Low, state.Careful[island.SourceBranch[source]]);
            var minutes = capacity is { } held && amps is > 0 and var current ? Battery.Minutes(held, null, current) : (BatteryMinutes?)null;
            var word = island.HasMotor || minutes is null ? Verdict.NotVerified : minutes.Value.Word(wanted);
            var judged = Capped(island.Unknown(new(word, capacity is null ? [sheet.Input("capacityAh")] : []),
                at => at.Careful[island.SourceBranch[source]] is { } one ? (Battery.Minutes(capacity!.Value, null, Math.Max(one, 1e-12)).Word(wanted) >= word ? 1 : -1) : null));
            check._lines.OfPart("battery-time", judged.Word, source.Part, null, new("min", minutes?.Low, Low: wanted) { Limit = judged.Limit, LimitOf = judged.LimitOf }, judged.Inputs);
        }
    }
}
