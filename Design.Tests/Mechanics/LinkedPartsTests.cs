using System.Security.Cryptography;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Tests.Mechanics;

// The tree of linked parts, the needed effort of each motor and the force in each joint (row S2.3): the cases MOT-16, MOT-25 (its peaks), MOT-27 and
// MOT-43, and random trees against MassPointJudge.
public class LinkedPartsTests
{
    private const double Gravity = 9.81;
    private static readonly Vector3D Down = new(0, -Gravity, 0);
    private static readonly UnitQuaternion NoTurn = new(1, 0, 0, 0);
    private static readonly LinkedPart Base = new(default, ValueState.Typed);

    private static JointFrame At(double x, double y = 0, double z = 0) => new(new(x, y, z), NoTurn);

    private static JointFrame Turned(double angle) => new(default, UnitQuaternion.About(new(0, 0, 1), angle));

    // A bar of 100 mm along x from the origin of its frame, in the plane x, y. Its height gives it a little more inertia.
    internal static BodyMass Bar(double mass, double height = 0)
    {
        var across = mass * (0.1 * 0.1 + height * height) / 12;
        return new(mass, new(0.05, 0, 0), new(0, across, across, 0, 0, 0));
    }

    // Two parts in a row, that turn in the plane x, y: the hip of the held part and the knee at 100 mm.
    internal static LinkedParts Leg(BodyMass first, BodyMass second) => new(
        [Base, new(first, ValueState.Typed), new(second, ValueState.Typed)],
        [new("hip", JointKind.Pivot, 0, 1, At(0), At(0)), new("knee", JointKind.Pivot, 1, 2, At(0.1), At(0))], 0, At(0), Down);

    private static readonly JointMotion[] Case16 = [new(0.3, 2, 4), new(-0.7, -3, 5)];

    [Fact]
    public void The_Two_Bars_Of_Case_MOT_16_Have_Their_Needed_Effort()
    {
        var arm = Leg(Bar(0.1), Bar(0.1));
        var (moving, level) = (arm.Forces(Case16, []), arm.Forces([default, default], []));
        MotionCase.Judge("MOT-16.json", new()
        {
            ["hip"] = moving[0].Effort,
            ["elbow"] = moving[1].Effort,
            ["level at rest: hip"] = level[0].Effort,
            ["level at rest: elbow"] = level[1].Effort,
        });
    }

    // The servo is a part of its own on a fixed joint, so the joint gives the force that carries it.
    [Fact]
    public void The_Leg_Of_Case_MOT_27_Is_Level_At_Rest()
    {
        var (bar, servo) = (Bar(0.0496, 0.02), new BodyMass(0.055, default, default));
        var leg = new LinkedParts([Base, new(bar, ValueState.Typed), new(bar, ValueState.Typed), new(servo, ValueState.Typed)],
            [new("hip", JointKind.Pivot, 0, 1, At(0), At(0)), new("knee", JointKind.Pivot, 1, 2, At(0.1), At(0)), new("servo", JointKind.Fixed, 1, 3, At(0.1), At(0))], 0, At(0), Down);
        var forces = leg.Forces(new JointMotion[3], []);
        MotionCase.Judge("MOT-27.json", new() { ["hip"] = forces[0].Effort, ["knee"] = forces[1].Effort, ["weight"] = forces[0].Reaction.Force.Y });
        Assert.Equal((0, 0.055 * Gravity), (forces[2].Effort, forces[2].Reaction.Force.Y));
    }

