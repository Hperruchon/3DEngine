using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Mechanics.Ground;

// What acts in a joint of a machine on the ground: its stops, its spring, the rotor and the losses of its motor. The laws are those of the calculation in the air
// (MotionStep, GearedPushes, JointLimits).
public sealed partial class GroundStep
{
    // One stop of one line of the list of the joints. Side 1: the lowest place, and the stop pushes up. Side -1: the highest place.
    private readonly record struct Stop(int Line, int Side);

    // How the load goes through the transmission of a motor in one piece.
    private enum Way
    {
        // The motor drives the load: the losses take a part of its effort.
        Drives,

        // The load drives the motor: the losses hold a part of the load.
        Driven,

        // The motor is too weak to lift the load, and the losses keep the load from driving the motor: the joint stands.
        Held,
    }

    private static bool IsRight(GroundJoint joint) =>
        joint is { Friction: >= 0, Rotor: >= 0, Stiffness: >= 0, Damping: >= 0 } && double.IsFinite(joint.Friction + joint.Rotor + joint.Stiffness + joint.Damping + joint.Rest)
        && joint.Low <= joint.High && (joint.Motor is not { } motor || motor is { Stall: > 0, FreeSpeed: > 0, Forward: > 0 and <= 1, Back: > 0 and <= 1 }
            && double.IsFinite(motor.Stall + motor.Brake) && Math.Abs(motor.Command) <= motor.Stall && (motor.Order is not null || !motor.HasLosses));

    // How far the joint is from its stop, in rad or in m. Below 0: it is past it.
    private double Gap(Stop stop, GroupState[] states)
    {
        var joint = joints[stop.Line];
        var value = states[joint.Group].Values[joint.Joint];
        return stop.Side > 0 ? value - joint.Low : joint.High - value;
    }

    private double Speed(Stop stop, double[][] speeds) => stop.Side * speeds[joints[stop.Line].Group][joints[stop.Line].Joint];

    // The stops that the joints touch, or that they do not touch yet.
    private Stop[] Stops(GroupState[] states, bool isClosed) => [.. Enumerable.Range(0, joints.Length).SelectMany(line => new Stop[] { new(line, 1), new(line, -1) })
        .Where(stop => Gap(stop, states) <= Touch == isClosed)];

    // One number for a stop, after those of the points.
    private int Number(Stop stop) => points.Length + 2 * stop.Line + (stop.Side > 0 ? 0 : 1);

    private Stop StopOf(int number) => new((number - points.Length) / 2, (number - points.Length) % 2 == 0 ? 1 : -1);

    private double[] Column(int line, double value, GroundState state)
    {
        var column = new double[state.Groups[joints[line].Group].Speeds.Length];
        column[joints[line].Joint] = value;
        return column;
    }

    // A piece that ends at the given time, or at the first instant when a point comes to its plane or a joint to its stop.
    private GroundPiece? UpToStop(GroundState state, double[] gaps, Touching closed, double end, double whole, ref int tests, out MotionFault? fault)
    {
        var piece = UpToLanding(state, gaps, closed, end, whole, ref tests, out fault);
        var open = Stops(state.Groups, false);
        double Least(GroundState at) => open.Select(stop => Gap(stop, at.Groups)).DefaultIfEmpty(double.PositiveInfinity).Min();
        if (piece is null || Least(piece.End) >= Through)
            return piece;
        var (low, lowGap, high, highGap) = (state.Time, Least(state), piece.End.Time, Least(piece.End));
        for (var trial = 1; trial <= MostTrials && high - low > SameInstant; trial++)
        {
            var time = trial % 3 == 0 ? (low + high) / 2 : low + (high - low) * (lowGap / (lowGap - highGap));
            if (!(time > low && time < high))
                time = (low + high) / 2;
            if (UpToLanding(state, gaps, closed, time, whole, ref tests, out fault) is not { } part)
                return null;
            var gap = Least(part.End);
            if (gap >= Through && (gap <= Arrived || part.End.Time < time))
                return part;
            if (gap > 0)
                (low, lowGap) = (time, gap);
            else
                (high, highGap) = (time, gap);
        }
        fault = MotionFault.Limits;
        return null;
    }

    // The row of a stop that touches: it only pushes. In a shock it is a contact with no friction and no bounce, and its two sides move nothing.
    private IEnumerable<Row> StopRows(Stop stop, GroundState state, bool isShock)
    {
        var group = joints[stop.Line].Group;
        yield return new(group, Column(stop.Line, stop.Side, state), 0, null, 0, new Push(isShock ? PushKind.Contact : PushKind.OneSided), 0) { Effort = NoEffort };
        for (var side = 0; isShock && side < 2; side++)
            yield return new(group, Column(stop.Line, 0, state), 0, null, 0, null, 0) { Effort = NoEffort };
    }

