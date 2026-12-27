using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Mechanics.Motion;

// The spring and the damper of a joint: their effort is Stiffness x (Rest - value) - Damping x speed. In N.m, rad and s for a pivot, in N, m and s for a
// slider. Joint is the number of the joint in the list. Some springs on one joint add their efforts.
public readonly record struct JointSpring(int Joint, double Stiffness, double Rest, double Damping, ValueState Status);

// One instant of a motion, in s: the value and the speed of each joint, and what the sources of force remember, one source after the other. The next
// step needs nothing else. So a program can save it, put it back and get the same bits. Nobody changes its lists.
public sealed record MotionState(double Time, double[] Values, double[] Speeds, double[] Memory);

// The work of one part of a step, in J: what the weight, the springs of the joints, the outside forces, the dampers, the friction, the motors and the
// shocks on the stops give to the motion. The dampers, the friction and the shocks take energy, so their work is negative. The friction has the
// loss of the transmissions of the motors. Gross is never less than the sum of the parts with no sign, without the shocks: the rounding is in
// proportion to it.
public readonly record struct StepWork(double Weight, double Springs, double Outside, double Dampers, double Friction, double Motors, double Shocks, double Gross);

// One part of a step: the whole step, or what is between two cuts. Forces are those of its middle. Pushes are what the friction and the stop of each
// joint give there, and they are in the effort of Forces. For a joint with a motor, it is what the side of the motor gives to the parts. Motors
// are the efforts of the motors: the current of a motor goes with this number. Shocks are at the end of the part, and End is after them. Kinetic is the
// energy of the motion at its end, in J. Status is the weakest state of the numbers that the joints feel. A fixed joint moves nothing, so its force keeps its own state.
public sealed record StepResult(
    MotionState Start, MotionState End, JointForce[] Forces, double[] Pushes, double[] Motors, JointShock[] Shocks, StepWork Work, double Kinetic, ValueState Status);

// Why a motion has no number. The word is then "not verified" (docs/design/sheets/pieces-reliees.md, section 4).
public enum MotionFault
{
    // The numbers still change at the smallest step.
    NotSettled,

    // A spring, a damper, a turn or the change of an outside force is too fast for the step.
    TooFast,

    // A joint moves almost no mass.
    AlmostNoMass,

    // The friction and the stops: a step has too many cuts, the instant of a cut does not settle, or no state of the joints fits.
    Limits,

    // A screw that holds alone can jam while it goes down: more than one motion fits.
    Jams,

    // The pushes of the ground, of the frictions and of the motors have no common answer, also with a smaller step (the sheet sol-chocs-marche, section 6.2).
    NotSolved,

    // Two or more points hit the ground at one instant, and the order of their shocks decides. Nobody knows this order.
    Shock,

    // A flat round end turns while it slides, or it is near that. Its friction then depends on how the load goes around its rim, and nobody knows this. Or a shock
    // hits it: nobody knows which place of the rim comes first.
    Twist,

    // Nobody knows a mass, a spring, a friction, a stop or an outside force.
    UnknownValue,

    // A number is too large, or it is not a number.
    TooLarge,

    // The efforts of the step do not agree with a second calculation.
    Efforts,

    // The work does not agree with the change of the energy.
    Energy,

    // Two round faces, or a round face and a border, come near each other. The method does not know this pair.
    UnknownShape,

    // The faces at a contact turn by less than 15 degrees from one to the next: the part can be round, and only a person knows it.
    LooksRound,

    // The caller stopped the calculation.
    Stopped,
}

// From the efforts to the motion, one step at a time (docs/design/sheets/pieces-reliees.md, sections 3.6 and 3.7). The rule takes each effort at the
// middle of the step. So its error becomes 4 times smaller with half of the step, and a spring keeps its energy.
//
// A motor gives in each step what closes the gap to its order, as far as it can. The loss of its transmission depends on the sense of the load, so its row is
// not symmetric (GearedPushes). A shock on a stop does not count this loss.
//
// The effort of a friction or of a stop jumps (section 3.8). So the step is cut at each instant when a joint with one of them turns back, comes to a stop,
// or starts from rest: between two cuts, each joint keeps one state. A step that does not see such an instant gives a false number that settles.
public sealed class MotionStep
{
    // A step is at most 1/16 of the period of the fastest spring (section 3.12): w h is at most 2 pi / 16. In the matrix of the step, this spring has the
    // part x / (1 + x), with x = (w h)^2 / 4. A damper has x = h c / (2 m). Above 1, the rule turns its speed around at each step. A damper on the same
    // joint makes the part of the spring smaller, so the step is then at most 1/11 of the period.
    private const double LargestSpringPart = 0.0371;
    private const double LargestDamperPart = 0.5;

    // A part turns at most 1/16 of a turn in a step. A part that makes whole turns in each step feels its weight always on the same side, also with half of
    // the step, and its false speed would settle.
    private const double LargestTurn = Math.PI / 8;

    // The two calculations of the efforts agree to this part of the largest one (section 3.12, check 3).
    private const double EffortError = 1e-9;

    // The cuts of one step, the trials to find the instant of one cut, and the largest speed that is left there, as a part of the largest speed. The speeds
    // are compared with the root of the mass that each joint feels.
    private const int MostCuts = 8;
    private const int MostTrials = 6;
    private const double CutError = 1e-13;

    // A joint at rest holds an effort that is above its friction by no more than this part of the largest effort: the rounding does not start a motion.
    private const double HoldError = 1e-11;

    // The efforts just after a cut and just before the next one are read at this part of the time between them. An order can jump at the end of a step, and
    // the step must not feel what comes after it.
    private const double Inside = 1e-6;

    // The rate of an effort comes from this part of the time between two cuts.
    private const double Near = 1e-3;