    // The last bar is held, at -0.4 rad. The other arm starts at this bar: its first bar goes from the elbow to the hip, so its joints have the
    // opposite sign, and half a turn more at the elbow.
    [Fact]
    public void The_Arm_Of_Case_MOT_43_Hangs_On_Its_Last_Bar()
    {
        LinkedPart bar = new(Bar(0.1), ValueState.Typed), turned = new(new(0.1, new(0.05, 0, 0), bar.Mass.Inertia), ValueState.Typed);
        var arm = new LinkedParts([Base, bar, bar],
            [new("hip", JointKind.Pivot, 0, 1, At(0), At(0)), new("elbow", JointKind.Pivot, 1, 2, At(0.1), At(0))], 2, Turned(-0.4), Down);
        var other = new LinkedParts([bar, turned, Base],
            [new("elbow", JointKind.Pivot, 0, 1, At(0), At(0)), new("hip", JointKind.Pivot, 1, 2, At(0.1), At(0))], 0, Turned(-0.4), Down);
        var (forces, others) = (arm.Forces(Case16, []), other.Forces([new(0.7 + Math.PI, 3, -5), new(-0.3, -2, -4)], []));
        MotionCase.Judge("MOT-43.json", new()
        {
            ["elbow"] = forces[1].Effort,
            ["hip"] = forces[0].Effort,
            ["difference from the arm built from that bar"] = Math.Max(Math.Abs(forces[1].Effort + others[0].Effort), Math.Abs(forces[0].Effort + others[1].Effort)),
        });
        // The force goes from the parent of the drawing to its child: the first bar, which hangs, pulls the held bar down.
        Assert.Equal((2, 1), (forces[1].Reaction.Body, forces[1].Reaction.Against!.Value));
        Assert.True(forces[1].Reaction.Force.Y < -0.5);
    }

    // "Go to": a third of the time to speed up, a third at one speed, a third to brake (section 3.11). At a corner, the later third counts.
    private static JointMotion GoTo(double from, double to, double duration, double time)
    {
        var (change, third) = (4.5 * (to - from) / (duration * duration), duration / 3);
        if (time < third)
            return new(from + change * time * time / 2, change * time, change);
        return time < 2 * third
            ? new(from + change * third * (time - third / 2), change * third, 0)
            : new(to - change * (duration - time) * (duration - time) / 2, change * (duration - time), -change);
    }

    // The hip goes from -5 to 35 degrees in 0.4 s and back in 0.4 s, from the leg down. The knee goes from 30 to 70 degrees in 0.2 s and back in 0.2 s,
    // then it waits. It bends against the hip. The three steps are equal, so one is sufficient. Each corner is read just before it and just after it.
    [Fact]
    public void The_Leg_Of_Case_MOT_25_Has_The_Peaks_Of_Its_Motors()
    {
        JointMotion Hip(double time) => time < 0.4 ? GoTo(-5, 35, 0.4, time) : GoTo(35, -5, 0.4, time - 0.4);
        JointMotion Knee(double time) => time < 0.2 ? GoTo(30, 70, 0.2, time) : time < 0.4 ? GoTo(70, 30, 0.2, time - 0.2) : new(30, 0, 0);
        JointMotion Radians(JointMotion motion, double sign, double start) =>
            new((start + sign * motion.Value) * SineCosine.Degree, sign * motion.Speed * SineCosine.Degree, sign * motion.Acceleration * SineCosine.Degree);

        var bar = Bar(0.0496, 0.02);
        var leg = Leg(bar + new BodyMass(0.055, new(0.1, 0, 0), default), bar);
        var motor = new MotorAtJoint(0.022, 0.05);
        var peaks = new double[2];
        foreach (var part in Enumerable.Range(0, 24))
            foreach (var step in Enumerable.Range(0, 41))
            {
                var time = part / 30.0 + Math.Clamp(step / 1200.0, 1e-9, 1 / 30.0 - 1e-9);
                JointMotion[] motions = [Radians(Hip(time), 1, -90), Radians(Knee(time), -1, 0)];
                var forces = leg.Forces(motions, []);
                for (var joint = 0; joint < 2; joint++)
                    peaks[joint] = Math.Max(peaks[joint], Math.Abs(motor.NeededEffort(forces[joint].Effort, motions[joint])));
            }
        MotionCase.Judge("MOT-25.json", new() { ["rotor 0.022: peak at the hip"] = peaks[0], ["rotor 0.022: peak at the knee"] = peaks[1] },
            "2.4 s: word", "shortest time, rotor 0.022", "shortest time, rotor 0.024", "shortest time, rotor 0.026",
            "2.4 s, rotor 0.024: the knee is 0.1 degree late at", "2.4 s, rotor 0.024: largest lag of the knee");
    }
    internal static double Number(Random random, double size) => (random.NextDouble() * 2 - 1) * size;

