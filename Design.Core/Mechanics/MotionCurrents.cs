using Design.Core.Analysis;
using Design.Core.Persistence;
using Design.Core.Wiring;
using Design.Electric;
using Design.Values;

namespace Design.Core.Mechanics;

// The current of each conductor of a circuit at one instant of a motion, in A: what it can be at most, and what it is at least. IsHold: the machine stays there, and nobody knows how long.
internal readonly record struct WireAmps(double Time, bool IsHold, double[] Most, double[] Least);

// ADR-0411 (row S6.10, TASK-0828; docs/design/sheets/electronique.md, sections 4.7, 4.8 and 4.10): the fuses, the heat of the wires and the time of the battery in a motion, for each part
// that gets the current of a motor.
//
// The motion starts again with no pause, and the machine can also stay at its first or at its last place, before a motion or after it. So "good" is for the motion with at least the current of these
// places at each instant: this is above each of the cases. "Refused" is only for a proof: a fuse opens in one motion alone, or a full new battery is empty too early, also with pauses.
//
// doubts are the things that nobody knows, such as a motor that does not follow its order. With one of them, a line is not "good" and not "refused".
internal sealed class MotionCurrents(SolvedIsland solved, PowerCheck power, IReadOnlyList<WireAmps> instants, Func<int, bool> hasMotor, IReadOnlyList<string> doubts, CancellationToken stop)
{
    public const string NoPause = "a pause between two motions: for the fuses, the wires and the battery, the motion starts again at once";
    public const string FuseOpens = "the fuse opens during the motion";
    public const string FuseCanOpen = "a peak or the mean current of the motion can open the fuse";
    public const string FuseInHold = "the fuse can open when the machine stays at its first or at its last place, or moves after such a stop";
    public const string FuseInAir = "the sheet does not give the current of the fuse in this air";
    public const string WireIsHot = "the wire can become too hot when the motion starts again with no pause";
    public const string WireInHold = "the wire can become too hot when the machine stays at its first or at its last place, or moves after such a stop";
    public const string NoWireHeat = "the sheet of the wire, its bundle or the air does not permit the calculation of its heat";
    public const string BatteryIsEmpty = "a new and full battery is empty before the time that the project wants";
    public const string BatteryCanBeEmpty = "an old battery can be empty before the time that the project wants";
    public const string OldBattery = "the least time of the battery is only supposed: its sheet does not give its capacity at this current";

    private readonly PowerIsland island = solved.Island;

    // The fuses. A fuse that opens stops the motors.
    public List<ResultLine> Fuses() => [.. Conductors().Where(i => island.Branches[i].Link?.Part.Kind == "fuse").Select(Fuse)];

    public List<ResultLine> WiresAndBatteries()
        => [.. Conductors().Where(i => island.Branches[i].Wire is { } wire && wire.Record.Carrier != Design.Contracts.Wiring.ConnectionRecord.Plug).Select(Heat),
            .. power.WantedMinutes is { } wanted ? island.Sources.Where(source => source.Part.Kind == "battery" && hasMotor(island.SourceBranch[source])).Select(source => Time(source, wanted)) : []];

    private IEnumerable<int> Conductors() => Enumerable.Range(0, island.Branches.Count).Where(hasMotor);

    private ResultLine Fuse(int i)
    {
        var part = island.Branches[i].Link!.Part;
        var name = $"fuse {part.Id}";
        if (part.Sheet.FuseModels() is not { } models)
            return new(name, Verdict.NotVerified, MotorSupplyCheck.NotSure + "amps", []);
        if (!IsKnown(i))
            return Line(name, Verdict.NotVerified, MotorSupplyCheck.NoOrder, []);
        var (most, least) = (Most(i), Least(i));
        Verdict Word(CurrentPart[] cycle) => FuseCheck.NormalCurrent(models, CurrentCycle.RootMeanSquare(cycle), power.Air) is var mean && mean == Verdict.NotVerified ? mean : Worst(mean, FuseCheck.Peaks(models, cycle, power.Air));
        ResultNumber[] numbers = [new("highest current of the fuse", most.Max(one => one.Amps), "A"), new("constant current with the heat of the motion", CurrentCycle.RootMeanSquare(most), "A"), new("rating of the fuse", models[0].Amps, "A")];
        var word = Word(most);
        // One motion alone, with no current before it and after it.
        if (word is Verdict.Depends or Verdict.Refused)
            return FuseCheck.Peaks(models, [.. least, new(1, 0)], power.Air) == Verdict.Refused ? Line(name, Verdict.Refused, FuseOpens, numbers) : Line(name, Verdict.Depends, FuseCanOpen, numbers);
        return word == Verdict.NotVerified ? Line(name, word, FuseInAir, numbers)
            : Word(AfterHold(i, most)) == Verdict.Good ? Line(name, word, null, numbers) : Line(name, Verdict.Depends, FuseInHold, numbers);
    }