    // In rad or in m. Our own sine refuses an angle a little above it.
    private const double LargestValue = 1e6;

    // One vacuum for each step, so two steps with no medium have the same one (KeptEfforts).
    private static readonly IMedium Nothing = new Vacuum();

    private readonly LinkedParts linked;
    private readonly JointSpring[] springs;
    private readonly IForceSource[] sources;
    private readonly IMedium medium;
    private readonly JointLimits limits;
    private readonly JointMotor?[] motorAt;
    private readonly bool hasMotors;
    private readonly ValueState ownState;
    private readonly KeptEfforts? kept;

    // Kept gives the efforts of the parts that a step with the same parts, springs, forces and orders already read.
    // With no medium, the machine is in the vacuum. A joint has at most one friction and one range. The friction of a joint with a motor is in its motor.
    public MotionStep(
        LinkedParts linked, IReadOnlyList<JointSpring> springs, IReadOnlyList<IForceSource> sources, IMedium? medium = null,
        IReadOnlyList<JointFriction>? frictions = null, IReadOnlyList<JointRange>? ranges = null, IReadOnlyList<JointMotor>? motors = null, KeptEfforts? kept = null)
    {
        (this.linked, this.springs, this.sources, this.medium) = (linked, [.. springs], [.. sources], medium ?? Nothing);
        if (springs.Any(spring => spring.Joint < 0 || spring.Joint >= linked.Moves.Count || !linked.Moves[spring.Joint]))
            throw new ArgumentException("A spring is on a joint that is not in the list, or on a fixed joint.", nameof(springs));
        if (!springs.All(spring => spring.Stiffness >= 0 && spring.Damping >= 0 && double.IsFinite(spring.Stiffness + spring.Damping + spring.Rest)))
            throw new ArgumentException("The stiffness and the damping of a spring are 0 or more, and its rest is a number.", nameof(springs));
        motors ??= [];
        if (!motors.All(motor => motor.Side.IsPossible && (motor.Line.IsComplete || motor.IsStepper)))
            throw new ArgumentException("A motor has an inertia and a friction of 0 or more, efficiencies of at most 1, and a line that comes to the effort 0 or the curve of a stepper.", nameof(motors));
        // The step looks for the instants when a joint with a motor turns back, as for a joint with a friction.
        limits = new(linked.Moves, [.. frictions ?? [], .. motors.Select(motor => new JointFriction(motor.Joint, motor.Side.Friction, motor.Side.Friction, motor.Status))], ranges ?? []);
        (motorAt, hasMotors) = ([.. linked.Moves.Select((_, joint) => motors.FirstOrDefault(motor => motor.Joint == joint))], motors.Count > 0);
        ownState = springs.Select(spring => spring.Status).Append(limits.Status).Min();
        this.kept = kept?.IsOf(linked, this.springs, this.sources, this.medium, [.. motorAt.Select(motor => motor?.Order)]) == true ? kept : null;
    }

    // The energy of the motion at an instant, in J.
    public double Kinetic(MotionState state) => linked.Energy(linked.Bodies(Motions(state.Values, state.Speeds, 0))).Kinetic
        + motorAt.Select((motor, joint) => motor is null ? 0 : motor.Side.RotorInertia * state.Speeds[joint] * state.Speeds[joint] / 2).Sum();

    // The mass that the joints feel, with the rotors of the motors.
    private double[,] WithRotors(double[,] matrix)
    {
        if (!hasMotors)
            return matrix;
        var all = (double[,])matrix.Clone();
        for (var joint = 0; joint < motorAt.Length; joint++)
            all[joint, joint] += motorAt[joint]?.Side.RotorInertia ?? 0;
        return all;
    }

    // What the driver of a motor wants in one step: its speed goes in a straight line from From to To. It is the same line for each part of the step: a
    // driver that aims again after each cut would never let the instant of the cut settle.
    private readonly record struct Aim(double Time, double Duration, double From, double? To)
    {
        public double? At(double time) => To is not { } to || time - Time >= Duration * (1 - 1e-12) ? To : From + (to - From) * ((time - Time) / Duration);
    }

    // The next instant, or null with the reason. The step comes in some parts when it has cuts.
    public IReadOnlyList<StepResult>? Next(MotionState start, double step, out MotionFault? fault)
    {
        var count = linked.Moves.Count;
        if (start.Values.Length != count || start.Speeds.Length != count || start.Memory.Length != sources.Sum(source => source.StateSize))
            throw new ArgumentException("The state does not have one value and one speed for each joint, and the memory of each source.", nameof(start));
        if (!(step > 0))
            throw new ArgumentException("A step takes more than 0 s.", nameof(step));
        if (!limits.Permits(start.Values, start.Speeds))
            throw new ArgumentException("A joint starts outside its stops, or it goes into a stop.", nameof(start));

        Aim[] aims = [.. motorAt.Select((motor, joint) => new Aim(start.Time, step, start.Speeds[joint], motor?.Order.Aim(start.Time, step, start.Values[joint], start.Speeds[joint])))];
        var parts = new List<StepResult>();
        var (state, left, started) = (start, step, (int?)null);
        for (var cuts = 0; cuts <= MostCuts; cuts++)
        {
            if (Grip(state, left, started, aims, out fault) is not { } grip || Until(state, left, step, grip, out var broken, out fault) is not { } part)
                return null;
            started = broken is { Kind: RuleKind.Holds } ? broken.Joint : null;
            if (Closed(part, broken, part.Size < left ? state.Time + part.Size : start.Time + step, out fault) is not { } result)
                return null;
            parts.Add(result);
            if (part.Size.Equals(left))
                return parts;
            (state, left) = (result.End, left - part.Size);
        }
        return Without(MotionFault.Limits, out fault);
    }