    internal static Vector3D VectorOf(Random random, double size) => new(Number(random, size), Number(random, size), Number(random, size));

    // The same place for the module and for the judge.
    internal static (JointFrame Frame, double[,] Matrix) FrameOf(Random random)
    {
        var (axis, angle, move) = ((VectorOf(random, 1) + new Vector3D(0, 0, 1.1)).Unit(), Number(random, 3), VectorOf(random, 0.4));
        return (new(move, UnitQuaternion.About(axis, angle)), MassPointJudge.Matrix(axis, angle, move));
    }

    // Some heavy points, and the same mass as one body: the sums of the mass, of the centre and of the inertia about it.
    internal static (LinkedPart Part, MassPointJudge.Part Points) PartOf(Random random, int least = 0)
    {
        var points = Enumerable.Range(0, random.Next(least, 6)).Select(_ => (Mass: random.NextDouble(), Point: VectorOf(random, 0.3))).ToArray();
        var mass = points.Sum(point => point.Mass);
        var centre = points.Aggregate(default(Vector3D), (sum, point) => sum + point.Point * (point.Mass / mass));
        double Sum(Func<Vector3D, double> of) => points.Sum(point => point.Mass * of(point.Point - centre));
        SymmetricMatrix inertia = new(Sum(p => p.Y * p.Y + p.Z * p.Z), Sum(p => p.X * p.X + p.Z * p.Z), Sum(p => p.X * p.X + p.Y * p.Y), -Sum(p => p.X * p.Y), -Sum(p => p.X * p.Z), -Sum(p => p.Y * p.Z));
        return (new(new(mass, centre, inertia), ValueState.Typed), new(points));
    }

    private static void Near(Vector3D expected, Vector3D actual, double tolerance) =>
        Assert.True((actual - expected).Length() <= tolerance, $"{actual} in place of {expected}");

