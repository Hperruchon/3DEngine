using System.Globalization;
using Design.Contracts.Mechanics;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Air;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0815 (row S3.6, TASK-1640; docs/design/sheets/pieces-reliees.md, section 4): the lines of the answer of CheckMotion. Each motor has its line, and so has each joint that
// moves with no motor, each spring, the contact and each thing that the reader found. The worst motor is the first of the motors (ADR-0408, row S4.3).
//
// A line is never "good" when a value is missing, when a limit stopped a calculation, or when a value is only supposed.
internal sealed class MotionCheck
{
    public const string MovesAnother = "a motor that moves another joint through a transmission is not calculated yet";
    public const string NoVoltage = "the sheet of the motor has no complete row for one voltage";
    public const string ChooseVoltage = "the sheet of the motor has several voltages: give the one to use";
    public const string OtherVoltage = "the sheet of the motor has no row for this voltage, or does not permit it";
    public const string SeveralMotors = "several motors are on one joint";
    public const string SeveralTransmissions = "several transmissions are on one joint";
    public const string NoTransmission = "a motor turns, and no transmission changes its turns into the travel of the slider";
    public const string NoFrictionValue = "the friction is needed for the word";
    public const string NoInertiaValue = "the inertia of the rotor and the gear ratio are needed for the word";
    public const string NoRatedEffort = "the sheet does not say which effort the motor can give with no end";
    public const string NoCurve = "a stepper loses its place above its curve, and its sheet does not give this curve";
    public const string StepperProtection = "a protection of the stepper cuts at a current, and the current that its driver gives is not calculated yet";
    public const string SameVoltage = "the sheet of the motor has this voltage two times";
    public const string LosesPlace = "the motion asks the stepper for more than its curve, so it loses its place";
    public const string AboveCurve = "the stepper turns faster than the last speed of its curve";
    public const string StepperOnFloor = "a stepper is not calculated on the floor yet";
    public const string StepperAtRest = "the driver of a stepper can lower its current at rest, and this is not calculated yet";
    public const string StepperNotCounted = "the resonance of a stepper and the setting of its driver: the driver gives the current and the voltage of the curve all the time, also at rest";
    public const string NoEffortForCurrent = "the free current of the motor can be as high as its blocked current, so nobody knows the effort of a current";
    public const string NearLimit = DiagnosticCodes.MotionNearLimit + ": the numbers are too near to a limit";
    public const string NoMotor = "no motor moves or holds this joint";
    public const string DoesNotFollow = "the motor does not follow its order";
    public const string IsLate = "the motor is late on the way, and the motion does not say which delay or which gap it permits";
    public const string TooMuchEffort = "the motor gives more than its sheet permits for this time";
    public const string OthersNotGood = "another part of the machine is not good";
    public const string AirDecides = "the high estimate of the air changes the answer";
    public const string NoAirShape = "the area of a moving body is not known, so the air has no estimate";
    public const string AirIsSmall = "the air (its high estimate does not change the answer)";
    public const string NoAir = "the air";
    public const string Supposed = "a value is only supposed or has no sides";
    public const string OneLegCarries = "the motor holds its share, but not the whole push of the floor on its one leg";
    public const string HasPlay = "the play of the gears is not known, or it uses the gap that is permitted";
    public const string TooManyValues = "too many values are not exact";
    public const string TooMuchSpring = "the spring gets more than its largest effort";
    public const string CannotCalculate = "the machine cannot be calculated: see the other lines";

    public const string PartOfMotor = "part of the motor that the motion uses";
    public const string PartOfWeakest = "part of the weakest motor that the motion uses";
    public const string LargestInertia = "largest inertia of the rotor with which the weakest motor follows";

    // The usual spread of a motor whose sheet has no tolerance (docs/design/registry.md, section 11.3).
    private const double Spread = 0.1;

    // The motor of a leg holds this many times the highest effort that the floor can give to it.
    private const double PushMargin = 1.2;

    // MotorLoad is exact to 1e-5. A motor that uses more than this part of its effort gets the calculation with time steps.
    private const double NearTheEnd = 1e-4;

    private const int MostNumbers = 10;

    // The search for the largest inertia of a rotor takes about 30 looks, each with all the sides of these values.
    private const int MostForRotor = 3;

    // The machines with other masses or springs whose efforts stay in the memory.
    private const int MostMachines = 4;

    // Two sides that differ less than this are one number with its rounding.
    private const double Same = 1e-9;

    // The gap that the calculation makes exact when the motion permits none, in m or rad.
    private const double SmallGap = 1e-4;

    // How much less exact the first calculations of a late motor are than the last one, which is exact to the gap. A motor that is very late needs no more than the first one.
    private static readonly double[] LessExact = [1000, 30, 1];

    // For a joint with no motor: it gives what the order needs, and the number says how much. It is above each real motor.
    private const double AnyEffort = 1e9;

    private static readonly string[] AlwaysNotCounted =
    [
        "the setting of the motor",
        "the turning effect of a rotor on the part that holds it",
        "the friction of the guides and the bearings that no sheet of the project gives",
        "wear, heat and the bending of the parts",
        "the numbers are calculated and not measured",
    ];

    private readonly Machine machine;
    private readonly MotionRecord motion;
    private readonly MotionOrders orders;
    private readonly CancellationToken stop;
    private readonly AirPush? air;
    private readonly double? volts;
    private readonly JointRange[] ranges;
    private readonly MotionState start;
    private readonly Drive?[] drives;
    private readonly JointOrder[] wanted;
    private readonly Dictionary<string, (LinkedParts Linked, IForceSource[] Air, KeptEfforts Efforts)> machines = [];
    private readonly List<SelfCheck> checks = [];
    private readonly Dictionary<int, (List<MotionStep> Runs, bool IsSure)> steps = [];
    private IReadOnlyDictionary<int, double> legs = new Dictionary<int, double>();
    private bool isInAir;
    private (HashSet<int> Real, IReadOnlyList<FollowedOrder?>? Joints, MotionFault? Fault)? withRoom;

    // Air        which way the high estimate of the air pushes the joints, or null for a check with no air.
    private MotionCheck(Machine machine, MotionRecord motion, MotionOrders orders, double? volts, CancellationToken stop, AirPush? air = null)
    {
        (this.air, this.volts) = (air, volts);
        (this.machine, this.motion, this.orders, this.stop) = (machine, motion, orders, stop);
        ranges = [.. machine.Joints.Select((joint, index) => (joint, index)).Where(item => IsMoving(item.index) && !(double.IsInfinity(item.joint.Low) && double.IsInfinity(item.joint.High)))
            .Select(item => new JointRange(item.index, item.joint.Low, item.joint.High, ValueState.Standard))];
        wanted = [.. machine.Joints.Select((joint, at) => orders.Joints.TryGetValue(at, out var order) ? order : JointOrder.Hold(joint.Now))];
        start = new(0, [.. machine.Joints.Select((_, joint) => OrderOf(joint).Wanted(0, 0)!.Value.Value)], new double[machine.Joints.Count], []);
        drives = [.. machine.Joints.Select((_, joint) => IsMoving(joint) ? new Drive(machine, joint, volts) : null)];
    }

    private bool IsMoving(int joint) => JointKinds.Of(machine.Joints[joint].Link.Kind, @fixed: false, pivot: true, slider: true);

    private bool IsPivot(int joint) => JointKinds.Of(machine.Joints[joint].Link.Kind, @fixed: false, pivot: true, slider: false);

