using Design.Contracts;
using Design.Contracts.Mechanics;
using Design.Core.Analysis;
using Design.Core.Data;
using Design.Core.Queries;
using Design.Core.Wiring;
using Design.Electric;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;
using Design.Core.Persistence;
using MotorRow = Design.Electric.MotorRow;

namespace Design.Core.Mechanics;

// The circuits of the motors of a motion. Key is the key of what they read.
internal sealed class MotionWiring(PowerCheck power, string key, IReadOnlyDictionary<Guid, Guid> partOf)
{
    public string Key => key;

    public PowerCheck Power => power;

    // The electric part of each motor that has a wire.
    public IReadOnlyDictionary<Guid, Guid> PartOf => partOf;

    // Null: no motor of the project has a wire.
    public static MotionWiring? Begin(Document document)
    {
        var motors = ((IDocumentView)document).Records<MotorRecord>().Where(motor => motor.ComponentId is not null).ToDictionary(motor => motor.Id, motor => motor.ComponentId!.Value);
        if (motors.Count == 0)
            return null;
        var (power, key) = ElectricCheck.Circuits(document);
        var wired = motors.Where(motor => power.Parts.Loads.Any(load => load.Part.Id == motor.Value) || power.Parts.Opaque.Any(part => part.Id == motor.Value)).ToDictionary();
        return wired.Count == 0 ? null : new(power, key, wired);
    }
}

// One motor of the motion. Runs holds the machine with each choice of the values that are not exact. Fault says why nobody knows its effort. IsSure: no value is only supposed.
internal sealed record SuppliedMotor(Guid Id, int Joint, double Ratio, IReadOnlyList<MotionStep> Runs, string? Fault, bool IsSure);

// ADR-0410 (row S6.5, TASK-0826; docs/design/sheets/electronique.md, sections 4.13 and 4.14): one line for each motor that has a wire. It says if the motor gets the voltage that its
// motion needs, with all motors of its circuit in motion.
//
// "Good": the weakest motors, with their whole currents, hot wires and an empty battery, have enough voltage at each instant. "Refused": the strongest motor alone, with cold wires, does not have
// enough at one instant. A battery becomes empty, so the empty one is the proof. A supply has its highest voltage there.
internal sealed class MotorSupplyCheck(MotionWiring wiring, IReadOnlyList<SuppliedMotor> motors, double end, CancellationToken stop)
{
    public const string NoWire = "the wires of the motors: no motor of the motion has one, so each motor has the voltage that its sheet gives";
    public const string OneNoWire = "the wires and the current of a motor that has no part in the wiring: ";
    public const string NotInMotion = "the fuses, the heat of the wires and the time of the battery during the motion, and the other lines of CheckElectric";
    public const string OnFloor = "the efforts of a machine that stands on the floor do not go to the wires yet";
    public const string NoCircuit = "the circuit of the motor is not calculated: see CheckElectric";
    public const string BehindRegulator = "a motor behind a regulator is not calculated in its motion yet";
    public const string OtherMotor = "another motor of the circuit has no known effort in this motion";
    public const string BadSheet = "the sheet of the motor has no complete row for one voltage, or its rows contradict each other";
    public const string TooManyInstants = "the motion needs too many instants";
    public const string NotSure = "the circuit has a number that nobody knows or that is only supposed: ";
    public const string Falls = "the voltage falls or does not settle at one instant";
    public const string IsLate = "the motor gets less voltage than its motion needs, so it comes late";
    public const string OutsideRows = "the voltage of the motor is outside the rows of its sheet, so its line is only supposed";
    public const string Depends = "it depends on the motor, the battery, the wires and the other parts";
    public const string BelowLowest = "the motor gets less than the lowest voltage of its sheet";
    public const string GivesBack = "a motor brakes and sends current back, and the source does not take it: the voltage can rise";
    public const string AboveLimit = "the source can come to its largest current";
    public const string NoOrder = "the circuit has a loop, or two sources share a wire, so the worst case is not one case";
    public const string NoLimit = "the sheet of the source does not give its largest current";