    // Trees of 2 to 9 parts, with each kind of joint, a joint in each direction, any held part and forces of the outside.
    [Fact]
    public void Random_Trees_Have_The_Efforts_And_The_Forces_Of_Their_Mass_Points()
    {
        var random = new Random(1618);
        for (var tree = 0; tree < 100; tree++)
        {
            var parts = Enumerable.Range(0, random.Next(2, 10)).Select(_ => PartOf(random)).ToArray();
            var joints = Enumerable.Range(1, parts.Length - 1).Select(part =>
            {
                var (kind, other, turned, inParent, inChild) = ((JointKind)random.Next(3), random.Next(part), random.Next(2) == 0, FrameOf(random), FrameOf(random));
                var (parent, child) = turned ? (part, other) : (other, part);
                return (Joint: new LinkedJoint($"joint {part}", kind, parent, child, inParent.Frame, inChild.Frame),
                    Points: new MassPointJudge.Joint(kind, parent, child, inParent.Matrix, inChild.Matrix));
            }).OrderBy(_ => random.Next()).ToArray();
            var (held, place, gravity) = (random.Next(parts.Length), FrameOf(random), VectorOf(random, 10));
            var linked = new LinkedParts([.. parts.Select(part => part.Part)], [.. joints.Select(joint => joint.Joint)], held, place.Frame, gravity);
            var judge = new MassPointJudge([.. parts.Select(part => part.Points)], [.. joints.Select(joint => joint.Points)], held, place.Matrix, gravity);

            JointMotion[] motions = [.. joints.Select(joint => joint.Joint.Kind switch
            {
                JointKind.Fixed => default,
                JointKind.Pivot => new JointMotion(Number(random, 10), Number(random, 5), Number(random, 30)),
                _ => new(Number(random, 0.5), Number(random, 2), Number(random, 20)),
            })];
            var places = judge.Places(motions);
            var bodies = linked.Bodies(motions);
            for (var part = 0; part < parts.Length; part++)
            {
                Near(MassPointJudge.On(places[part].At, default), bodies[part].Position, 1e-13);
                Near(MassPointJudge.On(places[part].Speed, default), bodies[part].Velocity, 1e-12);
                var point = VectorOf(random, 1);
                Near(MassPointJudge.On(places[part].At, point), bodies[part].Position + bodies[part].Turn * point, 1e-13);
                Near(MassPointJudge.On(places[part].Speed, point), bodies[part].Velocity + bodies[part].TurnRate.Cross(bodies[part].Turn * point), 1e-12);
            }

            // Each record is two forces on one part, so it has a moment too. One of the two can push on another part.
            List<MassPointJudge.Push> pushes = [];
            List<ForceRecord> outside = [];
            for (var i = random.Next(4); i > 0; i--)
            {
                var body = random.Next(parts.Length);
                int? against = random.Next(2) == 0 ? null : (body + random.Next(1, parts.Length)) % parts.Length;
                MassPointJudge.Push first = new(body, against, VectorOf(random, 0.5), VectorOf(random, 9)), second = new(body, against, VectorOf(random, 0.5), VectorOf(random, 9));
                pushes.AddRange([first, second]);
                var arm = bodies[body].Turn * (second.Point - first.Point);
                outside.Add(new(body, against, first.Point, first.Force + second.Force, arm.Cross(second.Force), null, null, null, "push", ValueState.Typed));
            }

            var forces = linked.Forces(motions, outside);
            var expected = judge.Forces(motions, pushes, out var size);
            var tolerance = 1e-14 * size;
            for (var i = 0; i < joints.Length; i++)
            {
                var ((effort, drive, reaction), joint) = (forces[i], joints[i].Joint);
                Assert.Equal(expected[i].Effort, effort, tolerance);
                Near(expected[i].Force, drive.Force + reaction.Force, tolerance);
                Near(expected[i].Moment, drive.Moment + reaction.Moment, tolerance);

                // Drive is along the axis, and the reaction has nothing there.
                var axis = bodies[joint.Parent].Turn * (joint.InParent.Turn * new Vector3D(0, 0, 1));
                Near(joint.Kind == JointKind.Slider ? axis * effort : default, drive.Force, tolerance);
                Near(joint.Kind == JointKind.Pivot ? axis * effort : default, drive.Moment, tolerance);
                Assert.Equal(0, joint.Kind switch { JointKind.Pivot => axis.Dot(reaction.Moment), JointKind.Slider => axis.Dot(reaction.Force), _ => effort }, tolerance);
                foreach (var record in new[] { drive, reaction })
                    Assert.Equal((joint.Child, joint.Parent, joint.InChild.Position, joint.Id, ValueState.Typed), (record.Body, record.Against!.Value, record.Point, record.Source, record.Status));
            }
        }
    }