    private JointOrder OrderOf(int joint) => wanted[joint];

    // tell gets the percent and the lines that are ready. The contact is not ready before its check ends.
    public static CalculationAnswer Answer(Machine machine, MotionRecord motion, MotionOrders orders, CheckMotionQuery query, MotionContact contact, MotionGround? ground, MotionWiring? wiring, CalculationProgress tell, CancellationToken stop, int slice = GroundRun.StepsInSlice, int? workers = null)
    {
        List<ResultLine> lines = [.. machine.Findings.Where(finding => finding.Best != Verdict.Good).Select(LineOf)];
        List<string> notCounted = [.. machine.Findings.Where(finding => finding.Best == Verdict.Good).Select(finding => $"{finding.Kind}{Names(finding.Ids)}"),
            .. query.IntendedPairs is { Length: > 0 } pairs ? [$"the contact of the pairs that the caller gave: {pairs}"] : Array.Empty<string>(), .. AlwaysNotCounted];
        if (machine.Motors.Any(motor => motor.IsStepper))
            notCounted.Add(StepperNotCounted);
        IReadOnlyList<SelfCheck> checks = [];
        // A hot wire and a short time of the battery do not change this motion, so they change no other line.
        List<ResultLine> others = [];
        var air = NoAir;
        var (isOnGround, missing) = (false, (string?)null);
        // The word of a list that switches a part of the circuit is never better than "it depends": the part can move the machine.
        if (orders.Switches)
            lines.Add(new("orders that switch a part", Verdict.Depends, MotionOrders.Switched, []));
        foreach (var (part, word, reason) in orders.Notes)
            lines.Add(new($"sensor {part}", word, reason, []));
        if (orders.Notes.Count > 0)
            notCounted.Add(MotionOrders.TouchGiven);
        if (orders.Fault is { } fault)
        {
            var name = orders.FaultPart is { } sensor ? $"sensor {sensor}" : $"orders{(orders.FaultJoint is { } joint ? " of the joint " + joint : string.Empty)}";
            lines.Add(new(name, orders.FaultWord, fault, []));
        }
        else if (machine.Linked(part => part.Value ?? part.High ?? part.Low) is null)
        {
            lines.Add(new("motion", Verdict.NotVerified, CannotCalculate, []));
        }
        else
        {
            var check = new MotionCheck(machine, motion, orders, query.Volts, stop);
            var onGround = check.OnGround();

            // A held machine keeps the check of its motors: the ground can give no numbers, and it does not know that a motor is too weak above the floor.
            missing = contact.IsAtFloor ? ground?.Missing(machine, onGround) : null;
            var isCalculated = ground is not null && (contact.Floor is null || contact.IsAtFloor && missing is null);
            var part = !isCalculated ? 60 : contact.IsAtFloor ? 30 : 0;
            check.isInAir = machine.Held.Count > 0 && !contact.IsAtFloor;
            var motors = part > 0 ? check.Motors(done => tell(part * done)) : [];
            var alone = !contact.IsAtFloor ? motors : [.. motors.Select(line => line.Verdict == Verdict.Good ? line with { Verdict = Verdict.Depends, Reason = MotionGround.WithNoFloor } : line)];
            List<ResultLine> found = [];
            if (isCalculated)
            {
                var most = contact.IsAtFloor ? 60 : 45;
                found = ground!.Judge(machine, orders, onGround, motion.AllowedGap * 1e-3, done => tell(part + (most - part) * done), stop, slice, workers ?? Environment.ProcessorCount);
                notCounted.AddRange(ground.NotCounted);
            }

            // Only a machine that nobody holds is "good" on the floor. Its first body stands still, so its motors have the check of a machine that is held there (ADR-0839).
            var stands = found is [{ Verdict: Verdict.Good }, ..] && ground?.IsWalk != true;
            // The motor of a leg also carries the machine, and the wires do not know this effort (ADR-0843).
            if (stands)
            {
                check.legs = ground!.Legs;
                motors = alone = check.Motors(done => tell(45 + 15 * done));
            }

            if (isCalculated && !stands)
            {
                if (contact.IsAtFloor)
                    found = found[0].Verdict == Verdict.NotVerified || found[0].Numbers.Count == 0 ? [found[0], .. alone]
                        : [.. found.Select(line => contact.CanLeanOnFloor ? line : motors.FirstOrDefault(own => own.Name == line.Name && own.Verdict == Verdict.Refused) ?? line)];
                lines.AddRange(found);
                // The largest effort of a spring is compared with its orders. What the floor does to it is not in this word, so it is never "good" here.
                lines.AddRange(check.Springs(motors).Select(line => line.Verdict == Verdict.Good ? line with { Verdict = Verdict.Depends, Reason = MotionGround.WithNoFloor } : line));
                lines.AddRange(machine.Motors.Where(motor => wiring?.PartOf.ContainsKey(motor.Id) == true).Select(motor => new ResultLine(MotorSupplyCheck.NameOf(motor.Id), Verdict.NotVerified, MotorSupplyCheck.OnFloor, [])));
                isOnGround = true;
            }
            else
            {
                lines.AddRange(alone);
                lines.AddRange(check.Springs(motors));
                if (stands)
                    lines.Add(lines.Any(line => line.Verdict != Verdict.Good) ? NotAlone(found[0]) : found[0]);
                if (check.legs.Count > 0)
                    others = [.. machine.Motors.Where(motor => wiring?.PartOf.ContainsKey(motor.Id) == true).Select(motor => new ResultLine(MotorSupplyCheck.NameOf(motor.Id), Verdict.NotVerified, MotorSupplyCheck.OnFloor, []))];
                else if (wiring is not null)
                {
                    (var supplies, others) = check.Supplies(wiring, [check]);
                    var bad = lines.Any(line => line.Verdict != Verdict.Good);
                    lines = supplies.Any(line => line.Verdict != Verdict.Good) ? [.. lines.Select(NotAlone)] : lines;
                    lines.AddRange(bad ? supplies.Select(NotAlone) : supplies);
                    others = lines.Any(line => line.Verdict != Verdict.Good) ? [.. others.Select(NotAlone)] : others;
                }
                checks = check.checks;
                var hasShapes = machine.Parts.All(part => !part.Moves || part.Air is not null);
                var good = lines.Concat(others).Where(line => line.Verdict == Verdict.Good).Select(line => line.Name).ToHashSet();
                if (good.Count > 0)
                {
                    if (hasShapes)
                        good.IntersectWith(check.NotGoodInAir(query.Volts, check.legs.Count > 0 ? null : wiring, workers ?? Environment.ProcessorCount));
                    if (good.Count > 0)
                        (lines, others) = ([.. lines.Select(InAir)], [.. others.Select(InAir)]);
                    else if (!stands && lines.Concat(others).All(line => line.Verdict == Verdict.Good))
                        air = AirIsSmall;
                    ResultLine InAir(ResultLine line) => line.Verdict == Verdict.Good && good.Contains(line.Name) ? line with { Verdict = Verdict.Depends, Reason = hasShapes ? AirDecides : NoAirShape } : NotAlone(line);
                }
            }
        }

        notCounted.AddRange(wiring is null || !machine.Motors.Any(motor => wiring.PartOf.ContainsKey(motor.Id)) ? [MotorSupplyCheck.NoWire]
            : [MotorSupplyCheck.NotInMotion, MotionCurrents.NoPause, .. machine.Motors.Where(motor => !wiring.PartOf.ContainsKey(motor.Id)).Select(motor => MotorSupplyCheck.OneNoWire + motor.Id)]);

        notCounted.Add(air);

        // The places of the contact are the ones of the orders. A motor that is late or that nobody checked does not have them.
        var follows = lines.Count == 0 ? Verdict.Good : lines.Any(line => line.Verdict is Verdict.NotVerified or Verdict.Refused) ? Verdict.NotVerified : Verdicts.Worst([.. lines.Select(line => line.Verdict)]);
        lines.AddRange(others);
        if (contact.Floor is { } floor)
        {
            notCounted.Add(FloorWalk.StillOnFloor);
            if (!isOnGround)
                lines.Add(AsSure(missing is null ? floor : floor with { Reason = $"{floor.Reason}: {missing}" }, "the moving bodies stay above the floor at the places of the orders, and it is not sure that the machine is there"));
        }

        tell(60, Of([.. lines, new(MotionContact.Line, Verdict.NotVerified, MotionContact.NotFinished, [])]));
        var place = contact.Check(done => tell(60 + 40 * done), stop);
        return Of([.. lines, AsSure(place, "the bodies are free at the places of the orders, and it is not sure that the machine is there")]);

        ResultLine AsSure(ResultLine line, string reason) => line.Verdict == Verdict.Good && follows != Verdict.Good ? line with { Verdict = follows, Reason = reason } : line;

        // The worst line is the first one. Lines with the same word keep their order.
        CalculationAnswer Of(IReadOnlyList<ResultLine> all) => new([.. all.OrderBy(line => WorstFirst(line.Verdict))]) { NotCounted = [.. notCounted], SelfChecks = checks, OnFloor = ground?.Motion };
    }