    private const int MostInstants = 4000;
    private const int Looks = 3;

    // A margin below this part of the voltage gets a closer look, and one below the second part is too near to the limit.
    private const double Close = 0.1;
    private const double Near = 1e-4;

    // How much higher a current can be between two instants.
    private const double BetweenInstants = 1.01;

    private sealed record Turning(SuppliedMotor Motor, int Load, PowerLoad Part, MotorEnds Ends);

    // The efforts of one motor at one instant, at its shaft, in N.m and rad/s: the two ends of what the values of its sheet and of the masses permit.
    private readonly record struct Effort(double Low, double High, double Speed)
    {
        public double Most => Math.Abs(Low) > Math.Abs(High) ? Low : High;

        // The effort that is nearest to 0, or 0.
        public double Least => Low * High <= 0 ? 0 : Math.Abs(Low) < Math.Abs(High) ? Low : High;

        public bool CanGiveBack(MotorRow row)
        {
            var speed = Speed;
            double[] brakes = [.. new[] { Low, High }.Where(torque => torque * speed < 0).Select(Math.Abs)];
            return brakes.Length > 0 && row.GivesBack(Math.Abs(Least), brakes.Max(), speed);
        }
    }

    private sealed record Instant(MotionInstant At, Effort[] Efforts);

    public List<ResultLine> Lines()
    {
        List<ResultLine> lines = [];
        var left = motors.Where(motor => wiring.PartOf.ContainsKey(motor.Id)).ToList();
        foreach (var solved in wiring.Power.Circuits())
        {
            var island = solved.Island;
            var here = left.Where(motor => LoadOf(island, motor) >= 0).OrderBy(motor => LoadOf(island, motor)).ToList();
            left = [.. left.Except(here)];
            if (here.Count > 0)
                lines.AddRange(Circuit(solved, here));
        }

        return [.. lines, .. left.Select(motor => NotVerified(motor, NoCircuit))];
    }

    private int LoadOf(PowerIsland island, SuppliedMotor motor) => island.Loads.ToList().FindIndex(load => load.Part.Id == wiring.PartOf[motor.Id]);

    public static string NameOf(Guid motor) => $"supply of the motor {motor}";

    private static ResultLine NotVerified(SuppliedMotor motor, string reason) => new(NameOf(motor.Id), Verdict.NotVerified, reason, []);

    private IEnumerable<ResultLine> Circuit(SolvedIsland solved, List<SuppliedMotor> here)
    {
        var island = solved.Island;
        List<ResultLine> All(string reason) => [.. here.Select(motor => NotVerified(motor, motor.Fault ?? reason))];
        if (here.Any(motor => motor.Fault is not null) || island.Loads.Count(load => load.Part.IsMotor) != here.Count)
            return All(OtherMotor);
        var turning = here.Select(motor => Read(motor, island)).OfType<Turning>().ToList();
        if (turning.Count != here.Count)
            return All(BadSheet);
        int[] sources = [.. turning.Select(motor => SourceOf(island, island.Loads[motor.Load]))];
        if (sources.Any(source => source < 0))
            return All(NoCircuit);
        if (sources.Any(source => island.Sources[source].IsOutput))
            return All(BehindRegulator);

        var sure = solved.Capped(new(Verdict.Good, [])).AtMost(Verdict.NotVerified, island.Missing);
        var hasOrder = island.At(0).Low is { } solvedLines && Enumerable.Range(0, island.Branches.Count).All(solvedLines.HasOrder);
        int[] loads = [.. turning.Select(motor => motor.Load)];
        MotorSupply? Supply(bool careful, double charge) => MotorSupply.Of(island.ForMotion(careful, charge), loads);
        if (Supply(true, 0) is not { } empty || Supply(true, 1) is not { } full || Supply(false, 0) is not { } best || Supply(false, 1) is not { } bestFull)
            return All(NoCircuit);
        if (MotorMoments.Instants(turning[0].Motor.Runs[0], OutsideTimes.None, end, MostInstants) is not { } parts)
            return All(TooManyInstants);
        List<List<Instant>> all = [];
        foreach (var part in parts)
        {
            if (part.Select(at => At(turning, at)).ToList() is var read && read.Contains(null))
                return All(OtherMotor);
            all.Add([.. read.OfType<Instant>()]);
        }

        Look(turning, empty, all);
        List<Instant> instants = [.. all.SelectMany(part => part)];
        return [.. turning.Select((motor, i) => Judge(turning, i, island, island.Sources[sources[i]], sources[i], sure, instants, (empty, full, best, bestFull), hasOrder, charge => Supply(true, charge)))];
    }