    // The place of a child in the project, with the half turn that JointTree calls "Flip", is the one of the module.
    [Theory]
    [InlineData(JointRecord.Fixed)]
    [InlineData(JointRecord.Pivot)]
    [InlineData(JointRecord.Slider)]
    public void A_Child_Is_Where_The_Drawing_Puts_It(string kind)
    {
        var random = new Random(16);
        DatumFrame FaceOf(JointFrame frame)
        {
            DatumAxis Axis(double x, double y, double z)
            {
                var axis = frame.Turn * new Vector3D(x, y, z);
                return new(axis.X, axis.Y, axis.Z);
            }
            return new(new(frame.Position.X, frame.Position.Y, frame.Position.Z), Axis(1, 0, 0), Axis(0, 1, 0), Axis(0, 0, 1));
        }
        for (var i = 0; i < 20; i++)
        {
            var (parent, inParent, inChild, value) = (FrameOf(random).Frame, FrameOf(random).Frame, FrameOf(random).Frame, kind == JointRecord.Fixed ? 0 : Number(random, 3));
            var record = new JointRecord(Guid.NewGuid(), kind, Guid.NewGuid(), new(null, null, FaceOf(inParent)), Guid.NewGuid(), new(null, null, FaceOf(inChild)),
                kind == JointRecord.Pivot ? new(Math.Cos(value), Math.Sin(value), 0) : new(1, 0, value), null);
            var drawn = JointTree.Child(new(parent.Turn.W, parent.Turn.X, parent.Turn.Y, parent.Turn.Z, parent.Position.X, parent.Position.Y, parent.Position.Z), record);

            var turned = inChild with { Turn = inChild.Turn * new UnitQuaternion(0, 1, 0, 0) };
            var linked = new LinkedParts([Base, Base], [new("joint", Enum.Parse<JointKind>(kind, true), 0, 1, inParent, turned)], 0, parent, Down);
            var child = linked.Bodies([new(value, 0, 0)])[1];
            foreach (var point in new Vector3D[] { default, new(1, 0, 0), new(0, 1, 0), new(0, 0, 1) })
            {
                var (x, y, z) = Placements.Apply(drawn, point.X, point.Y, point.Z);
                Near(new(x, y, z), child.Position + child.Turn * point, 1e-14);
            }
        }
    }

    [Fact]
    public void A_Tree_That_Is_Not_One_Is_Refused()
    {
        LinkedJoint Joint(int parent, int child) => new("joint", JointKind.Pivot, parent, child, At(0), At(0));
        LinkedPart[] three = [Base, Base, Base];
        string Refused(LinkedPart[] parts, int held, params LinkedJoint[] joints) =>
            Assert.Throws<ArgumentException>(() => new LinkedParts(parts, joints, held, At(0), Down)).Message;
        Assert.Contains("loop", Refused(three, 0, Joint(0, 1), Joint(1, 2), Joint(2, 0)));
        Assert.Contains("loop", Refused(three, 0, Joint(0, 1), Joint(1, 2), Joint(0, 1)));
        Assert.Contains("loop", Refused(three, 0, Joint(0, 1), Joint(1, 2), Joint(2, 2)));
        Assert.Contains("No joint", Refused(three, 0, Joint(0, 1)));
        // As many joints as a tree has, with a loop that does not touch the held part.
        Assert.Contains("No joint", Refused(three, 0, Joint(1, 2), Joint(2, 1)));
        foreach (var wrong in new[] { -1, 3 })
        {
            Assert.Contains("not in the list", Refused(three, wrong, Joint(0, 1), Joint(1, 2)));
            Assert.Contains("not in the list", Refused(three, 0, Joint(0, 1), Joint(1, wrong)));
            Assert.Contains("not in the list", Refused(three, 0, Joint(0, 1), Joint(wrong, 2)));
        }
        foreach (var wrong in new[] { -1e-9, double.NaN })
            foreach (var mass in new BodyMass[]
                { new(wrong, default, default), new(1, default, new(wrong, 1, 1, 0, 0, 0)), new(1, default, new(1, wrong, 1, 0, 0, 0)), new(1, default, new(1, 1, wrong, 0, 0, 0)) })
                Assert.Contains("mass", Refused([Base, new(mass, ValueState.Typed)], 0, Joint(0, 1)));

        // Two points of 0.05 kg on the axis z. A turn and the turn back can leave a little less than 0 about their line.
        var points = new BodyMass(0.05, default, default) + new BodyMass(0.05, new(0, 0, 0.1), default);
        var random = new Random(53);
        BodyMass[] turned = [.. Enumerable.Range(0, 20).Select(_ => FrameOf(random).Frame.Turn).Select(turn => points.MovedBy(turn, default).MovedBy(turn.Inverse(), default))];
        Assert.Contains(turned, mass => mass.Inertia.ZZ < 0);
        Assert.All(turned, mass => new LinkedParts([Base, new(mass, ValueState.Typed)], [Joint(0, 1)], 0, At(0), Down));
    }