    internal static ResultLine NotAlone(ResultLine line) => line.Verdict == Verdict.Good ? line with { Verdict = Verdict.Depends, Reason = OthersNotGood } : line;

    // The circuit of each motor that has a wire. The efforts come from the runs of the words of the motors.
    // With the air, the runs of each push come together: the worst side of one motor can be in another push than the worst side of the next motor.
    private (List<ResultLine> Needed, List<ResultLine> Others) Supplies(MotionWiring wiring, IReadOnlyList<MotionCheck> all) => new MotorSupplyCheck(wiring, [.. machine.Motors.Select(motor =>
    {
        var drive = drives[motor.Joint];
        var known = all.Select(check => check.steps.GetValueOrDefault(motor.Joint)).ToList();
        List<MotionStep>? runs = known.Any(one => one.Runs is null) ? null : [.. known.SelectMany(one => one.Runs)];
        return new SuppliedMotor(motor.Id, motor.Joint, drive?.Values?.Ratio ?? 1, runs ?? [], drive?.Fault ?? (motor.IsStepper ? MotorSupplyCheck.Stepper : runs is null ? MotorSupplyCheck.OtherMotor : null), known.All(one => one.IsSure));
    })], orders.End, stop).Lines();

    // The names of the lines that are not good by themselves with the high estimate of the air (row S3.11).
    // Each push is one more check of the same machine. The way of the air can make a motor easier, so a refused line never becomes good.
    private HashSet<string> NotGoodInAir(double? volts, MotionWiring? wiring, int workers)
    {
        var pushes = ParallelRuns.Of(Enum.GetValues<AirPush>().Length, workers, push =>
        {
            var check = new MotionCheck(machine, motion, orders, volts, stop, (AirPush)push) { legs = legs };
            var motors = check.Motors(_ => { });
            return (Check: check, Lines: motors.Concat(check.Springs(motors)).ToList());
        });
        var (supplies, others) = wiring is null ? ([], []) : Supplies(wiring, [.. pushes.Select(push => push.Check)]);
        return [.. pushes.SelectMany(push => push.Lines).Concat(supplies).Concat(others).Where(line => line.Verdict != Verdict.Good && line.Reason != OthersNotGood).Select(line => line.Name)];
    }

    private static int WorstFirst(Verdict word) => word switch { Verdict.Refused => 0, Verdict.NotVerified => 1, Verdict.Depends => 2, _ => 3 };

    private static ResultLine LineOf(MachineFinding finding) => new(finding.Kind + Names(finding.Ids), finding.Best, finding.Reasons.Count > 0 ? string.Join("; ", finding.Reasons) : finding.Kind, []);

    private static string Names(IReadOnlyList<Guid> ids) => ids.Count == 0 ? string.Empty : ": " + string.Join(", ", ids);

    // Each joint that can move, for the run on the ground. A joint with no motor and no order goes as the forces say. A motor with no order holds its joint.
    private List<GroundDrive> OnGround() => [.. drives.OfType<Drive>().Select(drive => machine.Motors.Any(motor => motor.Joint == drive.Joint) || orders.Joints.ContainsKey(drive.Joint)
        ? new GroundDrive(NameOf(drive), drive.Joint, false, drive.Fault is null && drive.Values?.Curve is null ? side => drive.Motor(OrderOf(drive.Joint), true, side[0], side[1], side[2], side[3], side[4], side[5]) : null, drive.Fault ?? (drive.Values?.Curve is null ? null : StepperOnFloor)) : new(NameOf(drive), drive.Joint, true, null, null))
        .Select((ground, at) => ground with { Play = drives.OfType<Drive>().ElementAt(at).Values?.Play ?? 0 })];

    private string NameOf(Drive drive) => drive.MotorId is { } motor ? $"motor {motor}" : $"joint {machine.Joints[drive.Joint].JointId}";

    // One motor with its place in the list. Used is the largest part of a limit that a run uses, and Over the first instant at which a run asks more than the motor gives.
    private sealed record Judged(ResultLine Line, double Used, double Over);

    private List<ResultLine> Motors(Action<double> tell)
    {
        var moving = drives.OfType<Drive>().ToList();
        List<Judged> found = [];
        for (var at = 0; at < moving.Count; at++)
        {
            tell((double)at / moving.Count);
            found.Add(Judge(moving[at], done => tell((at + done) / moving.Count)));
        }

        // The worst one first: its own word, then the part of its limit that it uses, then the one that fails first. A motor that is good alone stays after each other one.
        var lines = found.OrderBy(motor => WorstFirst(motor.Line.Verdict)).ThenByDescending(motor => motor.Used).ThenBy(motor => motor.Over).Select(motor => motor.Line).ToList();

        // Each word is for a machine whose other parts do what their orders say.
        var bad = lines.Count(line => line.Verdict != Verdict.Good);
        var machineIsBad = machine.Best != Verdict.Good;
        return [.. lines.Select(line => line.Verdict == Verdict.Good && (bad > 0 || machineIsBad) ? line with { Verdict = Verdict.Depends, Reason = OthersNotGood } : line)];
    }

    // One value with its two sides. The runs give -1 for its low side, 0 for its middle and 1 for its high side.
    private sealed record Number(string Name, ValueState State);