    private ResultLine Heat(int i)
    {
        stop.ThrowIfCancellationRequested();
        var branch = island.Branches[i];
        var name = $"heat of the wire {branch.Wire!.Record.Id}";
        if (branch.Run is not { Kind: { } kind, InsulationCelsius: { } insulation } run)
            return Line(name, Verdict.NotVerified, NoWireHeat, []);
        // Null: the law does not cover the wire. Infinite: the wire gets hotter with no end.
        double? Celsius(IReadOnlyList<CurrentPart> cycle) => WireHeat.Temperature(kind, cycle, run.Together, power.Air, power.Air) is { } heat ? heat.High ?? double.PositiveInfinity : null;
        var most = Most(i);
        if (!IsKnown(i))
            return Line(name, Verdict.NotVerified, MotorSupplyCheck.NoOrder, []);
        if (Celsius(most) is not { } inMotion || Celsius(AfterHold(i, most)) is not { } inHold)
            return Line(name, Verdict.NotVerified, NoWireHeat, []);
        var permitted = Math.Min(insulation, PowerCheck.PrintKeeps);
        List<ResultNumber> numbers = [new("highest current of the wire", most.Max(one => one.Amps), "A"), new("highest temperature that is permitted", permitted, "C")];
        if (double.IsFinite(inMotion))
            numbers.Insert(0, new("highest temperature of the wire", inMotion, "C"));
        return !CircuitChecks.AtMost(inMotion, permitted) ? Line(name, Verdict.Depends, WireIsHot, numbers)
            : !CircuitChecks.AtMost(inHold, permitted) ? Line(name, Verdict.Depends, WireInHold, numbers) : Line(name, Verdict.Good, null, numbers);
    }

    private ResultLine Time(PowerSource source, double wanted)
    {
        var name = $"time of the battery {source.Part.Id}";
        var branch = island.SourceBranch[source];
        // A pause between two motions has the current of the place where the machine stays.
        var (most, least) = (CurrentCycle.Mean(Most(branch)), instants.Where(at => at.IsHold).Select(at => at.Least[branch]).Append(CurrentCycle.Mean(Least(branch))).Min());
        if (source.Part.Sheet.Number("capacityAh") is not { Low: { } old, High: { } full })
            return Line(name, Verdict.NotVerified, MotorSupplyCheck.NotSure + "capacityAh", [new("mean current of the battery, at most", most, "A")]);
        List<ResultNumber> numbers = [new("mean current of the battery, at most", most, "A"), new("time that the project wants", wanted, "min")];
        var shortest = Battery.Minutes(old, null, most);
        if (most > 0)
            numbers.AddRange([new("time of the battery, at least", shortest.Low, "min"), new("part of the battery that the wanted time uses, at most", wanted / shortest.Low, "1")]);
        if (least > 0 && Battery.Minutes(full, null, least) is var longest)
        {
            numbers.Add(new("time of the battery, at most", longest.High, "min"));
            // The wanted time can end inside a motion that starts with a small current.
            if (longest.Word(wanted - Most(branch).Sum(part => part.Seconds) / 60) == Verdict.Refused)
                return Line(name, Verdict.Refused, BatteryIsEmpty, numbers);
        }

        return Line(name, Verdict.Depends, most > 0 && !CircuitChecks.AtMost(wanted, shortest.Low) ? BatteryCanBeEmpty : OldBattery, numbers);
    }

    // The word with what the circuit does not know. The sheets are read now, so their supposed numbers are known.
    private ResultLine Line(string name, Verdict word, string? reason, IReadOnlyList<ResultNumber> numbers)
    {
        var sure = solved.Capped(new(Verdict.Good, [])).AtMost(Verdict.NotVerified, island.Missing);
        var names = MotorSupplyCheck.NotSure + string.Join(", ", sure.Inputs.Select(input => input.Key).Distinct());
        if (sure.Word == Verdict.NotVerified || word == Verdict.NotVerified)
            return new(name, Verdict.NotVerified, word == Verdict.NotVerified ? reason : names, numbers);
        string[] all = [.. doubts, .. sure.Word == Verdict.Good ? [] : new[] { names }];
        return word is Verdict.Good or Verdict.Refused && all.Length > 0 ? new(name, Verdict.Depends, string.Join("; ", all.Prepend(reason).OfType<string>()), numbers) : new(name, word, reason, numbers);
    }

    private static Verdict Worst(Verdict one, Verdict two) => two == Verdict.NotVerified ? two : Verdicts.Worst([one, two]);

    // A motion with no time is only a hold.
    private CurrentPart[] Most(int i) => CurrentCycle.Of([.. instants.Select(at => (at.Time, at.Most[i]))], Math.Max) is { Length: > 0 } cycle ? cycle : [new(1, Holds(i).DefaultIfEmpty(0).Max())];

    private CurrentPart[] AfterHold(int i, CurrentPart[] motion) => Holds(i).DefaultIfEmpty(0).Max() is var held ? [.. motion.Select(part => part with { Amps = Math.Max(part.Amps, held) })] : motion;

    private CurrentPart[] Least(int i) => CurrentCycle.Of([.. instants.Select(at => (at.Time, at.Least[i]))], Math.Min) is { Length: > 0 } cycle ? cycle : [new(1, 0)];

    // Wires with no resistance that make a loop share their current in a way that nobody knows.
    private bool IsKnown(int i) => instants.All(at => double.IsFinite(at.Most[i]));

    private IEnumerable<double> Holds(int i) => instants.Where(at => at.IsHold).Select(at => at.Most[i]);
}