    // The state of each joint until the next cut. Held: it stays. Direction: the sign of its motion, or 0 for a joint with no friction and no stop. Pushes:
    // the effort of its friction. For a held joint, it is what holds it now, with its rounding in Slack. Aims: what the drivers of the motors want.
    private sealed record JointGrip(bool[] Held, double[] Direction, double[] Pushes, double[] Accelerations, double[] Slack, Aim[] Aims);

    // A part before its shocks. Size is its duration. Largest is the largest speed and the largest effort times the time of the whole step, with the root
    // of the mass that each joint feels: it gives one unit to an angle and to a length.
    private sealed record Part(MotionState Start, MotionState End, double Size, double Whole, JointForce[] Forces, double[] Pushes, double[] Motors, StepWork Work, double[] Roots, double Largest);

    // What a joint keeps between two cuts: its direction, its place between its stops, and its rest.
    private enum RuleKind
    {
        Direction,
        Stops,
        Holds,
    }

    private sealed record Rule(int Joint, RuleKind Kind);

    // A joint that moves keeps the sign of its speed. For a joint at rest, the efforts just after this instant say if it starts. When the step was cut
    // because a joint starts, its effort is on the limit, so its rounding is smaller.
    private JointGrip? Grip(MotionState state, double left, int? started, Aim[] aims, out MotionFault? fault)
    {
        fault = null;
        var count = state.Values.Length;
        double[] direction = [.. state.Speeds.Select(Sign)];
        var ranges = Enumerable.Repeat(PushRange.Of(0), count).ToArray();
        foreach (var joint in limits.Joints)
            ranges[joint] = limits.Pushes(joint, state.Values[joint], state.Speeds[joint]);
        if (limits.Joints.All(joint => state.Speeds[joint] != 0))
            return new([.. linked.Moves.Select(moves => !moves)], direction, [.. ranges.Select(range => range.Low)], new double[count], new double[count], aims);

        for (var joint = 0; joint < count; joint++)
            if (!linked.Moves[joint])
                ranges[joint] = PushRange.Held;

        // A joint that starts has an effort that rises by almost nothing in so short a time. So the machine then moves too, with the accelerations that the
        // first pass found: with the time of the orders only, an order that falls would hold a joint that the other parts pull more and more.
        var accelerations = new double[count];
        for (var pass = 1; ; pass++)
        {
            if (At(state, accelerations, Inside * left, out var matrix, out var efforts, out var slack, out var weakest) is false)
                return Without<JointGrip>(MotionFault.TooLarge, out fault);
            double[] permitted = [.. slack.Select((number, joint) => joint == started ? number / 2 : number)];
            if (hasMotors)
            {
                GearedRow RowOf(int joint) => !linked.Moves[joint] ? GearedRow.Known(0)
                    : motorAt[joint] is { } motor
                        ? direction[joint] == 0 ? motor.Rest(aims[joint].At(state.Time + left), ranges[joint]) : motor.Moving(direction[joint], state.Speeds[joint], state.Speeds[joint], aims[joint].At(state.Time + left))
                        : ranges[joint].Low.Equals(ranges[joint].High) ? GearedRow.Passive(PushPiece.Free(ranges[joint].Low, 0, 0)) : GearedRow.Rest(new(0, 0), ranges[joint]);
                GearedRow[] rows = [.. Enumerable.Range(0, count).Select(RowOf)];
                if (GearedPushes.Of(matrix, [.. efforts.Select(effort => left * effort)], left, rows, permitted, linked.Moves.Count(moves => moves), out fault) is not { } geared)
                    return Without<JointGrip>(weakest == ValueState.Unknown ? MotionFault.UnknownValue : fault!.Value, out fault);
                accelerations = [.. geared.Moves.Select(move => move / left)];
                if (pass == 1 && started is not null)
                    continue;
                bool[] rests = [.. geared.Pieces.Select((piece, joint) => !linked.Moves[joint] || state.Speeds[joint] == 0 && piece is { At: 0, Direction: 0 })];
                return new(rests, [.. direction.Select((sign, joint) => sign == 0 ? geared.Pieces[joint].Direction : sign)], geared.Pushes, accelerations, slack, aims);
            }
            if (BoundedPushes.Of(matrix, efforts, ranges, permitted, out fault) is not { } answer)
                return Without<JointGrip>(weakest == ValueState.Unknown ? MotionFault.UnknownValue : fault!.Value, out fault);
            accelerations = answer.Moves;
            if (pass == 1 && started is not null)
                continue;
            foreach (var joint in limits.Joints.Where(joint => state.Speeds[joint] == 0))
                direction[joint] = Sign(answer.Moves[joint]);
            return new(answer.Held, direction, answer.Pushes, answer.Moves, slack, aims);
        }
    }

    // It has no exception for a number that is not a number: the step gives its reason.
    private static double Sign(double number) => number > 0 ? 1 : number < 0 ? -1 : 0;

    // The matrix and the efforts a very short time after an instant or before it, without the frictions and the stops. The places and the speeds move together:
    // an effort that depends on the two would give a false rate. The slack is the rounding of each effort.
    private bool At(MotionState state, double[] accelerations, double later, out double[,] matrix, out double[] efforts, out double[] slack, out ValueState weakest)
    {
        var motions = Motions(state.Values, [.. state.Speeds.Zip(accelerations, (speed, acceleration) => speed + later * acceleration)], later);
        var bodies = linked.Bodies(motions);
        var outside = new List<ForceRecord>();
        Evaluate(state.Time + later, bodies, state.Memory, outside);
        var acting = Acting(motions, bodies, outside, 0);
        matrix = acting.Matrix;
        var mass = WithRotors(matrix);
        double[] roots = [.. Enumerable.Range(0, motions.Length).Select(joint => Math.Sqrt(mass[joint, joint]))];
        var largest = roots.Zip(acting.Sizes, (root, size) => root > 0 ? size / root : 0).Append(linked.WeightSize).Max();
        efforts = [.. Enumerable.Range(0, motions.Length).Select(joint => acting.Springs[joint] + acting.Dampers[joint] - acting.Needed[joint].Effort)];
        slack = [.. roots.Select(root => HoldError * root * largest)];
        weakest = Weakest(acting.Needed);
        return efforts.All(double.IsFinite) || weakest == ValueState.Unknown;
    }

