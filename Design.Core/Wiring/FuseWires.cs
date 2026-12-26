using Design.Contracts.Wiring;
using Design.Core.Queries;
using Design.Electric;
using Design.Values;

namespace Design.Core.Wiring;

// The words of the fuses of one source (docs/design/sheets/electronique.md, section 4.7, tests 2 to 6): is a fuse near the source, can it cut the current, and does
// it open before a wire behind it is damaged. A fault is where the plus and the minus of a part touch, or a place of a wire before it.
internal sealed class FuseWires
{
    private readonly PowerIsland _island;
    private readonly IslandState _state;
    private readonly double _air;
    private readonly double _full;
    private readonly PowerSource _source;
    private readonly int[] _plus;
    private readonly int[] _minus;
    private readonly int[] _wires;
    private readonly int[] _fuses;

    // A motor that turns gives its current back into the fault. Null: the current of a motor is not known.
    private readonly double? _back;

    public FuseWires(PowerIsland island, IslandState state, PowerSource source, double air)
    {
        (_island, _state, _source, _air, _full) = (island, state, source, air, island.Sources.Max(one => one.Volts.High!.Value));
        (_plus, _minus) = ([.. island.Sources.Select(one => island.NodeOf(one.Plus))], [.. island.Sources.Select(one => island.NodeOf(one.Minus))]);
        _wires = [.. Enumerable.Range(0, island.Branches.Count).Where(i => island.Branches[i].Wire is not null)];
        _fuses = [.. Enumerable.Range(0, island.Branches.Count).Where(i => island.Branches[i].Link?.Part.Kind == "fuse")];
        _back = island.Loads.Where(load => load.Part.IsMotor).Sum(load => load is { Kind: LoadKind.Ohm, Most: > 0 and var ohm } ? _full / ohm : double.NaN) is var sum && double.IsFinite(sum) ? sum : null;
    }

    // Tests 5 and 6 and the place: the wires between the source and its first fuse have no protection.
    public (Judged Judged, LineNumbers Numbers) AtSource()
    {
        var before = Reach([_island.NodeOf(_source.Plus)], _fuses);
        bool IsBefore(int i) => before.Contains(_island.Branches[i].A) || before.Contains(_island.Branches[i].B);
        var opens = _fuses.Where(IsBefore).Select(i =>
        {
            var far = before.Contains(_island.Branches[i].A) ? _island.Branches[i].B : _island.Branches[i].A;
            var highest = _state.Low!.ShortCircuit(i, far, _island.NodeOf(_source.Minus), _wires).Highest;
            return Models(i) is { } models && highest is { } most && _back is { } back ? FuseCheck.Opens(models, _full, Math.Max(most, back)) : Verdict.NotVerified;
        }).Append(Verdict.Good).ToList();
        if (Verdicts.Worst(opens) is var cuts and not Verdict.Good)
            return (new(cuts, []), new("V", _full, Situation: "fuse-cuts"));

        var bare = _wires.Where(i => IsBefore(i) && _island.Branches[i].Run is not null).ToList();
        List<ElectricInput> missing = [.. bare.Where(i => _island.Branches[i].Run!.Metres is null).Select(i => new ElectricInput("length", _island.Branches[i].Wire!.Record.Id))];
        var millimetres = bare.Sum(i => _island.Branches[i].Run!.Metres ?? 0) * 1000;
        // The app does not know if the wire is in a sleeve. The sum of several wires is only the most that the distance can be.
        var place = FuseCheck.DistanceToSource(millimetres, inAClosedBox: true);
        if (place == Verdict.Refused && bare.Count > 1)
            place = Verdict.Depends;
        return (new(missing.Count > 0 ? Verdict.NotVerified : place, missing), new("mm", missing.Count > 0 ? null : millimetres, High: FuseCheck.NearSource, Situation: "fuse-far"));
    }

    // Tests 2 to 4 for each wire that has a fuse before it.
    public IEnumerable<(ConnectionRecord Wire, Judged Judged, LineNumbers Numbers)> Wires()
    {
        foreach (var i in _wires.Where(i => _island.Branches[i].Wire!.Record.Carrier != ConnectionRecord.Plug))
        {
            var isPlus = Reach(_plus).Contains(_island.Branches[i].A);
            if (isPlus && FusesBefore(_island.Branches[i].A, _island.Branches[i].B).Count == 0)
                continue;
            var record = _island.Branches[i].Wire!.Record;
            if (_island.Missing.Count > 0 || _back is null || _island.Branches[i].Run is not { Kind: { } kind, InsulationCelsius: { } insulation } run)
            {
                yield return (record, new(Verdict.NotVerified, _island.Missing), new("A", Situation: "fuse-late"));
                continue;
            }

            Verdict Long(double amps) => WireHeat.Word(PowerIsland.Heat(run, amps, _air), Math.Min(insulation, PowerCheck.PrintKeeps), Math.Min(insulation, PowerCheck.PrintBends));
            double Seconds(double amps) => WireHeat.SecondsOfShortCircuit(kind.CoreMm2, amps);
            var along = Along(i);
            List<(Verdict Late, Verdict Long, double? Amps)> faults = [];
            foreach (var load in Behind(i))
            {
                var fuses = isPlus ? FusesBefore(_island.Branches[i].A, _island.Branches[i].B, _island.NodeOf(load.Plus)) : FusesBefore(_island.NodeOf(load.Plus));
                // The fuse that gives the best word protects the wire.
                if (fuses.Count > 0)
                    faults.Add(fuses.Select(fuse => Fault(fuse, load, along, Long, Seconds)).MaxBy(one => Rank(Verdicts.Worst([one.Late, one.Long]))));
            }

            var (late, longest) = faults.Count == 0 ? (Verdict.NotVerified, Verdict.Good) : (Verdicts.Worst([.. faults.Select(one => one.Late)]), Verdicts.Worst([.. faults.Select(one => one.Long)]));
            yield return (record, new(Verdicts.Worst([late, longest]), []), new("A", faults.Max(one => one.Amps), Situation: Rank(late) <= Rank(longest) ? "fuse-late" : "fuse-long"));
        }
    }