    private Judged Judge(Drive drive, Action<double> tell)
    {
        var joint = drive.Joint;
        List<Number> numbers = [];
        int? Add(string name, bool isRange, ValueState state)
        {
            if (!isRange)
                return null;
            numbers.Add(new(name, state));
            return numbers.Count - 1;
        }

        // Only the parts that the joint carries act on its motor.
        var carried = machine.Carried(joint);
        int?[] masses = [.. machine.Parts.Select((part, index) => carried.Contains(index) && part is { Low.Mass: > 0, High: not null } && part.High.Value.Mass > part.Low.Value.Mass * (1 + Same)
            ? Add("mass of the body " + part.BodyId, true, part.Status) : null)];
        var spring = machine.Springs.Where(item => item.Joint == joint).ToList();
        (int? Stiffness, int? Damping)[] springs = [.. spring.Select(item => (Add("stiffness of the spring " + item.Id, IsRange(item.Stiffness), StateOf(item.Stiffness)),
            Add("damping of the spring " + item.Id, IsRange(item.Damping), StateOf(item.Damping))))];
        var own = drive.Values is { } values
            ? (Stall: Add(values.Curve is null ? "stall torque" : "curve of the stepper", true, values.Stall.State), Free: Add("free speed", values.Curve is null, values.Free.State), Friction: Add("friction", values.MostFriction > 0, values.FrictionState),
                Rotor: Add("inertia of the rotor", IsRange(values.Rotor), values.Rotor.State), Forward: Add("efficiency", IsRange(values.Forward), values.Forward.State),
                Back: Add("efficiency when the load drives", IsRange(values.Back), values.Back.State))
            : default;

        var name = NameOf(drive);
        var (highest, middle, topSpeed) = (0.0, (Load: (MotorLoad?)null, Word: Verdict.NotVerified), TopSpeed(joint));
        MotionFault? fault = null;
        FollowedOrder? followed = null;
        var (someFail, someFollow, someLate, late, heavy, done) = (false, false, false, false, false, 0);
        var (used, over, weakest) = (double.NegativeInfinity, double.PositiveInfinity, 0.0);
        var state = numbers.Select(number => number.State).Append(ValueState.Standard).Min();
        // A drive with a missing value gets one run, for the effort that the joint needs.
        var tooMany = numbers.Count > MostNumbers;
        var all = 1 + 2 * numbers.Count + (1 << Math.Min(numbers.Count, MostNumbers));
        var (machines, hasEach) = (new List<MotionStep>(), true);
        var runs = drive.Values is null || tooMany ? new LowAndHighRuns(Verdict.NotVerified, null, [Run(new double[numbers.Count])])
            : LowAndHighRuns.Of([.. numbers.Select(number => new LowHigh(-1, 0, 1, number.State))], Run);

        // The efforts are for the wires too: only when each run has them, and when a person confirmed each value.
        if (drive.Values is { } sure && !tooMany && hasEach && machines.Count > 0 && fault is null && state > ValueState.Unconfirmed)
            steps[joint] = (machines, !sure.IsNotSure && state > ValueState.Supposed);

        var onLeg = legs.TryGetValue(joint, out var effort) ? effort : (double?)null;
        var (word, reason) = (runs.Word, (string?)null);
        if (word == Verdict.NotVerified)
            reason = drive.Fault ?? (tooMany ? TooManyValues : fault is { } why ? TextOf(why) : drive.Values?.Curve is not null && !hasEach ? AboveCurve : drive.Values?.Rated is null ? NoRatedEffort : Supposed);
        else if (word == Verdict.Refused)
            reason = !late ? TooMuchEffort : drive.Values?.Curve is null ? DoesNotFollow : LosesPlace;
        else if (word == Verdict.Depends)
            reason = someFail && runs.Decides is { } decides ? $"it depends on the {numbers[decides].Name}" : (drive.Values!.IsNotSure || numbers.Any(number => number.State <= ValueState.Supposed)) ? Supposed
                : heavy ? TooMuchEffort : late && drive.Values!.Curve is null ? motion.AcceptedDelay is null || GapOf(joint) is null ? IsLate : DoesNotFollow : NearLimit;
        else if (drive.Values!.IsNotSure || spring.Any(item => item.Stiffness is null || item.Damping is null))
            (word, reason) = (Verdict.Depends, Supposed);
        else if (HasGapForPlay(drive) is false)
            (word, reason) = (Verdict.Depends, HasPlay);
        else if (onLeg is { } more && !(PushMargin * (highest + more) <= Math.Min(drive.Values.HeldAtJoint.Low ?? 0, drive.Values.AtSpeed(topSpeed))))
            (word, reason) = (Verdict.Depends, OneLegCarries);

        var size = drive.Values is { } known ? Math.Abs(known.Ratio) : 1;
        var unit = drive.Values is not null || IsPivot(joint) ? "N.m" : "N";
        List<ResultNumber> found = [];
        if (middle.Load is { } load)
        {
            found.Add(new(drive.Values is null ? "highest effort of the joint" : "highest effort of the motor", load.Highest * size, unit));
            if (drive.Values is { } sheet)
            {
                found.Add(new("highest effort of the motor with the values that are not exact", highest * size, unit));
                if (sheet.Curve is null || topSpeed / size <= sheet.Curve.LastSpeed)
                    found.Add(new("effort that the weakest motor gives at the top speed", sheet.Line(-1, -1).At(topSpeed / size).Effort, unit));
                if (load.Share is { } share && double.IsFinite(share))
                    found.Add(new(PartOfMotor, share, "1"));
                if (double.IsFinite(weakest))
                    found.Add(new(PartOfWeakest, weakest, "1"));
                // The blocked effort and the speed, or the effort that the motor gives with no end: the one that is nearer to its limit.
                found.Add(new("instant of the worst moment", load.Share is { } of && of >= sheet.PartOfRated(load) ? load.Instants.Share!.Value : load.Instants.Highest, "s"));
                if (onLeg is { } fromFloor)
                    found.Add(new("highest effort that the floor can give to the motor", fromFloor * size, unit));
                if (double.IsFinite(over))
                    found.Add(new("first instant at which the motion asks more than the weakest motor gives", over, "s"));
            }
        }

        // The motor that permits the smallest inertia comes first. At 0, the motor is too weak with each rotor.
        if (LargestRotor() is { } inertia)
        {
            used = 1 / inertia;
            if (inertia > 0)
                found.Add(new(LargestInertia, inertia, "kg.m2"));
        }

        if (drive.Values is not null && followed is { } lag && double.IsFinite(lag.LargestLag + lag.LagAtEnds + lag.Error))
        {
            var (factor, place) = IsPivot(joint) ? (1 / SineCosine.Degree, "deg") : (1000, "mm");
            found.Add(new("largest lag", lag.LargestLag * factor, place));
            found.Add(new("lag at the end", lag.LagAtEnds * factor, place));
            found.Add(new("estimated error of these lags", lag.Near * factor, place));
        }

        return new(new(name, word, reason, found), used, over);

        RunWord Run(double[] sides)
        {
            stop.ThrowIfCancellationRequested();
            tell((double)done++ / all);
            var isMiddle = sides.All(side => side == 0);
            var step = Step(sides, item => item == drive);
            if (step is null)
                return new(Verdict.NotVerified, double.NaN);
            var loads = MotorLoad.Of(step, OutsideTimes.None, orders.End, out var why, stop, joint);
            stop.ThrowIfCancellationRequested();
            if (loads?[joint] is not { } load)
            {
                fault ??= why;
                return new(Verdict.NotVerified, double.NaN);
            }

            highest = Math.Max(highest, load.Highest);
            if (isMiddle)
                middle.Load = load;
            // The blocked effort and the free speed change no effort of the motion, so one choice of them is enough.
            hasEach &= load.Share is not null;
            if (Side(sides, own.Stall) < 0 && Side(sides, own.Free) < 0)
                machines.Add(step);
            state = Weakest(state, load.Status);
            if (drive.Values is not { } values || load.Share is not { } share)
                return new(Verdict.NotVerified, double.NaN);
            weakest = Math.Max(weakest, share);
            var part = Math.Max(share, values.PartOfRated(load));
            (used, over) = (Math.Max(used, part), Math.Min(over, load.Instants.Over ?? over));
            var time = values.TimeWord(load, Side(sides, own.Stall));
            var follow = Follow(step, share, sides, isMiddle);
            (late, someLate) = (late || follow != Verdict.Good, someLate || follow == Verdict.Depends);
            heavy |= time != Verdict.Good;
            Verdict[] words = [time, follow];
            var word = words.Contains(Verdict.NotVerified) ? Verdict.NotVerified : Verdicts.Worst(words);
            (someFail, someFollow) = (someFail || word == Verdict.Refused, someFollow || word is Verdict.Good or Verdict.Depends);
            return new(word, part);
        }

        // Section 4 of the sheet, "Supposed values": the largest inertia of the rotor, as the sheet of the motor gives it, with which the weakest motor still gives what the motion asks.
        // 0: the motor is too weak with no rotor. Null: another value is missing too, or no inertia is too large. The share is a convex function of the inertia, so each smaller inertia also fits.
        // On the floor, the legs ask more from the motor, and this number would be too large.
        double? LargestRotor()
        {
            if (drive.Fault != NoInertiaValue || !isInAir || numbers.Count > MostForRotor || TopSpeed(joint) <= 0 || new Drive(machine, joint, volts, 0).Values is null)
                return null;
            const double First = 1e-3, Most = 1e6, Error = 1e-4;
            return !Fits(0) ? 0 : Fits(Most) ? null : LimitSearch.Largest(First, Fits, Error);

            bool Fits(double rotor)
            {
                var typed = new Drive(machine, joint, volts, rotor);
                // The sides after the masses and the springs are the friction, which helps a motor that brakes, and the two efficiencies: a motor that brakes a mass gives more with a good one.
                var sheet = typed.Values!;
                return Enumerable.Range(0, 1 << (numbers.Count + (IsRange(sheet.Forward) || IsRange(sheet.Back) ? 3 : 1))).All(run =>
                {
                    stop.ThrowIfCancellationRequested();
                    double SideAt(int at) => (run >> at & 1) == 0 ? -1 : 1;
                    var motor = typed.Motor(OrderOf(joint), true, -1, -1, SideAt(numbers.Count), 0, SideAt(numbers.Count + 1), SideAt(numbers.Count + 2));
                    return Step([.. numbers.Select((_, at) => SideAt(at))], item => item == drive, motor) is { } step && MotorLoad.Of(step, OutsideTimes.None, orders.End, out _, stop, joint)?[joint] is { Share: <= 1 } load
                        && sheet.Permits(load);
                });
            }
        }

        // The machine of this run, or null when a part has no mass. A joint whose motor is not real does what its order says.
        // Typed  the motor of this joint with a value that its sheet does not have.
        MotionStep? Step(double[] sides, Func<Drive, bool> isReal, JointMotor? typed = null)
        {
            // The runs with the same masses and springs have the same parts, and only their motors change.
            var key = string.Join(' ', masses.Select(number => number is { } at ? sides[at].ToString("R", CultureInfo.InvariantCulture) : "-")
                .Concat(springs.Select((side, at) => $"{machine.Springs.ToList().IndexOf(spring[at])}:{Side(sides, side.Stiffness):R}:{Side(sides, side.Damping):R}")));
            if (!this.machines.TryGetValue(key, out var parts))
            {
                if (machine.Linked(part => masses[IndexOf(part)] is { } number ? sides[number] < 0 ? part.Low : sides[number] > 0 ? part.High : part.Value ?? Middle(part) : part.Value ?? part.High ?? part.Low) is not { } made)
                    return null;
                // The efforts of a machine take memory, and the runs of the next motor mostly have the middle masses.
                if (this.machines.Count == MostMachines)
                    this.machines.Clear();
                this.machines[key] = parts = (made, air is { } push ? [new AirOnJoints(made, [.. machine.Parts.Select(part => part.Air)], [.. machine.Joints.Select((_, joint) => OrderOf(joint))], push)] : [], new());
            }
            var held = machine.Springs.Select(item =>
            {
                var at = spring.IndexOf(item);
                return new JointSpring(item.Joint, Of(item.Stiffness, at < 0 ? 0 : Side(sides, springs[at].Stiffness)), item.FreePlace, Of(item.Damping, at < 0 ? 0 : Side(sides, springs[at].Damping)),
                    Weakest(StateOf(item.Stiffness), StateOf(item.Damping)));
            });
            var motors = drives.OfType<Drive>().Select(item => item == drive && typed is { } motor ? motor : item == drive && isReal(item)
                ? item.Motor(OrderOf(item.Joint), true, Side(sides, own.Stall), Side(sides, own.Free), Side(sides, own.Friction), Side(sides, own.Rotor), Side(sides, own.Forward), Side(sides, own.Back))
                : item.Motor(OrderOf(item.Joint), isReal(item)));
            return new(parts.Linked, [.. held], parts.Air, air is null ? null : StillAir.Heaviest, null, ranges, [.. motors], parts.Efforts);
        }

        // The word of the motion with its time steps. A motor that gives more than each effort of the motion follows its order, so only the middle run of such a motor is
        // calculated, as a check of the program. All these motors are in one run, and each motor that can be late has its own runs: a late joint disturbs the others.
        Verdict Follow(MotionStep step, double share, double[] sides, bool isMiddle)
        {
            var hasRoom = share < 1 - NearTheEnd;
            if (!isMiddle && hasRoom)
                return Verdict.Good;
            // A stepper is never late: it follows, or it loses its place.
            if (!hasRoom && drive.Values!.Curve is not null)
                return EffortInTime.StepperWord(share);
            // One run fails and one does not, or one run is late: the word is "depends" already.
            if (!isMiddle && ((someFail && someFollow) || someLate))
                return Verdict.Depends;
            var gap = GapOf(joint);
            FollowedOrder? found = null;
            if (!hasRoom)
            {
                var word = Verdict.NotVerified;
                foreach (var less in LessExact)
                {
                    (var list, var why) = FollowedOrder.Of(step, OutsideTimes.None, start, orders.End, less * SmallestGap(), stop);
                    stop.ThrowIfCancellationRequested();
                    found = list?[joint];
                    fault ??= why;
                    word = found is null ? Verdict.NotVerified : InAir(found, WordOf(found));
                    // Only "refused" can come before the exact calculation.
                    if (word is Verdict.NotVerified or Verdict.Refused)
                        break;
                }

                followed = isMiddle ? found : followed;
                return word;
            }

            if (withRoom is null)
            {
                var loads = MotorLoad.Of(Step(sides, item => item.Values is not null)!, OutsideTimes.None, orders.End, out _, stop);
                stop.ThrowIfCancellationRequested();
                HashSet<int> real = [.. drives.OfType<Drive>().Where(item => item.Values is not null && loads?[item.Joint]?.Share < 1 - NearTheEnd).Select(item => item.Joint)];
                var (list, why) = FollowedOrder.Of(Step(sides, item => real.Contains(item.Joint))!, OutsideTimes.None, start, orders.End, SmallestGap(), stop);
                withRoom = (real, list, why);
            }

            // The masses of this motor are not always the ones of the run of the others. A motor that was not real there is not checked by it.
            var (joints, reason) = withRoom.Value.Real.Contains(joint) ? (withRoom.Value.Joints, withRoom.Value.Fault)
                : FollowedOrder.Of(step, OutsideTimes.None, start, orders.End, SmallestGap(), stop);
            stop.ThrowIfCancellationRequested();
            fault ??= reason;
            followed = found = joints?[joint];
            if (found is null)
                return Verdict.NotVerified;
            // With no limit, a lag inside the error is no lag. A motor with room has only a rounding.
            var agrees = (found.Word(null, null) == Verdict.Good && found.LargestLag <= FollowedOrder.NoLag) || found.Status <= ValueState.Supposed;
            checks.Add(new($"{name}: the motion with time steps agrees with the calculation of the efforts", agrees));
            return agrees ? InAir(found, Verdict.Good) : Verdict.NotVerified;

            // The air has the largest speed and acceleration of the order. A run that is faster has more air than that, so it proves no "good" (row S3.11).
            // This is a second guard: a motor that is late has no "good" before it, so it changes no word today.
            Verdict InAir(FollowedOrder of, Verdict word) =>
                word == Verdict.Good && air is not null && !of.IsWithin(topSpeed, OrderOf(joint).LargestAcceleration) ? Verdict.Depends : word;

            // A joint that only holds is at the end of its order at each instant.
            Verdict WordOf(FollowedOrder of) => of.Word(gap, topSpeed <= 0 ? gap : motion.AcceptedDelay is { } delay ? delay * topSpeed : null);
        }
    }