    private static int SourceOf(PowerIsland island, PowerLoad load)
    {
        var plus = island.NetOf(load.Bridge?.Plus ?? load.Plus);
        return island.Sources.ToList().FindIndex(source => island.NetOf(source.Plus) == plus);
    }

    // The rows of the sheet, each side with the usual spread of two motors. Null: a row is not complete, or the rows contradict each other.
    private Turning? Read(SuppliedMotor motor, PowerIsland island)
    {
        var place = LoadOf(island, motor);
        var sheet = island.Loads[place].Part.Sheet;
        List<(MotorRow Weak, MotorRow Strong)> rows = [];
        var conditions = sheet.Conditions("stallTorque");
        var knowsFree = conditions.All(condition => sheet.Number("freeAmps", condition) is { Low: not null, High: not null });
        foreach (var condition in conditions)
        {
            if (MechanicsValues.VoltsOf(condition) is not { } volts || sheet.Number("stallTorque", condition) is not { Low: { } leastTorque, High: { } mostTorque }
                || sheet.Number("stallAmps", condition) is not { Low: { } leastAmps, High: { } mostAmps } || sheet.Number("freeSpeed", condition) is not { Low: { } slow, High: { } fast })
                return null;
            var free = knowsFree ? sheet.Number("freeAmps", condition) : default;
            rows.Add((new MotorRow(volts, mostAmps, leastTorque, free.High ?? 0, slow * SineCosine.Degree).Weak(), new MotorRow(volts, leastAmps, mostTorque, free.Low ?? 0, fast * SineCosine.Degree).Strong()));
        }

        return MotorEnds.Of(rows, knowsFree) is { } ends ? new(motor, place, island.Loads[place], ends) : null;
    }

    private Instant? At(List<Turning> turning, MotionInstant at)
    {
        stop.ThrowIfCancellationRequested();
        var efforts = new Effort[turning.Count];
        for (var i = 0; i < efforts.Length; i++)
        {
            var (low, high, speed, size) = (double.PositiveInfinity, double.NegativeInfinity, 0.0, Math.Abs(turning[i].Motor.Ratio));
            foreach (var run in turning[i].Motor.Runs)
            {
                if (MotorMoments.At(run, turning[i].Motor.Joint, at) is not { } moment)
                    return null;
                (low, high, speed) = (Math.Min(low, moment.Effort * size), Math.Max(high, moment.Effort * size), moment.Speed / size);
            }

            efforts[i] = new(low, high, speed);
        }

        return new(at, efforts);
    }

    // All motors at one instant, each one weak, with its highest effort and with the highest free current: in a circuit with an order, this gives the lowest voltages.
    private static SupplyInstant? Worst(List<Turning> turning, MotorSupply supply, Instant instant)
        => supply.At([.. turning.Select((motor, i) => (TurningMotor?)new TurningMotor(motor.Ends.Weak, instant.Efforts[i].Most, instant.Efforts[i].Speed, 1))]);

    private static double Need(Turning motor, Effort effort, double volts) 
        => Math.Max(motor.Ends.Need(volts, effort.Low, effort.Speed), motor.Ends.Need(volts, effort.High, effort.Speed));