    // The part from a state to the first instant at which a joint breaks its rule, or to the end of the step.
    private Part? Until(MotionState state, double left, double whole, JointGrip grip, out Rule? cut, out MotionFault? fault)
    {
        cut = null;
        var part = PartOf(state, left, whole, grip, out fault);
        for (var cuts = 0; part is not null; cuts++)
        {
            Part? dip = null;
            if (Broken(part, grip) is not { } rule)
            {
                dip = Dip(part, grip, out fault);
                if (fault is not null)
                    return null;
                if (dip is null)
                    return part;
                part = dip;
                rule = Broken(part, grip)!;
            }
            if (cuts == MostCuts)
                return Without<Part>(MotionFault.Limits, out fault);
            cut = rule;

            // The secant method, between a size that keeps the rule and one that breaks it. A place has a curve: near the turn of a joint, a straight line
            // does not find the instant of its stop. The end of a dip is its lowest place, so the first trial takes a parabola that turns there.
            var (low, high, last, lastRoom, lastSpeed) = (0.0, part.Size, 0.0, RoomAtStart(state, rule, grip), Math.Abs(state.Speeds[rule.Joint]));
            var (size, room) = (part.Size, Room(part, rule, grip, null, out _));
            for (var trial = 0; ; trial++)
            {
                if (trial == MostTrials)
                    return Without<Part>(MotionFault.Limits, out fault);
                var speed = Math.Abs(part.End.Speeds[rule.Joint]);
                var next = rule.Kind == RuleKind.Stops
                    ? size + Back(room, speed, (speed - lastSpeed) / (size - last), trial == 0 ? 1 : (lastRoom - room) / ((size - last) * (speed + lastSpeed) / 2))
                    : dip is not null && trial == 0 ? size * (1 - Math.Sqrt(room / (room - lastRoom)))
                    : size - room * ((size - last) / (room - lastRoom));
                if (!(next > low && next < high))
                    next = (low + high) / 2;
                part = PartOf(state, next, whole, grip, out fault);
                if (part is null)
                    return null;
                (last, lastRoom, lastSpeed, size) = (size, room, speed, next);
                room = Room(part, rule, grip, null, out var error);
                if (Math.Abs(room) <= error)
                    break;
                (low, high) = room > 0 ? (size, high) : (low, size);
            }
        }
        return null;
    }

    // The time from a place to the stop: room = factor x (speed x time + rate x time^2 / 2). The factor corrects the two for the curve that they do not know.
    private static double Back(double room, double speed, double rate, double factor)
    {
        room /= factor;
        return 2 * room / (speed + Math.Sqrt(Math.Max(0, speed * speed + 2 * rate * room)));
    }

    private Rule? Broken(Part part, JointGrip grip)
    {
        var look = limits.Joints.Any(joint => grip.Held[joint]) ? LookAtEnd(part, grip) : null;
        foreach (var kind in Enum.GetValues<RuleKind>())
            foreach (var joint in limits.Joints)
                if (grip.Held[joint] == (kind == RuleKind.Holds) && !(kind == RuleKind.Holds && motorAt[joint] is not null) && !(Room(part, new(joint, kind), grip, look, out var error) >= -error))
                    return new(joint, kind);
        return null;
    }

    // The accelerations at one instant with the state of each joint, and what holds each held joint. The one of a joint with a motor is known: it is the one that the
    // caller gives.
    private sealed record Look(double[] Accelerations, double[] Pushes, double[] Slack);

    private Look LookAt(MotionState state, double[] accelerations, double later, JointGrip grip)
    {
        At(state, accelerations, later, out var matrix, out var efforts, out var slack, out _);
        double Driven(int row) => hasMotors ? motorAt.Select((motor, column) => motor is null ? 0 : matrix[row, column] * accelerations[column]).Sum() : 0;
        double[] free = [.. efforts.Select((effort, row) => motorAt[row] is not null ? accelerations[row] : grip.Held[row] ? 0 : effort + grip.Pushes[row] - Driven(row))];
        double[] none = [.. efforts.Select(_ => double.NaN)];
        bool[] known = hasMotors ? [.. grip.Held.Select((held, joint) => held || motorAt[joint] is not null)] : grip.Held;
        if (SymmetricSolver.Of(BoundedPushes.Without(matrix, known))?.Solve(free) is not { } moves)
            return new(none, none, slack);
        return new(moves, [.. efforts.Select((effort, joint) => moves.Select((move, column) => matrix[joint, column] * move).Sum() - effort)], slack);
    }

    private Look LookAtEnd(Part part, JointGrip grip) => LookAt(part.End, Mean(part), -Inside * part.Size, grip);

    private static double[] Mean(Part part) => [.. part.End.Speeds.Zip(part.Start.Speeds, (after, before) => (after - before) / part.Size)];