    private static int Rank(Verdict word) => word switch { Verdict.Good => 3, Verdict.Depends => 2, Verdict.NotVerified => 1, _ => 0 };

    // "Good" needs each place of the wires, and the wire also has the current of the motors that turn. "Refused" is a proof at one place, the pins of the part, with the wire
    // that has only what the other parts do not take.
    private (Verdict Late, Verdict Long, double? Amps) Fault(int fuse, PowerLoad load, int[] along, Func<double, Verdict> supports, Func<double, double> seconds)
    {
        if (Models(fuse) is not { } models)
            return (Verdict.NotVerified, Verdict.Good, null);
        var longest = Verdicts.Worst([.. models.Select(model => supports(FuseCheck.LongOverload * model.Amps))]);
        var (plus, minus) = (_island.NodeOf(load.Plus), _island.NodeOf(load.Minus));
        var each = _state.Low!.ShortCircuit(fuse, plus, minus, along);
        if (each.Highest is not { } highest)
            return (Verdict.NotVerified, longest, null);
        var back = _back!.Value;
        var late = FuseCheck.ShortCircuit(models, each.Lowest, highest, amps => seconds(amps + back), amps => supports(amps + back));
        if (late == Verdict.Good)
            return (late, longest, highest + back);
        // A regulator and a constant power take more while their voltage falls, so no part is sure then.
        var others = _island.Loads.Where(one => (_island.NodeOf(one.Plus), _island.NodeOf(one.Minus)) != (plus, minus))
            .Sum(one => one is { Takes: null, Most: { } most } ? one.Kind switch { LoadKind.Ohm => _full / most, LoadKind.Amps => most, _ => double.PositiveInfinity } : double.PositiveInfinity);
        var end = _state.Low!.ShortCircuit(fuse, plus, minus);
        var isLate = double.IsFinite(others) && end is { Lowest: > 0, Highest: { } top }
            && FuseCheck.ShortCircuit(models, end.Lowest, top, amps => seconds(Math.Max(0, amps - others)), amps => supports(Math.Max(0, amps - others))) == Verdict.Refused;
        return (isLate ? Verdict.Refused : late == Verdict.Refused ? Verdict.Depends : late, longest, highest + back);
    }

    private IReadOnlyList<FuseModel>? Models(int fuse) => _island.Branches[fuse].Link!.Part.Sheet.FuseModels() is { } models && models.All(model => model.Rows.Count > 0) ? models : null;

    // The parts whose fault sends its current through the conductor. For a conductor in a loop, each part can.
    private IEnumerable<PowerLoad> Behind(int i)
    {
        var (plus, minus) = (Reach(_plus, i), Reach(_minus, i));
        var (a, b) = (_island.Branches[i].A, _island.Branches[i].B);
        var isLoop = plus.Contains(a) && plus.Contains(b) || minus.Contains(a) && minus.Contains(b);
        return _island.Loads.Where(load => isLoop || !plus.Contains(_island.NodeOf(load.Plus)) || !minus.Contains(_island.NodeOf(load.Minus)));
    }

    // The wires on which the fault can be: each one but those that always come before the wire.
    private int[] Along(int i) => [.. _wires.Where(one => one == i || Reach([.. _plus, .. _minus], one) is var left && (left.Contains(_island.Branches[i].A) || left.Contains(_island.Branches[i].B)))];

    // The fuses that cut each of these nodes from each source.
    private List<int> FusesBefore(params int[] nodes) => [.. _fuses.Where(fuse => Reach(_plus, fuse) is var left && !nodes.Any(left.Contains))];

    private HashSet<int> Reach(IEnumerable<int> from, params int[] cut)
    {
        HashSet<int> found = [.. from];
        for (var before = 0; before < found.Count;)
        {
            before = found.Count;
            for (var i = 0; i < _island.Branches.Count; i++)
            {
                var (a, b) = (_island.Branches[i].A, _island.Branches[i].B);
                if (!cut.Contains(i) && (found.Contains(a) || found.Contains(b)))
                    found.UnionWith([a, b]);
            }
        }

        return found;
    }
}