    [Fact]
    public void A_Motion_That_Its_Joint_Does_Not_Have_Is_Refused()
    {
        LinkedParts With(JointKind kind) => new([Base, Base], [new("joint", kind, 0, 1, At(0), At(0))], 0, At(0), Down);
        foreach (var motion in new JointMotion[] { new(1, 0, 0), new(0, 1, 0), new(0, 0, 1) })
        {
            Assert.Throws<ArgumentException>(() => With(JointKind.Fixed).Forces([motion], []));
            Assert.Throws<ArgumentException>(() => With((JointKind)3).Bodies([motion]));
        }
        Assert.Throws<ArgumentException>(() => With(JointKind.Pivot).Forces([], []));
        foreach (var (body, against) in new (int, int?)[] { (-1, null), (2, null), (0, -1), (0, 2) })
            Assert.Contains("wind", Assert.Throws<ArgumentException>(() => With(JointKind.Pivot).Forces([default], [new(body, against, default, default, default, null, null, null, "wind", ValueState.Typed)])).Message);
        Assert.Throws<ArgumentException>(() => With(JointKind.Pivot).Bodies(new JointMotion[2]));
        Assert.Empty(new LinkedParts([Base], [], 0, At(0), Down).Forces([], []));
    }

    // Four parts in a row. A joint takes the state of the parts that it carries and of the forces on them, not the one of the parts before it.
    [Fact]
    public void A_Force_Has_The_Weakest_State_Of_What_The_Joint_Carries()
    {
        ValueState[] StatesOf(ValueState[] states, double mass, params ForceRecord[] outside)
        {
            LinkedPart[] parts = [.. states.Select(state => new LinkedPart(Bar(mass), state))];
            LinkedJoint Joint(int part) => new($"joint {part}", (JointKind)part, part, part + 1, At(0.1), At(0));
            var forces = new LinkedParts(parts, [Joint(0), Joint(1), Joint(2)], 0, At(0), Down).Forces(new JointMotion[3], outside);
            Assert.All(forces, force => Assert.Equal(force.Drive.Status, force.Reaction.Status));
            return [.. forces.Select(force => force.Reaction.Status)];
        }
        ForceRecord Push(int body, int? against, ValueState state) => new(body, against, default, default, default, null, null, null, "push", state);
        var (typed, chosen, supposed, unknown) = (ValueState.Typed, ValueState.Chosen, ValueState.Supposed, ValueState.Unknown);
        Assert.Equal([supposed, supposed, chosen], StatesOf([unknown, typed, supposed, chosen], 1));
        Assert.Equal([unknown, typed, typed], StatesOf([typed, typed, typed, typed], 1, Push(1, null, unknown)));
        Assert.Equal([unknown, unknown, typed], StatesOf([typed, typed, typed, typed], 1, Push(0, 2, unknown)));
        // An infinite moment, a force whose square is infinite, and numbers that pass the largest double.
        Assert.Equal([unknown, unknown, typed], StatesOf([typed, typed, typed, typed], 1, Push(2, null, typed) with { Moment = new(0, 0, double.PositiveInfinity) }));
        Assert.Equal([unknown, unknown, typed], StatesOf([typed, typed, typed, typed], 1, Push(2, null, typed) with { Force = new(0, 0, 1e200) }));
        Assert.Equal([unknown, unknown, unknown], StatesOf([typed, typed, typed, typed], 1e308));
    }