    // One number for each joint near one end of a part, and its rate: for a held joint, the effort that holds it, and for a joint that moves, its speed in its
    // direction. Side is the time to the other end: it is negative at the end of a part.
    private (double[] Numbers, double[] Rates) RatesOf(Part part, MotionState state, double side, JointGrip grip)
    {
        var first = LookAt(state, [.. Mean(part).Select((mean, joint) => motorAt[joint] is null ? 0 : mean)], Inside * side, grip);
        var second = first;
        if (limits.Joints.Any(joint => grip.Held[joint]))
        {
            first = LookAt(state, first.Accelerations, Inside * side, grip);
            second = LookAt(state, first.Accelerations, Near * side, grip);
        }
        return ([.. first.Pushes.Select((push, joint) => grip.Held[joint] ? push : grip.Direction[joint] * state.Speeds[joint])],
            [.. first.Pushes.Select((push, joint) => grip.Held[joint] ? (second.Pushes[joint] - push) / ((Near - Inside) * side) : grip.Direction[joint] * first.Accelerations[joint])]);
    }

    // The two ends of a part keep each rule, and a joint can break one between them: its effort goes above the hold and comes back, or its speed goes through 0
    // two times. Its room to a limit then falls at the start and rises at the end. A held joint has two limits, and
    // each one has its room: an effort can change its sign in the part. The two tangents give the smallest room that a curve with one bend can have. While it
    // is less than nothing, the search goes nearer to the lowest place. The answer is a part that ends where a rule is broken, or null.
    private Part? Dip(Part part, JointGrip grip, out MotionFault? fault)
    {
        fault = null;
        if (limits.Joints.Count == 0)
            return null;
        var end = RatesOf(part, part.End, -part.Size, grip);
        var rises = new List<(int Joint, double Side, double Limit)>();
        foreach (var joint in limits.Joints.Where(joint => !grip.Held[joint] || motorAt[joint] is null))
        {
            var range = limits.Pushes(joint, part.Start.Values[joint], 0);
            if (grip.Held[joint])
                rises.AddRange([(joint, 1, range.Low - grip.Slack[joint]), (joint, -1, range.High + grip.Slack[joint])]);
            else if (part.Start.Speeds[joint] != 0)
                rises.Add((joint, 1, 0));
        }
        rises.RemoveAll(rise => !double.IsFinite(rise.Limit) || !(rise.Side * end.Rates[rise.Joint] > 0));
        if (rises.Count == 0)
            return null;
        var start = RatesOf(part, part.Start, part.Size, grip);
        foreach (var (joint, side, limit) in rises)
        {
            (double Room, double Rate) Of((double[] Numbers, double[] Rates) at) => (side * (at.Numbers[joint] - limit), side * at.Rates[joint]);
            var (low, (room, rate)) = (0.0, Of(start));
            var (high, (lastRoom, lastRate)) = (part.Size, Of(end));
            for (var trial = 0; trial < MostTrials && rate < 0 && lastRate > 0; trial++)
            {
                var meeting = (lastRoom - room - lastRate * (high - low)) / (rate - lastRate);
                if (!(room + rate * meeting < 0))
                    break;
                var middle = low + (high - low) * (rate / (rate - lastRate));
                var nearer = PartOf(part.Start, middle, part.Whole, grip, out fault);
                if (nearer is null || Broken(nearer, grip) is not null)
                    return nearer;
                var (nextRoom, nextRate) = Of(RatesOf(nearer, nearer.End, -middle, grip));
                if (nextRate < 0)
                    (low, room, rate) = (middle, nextRoom, nextRate);
                else
                    (high, lastRoom, lastRate) = (middle, nextRoom, nextRate);
            }
        }
        return null;
    }

    // How far a joint is from breaking its rule at the end of a part. Error is what the end of a cut can leave. A joint that starts from rest has the
    // speed 0 at the two ends of a turn, so its mean acceleration says when it turns.
    private double Room(Part part, Rule rule, JointGrip grip, Look? look, out double error)
    {
        var joint = rule.Joint;
        var speed = CutError * part.Largest / part.Roots[joint];
        switch (rule.Kind)
        {
            case RuleKind.Direction:
                var time = part.Start.Speeds[joint] == 0 ? part.Size : 1;
                error = speed / time;
                return grip.Direction[joint] * part.End.Speeds[joint] / time;
            case RuleKind.Stops:
                error = PlaceError(part, joint);
                return limits.Room(joint, part.End.Values[joint]);
            default:
                look ??= LookAtEnd(part, grip);
                error = CutError / HoldError * look.Slack[joint];
                return RoomToHold(part.End.Values[joint], joint, look.Pushes[joint], look.Slack[joint]);
        }
    }

    private double RoomAtStart(MotionState state, Rule rule, JointGrip grip) => rule.Kind switch
    {
        RuleKind.Direction => Math.Abs(state.Speeds[rule.Joint] == 0 ? grip.Accelerations[rule.Joint] : state.Speeds[rule.Joint]),
        RuleKind.Stops => limits.Room(rule.Joint, state.Values[rule.Joint]),
        _ => RoomToHold(state.Values[rule.Joint], rule.Joint, grip.Pushes[rule.Joint], grip.Slack[rule.Joint]),
    };

    private double RoomToHold(double value, int joint, double push, double slack)
    {
        var range = limits.Pushes(joint, value, 0);
        return Math.Min(push - range.Low, range.High - push) + slack;
    }

    private static double PlaceError(Part part, int joint) =>
        CutError * part.Largest / part.Roots[joint] * part.Whole + 4e-16 * (Math.Abs(part.Start.Values[joint]) + Math.Abs(part.End.Values[joint]));