    private int IndexOf(MachinePart part) => machine.Parts.ToList().FindIndex(other => ReferenceEquals(other, part));

    private static BodyMass? Middle(MachinePart part) => part is { Low: { } low, High: { } high }
        ? new((low.Mass + high.Mass) / 2, high.Centre, (low.Inertia + high.Inertia) * 0.5) : null;

    private double TopSpeed(int joint) => TopSpeed(OrderOf(joint));

    private static double TopSpeed(JointOrder order) => order.Instants.Select(time => Math.Abs(order.Wanted(time, time)!.Value.Speed)).DefaultIfEmpty(0).Max();

    // In m or rad.
    private double? GapOf(int joint) => GapOf(motion, machine.Joints[joint].Link.Kind);

    private static double? GapOf(MotionRecord motion, JointKind kind) => JointKinds.Of(kind, @fixed: false, pivot: true, slider: false) ? motion.AllowedTurn is { } turn ? MachineDrives.Number(turn, "deg", "deg") * SineCosine.Degree : null : motion.AllowedGap / 1000;

    // How far a joint can be from its order in a motion that is good, in m or rad.
    internal static double MostLate(MotionRecord motion, MotionOrders orders, int joint, JointKind kind)
        => Math.Max(GapOf(motion, kind) ?? 0, orders.Joints.TryGetValue(joint, out var order) ? (motion.AcceptedDelay ?? 0) * TopSpeed(order) : 0);