    [Fact]
    public void A_Motor_Turns_Its_Rotor_And_Works_Against_The_Friction()
    {
        var motor = new MotorAtJoint(0.5, 2);
        Assert.Equal(10 + 0.5 * 4 + 2, motor.NeededEffort(10, new(1, 3, 4)));
        Assert.Equal(10 + 0.5 * 4 - 2, motor.NeededEffort(10, new(1, -3, 4)));
        Assert.Equal(10 - 0.5 * 4 + 2, motor.NeededEffort(10, new(1, 3, -4)));
        Assert.Equal((10 + 2, 10 - 2), (motor.NeededEffort(10, new(1, 3, 0)), motor.NeededEffort(10, new(1, -3, 0))));
        // A start or an end: the friction makes the effort larger, upwards and downwards.
        Assert.Equal(10 + 0.5 * 4 + 2, motor.NeededEffort(10, new(1, 0, 4)));
        Assert.Equal(10 - 0.5 * 4 + 2, motor.NeededEffort(10, new(1, 0, -4)));
        Assert.Equal(-10 + 0.5 * 4 - 2, motor.NeededEffort(-10, new(1, 0, 4)));
        Assert.Equal(2, motor.NeededEffort(-2, new(1, 0, 4)));
        // A joint that stands still.
        Assert.Equal(10, motor.NeededEffort(10, new(1, 0, 0)));
        Assert.Equal(-10, motor.NeededEffort(-10, new(1, 0, 0)));
        foreach (var wrong in new MotorAtJoint[] { new(-1, 0), new(0, -1), new(double.NaN, 0), new(0, double.NaN) })
            Assert.Throws<InvalidOperationException>(() => wrong.NeededEffort(1, default));
    }

    // The same bits on each system: the pipeline runs this test on three of them, and its macOS is arm64 (ADR-0801 item 1).
    [Fact]
    public void The_Results_Have_The_Same_Bits_On_Each_System()
    {
        JointFrame Frame(double number) => new(new(0.1 * number, 0.2, -0.05 * number), UnitQuaternion.About(new(number, 1, -2), 0.7 * number));
        LinkedPart Part(int number) => new(new(0.1 + 0.3 * number, new(0.03, 0.01 * number, -0.02), new(0.002, 0.003 * number, 0.0035, 0.0001, -0.0002, 0.0003)), ValueState.Typed);
        // Two branches. The held part is in the middle, and one joint goes the other way.
        var linked = new LinkedParts([.. Enumerable.Range(0, 7).Select(Part)],
            [
                new("a", JointKind.Pivot, 0, 1, Frame(1), Frame(2)), new("b", JointKind.Slider, 1, 2, Frame(3), Frame(4)), new("c", JointKind.Pivot, 3, 2, Frame(5), Frame(6)),
                new("d", JointKind.Fixed, 2, 4, Frame(7), Frame(8)), new("e", JointKind.Pivot, 4, 5, Frame(9), Frame(10)), new("f", JointKind.Slider, 5, 6, Frame(11), Frame(12)),
            ], 1, Frame(13), Down);
        var results = new List<double>();
        for (var i = 1; i <= 50; i++)
        {
            JointMotion Motion(double number) => new(0.13 * i - number, 0.7 * number - 0.05 * i, 1.1 * number - 0.3 * i);
            JointMotion[] motions = [Motion(1), Motion(2), Motion(3), default, Motion(5), Motion(6)];
            var forces = linked.Forces(motions, [new(6, 0, new(0.1, 0.2, 0.3), new(i, 1.3, -2), new(0.1, 0.2, -0.3 * i), null, null, null, "push", ValueState.Typed)]);
            results.AddRange(forces.SelectMany(force => new[] { force.Drive, force.Reaction }).SelectMany(record => new[] { record.Force, record.Moment })
                .Concat(linked.Bodies(motions).SelectMany(body => new[] { body.Position, body.Velocity, body.TurnRate }))
                .SelectMany(vector => new[] { vector.X, vector.Y, vector.Z }));
            results.AddRange(forces.Zip(motions, (force, motion) => new MotorAtJoint(0.02, 0.05).NeededEffort(force.Effort, motion)));
        }
        var hash = Convert.ToHexString(SHA256.HashData(results.SelectMany(BitConverter.GetBytes).ToArray()));
        Assert.True(hash == "47A621B638B5B781F966B3F74900B6A5F09FF94D060A35DEA6D6896442A4A156", $"The results changed: {hash}");
    }
}