    // More instants near each low margin.
    private void Look(List<Turning> turning, MotorSupply supply, List<List<Instant>> all)
    {
        double Margin(Instant instant, int motor) => Worst(turning, supply, instant)?.Motors[motor].Volts is { } volts ? (volts - Need(turning[motor], instant.Efforts[motor], volts)) / volts : double.NegativeInfinity;
        for (var motor = 0; motor < turning.Count; motor++)
        {
            var margins = all.Select(part => part.Select(instant => Margin(instant, motor)).ToArray()).ToList();
            var least = Math.Max(Close, margins.Min(part => part.Min()));
            for (var part = 0; part < all.Count; part++)
            {
                var (numbers, points) = (margins[part], all[part].ToList());
                List<Instant> more = [];
                for (var k = 0; k < numbers.Length && numbers.Length > 1; k++)
                {
                    if (numbers[k] > least || k > 0 && numbers[k] >= numbers[k - 1] || k < numbers.Length - 1 && numbers[k] > numbers[k + 1])
                        continue;
                    var (near, best) = (points, k);
                    for (var look = 0; look < Looks; look++)
                    {
                        near = [.. MotorMoments.Between(near[Math.Max(best - 1, 0)].At, near[Math.Min(best + 1, near.Count - 1)].At).Select(at => At(turning, at)!)];
                        more.AddRange(near);
                        best = near.IndexOf(near.MinBy(instant => Margin(instant, motor))!);
                    }
                }

                all[part] = [.. all[part].Concat(more).DistinctBy(instant => instant.At.Time).OrderBy(instant => instant.At.Time)];
            }
        }
    }

