using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Tests.Mechanics.Ground;

// The walking robot of the cases GND-26 to GND-33 and GND-51 (row S7.14): a trunk with six legs, that is an ordinary machine with joints and motors. The program
// eng/long-cases compiles this file too. Lengths in m, and angles in rad.
internal sealed record WalkRobot
{
    private const double HipLength = 0.02, UpperLength = 0.05, LowerLength = 0.08, HalfCycle = 0.5, HalfStep = 0.02, Reach = 0.06, CycleCount = 8;
    private static readonly Vector3D Trunk = new(0.2, 0.12, 0.06);

    // The hips of group A, that is on the floor in the first half cycle, then those of group B.
    public (double X, double Side)[] Hips { get; init; } = [(-0.1, 1), (0, -1), (0.1, 1), (-0.1, -1), (0, 1), (0.1, -1)];

    public double Friction { get; init; } = 0.5;

    // The largest effort of each motor, in N.m. 0: the robot has no motor.
    public double Stall { get; init; } = 1.91;

    public double JointFriction { get; init; }

    // The knee holds the angle of the middle of the step, and the other two joints do their best.
    public bool IsKneeFixed { get; init; }

    // The foot is a point, and the legs have almost no mass.
    public bool HasPointFeet { get; init; }

    // How far the mass centre of the trunk is in front of its middle, and its lowest side under the hips.
    public double Forward { get; init; }
    public double Belly { get; init; } = 0.03;

    // How much the last bar of the hip (0, -60) is shorter than its orders say.
    public double Shorter { get; init; }

    private double Radius => HasPointFeet ? 0 : 0.006;

    private double Depth => 0.08 - Radius;

    // The place where the program wants a foot: in front of its hip, and under it.
    private (double X, double Down) Foot(int leg, double time)
    {
        var cycle = Math.Min((int)(time / HalfCycle), (int)CycleCount - 1);
        var u = Math.Clamp(time / HalfCycle - cycle, 0, 1);
        var x = HalfStep - 2 * HalfStep * u * u * (3 - 2 * u);
        return cycle % 2 == 0 == leg < 3 ? (x, Depth) : (-x, Depth - 0.32 * u * u * (1 - u) * (1 - u));
    }

    // The angles of a leg that put its foot there: the turn, the lift and the knee.
    private double[] Angles(int leg, double time)
    {
        var (x, down) = Foot(leg, time);
        var (lift, knee) = Bend(Reach, Depth);
        if (IsKneeFixed)
        {
            var far = Math.Sqrt((Reach - HipLength) * (Reach - HipLength) + Depth * Depth);
            return [-Hips[leg].Side * Arc(x / Reach), lift + Arc(Depth / far) - Arc(down / far)];
        }
        (lift, knee) = Bend(Math.Sqrt(x * x + Reach * Reach), down);
        return [-Hips[leg].Side * Angle(x, Reach), lift, knee];
    }

    public static (double Lift, double Knee) Bend(double reach, double down)
    {
        var far = Math.Sqrt((reach - HipLength) * (reach - HipLength) + down * down);
        return (Between((UpperLength * UpperLength + far * far - LowerLength * LowerLength) / (2 * UpperLength * far)) - Angle(down, reach - HipLength),
            Between((UpperLength * UpperLength + LowerLength * LowerLength - far * far) / (2 * UpperLength * LowerLength)) - Math.PI);
    }

    // The orders must have the same bits on each system (SameBitsTests): these are the functions of PlaneAngle, not those of the system.
    private static double Angle(double y, double x) => y < 0 ? -PlaneAngle.Of(x, -y) : PlaneAngle.Of(x, y);

    private static double Arc(double sine) => Angle(sine, Math.Sqrt((1 - sine) * (1 + sine)));

    private static double Between(double cosine) => Angle(Math.Sqrt((1 - cosine) * (1 + cosine)), cosine);

    private JointMotion Order(int leg, int joint, double time)
    {
        const double Near = 1e-6;
        var (before, after) = (Math.Max(0, time - Near), Math.Min(CycleCount * HalfCycle, time + Near));
        return new(Angles(leg, time)[joint], after > before ? (Angles(leg, after)[joint] - Angles(leg, before)[joint]) / (after - before) : 0, 0);
    }