    // The end of a part. A joint that turns has the speed 0 exactly, a joint that comes to its stop is on it exactly, and the shocks change the speeds.
    private StepResult? Closed(Part part, Rule? cut, double time, out MotionFault? fault)
    {
        fault = null;
        var (_, places, speeds, _) = part.End;
        bool IsNothing(int joint, double speed) => Math.Abs(speed) * part.Roots[joint] <= CutError * part.Largest;
        foreach (var joint in limits.Joints)
        {
            if ((part.Start.Speeds[joint] != 0 || cut == new Rule(joint, RuleKind.Direction)) && IsNothing(joint, speeds[joint]))
                speeds[joint] = 0;
            if (Math.Abs(limits.Room(joint, places[joint])) <= PlaceError(part, joint))
                places[joint] = limits.Stop(joint, places[joint]);
        }

        JointShock[] shocks = [];
        var end = part.End with { Time = time };
        if (!limits.Permits(places, speeds))
        {
            // M u = M v + p: the speeds change with no motion, and a stop only pushes.
            var matrix = WithRotors(linked.MassMatrix(linked.Bodies(Motions(places, speeds, 0))));
            double[] momentum = [.. speeds.Select((_, row) => speeds.Select((speed, column) => matrix[row, column] * speed).Sum())];
            var ranges = linked.Moves.Select(moves => moves ? PushRange.Of(0) : PushRange.Held).ToArray();
            foreach (var joint in limits.Joints)
                ranges[joint] = limits.Shock(joint, places[joint]);
            double[] slack = [.. part.Roots.Select(root => HoldError * root * part.Largest)];
            if (BoundedPushes.Of(matrix, momentum, ranges, slack, out fault) is not { } answer)
                return null;
            var after = answer.Moves;
            foreach (var joint in limits.Joints.Where(joint => IsNothing(joint, after[joint])))
                after[joint] = 0;
            shocks = [.. limits.Joints.Where(joint => Math.Abs(answer.Pushes[joint]) > slack[joint])
                .Select(joint => new JointShock(joint, time, speeds[joint], answer.Pushes[joint], -answer.Pushes[joint] * (speeds[joint] + after[joint]) / 2))];
            end = end with { Speeds = after };
        }
        return new(part.Start, end, part.Forces, part.Pushes, part.Motors, shocks, part.Work with { Shocks = -shocks.Sum(shock => shock.Lost) }, Kinetic(end), Weakest(part.Forces));
    }

    // A part with one state of each joint, or null with the reason.
    private Part? PartOf(MotionState start, double step, double whole, JointGrip grip, out MotionFault? fault)
    {
        var (time, values, speeds, memory) = start;
        var count = values.Length;

        // The first pass takes the middle of the step from the speeds at its start, and the second one from the end that the first one found.
        fault = null;
        var end = speeds;
        for (var pass = 1; ; pass++)
        {
            var guess = end;
            double[] middle = [.. speeds.Zip(guess, (first, last) => (first + last) / 2)];
            var motions = Motions(values, middle, step / 2);
            if (!motions.All(motion => Math.Abs(motion.Value) < LargestValue))
                return Without<Part>(MotionFault.TooLarge, out fault);
            var bodies = linked.Bodies(motions);
            var outside = Outside(start, step, middle, bodies);
            var (needed, springEfforts, damperEfforts, outsideEfforts, sizes, matrix, springPart, damperPart) = Acting(motions, bodies, outside, step);

            // A u = r of section 3.7, for the change of the speeds: a small acceleration then keeps its digits. A held joint and a fixed one have the speed 0.
            var right = new double[count];
            for (var row = 0; row < count; row++)
            {
                right[row] = -step * (needed[row].Effort - springEfforts[row] - damperEfforts[row]);
                for (var column = 0; column < count; column++)
                {
                    var resistance = damperPart[row, column] + springPart[row, column];
                    right[row] += resistance * (guess[column] - speeds[column]);
                    matrix[row, column] += resistance;
                }
            }
            if (!right.All(double.IsFinite))
                return Without<Part>(outside.Any(record => record.Status == ValueState.Unknown) ? MotionFault.UnknownValue : MotionFault.TooLarge, out fault);
            var mass = WithRotors(matrix);
            if (SymmetricSolver.Of(BoundedPushes.Without(mass, grip.Held)) is not { } solver)
                return Without<Part>(Weakest(needed) == ValueState.Unknown ? MotionFault.UnknownValue : MotionFault.AlmostNoMass, out fault);
            GearedPushes? geared = null;
            if (hasMotors)
            {
                double[] weights = [.. Enumerable.Range(0, count).Select(joint => linked.Moves[joint] ? Math.Sqrt(mass[joint, joint]) : 1)];
                var largest = weights.Select((root, joint) => sizes[joint] / root + root * Math.Abs(speeds[joint]) / step).Append(linked.WeightSize).Max();
                GearedRow RowOf(int joint) => grip.Held[joint] ? GearedRow.Known(-speeds[joint])
                    : motorAt[joint] is { } motor ? motor.Moving(grip.Direction[joint], speeds[joint], guess[joint], grip.Aims[joint].At(time + step))
                    : GearedRow.Passive(PushPiece.Free(grip.Pushes[joint], 0, 0));
                geared = GearedPushes.Of(matrix, right, step, [.. Enumerable.Range(0, count).Select(RowOf)], [.. weights.Select(root => HoldError * root * largest)], linked.Moves.Count(moves => moves), out fault);
                if (geared is null)
                    return null;
            }
            var change = geared?.Moves ?? solver.Solve([.. right.Select((number, row) => grip.Held[row] ? -speeds[row] : number + step * grip.Pushes[row])]);
            end = [.. speeds.Zip(change, (speed, more) => speed + more)];
            if (pass == 1)
                continue;

            // The line of a motor falls with its speed, as the effort of a damper.
            for (var joint = 0; joint < count; joint++)
                damperPart[joint, joint] += step * (geared?.Pieces[joint].Slope ?? 0);
            if (Trace(solver, springPart) > LargestSpringPart || Trace(solver, damperPart) > LargestDamperPart)
                return Without<Part>(MotionFault.TooFast, out fault);
            if (bodies.Any(body => body.TurnRate.Length() * step > LargestTurn))
                return Without<Part>(MotionFault.TooFast, out fault);
            double[] places = [.. values.Select((value, joint) => value + step * ((speeds[joint] + end[joint]) / 2))];
            if (!places.Concat(end).All(number => Math.Abs(number) < LargestValue))
                return Without<Part>(MotionFault.TooLarge, out fault);

            // What holds a joint at rest, and what the side of a motor gives to the parts.
            double[] pushes = [.. grip.Pushes];
            for (var row = 0; row < count; row++)
            {
                if (!grip.Held[row] && motorAt[row] is null)
                    continue;
                var push = -right[row];
                for (var column = 0; column < count; column++)
                    push += matrix[row, column] * change[column];
                pushes[row] = push / step;
            }

            // The efforts again, from the motion that came out. The roots of the diagonal give one unit to an angle and to a length. A part of a step is
            // compared with the numbers of the whole step.
            var forces = linked.Forces([.. motions.Select((motion, joint) => motion with { Acceleration = change[joint] / step })], outside);
            double[] roots = [.. Enumerable.Range(0, count).Select(joint => linked.Moves[joint] ? Math.Sqrt(mass[joint, joint]) : 1)];
            var size = linked.WeightSize * whole;
            for (var joint = 0; joint < count; joint++)
                size = Math.Max(size, roots[joint] * Math.Max(Math.Abs(speeds[joint]), Math.Abs(end[joint])) + whole * sizes[joint] / roots[joint]);
            for (var row = 0; row < count; row++)
            {
                var rest = step * (forces[row].Effort - springEfforts[row] - damperEfforts[row] - pushes[row]);
                for (var column = 0; column < count; column++)
                    rest += (damperPart[row, column] + springPart[row, column]) * (end[column] - guess[column]);
                rest -= step * (geared?.Pieces[row].Slope ?? 0) * (end[row] - guess[row]);
                if (!(Math.Abs(rest) <= EffortError * roots[row] * size))
                    return Without<Part>(MotionFault.Efforts, out fault);
            }

            if (Weakest(forces) == ValueState.Unknown)
                return Without<Part>(MotionFault.UnknownValue, out fault);

            double Work(double[] efforts) => step * efforts.Zip(middle, (effort, speed) => effort * speed).Sum();
            var (kinetic, weightPower) = linked.Energy(bodies);
            double[] drives = [.. motorAt.Select((motor, joint) => motor is null ? 0
                : grip.Held[joint] ? motor.Standing(pushes[joint], grip.Aims[joint].At(time + step))
                : grip.Aims[joint].To is null ? 0 : geared!.Efforts[joint] + grip.Direction[joint] * motor.Side.Friction)];
            // What a joint loses. A motor side loses its friction, and the part of the load that its transmission does not pass on. This does not come from what the
            // motor gives, so check 2 also sees a wrong effort of a motor.
            double Lost(int joint) => motorAt[joint] is not { } motor || grip.Held[joint] ? pushes[joint] - drives[joint]
                : (1 - motor.Side.PartOfLoad(pushes[joint] * grip.Direction[joint] > 0)) * pushes[joint] - grip.Direction[joint] * motor.Side.Friction;
            var motorWork = Work(drives);
            var friction = Work([.. Enumerable.Range(0, count).Select(Lost)]);
            var work = new StepWork(step * weightPower, Work(springEfforts), Work(outsideEfforts), Work(damperEfforts), friction, motorWork, 0,
                step * linked.WeightSize * Math.Sqrt(2 * kinetic) + step * sizes.Zip(middle, (effort, speed) => effort * Math.Abs(speed)).Sum() + Math.Abs(friction));
            return new(start, new(time + step, places, end, Remembered(memory, time + step / 2, step, bodies)), step, whole, forces, pushes, drives, work, roots, size);
        }
    }