    private ResultLine Judge(List<Turning> turning, int i, PowerIsland island, PowerSource source, int place, Judged sure, List<Instant> instants, (MotorSupply Empty, MotorSupply Full, MotorSupply Best, MotorSupply BestFull) supply, bool hasOrder, Func<double, MotorSupply?> atCharge)
    {
        var motor = turning[i];
        var (least, voltsThere, worst, lowest) = (double.PositiveInfinity, 0.0, instants[0], double.PositiveInfinity);
        var (falls, isKnown, fullWorks, givesBack, sourceAmps) = (false, true, true, false, 0.0);
        List<(double Time, double Most, double Least)> amps = [];
        var (open, openFull) = (supply.Best.OpenVolts(i), supply.BestFull.OpenVolts(i));
        foreach (var instant in instants)
        {
            var effort = instant.Efforts[i];
            if (Worst(turning, supply.Empty, instant) is not { } empty || Worst(turning, supply.Full, instant) is not { } full)
            {
                falls = true;
                continue;
            }

            var (volts, high) = (empty.Motors[i], full.Motors[i]);
            var margin = volts.Volts - Need(motor, effort, volts.Volts);
            if (margin < least)
                (least, voltsThere, worst) = (margin, volts.Volts, instant);
            lowest = Math.Min(lowest, volts.Volts);
            fullWorks &= high.Volts - Need(motor, effort, high.Volts) >= Near * high.Volts;
            isKnown &= volts.IsKnown && high.IsKnown;
            givesBack |= SomeGiveBack(turning, instant, empty);
            sourceAmps = new[] { sourceAmps, Math.Abs(empty.SourceAmps[place]), Math.Abs(full.SourceAmps[place]) }.Max();
            amps.Add((instant.At.Time, Math.Max(volts.Amps, high.Amps), motor.Ends.Strong.At(openFull, 0).SupplyAmps(effort.Least, effort.Speed, openFull)));
        }

        List<ResultNumber> numbers = [];
        if (amps.Count > 0)
        {
            numbers.AddRange([new("lowest voltage of the motor against its need", voltsThere, "V"), new("voltage that the motion needs at this instant", voltsThere - least, "V"),
                new("instant of the worst moment", worst.At.Time, "s"), new("highest current of the motor", amps.Max(one => one.Most), "A")]);
            var steps = amps.Zip(amps.Skip(1)).Where(two => two.Second.Time > two.First.Time).ToList();
            if (steps.Count > 0)
            {
                numbers.Add(new("mean current from the source, at least", CurrentCycle.Mean([.. steps.Select(two => new CurrentPart(two.Second.Time - two.First.Time, Math.Min(two.First.Least, two.Second.Least)))]), "A"));
                numbers.Add(new("mean current from the source, at most", CurrentCycle.Mean([.. steps.Select(two => new CurrentPart(two.Second.Time - two.First.Time, Math.Max(two.First.Most, two.Second.Most)))]), "A"));
            }
        }

        var works = least >= Near * voltsThere && !falls;
        if (source.Part.Kind == "battery" && !works && !falls && fullWorks && Charge() is { } volt)
            numbers.Add(new("lowest open voltage of the battery that works", volt, "V"));
        ResultLine Line(Verdict word, string reason) => new(NameOf(motor.Motor.Id), word, reason, numbers);
        var names = NotSure + string.Join(", ", sure.Inputs.Select(input => input.Key).Distinct());
        if (sure.Word == Verdict.NotVerified)
            return Line(Verdict.NotVerified, names);
        if (falls)
            return Line(Verdict.NotVerified, Falls);
        if (motor.Part.NoLimit.FirstOrDefault(input => input.Key == "voltsLow") is { } absent)
            return Line(Verdict.NotVerified, NotSure + absent.Key);
        var isExact = hasOrder && sure.Word == Verdict.Good && turning.All(one => one.Motor.IsSure);
        if (isExact && !works && StrongFails())
            return Line(Verdict.Refused, IsLate);
        if (source.LimitAmps is not { } limit)
            return Line(Verdict.NotVerified, NoLimit);
        var takesBack = source.Part.Kind == "battery" || source.Part.Sheet.Word("takesCurrentBack") == "yes";
        (bool Is, string Reason)[] reasons =
        [
            (!hasOrder, NoOrder), (!isKnown, OutsideRows), (!works, Depends), (sourceAmps * BetweenInstants > Math.Min(limit, source.HighLimitAmps), AboveLimit), (lowest < motor.Part.Needed, BelowLowest),
            (givesBack && !takesBack, GivesBack), (sure.Word != Verdict.Good, names), (!turning.All(one => one.Motor.IsSure), MotionCheck.Supposed),
        ];
        string[] found = [.. reasons.Where(one => one.Is).Select(one => one.Reason)];
        return found.Length > 0 ? Line(Verdict.Depends, string.Join("; ", found)) : new(NameOf(motor.Motor.Id), Verdict.Good, null, numbers);

        // The strongest motor alone, with its lowest effort. If it takes more than one half of the voltage, a driver can find another way, and this is no proof. The same when a motor brakes.
        bool StrongFails()
        {
            var effort = worst.Efforts[i];
            if (effort.Least * effort.Speed < 0 || Worst(turning, supply.Empty, worst) is not { } there || SomeGiveBack(turning, worst, there))
                return false;
            var alone = turning.Select((one, at) => at == i ? new TurningMotor(one.Ends.Strong, effort.Least, effort.Speed) : (TurningMotor?)null).ToList();
            return supply.Best.At(alone)?.Motors[i] is { IsKnown: true } best && best.Volts > open / 2 && best.Margin < -Near * best.Volts;
        }

        // The voltage of the battery when its motor starts to be late, between empty and full.
        double? Charge()
        {
            var (fails, passes) = (0.0, 1.0);
            for (var half = 0; half < 12; half++)
            {
                stop.ThrowIfCancellationRequested();
                var middle = (fails + passes) / 2;
                if (atCharge(middle) is not { } there)
                    return null;
                if (instants.All(instant => Worst(turning, there, instant)?.Motors[i].Volts is { } volts && volts - Need(motor, instant.Efforts[i], volts) >= Near * volts))
                    passes = middle;
                else
                    fails = middle;
            }

            return source.Volts.Low + passes * (source.Volts.High - source.Volts.Low);
        }
    }

    private static bool SomeGiveBack(List<Turning> turning, Instant instant, SupplyInstant there)
        => turning.Select((motor, i) => instant.Efforts[i].CanGiveBack(motor.Ends.Weak.At(there.Motors[i].Volts, 0)) || instant.Efforts[i].CanGiveBack(motor.Ends.Strong.At(there.Motors[i].Volts, 0))).Contains(true);
}