    // The machine, and its joints at their orders at this time. The first six points are the feet, and the other eight are the corners of the trunk.
    public (GroundStep Step, double[] Pose, IReadOnlyList<GroundJoint> Joints) Build(double time = 0)
    {
        var parts = new List<LinkedPart> { new(GroundScenes.Solid(HasPointFeet ? 1.5 : 0.9, Trunk, new(Forward, 0, 0)), ValueState.Standard) };
        var (joints, motors, feet) = (new List<LinkedJoint>(), new List<GroundJoint>(), new List<GroundPoint>());
        var knee = new UnitQuaternion(Math.Cos(Bend(Reach, Depth).Knee / 2), 0, 0, Math.Sin(Bend(Reach, Depth).Knee / 2));
        for (var i = 0; i < Hips.Length; i++)
        {
            // Along each bar, up, and the axis of its joint.
            var (leg, side) = (i, Hips[i].Side);
            var turn = side > 0 ? new UnitQuaternion(0.5, 0.5, 0.5, 0.5) : new UnitQuaternion(0.5, 0.5, -0.5, -0.5);
            Bar(0, HipLength, 0, new(new(Hips[i].X, side * Trunk.Y / 2, 0), GroundScenes.NoTurn), new(default, new(turn.W, -turn.X, -turn.Y, -turn.Z)));
            Bar(1, UpperLength, parts.Count - 1, new(new(HipLength, 0, 0), GroundScenes.NoTurn), new(default, GroundScenes.NoTurn));
            var last = LowerLength - (Hips[i] == (0, -1) ? Shorter : 0);
            Bar(2, last, parts.Count - 1, new(new(UpperLength, 0, 0), IsKneeFixed ? knee : GroundScenes.NoTurn), new(default, GroundScenes.NoTurn));
            feet.Add(new($"foot {i}", new(0, parts.Count - 1), new(last, 0, 0), Radius, GroundScenes.Floor, Friction, ValueState.Standard, Bounce: 0));

            void Bar(int joint, double length, int parent, JointFrame inParent, JointFrame inChild)
            {
                const double Section = 0.01;
                var isFixed = joint == 2 && IsKneeFixed;
                if (!isFixed)
                    motors.Add(new(0, joints.Count, JointFriction, Stall > 0 ? new(Stall, 312.5 * Math.PI / 180, at => Order(leg, joint, at)) : null, ValueState.Standard));
                joints.Add(new($"joint {joints.Count}", isFixed ? JointKind.Fixed : JointKind.Pivot, parent, parts.Count, inParent, inChild));
                parts.Add(new(GroundScenes.Solid((HasPointFeet ? 1e-5 : 0.1) * length / (HipLength + UpperLength + LowerLength), new(length, Section, Section), new(length / 2, 0, 0)), ValueState.Standard));
            }
        }
        var trunk = Trunk with { Z = 2 * Belly };
        var linked = new LinkedParts(parts, joints, 0, new(new(0, 0, Depth + Radius), GroundScenes.NoTurn), GroundScenes.Weight);
        return (new([new(linked, true)], [.. feet, .. GroundScenes.Corners(0, trunk, GroundScenes.Floor, Friction), .. GroundScenes.Corners(0, trunk, GroundScenes.Floor, Friction, 1)], motors),
            [.. Hips.SelectMany((_, leg) => IsKneeFixed ? [.. Angles(leg, time), 0] : Angles(leg, time))], motors);
    }

    // How far forward the mass centre can be before the robot tips, in mm. The robot brakes the most at the end of the first half cycle. The middle of the loads of
    // the feet then goes to the line between the two feet in front. It moves in a straight line with the time, and a step gives the middle of its own time. Thus the
    // last two steps before the end give the last place.
    public double ForwardLimit(int steps)
    {
        var (before, last) = (0.0, 0.0);
        Go(HalfCycle * (steps - 1) / steps, steps - 1, piece =>
        {
            var contacts = piece.End.Contacts;
            before = last;
            last = contacts.Sum(contact => contact.Force.Z * contact.Place.X) / contacts.Sum(contact => contact.Force.Z) - GroundScenes.Place(piece.End).X;
            return true;
        });
        return 1000 * ((Hips[1].X + Hips[2].X) / 2 + Foot(0, HalfCycle).X - last - 1.5 * (last - before));
    }