    private double SmallestGap() => new[] { GapOf(machine.Joints.ToList().FindIndex(joint => JointKinds.Of(joint.Link.Kind, @fixed: false, pivot: true, slider: false)) is var pivot and >= 0 ? pivot : 0), motion.AllowedGap / 1000 }
        .Where(gap => gap > 0).Append(SmallGap).Min()!.Value;

    // The joint can be anywhere in the play. With a play and no gap that the motion permits, nobody knows if it is too much.
    private bool? HasGapForPlay(Drive drive)
    {
        if (drive.Values!.Play is not { } play)
            return false;
        return play == 0 || (GapOf(drive.Joint) is { } gap && play < gap);
    }

    private IEnumerable<ResultLine> Springs(IReadOnlyList<ResultLine> motors)
    {
        foreach (var spring in machine.Springs.Where(spring => IsMoving(spring.Joint)))
        {
            var name = $"spring {spring.Id}";
            if (spring is not { Stiffness: { Low: not null, High: not null } stiffness, Largest: { Low: not null, High: not null } largest })
            {
                yield return new(name, Verdict.NotVerified, Supposed, []);
                continue;
            }

            var order = OrderOf(spring.Joint);
            var travel = order.Instants.Append(0).Max(time => Math.Abs(order.Wanted(time, time)!.Value.Value - spring.FreePlace));
            var speed = TopSpeed(spring.Joint);
            var (low, high) = (stiffness.Low.Value * travel, stiffness.High.Value * travel + (spring.Damping?.High ?? spring.Damping?.Value ?? 0) * speed);
            var isSure = stiffness.State > ValueState.Supposed && largest.State > ValueState.Supposed && (speed == 0 || spring.Damping is { High: not null, State: > ValueState.Supposed });
            var word = stiffness.State <= ValueState.Unconfirmed || largest.State <= ValueState.Unconfirmed ? Verdict.NotVerified
                : low > largest.High ? Verdict.Refused
                : high > largest.Low || !isSure || motors.Any(line => line.Verdict != Verdict.Good) ? Verdict.Depends : Verdict.Good;
            yield return new(name, word, word switch { Verdict.Good => null, Verdict.Refused => TooMuchSpring, Verdict.NotVerified => Supposed, _ => high > largest.Low ? TooMuchSpring : isSure ? OthersNotGood : Supposed },
                [new("highest effort of the spring", high, IsPivot(spring.Joint) ? "N.m" : "N")]);
        }
    }

    internal static string TextOf(MotionFault fault) => fault switch
    {
        MotionFault.NotSettled => $"{DiagnosticCodes.MotionStep}: two sizes of the time step do not give the same numbers",
        MotionFault.TooFast or MotionFault.TooLarge => $"{DiagnosticCodes.MotionOutOfRange}: a speed or a place is above what the calculation can do",
        MotionFault.UnknownValue => Supposed,
        _ => $"{DiagnosticCodes.MotionNotSolved}: the calculation of the motion has no result ({fault})",
    };

    private static bool IsRange(LowHigh? value) => value is { Low: { } low, High: { } high } && high - low > Same * Math.Max(Math.Abs(low), Math.Abs(high));

    private static ValueState StateOf(LowHigh? value) => value?.State ?? ValueState.Unknown;

    private static ValueState Weakest(ValueState one, ValueState two) => one < two ? one : two;

    private static double Side(double[] sides, int? number) => number is { } at ? sides[at] : 0;

    // The value at a side: -1 is its low end, 0 its middle and 1 its high end. Between them, it changes evenly. A value that is absent is 0, and the caller does not say "good".
    internal static double Of(LowHigh? value, double side) => value is null ? 0
        : Math.Abs(side) is > 0 and < 1 ? Of(value, 0) + Math.Abs(side) * (Of(value, Math.Sign(side)) - Of(value, 0))
        : (side < 0 ? value.Low : side > 0 ? value.High : value.Value) ?? value.Value ?? (value.Low + value.High) / 2 ?? value.High ?? value.Low ?? 0;