    // The part of the effort of the motor that the load gets, for each line.
    private double[] Parts(Way[] ways) => [.. joints.Zip(ways, (joint, way) => joint.Motor is not { } motor ? 1 : way == Way.Drives ? motor.Forward : 1 / motor.Back)];

    // The search starts from what the motor did in the last step.
    private Way[] FirstWays(GroundState state) => [.. joints.Select((joint, i) => joint.Motor is { HasLosses: true }
        && (state.Efforts[2 * i] + state.Efforts[2 * i + 1]) * state.Groups[joint.Group].Speeds[joint.Joint] < 0 ? Way.Driven : Way.Drives)];

    // Changes the first joint whose way does not agree with the answer. A joint that goes from one way to the other and back stands. Null: no way agrees.
    private bool? HasChanged(Way[] ways, int[] changes, GroundState state, List<Row> rows, Answer answer, double size)
    {
        for (var i = 0; i < joints.Length; i++)
        {
            if (joints[i].Motor is not { HasLosses: true } motor)
                continue;
            var (part, before, after) = (answer.Parts[i], SpeedOf(joints[i], [.. state.Groups.Select(group => group.Speeds)]), SpeedOf(joints[i], answer.Speeds));

            // What the load gets, in N.m.s or N.s.
            var given = rows.Select((row, k) => row.Point is null && row.Effort / 2 == i && row.Effort >= 0 ? answer.Pushes[k] : 0).Sum()
                - part * (size * motor.Brake * after + joints[i].Rotor * (after - before));
            var isStill = Math.Abs(after) <= LargestSlip;
            var isWrong = !isStill && Math.Abs(given) > PartOfLimit * size * motor.Stall && given * after > 0 == (ways[i] != Way.Drives);

            // It stands only when the motor pushes the load as hard as it can, and the load would not follow. Its rotor takes or gives a part of the effort.
            if (ways[i] == Way.Held)
            {
                var wanted = Math.Sign(rows.Find(row => row.Point is null && row.Effort == 2 * i + 1)!.Wanted);
                var most = motor.Forward * (size * (motor.Stall - joints[i].Friction) - wanted * joints[i].Rotor * (after - before));
                isWrong |= isStill && !(wanted != 0 && given * wanted >= most - PartOfLimit * size * motor.Stall);
            }
            if (!isWrong)
                continue;
            if (ways[i] == Way.Held)
                return null;
            ways[i] = ++changes[i] > 1 ? Way.Held : ways[i] == Way.Drives ? Way.Driven : Way.Drives;
            return true;
        }
        return false;
    }

    private static double SpeedOf(GroundJoint joint, double[][] speeds) => speeds[joint.Group][joint.Joint];

    // What a joint adds to the change of its own speed when this speed stays: the motor, and the spring at the middle of the step.
    private double Impulse(int line, double part, GroundState state, double size)
    {
        var (joint, speed) = (joints[line], SpeedOf(joints[line], [.. state.Groups.Select(group => group.Speeds)]));
        var spring = joint.Stiffness * (joint.Rest - state.Groups[joint.Group].Values[joint.Joint] - size * speed / 2) - joint.Damping * speed;
        return size * (spring + (joint.Motor is { } motor ? part * (Command(motor) - motor.Brake * speed) : 0));
    }

    // What a joint adds to the mass that its own speed feels. Size 0: a shock, where only the rotor counts, and nothing is lost.
    private static double Mass(GroundJoint joint, double part, double size) =>
        part * joint.Rotor + size * (part * (joint.Motor?.Brake ?? 0) + joint.Damping / 2 + size * joint.Stiffness / 4);

    // The work of a joint in a piece without its rows, in J. The losses also act on the effort that turns the rotor.
    private double Work(int line, double part, GroundState state, double size, double[][] speeds, double[][] mean)
    {
        var (joint, before, after, middle) = (joints[line], SpeedOf(joints[line], [.. state.Groups.Select(group => group.Speeds)]), SpeedOf(joints[line], speeds), SpeedOf(joints[line], mean));
        var spring = joint.Stiffness * (joint.Rest - state.Groups[joint.Group].Values[joint.Joint] - size * middle / 2) - joint.Damping * middle;
        return middle * (size * (spring + (joint.Motor is { } motor ? part * (Command(motor) - motor.Brake * after) : 0)) + (1 - part) * joint.Rotor * (after - before));
    }

    private double Rotors(double[][] speeds) => joints.Sum(joint => joint.Rotor * SpeedOf(joint, speeds) * SpeedOf(joint, speeds) / 2);
}