    // The walk from the start, in steps of one size. It ends when the trunk touches the floor.
    public Walk Go(double duration, int steps, Func<GroundPiece, bool>? read = null)
    {
        var (step, pose, joints) = Build();
        var start = step.Start([pose]);
        var walk = new Walk { IsTouching = Belly > Depth + Radius };
        if (walk.IsTouching)
            return walk;
        var end = GroundScenes.Run(step, start, duration, steps, piece =>
        {
            walk.Read(step, joints, piece);
            return !walk.IsTouching && (read?.Invoke(piece) ?? true);
        });
        var way = step.Bodies(end)[0][0].Position - step.Bodies(start)[0][0].Position;
        return walk with { Time = end.Time, Distance = 1000 * way.X, Side = 1000 * way.Y };
    }
}

// What a walk gave: the time in s, lengths in mm, angles in degrees and efforts in N.m.
internal sealed record Walk
{
    public double Time { get; init; }
    public double Distance { get; init; }
    public double Side { get; init; }

    // The trunk touches the floor.
    public bool IsTouching { get; set; }
    public double Tilt { get; private set; }
    public double Lag { get; private set; }
    public double Effort { get; private set; }

    // The largest part of its command that a motor uses.
    public double Command { get; private set; }

    // The path of each foot along the floor while it touches it.
    public double[] Slips { get; } = new double[6];

    // How far the mass centre is from the place where the robot tips, in mm, when a case asks for it.
    public double Margin { get; init; } = double.PositiveInfinity;

    // The largest friction that the feet need together to push the machine.
    public double Needed { get; private set; }

    public void Read(GroundStep step, IReadOnlyList<GroundJoint> joints, GroundPiece piece)
    {
        const double Degree = Math.PI / 180;
        var (state, size) = (piece.End, piece.End.Time - piece.Start.Time);
        var (before, after) = (step.Bodies(piece.Start)[0], step.Bodies(state)[0]);
        IsTouching = state.Contacts.Skip(6).Any(contact => contact.IsClosed);
        Tilt = Math.Max(Tilt, Math.Acos(Math.Min(1, (after[0].Turn * new Vector3D(0, 0, 1)).Z)) / Degree);
        for (var foot = 0; foot < 6 && size > 0; foot++)
            if (state.Contacts[foot] is { IsClosed: true, Place: var place })
                Slips[foot] += 500 * size * (Speed(before[3 * foot + 3], place) + Speed(after[3 * foot + 3], place));
        var all = state.Contacts.Aggregate(default(Vector3D), (sum, contact) => sum + contact.Force);
        if (all.Z > 0)
            Needed = Math.Max(Needed, Math.Sqrt(all.X * all.X + all.Y * all.Y) / all.Z);
        foreach (var (joint, i) in joints.Select((joint, i) => (joint, i)))
        {
            if (joint.Motor is not { Order: { } order } motor)
                continue;
            Command = Math.Max(Command, Math.Abs(state.Efforts[2 * i + 1]) / motor.Stall);
            Effort = Math.Max(Effort, Math.Abs(state.Efforts[2 * i + 1] - motor.Brake * state.Groups[0].Speeds[joint.Joint]));
            Lag = Math.Max(Lag, Math.Abs(order(state.Time).Value - state.Groups[0].Values[joint.Joint]) / Degree);
        }

        static double Speed(BodyMotion body, Vector3D place)
        {
            var speed = body.Velocity + body.TurnRate.Cross(place - body.Position);
            return Math.Sqrt(speed.X * speed.X + speed.Y * speed.Y);
        }
    }

    // The word of the sheet of the ground, section 7: a fall is refused, and so is a mass centre outside its support. A motor at its limit, a
    // margin below 1 mm, a gap or a tilt that the person did not accept is "depends". Lengths in mm, and the tilt in degrees.
    public Verdict Word(double wanted, double gap = 0, double tilt = 0) => IsTouching || Margin < 0 ? Verdict.Refused
        : Command >= 1 - 1e-9 || Margin < 1 || !(Math.Abs(Distance - wanted) <= gap && Tilt <= tilt) ? Verdict.Depends : Verdict.Good;
}