    // What the motor of a joint can give all the time at this joint, in N.m or N, at each voltage that its sheet permits (ADR-0818). With no effort, Reason says why.
    internal static (LowHigh? Effort, string? Reason) HeldAtJoint(Machine machine, int joint)
    {
        double[] volts = [.. machine.Motors.Where(motor => motor.Joint == joint).SelectMany(motor => motor.Points).Select(point => point.Volts).Distinct()];
        Drive[] drives = volts.Length == 0 ? [new(machine, joint, null)] : [.. volts.Select(volt => new Drive(machine, joint, volt))];
        Drive[] permitted = [.. drives.Where(drive => drive.Fault != OtherVoltage)];
        var bad = permitted.Length == 0 ? drives[0] : permitted.FirstOrDefault(drive => drive.Fault is not null);
        if (bad is not null)
            return (null, bad.Fault);
        if (permitted.Any(drive => drive.Values!.Curve is not null))
            return (null, StepperAtRest);
        if (permitted.Any(drive => drive.Values!.Rated is null))
            return (null, NoRatedEffort);
        LowHigh[] efforts = [.. permitted.Select(drive => drive.Values!.HeldAtJoint)];
        return (new(efforts.Min(effort => effort.Low), null, efforts.Max(effort => effort.High), efforts.Min(effort => effort.State)), null);
    }

    // The motor of one joint with its transmission, or what stands for it.
    private sealed class Drive
    {
        // Rotor  the inertia that stands for the one that the sheet does not have.
        public Drive(Machine machine, int joint, double? volts, double? rotor = null)
        {
            Joint = joint;
            var motors = machine.Motors.Where(motor => motor.Joint == joint).ToList();
            MotorId = motors.Count == 1 ? motors[0].Id : null;
            (Values, Fault) = Read(machine, joint, motors, volts, rotor);
        }

        public int Joint { get; }

        public Guid? MotorId { get; }

        public Sheet? Values { get; }

        public string? Fault { get; }

        // Not real: a motor that gives each effort, so the joint does what the order says.
        public JointMotor Motor(JointOrder order, bool isReal, double stall = 0, double free = 0, double friction = 0, double rotor = 0, double forward = 0, double back = 0)
        {
            if (!isReal || Values is not { } sheet)
                return new(Joint, new(0, 0), SpeedLine.Of(AnyEffort, AnyEffort), order, ValueState.Standard);
            var (side, line) = new Transmission(sheet.Ratio, Of(sheet.Forward, forward), Of(sheet.Back, back))
                .AtJoint(sheet.Line(stall, free), Of(sheet.Rotor, rotor), friction >= 1 ? sheet.MostFriction : sheet.Friction + friction * (friction < 0 ? sheet.Friction : sheet.MostFriction - sheet.Friction));
            return new(Joint, side, line, order, sheet.State) { IsStepper = sheet.Curve is not null };
        }

        private static (Sheet? Values, string? Fault) Read(Machine machine, int joint, List<MachineMotor> motors, double? volts, double? rotor)
        {
            var transmissions = machine.Transmissions.Where(item => item.Driver == joint || item.Driven == joint).ToList();
            if (transmissions.Any(item => item.Driver != item.Driven))
                return (null, MovesAnother);
            if (motors.Count != 1)
                return (null, motors.Count == 0 ? NoMotor : SeveralMotors);
            if (transmissions.Count > 1)
                return (null, SeveralTransmissions);
            var points = motors[0].Points;
            if (points.Count == 0)
                return (null, motors[0].IsStepper ? NoCurve : NoVoltage);
            if (volts is null && points.Count > 1)
                return (null, ChooseVoltage);
            // Two texts such as "24 V" and "24.0 V" are one voltage, and nobody knows which line is the true one.
            if (points.Count(point => point.Volts == volts) > 1)
                return (null, SameVoltage);
            if (points.FirstOrDefault(point => volts is null || point.Volts == volts) is not { } point
                || point.Volts < point.Limits.GetValueOrDefault("voltsLow")?.Value * (1 - Same) || point.Volts > point.Limits.GetValueOrDefault("voltsHigh")?.Value * (1 + Same))
                return (null, OtherVoltage);
            var transmission = transmissions.SingleOrDefault();
            if (transmission is null && JointKinds.Of(machine.Joints[joint].Link.Kind, @fixed: false, pivot: false, slider: true))
                return (null, NoTransmission);
            if (transmission is { Forward: null } or { Back: null })
                return (null, MechanicsWords.NoEfficiency);
            if (rotor is { } inertia)
                point = point with { RotorInertia = point.RotorInertia ?? LowHigh.Exact(inertia) };
            if (point.RotorInertia is null || point.GearRatio is null)
                return (null, NoInertiaValue);
            if (point.HoldFriction is null || point.SlideFriction is null)
                return (null, NoFrictionValue);
            if (point.Curve is not null && point.Limits.ContainsKey("protectionAmps"))
                return (null, StepperProtection);
            return !(Of(point.StallAmps, -1) > Of(point.FreeAmps, 1)) && (point.Limits.ContainsKey("ratedAmps") || point.Limits.ContainsKey("protectionAmps")) ? (null, NoEffortForCurrent)
                : (new Sheet(point, transmission), null);
        }
    }

    // The values of a motor for one joint, at the shaft of the motor.
    private sealed class Sheet
    {
        private readonly IReadOnlyList<(LowHigh Effort, bool PartOfStall, LowHigh Seconds)> limits;
        private readonly ShortEffort? shortEffort;

        public Sheet(MotorPoint point, MachineTransmission? transmission)
        {
            (Ratio, Forward, Back) = (transmission?.Ratio ?? 1, transmission?.Forward ?? LowHigh.Exact(1), transmission?.Back ?? LowHigh.Exact(1));
            Curve = point.Curve;
            // Above its curve, a stepper is refused. Below it, the usual spread can still be missing, so the low side alone gives "good" (ADR-0412 item 3).
            var curve = new LowHigh((1 - Spread) * Of(point.StallTorque, 0), Of(point.StallTorque, 0), Of(point.StallTorque, 0), point.StallTorque.State);
            (Stall, Free) = (Curve is null ? WithSpread(point.StallTorque) : curve, WithSpread(point.FreeSpeed));
            // The inertia of the sheet is before the gears.
            Rotor = Product(Product(point.GearRatio!, point.GearRatio!), point.RotorInertia!);
            MostFriction = Math.Max(Of(point.HoldFriction, 1), Of(point.SlideFriction, 1));
            Friction = Of(point.SlideFriction, 0);
            FrictionState = Weakest(point.HoldFriction!.State, point.SlideFriction!.State);

            // In N.m for each A. The free current gives no effort.
            var all = point.Limits;
            LowHigh Effort(LowHigh current)
            {
                double At(double amperes, double torque, double stall, double free) => (Of(current, amperes) - Of(point.FreeAmps, free)) * Of(point.StallTorque, torque) / (Of(point.StallAmps, stall) - Of(point.FreeAmps, free));
                double[] sides = [-1, 1];
                return AtLeastSpread(At(0, 0, 0, 0), [.. from amperes in sides from torque in sides from stall in sides from free in sides select At(amperes, torque, stall, free)],
                    Weakest(current.State, Weakest(StateOf(point.StallAmps), StateOf(point.FreeAmps))));
            }
            var amperes = all.TryGetValue("ratedAmps", out var rated) ? Effort(rated) : null;
            var torque = point.RatedTorque is { } typed ? new LowHigh(Of(typed, -1), Of(typed, 0), Of(typed, 1), typed.State) : null;
            Rated = torque is null ? amperes : amperes is null ? torque
                : new(Math.Min(torque.Low!.Value, amperes.Low!.Value), null, Math.Min(torque.High!.Value, amperes.High!.Value), Weakest(torque.State, amperes.State));
            // The current of a stepper does not change with its effort. So with no rated torque in its sheet, it can give its curve with no end.
            if (Curve is not null)
                Rated ??= curve;

            // A limit with no time acts at once.
            var atOnce = LowHigh.Exact(0);
            List<(LowHigh, bool, LowHigh)> found = [];
            if (all.TryGetValue("gearLimit", out var gears))
                found.Add((new(Of(gears, -1), Of(gears, 0), Of(gears, 1), gears.State), false, atOnce));
            if (all.TryGetValue("protectionPart", out var part))
                found.Add((part, true, all.GetValueOrDefault("protectionTime") ?? atOnce));
            if (all.TryGetValue("protectionAmps", out var cut))
                found.Add((Effort(cut), false, all.GetValueOrDefault("protectionAmpsTime") ?? atOnce));
            limits = found;
            if (all.TryGetValue("shortTorque", out var most) && all.TryGetValue("shortTime", out var time) && Weakest(most.State, time.State) > ValueState.Supposed)
                shortEffort = new(Of(most, -1), Of(time, -1));

            Play = Slack(transmission is null ? LowHigh.Exact(0) : transmission.Play) + Slack(all.GetValueOrDefault("play")) * Math.Abs(Ratio);
            // The load can hold a stepper back by up to one step, and it does not lose its place.
            if (Curve is not null)
                Play += Slack(all.GetValueOrDefault("step")) * Math.Abs(Ratio);
            State = new[] { Stall, Free, Rotor, Forward, Back }.Min(value => value.State);
            State = Weakest(State, FrictionState);
            LowHigh?[] used = [Rotor, Forward, Back, point.HoldFriction, point.SlideFriction, point.RatedTorque, .. all.Values];
            IsNotSure = State <= ValueState.Supposed || used.OfType<LowHigh>().Any(value => value.Low is null || value.High is null || value.State <= ValueState.Supposed);
        }