    // The effort that each motor must give at one instant to follow its order, with no motion calculated: the load of the wanted motion. Inside is a time in the
    // part of the order that the caller reads. Weakest is the weakest state of the numbers. Null with the reason: a joint moves with no order for its place, or a
    // force has a memory.
    internal (double Effort, JointMotion Motion)[]? Needed(double time, double inside, out ValueState weakest, out MotionFault? fault)
    {
        weakest = ValueState.Unknown;
        fault = MotionFault.UnknownValue;
        if ((kept?.At(time, inside) ?? Load(time, inside)) is not { } load)
            return null;
        kept?.Keep(time, inside, load);
        weakest = load.Status < ownState ? load.Status : ownState;
        if (weakest == ValueState.Unknown)
            return null;
        fault = null;
        return [.. load.Motions.Select((motion, joint) => (motorAt[joint]?.Side.NeededEffort(load.Loads[joint], motion) ?? 0, motion))];
    }

    // What the parts ask from the joints when each one does what its order says.
    private KeptEfforts.One? Load(double time, double inside)
    {
        JointMotion?[] wanted = [.. motorAt.Select((motor, joint) => linked.Moves[joint] ? motor?.Order.Wanted(time, inside) : new JointMotion(0, 0, 0))];
        if (wanted.Contains(null) || sources.Any(source => source.StateSize > 0))
            return null;
        JointMotion[] motions = [.. wanted.Select(motion => motion!.Value)];
        var bodies = linked.Bodies(motions);
        var outside = new List<ForceRecord>();
        Evaluate(time, bodies, [], outside);
        var acting = Acting(motions, bodies, outside, 0, hasMatrix: false);
        return new(motions, [.. acting.Needed.Select((force, joint) => force.Effort - acting.Springs[joint] - acting.Dampers[joint])],
            acting.Needed.Where((_, joint) => linked.Moves[joint]).Select(force => force.Drive.Status).Append(ValueState.Standard).Min());
    }

    internal IReadOnlyList<JointMotor?> Motors => motorAt;