        public SpeedLine? Curve { get; }

        // The line of the motor at a side of its two numbers.
        public SpeedLine Line(double stall, double free) => Curve is null ? SpeedLine.Of(Of(Stall, stall), Of(Free, free)) : Curve.Times(Of(Stall, stall) / Of(Stall, 0), 1);

        public double Ratio { get; }
        public LowHigh Forward { get; }
        public LowHigh Back { get; }
        public LowHigh Stall { get; }
        public LowHigh Free { get; }
        public LowHigh Rotor { get; }
        public double Friction { get; }

        // The friction helps a motor that holds a load, and it is against one that lifts it. It changes with the heat and the grease, so its low side is 0.
        public double MostFriction { get; }

        public ValueState FrictionState { get; }
        public LowHigh? Rated { get; }
        public double? Play { get; }
        public ValueState State { get; }
        public bool IsNotSure { get; }

        // The part of the effort with no end that the motion uses, or 0 when the sheet does not give this effort.
        public double PartOfRated(MotorLoad load) => Rated is null ? 0 : load.Highest * Math.Abs(Ratio) / Of(Rated, 0);

        // The effort at the joint that the motor can hold with no end, below each of its limits. The gears take their part from the low side. The friction and the gears
        // help to hold on the high side. Only with a rated effort.
        public LowHigh HeldAtJoint
        {
            get
            {
                double Side(double side) => limits.Select(limit => limit.PartOfStall ? Of(limit.Effort, side) * Of(Stall, side) : Of(limit.Effort, side)).Append(Of(Rated, side)).Min();
                var (share, back) = (Of(Forward, -1), Of(Back, -1));
                var state = Weakest(State, Rated!.State);
                return new(Side(-1) * share / Math.Abs(Ratio), null, back > 1e-6 ? Math.Min(AnyEffort, (Side(1) + MostFriction) / Math.Abs(Ratio) / back) : AnyEffort,
                    IsNotSure ? Weakest(state, ValueState.Supposed) : state);
            }
        }

        // The effort at the joint that the weakest motor gives at a speed of the joint, after its losses.
        public double AtSpeed(double speed) => Math.Max(0, SpeedLine.Of(Of(Stall, -1), Of(Free, -1)).At(speed / Math.Abs(Ratio)).Effort - MostFriction) * Of(Forward, -1) / Math.Abs(Ratio);

        // The word for the efforts in time. A protection cuts after a time that has two sides: a motor that only its low side refuses is not refused.
        public Verdict TimeWord(MotorLoad load, double stall)
            => TimeWord(load, stall, -1) is var first && first == Verdict.Refused && TimeWord(load, stall, 1) != Verdict.Refused ? Verdict.Depends : first;

        // No limit that acts at once can stop the weakest motor or break its gears, and no other limit refuses it.
        public bool Permits(MotorLoad load) => TimeWord(load, -1) != Verdict.Refused
            && Timed(-1, -1).Where(limit => !(limit.Seconds > 0)).All(limit => EffortInTime.Word(load.Efforts, load.Status, limit.Effort, [], true) == Verdict.Good);

        private List<TimedLimit> Timed(double stall, double seconds) => [.. limits.Select(limit => new Transmission(Ratio).AtJoint(new TimedLimit(limit.PartOfStall
            ? AtLeastSpread(Of(limit.Effort, 0) * Of(Stall, stall), [Of(limit.Effort, -1) * Of(Stall, stall), Of(limit.Effort, 1) * Of(Stall, stall)], Weakest(limit.Effort.State, Stall.State))
            : limit.Effort, Of(limit.Seconds, seconds))))];

        // The protection that cuts at a part of the blocked effort has the blocked effort of the run.
        private Verdict TimeWord(MotorLoad load, double stall, double seconds)
        {
            var gear = new Transmission(Ratio);
            var forShort = shortEffort is { } effort ? effort with { Effort = effort.Effort / Math.Abs(Ratio) } : (ShortEffort?)null;
            var timed = Timed(stall, seconds);
            // A limit with no time is for the highest effort, also when it is there for one instant.
            Verdict[] words = [EffortInTime.Word(load.Efforts, load.Status, Rated is null ? null : gear.AtJoint(Rated), [.. timed.Where(limit => limit.Seconds > 0)], false, forShort),
                .. timed.Where(limit => !(limit.Seconds > 0)).Select(limit => EffortInTime.Word(load.Efforts, load.Status, limit.Effort, [], true))];
            return words.Contains(Verdict.NotVerified) ? Verdict.NotVerified : Verdicts.Worst(words);
        }

        private static double? Slack(LowHigh? value) => value is null || value.State <= ValueState.Supposed ? null : value.High ?? value.Value;

        // The sides of the sheet, or the usual spread. The state stays: a supposed value stays supposed.
        private static LowHigh WithSpread(LowHigh value) => IsRange(value) ? value
            : new((1 - Spread) * Of(value, 0), Of(value, 0), (1 + Spread) * Of(value, 0), value.State);

        // An effort that comes from other lines of the sheet: the sides that these lines give, and at least the usual spread.
        private static LowHigh AtLeastSpread(double middle, double[] sides, ValueState state)
            => new(sides.Append((1 - Spread) * middle).Append((1 + Spread) * middle).Min(), middle, sides.Append((1 - Spread) * middle).Append((1 + Spread) * middle).Max(), state);

        // The product keeps an absent side absent.
        private static LowHigh Product(LowHigh one, LowHigh two) => one.Times(two);
    }
}