    // What acts on the joints at one instant, and the mass that they feel. Sizes are the sum of the efforts of each joint with no sign. SpringPart and
    // DamperPart are how the efforts of the springs, of the dampers and of the outside forces resist a change of the speed at the end of a step.
    private sealed record Efforts(
        JointForce[] Needed, double[] Springs, double[] Dampers, double[] Outside, double[] Sizes, double[,] Matrix, double[,] SpringPart, double[,] DamperPart);

    // HasMatrix is false for a caller that reads no mass: the matrix then has only zeros, and a long chain of parts takes much less time.
    private Efforts Acting(JointMotion[] motions, BodyMotion[] bodies, List<ForceRecord> outside, double step, bool hasMatrix = true)
    {
        var count = motions.Length;
        var all = new Efforts(linked.Forces(motions, outside), new double[count], new double[count], new double[count], new double[count],
            hasMatrix ? linked.MassMatrix(bodies) : new double[count, count], new double[count, count], new double[count, count]);
        foreach (var (joint, stiffness, rest, damping, _) in springs)
        {
            var (push, brake) = (stiffness * (rest - motions[joint].Value), -damping * motions[joint].Speed);
            all.Springs[joint] += push;
            all.Dampers[joint] += brake;
            all.Sizes[joint] += Math.Abs(push) + Math.Abs(brake);
            all.SpringPart[joint, joint] += step * step / 4 * stiffness;
            all.DamperPart[joint, joint] += step / 2 * damping;
        }
        foreach (var (joint, side, line, _, _) in motorAt.OfType<JointMotor>())
            all.Sizes[joint] += line.Stall + side.Friction;
        foreach (var record in outside)
            Add(record, bodies, step, all.Outside, all.Sizes, all.SpringPart, all.DamperPart);
        return all;
    }

    private ValueState Weakest(JointForce[] forces) =>
        forces.Where((_, joint) => linked.Moves[joint]).Select(force => force.Drive.Status).Append(ownState).Min();

    private static List<StepResult>? Without(MotionFault reason, out MotionFault? fault) => Without<List<StepResult>>(reason, out fault);

    private static T? Without<T>(MotionFault reason, out MotionFault? fault) where T : class
    {
        fault = reason;
        return null;
    }

    // The outside forces at the middle of the step. The memory at the middle is a copy that moves by half of the step.
    private List<ForceRecord> Outside(MotionState start, double step, double[] middle, BodyMotion[] bodies)
    {
        var memory = start.Memory;
        if (memory.Length > 0)
        {
            double[] quarter = [.. start.Speeds.Zip(middle, (first, last) => (first + last) / 2)];
            memory = Remembered(memory, start.Time + step / 4, step / 2, linked.Bodies(Motions(start.Values, quarter, step / 4)));
        }
        var forces = new List<ForceRecord>();
        Evaluate(start.Time + step / 2, bodies, memory, forces);
        return forces;
    }

    private void Evaluate(double time, BodyMotion[] bodies, double[] memory, List<ForceRecord> forces)
    {
        var place = 0;
        foreach (var source in sources)
        {
            source.Evaluate(time, bodies, medium, memory.AsSpan(place, source.StateSize), forces);
            place += source.StateSize;
        }
    }

    // What the sources remember after a step. The time and the bodies are those of its middle.
    private double[] Remembered(double[] memory, double time, double step, BodyMotion[] bodies)
    {
        double[] after = [.. memory];
        var place = 0;
        foreach (var source in sources)
        {
            source.Advance(time, step, bodies, medium, after.AsSpan(place, source.StateSize));
            place += source.StateSize;
        }
        return after;
    }

    // An outside force as an effort of each joint, and its two matrices for the joints: the sum of each column with the change of the force that another
    // column makes.
    private void Add(ForceRecord record, BodyMotion[] bodies, double step, double[] efforts, double[] sizes, double[,] springPart, double[,] damperPart)
    {
        var point = bodies[record.Body].Position + bodies[record.Body].Turn * record.Point;
        var columns = linked.Columns(bodies, record.Body, point);
        if (record.Against is { } against)
            columns = [.. columns.Zip(linked.Columns(bodies, against, point), (left, right) => (left.Velocity - right.Velocity, left.TurnRate - right.TurnRate))];
        for (var row = 0; row < columns.Length; row++)
        {
            var (velocity, turnRate) = columns[row];
            var effort = velocity.Dot(record.Force) + turnRate.Dot(record.Moment);
            efforts[row] += effort;
            sizes[row] += Math.Abs(effort);
            for (var column = 0; column <= row; column++)
            {
                var other = columns[column];
                var spring = step * step / 4 * velocity.Dot((record.Stiffness ?? default) * other.Velocity);
                var damper = step / 2 * (velocity.Dot((record.Damping ?? default) * other.Velocity) + turnRate.Dot((record.TurnDamping ?? default) * other.TurnRate));
                springPart[row, column] += spring;
                damperPart[row, column] += damper;
                if (column != row)
                {
                    springPart[column, row] += spring;
                    damperPart[column, row] += damper;
                }
            }
        }
    }

    // The sum of the diagonal of A^-1 S. No direction has a larger part of S than this sum.
    private static double Trace(SymmetricSolver solver, double[,] part)
    {
        var (count, sum) = (part.GetLength(0), 0.0);
        for (var column = 0; column < count; column++)
        {
            double[] numbers = [.. Enumerable.Range(0, count).Select(row => part[row, column])];
            if (numbers.Any(number => number != 0))
                sum += solver.Solve(numbers)[column];
        }
        return sum;
    }

    private static JointMotion[] Motions(double[] values, double[] speeds, double time) =>
        [.. values.Zip(speeds, (value, speed) => new JointMotion(value + speed * time, speed, 0))];

    private sealed class Vacuum : IMedium
    {
        public MediumAtPoint At(Vector3D point, double time) => default;
    }
}
