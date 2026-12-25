using System.Security.Cryptography;
using System.Text.Json;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Tests.Mechanics;

// The step in time, the springs and the halving of the step (row S2.4): the cases MOT-01 to MOT-03, MOT-06, MOT-07, MOT-18, MOT-19, MOT-29 to MOT-33 and
// AIR-09, a second calculation on random trees, and each reason for no number.
public class MotionInTimeTests
{
    internal const double Gravity = 9.81;
    private static readonly Vector3D Down = new(0, -Gravity, 0);
    internal static readonly UnitQuaternion NoTurn = new(1, 0, 0, 0);
    internal static readonly UnitQuaternion AlongX = UnitQuaternion.About(new(0, 1, 0), Math.PI / 2);
    internal static readonly LinkedPart Base = new(default, ValueState.Typed);

    internal static JointFrame At(double x, double y = 0, double z = 0) => new(new(x, y, z), NoTurn);

    internal static LinkedPart Point(double mass, Vector3D place, ValueState state = ValueState.Typed) => new(new(mass, place, default), state);

    // Parts in a row from the held one.
    internal static LinkedParts Row(Vector3D gravity, params (JointKind Kind, JointFrame InParent, LinkedPart Part)[] links) => new(
        [Base, .. links.Select(link => link.Part)],
        [.. links.Select((link, i) => new LinkedJoint($"joint {i}", link.Kind, i, i + 1, link.InParent, new(default, link.InParent.Turn)))], 0, At(0), gravity);

    // A mass that slides along x.
    internal static LinkedParts Sliding(double mass, double gravity = 0) => Row(new(gravity, 0, 0), (JointKind.Slider, new(default, AlongX), Point(mass, default)));

    // Points of 1 kg that hang at 1 m from each other. The angles are 0 when they hang down.
    internal static LinkedParts Pendulum(int count, double gravity = Gravity) => Row(new(0, -gravity, 0),
        [.. Enumerable.Range(0, count).Select(i => (JointKind.Pivot, At(0, i == 0 ? 0 : -1), Point(1, new(0, -1, 0))))]);

    internal static JointSpring Spring(double stiffness, double damping = 0, int joint = 0) => new(joint, stiffness, 0, damping, ValueState.Typed);

    internal static MotionState Start(double[] values, double[]? speeds = null, int memory = 0) => new(0, values, speeds ?? new double[values.Length], new double[memory]);

    private static StepResult Step(MotionStep motion, MotionState state, double step)
    {
        var parts = motion.Next(state, step, out var fault);
        Assert.Null(fault);
        return Assert.Single(parts!);
    }

    private static MotionState Run(MotionStep motion, MotionState state, double duration, int steps)
    {
        for (var i = 0; i < steps; i++)
            state = Step(motion, state, duration / steps).End;
        return state;
    }

    // The instants when a joint passes through 0: a shorter last step ends there.
    private static List<MotionState> Crossings(MotionStep motion, MotionState state, double step, int count, int joint = 0)
    {
        var found = new List<MotionState>();
        while (found.Count < count)
        {
            var next = Step(motion, state, step).End;
            if (state.Values[joint] * next.Values[joint] < 0)
            {
                var (low, high) = (0.0, step);
                for (var i = 0; i < 40; i++)
                {
                    var middle = (low + high) / 2;
                    (low, high) = Step(motion, state, middle).End.Values[joint] * state.Values[joint] > 0 ? (middle, high) : (low, middle);
                }
                found.Add(Step(motion, state, high).End);
            }
            state = next;
        }
        return found;
    }

    // From a crossing to the second one after it.
    private static double Period(MotionStep motion, MotionState start, double step, int joint = 0)
    {
        var crossings = Crossings(motion, start, step, 3, joint);
        return crossings[2].Time - crossings[0].Time;
    }

    private static SettledMotion Settle(MotionStep motion, MotionState start, double duration, double margin) => SettledMotion.Of(
        motion, start, [duration], duration, [.. start.Values.Select(_ => margin)], (step, numbers) => step.End.Values.CopyTo(numbers, 0));

    [Fact]
    public void A_Free_Fall_Of_Case_MOT_01_Is_Exact()
    {
        var end = Run(new(Sliding(1, -Gravity), [], []), Start([0]), 1, 8);
        MotionCase.Judge("MOT-01.json", new() { ["place after 1 s"] = end.Values[0], ["speed after 1 s"] = end.Speeds[0] });
    }

    [Fact]
    public void A_Spring_Of_Case_MOT_02_Keeps_Its_Energy()
    {
        var motion = new MotionStep(Sliding(1), [Spring(100)], []);
        var period = 2 * Math.PI / 10;
        MotionState After(int steps) => Run(motion, Start([0.01]), period, steps);
        double PeriodWith(int steps) => Period(motion, Start([0.01]), period / steps);
        var (coarse, fine) = (After(64), After(128));
        MotionCase.Judge("MOT-02.json", new()
        {
            // Half of the step has 4 times less error, so the two periods give the one of a step of 0.
            ["period"] = (4 * PeriodWith(1024) - PeriodWith(512)) / 3,
            ["energy after one period, 64 steps"] = 50 * coarse.Values[0] * coarse.Values[0] + motion.Kinetic(coarse),
            ["place after one period, 64 steps"] = coarse.Values[0] * 1000,
            ["place after one period, 128 steps"] = fine.Values[0] * 1000,
        });
        Assert.InRange(coarse.Speeds[0] / fine.Speeds[0], 3.6, 4.4);
    }

    [Fact]
    public void A_Damper_Of_Case_MOT_03_Takes_Energy()
    {
        var motion = new MotionStep(Sliding(1), [Spring(100, 2)], []);
        var period = 2 * Math.PI / Math.Sqrt(99);
        MotionCase.Judge("MOT-03.json", new()
        {
            ["ratio after one period"] = Run(motion, Start([0.01]), period, 256).Values[0] / 0.01,
            ["period"] = Period(motion, Start([0.01]), period / 256),
        });
    }

    [Fact]
    public void A_Pendulum_Swings_As_In_Case_MOT_06()
    {
        var pendulum = Pendulum(1);
        var motion = new MotionStep(pendulum, [], []);
        double PeriodFrom(double degrees) => Period(motion, Start([degrees * SineCosine.Degree]), 1.0 / 1024);
        var bottom = Crossings(motion, Start([90 * SineCosine.Degree]), 1.0 / 1024, 1)[0];
        MotionCase.Judge("MOT-06.json", new()
        {
            ["period, small swing"] = PeriodFrom(0.01),
            ["period from 5 degrees"] = PeriodFrom(5),
            ["period from 90 degrees"] = PeriodFrom(90),
            ["released level: speed at the bottom"] = Math.Abs(bottom.Speeds[0]),
            ["released level: effort in the rod at the bottom"] = pendulum.Forces([new(0, bottom.Speeds[0], 0)], [])[0].Reaction.Force.Length(),
        });
    }

    [Fact]
    public void A_Rod_Swings_As_In_Case_MOT_07()
    {
        var rod = Row(Down, (JointKind.Pivot, At(0), new(new(1, new(0, -0.5, 0), new(1.0 / 12, 0, 1.0 / 12, 0, 0, 0)), ValueState.Typed)));
        MotionCase.Judge("MOT-07.json", new() { ["period, small swing"] = Period(new(rod, [], []), Start([1e-4]), 1.0 / 2048) });
    }

    // In a small swing of one kind, the second rod moves by plus or minus the root of 2 times the first one.
    [Fact]
    public void A_Double_Pendulum_Swings_As_In_Case_MOT_18()
    {
        var motion = new MotionStep(Pendulum(2), [], []);
        double Speed(double ratio) => 2 * Math.PI / Period(motion, Start([1e-5, 1e-5 * (ratio - 1)]), 1.0 / 2048);
        MotionCase.Judge("MOT-18.json", new() { ["slow swing"] = Speed(Math.Sqrt(2)), ["fast swing"] = Speed(-Math.Sqrt(2)) });
    }

    // 0.7 s in many steps is not 0.7 s when the steps add up.
    [Fact]
    public void Each_End_Is_An_Instant_Of_The_Motion()
    {
        var instants = new HashSet<double>();
        SettledMotion.Of(new(Sliding(1, 1), [], []), Start([0]), [0.7, 1.7], 0.1, [0.01], (part, numbers) =>
        {
            instants.Add(part.Start.Time);
            numbers[0] = part.End.Values[0];
        });
        Assert.Equal(0.7, Assert.Single(instants, time => Math.Abs(time - 0.7) < 1e-9));
    }

    [Fact]
    public void A_Double_Pendulum_Falls_As_In_Case_MOT_19()
    {
        var settled = Settle(new(Pendulum(2), [], []), Start([2, 0]), 2, 2e-4);
        MotionCase.Judge("MOT-19.json", new() { ["first angle"] = settled.Numbers![0], ["second angle"] = settled.Numbers[1] });
    }

    // The limit is 32,768 steps in a second, so 0.066 s has 2,048 at most. The true number needs more.
    [Fact]
    public void A_Stiff_Spring_Of_Case_MOT_29_Has_No_False_Number()
    {
        var motion = new MotionStep(Sliding(1), [Spring(1e6)], []);
        var settled = Settle(motion, Start([1]), 0.066, 1e-3);
        Assert.Equal((null, MotionFault.NotSettled, 2048), (settled.Numbers, settled.Fault, settled.Steps));
        Assert.Null(motion.Next(Start([1]), 0.066 / 66, out var fault));
        Assert.Equal(MotionFault.TooFast, fault);
        MotionCase.Judge("MOT-29.json", new() { ["place, part of the start"] = Run(motion, Start([1]), 0.066, 8192).Values[0] });
    }

    // The pendulum of 1 kg hangs on a cart that slides level. It starts at 60 degrees, and its angle after 2 s settles within 0.1 degree.
    private static SettledMotion Cart(double mass, int faster = 1) => SettledMotion.Of(
        new(Row(Down * faster * faster, (JointKind.Slider, new(default, AlongX), Point(mass, default)), (JointKind.Pivot, At(0), Point(1, new(0, -1, 0)))), [], []),
        Start([0, 60 * SineCosine.Degree]), [2.0 / faster], 2, [SineCosine.Degree], (step, numbers) => numbers[0] = step.End.Values[1]);

    [Fact]
    public void A_Light_Cart_Of_Case_MOT_30_Needs_Small_Steps()
    {
        var (heavy, middle, light) = (Cart(1), Cart(0.1), Cart(0.01));
        MotionCase.Judge("MOT-30.json", new()
        {
            ["cart of 1 kg: steps in 2 s"] = heavy.Steps,
            ["cart of 0.1 kg: steps in 2 s"] = middle.Steps,
            ["cart of 0.01 kg: steps in 2 s"] = light.Steps,
            ["cart of 1 kg: angle"] = heavy.Numbers![0],
            ["cart of 0.01 kg: angle"] = light.Numbers![0],
        }, later: "cart of 0.001 kg: word");
    }

    // With a weight 64 times larger, the same motion takes 0.25 s, so the limit is 8,192 steps and the test is short. The cart of 1 kg has the same bits as
    // before. With 4 times the weight, the limit is the 32,768 steps of the case: the last change is the 1.5 degrees of the case, and the run takes 3 s.
    [Fact]
    public void The_Lightest_Cart_Of_Case_MOT_30_Has_No_Number()
    {
        Assert.Equal((Cart(1).Steps, Cart(1).Numbers![0]), (Cart(1, faster: 8).Steps, Cart(1, faster: 8).Numbers![0]));
        var lightest = Cart(0.001, faster: 8);
        Assert.Equal(8192, lightest.Steps);
        Assert.True(lightest.Changes[0] > SineCosine.Degree, $"{lightest.Changes[0]} {lightest.Fault}");
        MotionCase.Judge("MOT-30.json", new Dictionary<string, double>(), new Dictionary<string, string> { ["cart of 0.001 kg: word"] = lightest.Numbers is null ? "not-verified" : "good" },
            "cart of 1 kg: steps in 2 s", "cart of 0.1 kg: steps in 2 s", "cart of 0.01 kg: steps in 2 s", "cart of 1 kg: angle", "cart of 0.01 kg: angle");
    }

    [Fact]
    public void An_Arm_On_A_Turning_Spring_Rests_As_In_Case_MOT_31()
    {
        // The arm of 200 mm is level at the angle 0, and it goes down for a positive angle.
        var arm = Row(new(0, Gravity, 0), (JointKind.Pivot, At(0), Point(0.1, new(0.2, 0, 0))));
        var rest = Run(new(arm, [Spring(0.5, 0.09)], []), Start([0]), 5, 1024);
        MotionCase.Judge("MOT-31.json", new() { ["rest, below level"] = rest.Values[0] / SineCosine.Degree });
        Assert.Equal(0, rest.Speeds[0], 1e-12);
    }

    // The body falls along x in still air. The step gets the air as a medium and the drag as a source.
    [Fact]
    public void A_Body_Falls_In_The_Air_As_In_Case_MOT_32()
    {
        var motion = new MotionStep(Sliding(0.2976, Gravity), [], [new ForceSourceTests.DiscInTheWind(1, 2 * 0.00385875 / 1.225)], new ForceSourceTests.Wind(0));
        SettledMotion Fall(double duration) => SettledMotion.Of(motion, Start([0]), [duration], duration, [1e-3, 1e-3], (step, numbers) => (numbers[0], numbers[1]) = (step.End.Speeds[0], step.End.Values[0]));
        var fall = Fall(2);
        MotionCase.Judge("MOT-32.json", new()
        {
            ["fall: speed after 2 s"] = fall.Numbers![0],
            ["fall: distance after 2 s"] = fall.Numbers[1],
            ["fall: limit speed"] = Fall(40).Numbers![0],
        }, "motor: speed after 0.05 s", "motor: steady speed");
    }

    // A propeller of 9 inches on a held arm, then on a body of 0.3 kg that slides up and down. Its inertia is large, so one short step keeps its speed.
    [Fact]
    public void A_Propeller_Pushes_As_In_Case_MOT_33()
    {
        IForceSource[] air = [new Propeller(2, 9 * 0.0254, 0.1192, 0.0484)];
        LinkedPart blades = new(new(0.1, default, new(1, 1, 1, 0, 0, 0)), ValueState.Typed);
        var held = new MotionStep(Row(default, (JointKind.Fixed, At(0), Base), (JointKind.Pivot, At(0), blades)), [], air, new ForceSourceTests.Wind(0));
        var free = new MotionStep(Row(new(0, 0, -Gravity), (JointKind.Slider, At(0), Point(0.2, default)), (JointKind.Pivot, At(0), blades)), [], air, new ForceSourceTests.Wind(0));
        (double Thrust, double Torque, double Climb) Look(MotionStep motion, double turnsAMinute)
        {
            const double Short = 1e-5;
            var step = Step(motion, Start([0, 0], [0, turnsAMinute / 60 * 2 * Math.PI]), Short);
            return (-step.Forces[1].Reaction.Force.Z, (step.Start.Speeds[1] - step.End.Speeds[1]) / Short, step.End.Speeds[0]);
        }

        var (low, high) = (0.0, 10000.0);
        for (var i = 0; i < 40; i++)
            (low, high) = Look(free, (low + high) / 2).Climb > 0 ? (low, (low + high) / 2) : ((low + high) / 2, high);
        var arm = Look(held, 6026);
        MotionCase.Judge("MOT-33.json", new()
        {
            ["thrust"] = arm.Thrust,
            ["torque"] = arm.Torque,
            ["to hold 0.3 kg: speed"] = low,
            ["to hold 0.3 kg: torque"] = Look(free, low).Torque,
            ["to hold 0.3 kg: power"] = Look(free, low).Torque * low / 60 * 2 * Math.PI,
        });
    }

    // The step knows nothing about the wind. The change of the speed in a short step gives the four forces of the case, and the speed after 3 s has a
    // closed form: the difference from the wind is u / (1 + k u t / m).
    [Fact]
    public void The_Wind_Of_Case_AIR_09_Moves_A_Disc()
    {
        const double Mass = 0.05;
        var motion = new MotionStep(Sliding(Mass), [], [new ForceSourceTests.DiscInTheWind(1, ForceSourceTests.DiscSize)], new ForceSourceTests.Wind(10));
        double Force(double speed) => (Step(motion, Start([0], [speed]), 1e-6).End.Speeds[0] - speed) / 1e-6 * Mass;
        MotionCase.Judge("AIR-09.json", new()
        {
            ["disc still"] = Force(0),
            ["disc at the speed of the wind"] = Force(10),
            ["disc at 5 m/s against the wind"] = Force(-5),
            ["disc at 5 m/s with the wind"] = Force(5),
        });
        var rate = 1.225 / 2 * ForceSourceTests.DiscSize / Mass * 10;
        var settled = SettledMotion.Of(motion, Start([0]), [3], 3, [1e-4, 1e-4], (step, numbers) => (numbers[0], numbers[1]) = (step.End.Values[0], step.End.Speeds[0]));
        Assert.Equal(10 * 3 - 10 / rate * Math.Log(1 + rate * 3), settled.Numbers![0], 1e-5);
        Assert.Equal(10 - 10 / (1 + rate * 3), settled.Numbers[1], 1e-5);
        Assert.Equal(ValueState.Typed, settled.Status);
    }

    // Two sources with a memory, and one without a memory between them. The state goes into a file and comes back.
    [Fact]
    public void A_Memory_Gives_The_Same_Bits_After_A_Restore()
    {
        const double Delay = 0.2;
        var motion = new MotionStep(Row(default, (JointKind.Slider, new(default, AlongX), Point(1, default)), (JointKind.Slider, new(default, AlongX), Point(2, default))), [],
            [new LatePush(1, 3, Delay), new DragAndPush(1, default, 0, default, 1), new LatePush(2, 4, 2 * Delay)]);
        var start = Start([0, 0], memory: 2);
        var saved = JsonSerializer.Serialize(Run(motion, start, 0.5, 64));
        var (whole, restored) = (Run(motion, Run(motion, start, 0.5, 64), 0.5, 64), Run(motion, JsonSerializer.Deserialize<MotionState>(saved)!, 0.5, 64));
        Assert.Equal(JsonSerializer.Serialize(whole), JsonSerializer.Serialize(restored));
        Assert.Equal(0, start.Memory[0]);

        // Of 1 kg alone and of 2 kg: the second one goes on the first one, so it feels its own push, and the first one feels the two parts.
        double Speed(double size, double delay) => size * (1 - delay * (1 - Math.Exp(-1 / delay)));
        double Error(MotionState end) => end.Speeds[0] + end.Speeds[1] - Speed(4, 2 * Delay) / 2;
        Assert.Equal(0, Error(whole), 1e-4);
        Assert.InRange(Error(Run(motion, start, 1, 64)) / Error(whole), 3.6, 4.4);
        Assert.Equal(Speed(3, Delay), whole.Speeds[0], 2e-4);
    }

    // Some joints of each kind, in each direction, on any held part, with springs, dampers, a drag and a push that changes.
    internal static (LinkedParts Linked, MassPointJudge Judge, LinkedJoint[] Joints, LinkedPart[] Parts) Machine(Random random, int size, Vector3D gravity, int held)
    {
        var parts = Enumerable.Range(0, size).Select(_ => LinkedPartsTests.PartOf(random, 2)).ToArray();
        var joints = Enumerable.Range(1, size - 1).Select(part =>
        {
            var (kind, other, turned) = ((JointKind)((part + random.Next(2)) % 3), held == 0 && part > 1 ? random.Next(1, part) : random.Next(part), random.Next(2) == 0);
            var (inParent, inChild) = (LinkedPartsTests.FrameOf(random), LinkedPartsTests.FrameOf(random));
            var (parent, child) = turned ? (part, other) : (other, part);
            return (Joint: new LinkedJoint($"joint {part}", kind, parent, child, inParent.Frame, inChild.Frame), Points: new MassPointJudge.Joint(kind, parent, child, inParent.Matrix, inChild.Matrix));
        }).ToArray();
        var place = LinkedPartsTests.FrameOf(random);
        LinkedPart[] masses = [.. parts.Select(part => part.Part)];
        LinkedJoint[] links = [.. joints.Select(joint => joint.Joint)];
        return (new(masses, links, held, place.Frame, gravity), new([.. parts.Select(part => part.Points)], [.. joints.Select(joint => joint.Points)], held, place.Matrix, gravity), links, masses);
    }

    internal static double[] Numbers(Random random, LinkedJoint[] joints, double turn, double slide) =>
        [.. joints.Select(joint => joint.Kind == JointKind.Fixed ? 0 : LinkedPartsTests.Number(random, joint.Kind == JointKind.Pivot ? turn : slide))];

    [Fact]
    public void Random_Machines_Move_As_Their_Mass_Points()
    {
        var random = new Random(1619);
        for (var i = 0; i < 6; i++)
        {
            var (linked, judge, joints, _) = Machine(random, 2 + i % 4, LinkedPartsTests.VectorOf(random, 10), 1 + random.Next(1 + i % 4));
            JointSpring[] springs = [.. Enumerable.Range(0, joints.Length).Where(joint => joints[joint].Kind != JointKind.Fixed)
                .Select(joint => new JointSpring(joint, 30 * random.NextDouble(), LinkedPartsTests.Number(random, 0.5), random.NextDouble(), ValueState.Typed))];
            var spring = new SpringBetweenPoints(0, LinkedPartsTests.VectorOf(random, 0.3), 1 + i % 4, LinkedPartsTests.VectorOf(random, 0.3), 50, 0.1, 1);
            var drag = new DragAndPush(random.Next(2 + i % 4), LinkedPartsTests.VectorOf(random, 0.3), 0.1, LinkedPartsTests.VectorOf(random, 3), 3);
            var (values, speeds) = (Numbers(random, joints, 3, 0.3), Numbers(random, joints, 3, 1));
            var motion = new MotionStep(linked, springs, [spring, drag]);

            const double Margin = 0.01;
            var settled = Settle(motion, Start(values, speeds), 0.4, Margin);
            Assert.Null(settled.Fault);
            var expected = MotionJudge.Move(judge, (time, now, rates, places) =>
            {
                var efforts = new double[joints.Length];
                foreach (var (joint, stiffness, rest, damping, _) in springs)
                    efforts[joint] = stiffness * (rest - now[joint]) - damping * rates[joint];
                return (efforts, [spring.Push(places), drag.Push(time, places)]);
            }, values, speeds, 0.4, 60);
            var finer = Run(motion, Start(values, speeds), 0.4, 10 * (int)settled.Steps);
            for (var joint = 0; joint < joints.Length; joint++)
            {
                Assert.Equal(expected.Values[joint], settled.Numbers![joint], Margin / 10);
                Assert.Equal(finer.Values[joint], settled.Numbers[joint], Margin / 10);
                Assert.Equal(expected.Values[joint], finer.Values[joint], Margin / 500);
                Assert.Equal(expected.Speeds[joint], finer.Speeds[joint], Margin / 50);
            }
        }
    }

    // With no weight and no outside force, the energy stays, and so does the momentum along a first slider or about a first pivot. The two come from the
    // places of the parts, and not from the numbers of the joints. Their error becomes 4 times smaller with half of the step.
    [Fact]
    public void A_Machine_Alone_Keeps_Its_Energy_And_Its_Momentum()
    {
        var random = new Random(24);
        for (var i = 0; i < 8; i++)
        {
            var (linked, _, joints, parts) = Machine(random, 3 + i % 3, default, 0);
            if (joints[0].Kind == JointKind.Fixed)
                continue;
            var motion = new MotionStep(linked, [], []);
            (double Energy, double Momentum) Kept(MotionState state)
            {
                var bodies = linked.Bodies([.. state.Values.Zip(state.Speeds, (value, speed) => new JointMotion(value, speed, 0))]);
                var (parent, frame) = (bodies[joints[0].Parent], joints[0].InParent);
                if (joints[0].Parent != 0)
                    (parent, frame) = (bodies[0], joints[0].InChild);
                var (axis, place) = (parent.Turn * (frame.Turn * new Vector3D(0, 0, 1)), parent.Position + parent.Turn * frame.Position);
                var (energy, momentum) = (0.0, 0.0);
                for (var part = 1; part < parts.Length; part++)
                {
                    var (mass, centre, inertia) = parts[part].Mass;
                    var arm = bodies[part].Turn * centre;
                    var (speed, spin) = (bodies[part].Velocity + bodies[part].TurnRate.Cross(arm), inertia.TurnedBy(bodies[part].Turn) * bodies[part].TurnRate);
                    energy += (mass * speed.Dot(speed) + spin.Dot(bodies[part].TurnRate)) / 2;
                    momentum += axis.Dot(joints[0].Kind == JointKind.Slider ? speed * mass : (bodies[part].Position + arm - place).Cross(speed * mass) + spin);
                }
                return (energy, momentum);
            }
            var start = Start(Numbers(random, joints, 3, 0.3), Numbers(random, joints, 3, 1));
            var (first, coarse, fine) = (Kept(start), Kept(Run(motion, start, 0.5, 256)), Kept(Run(motion, start, 0.5, 512)));
            Assert.Equal(first.Energy, motion.Kinetic(start), 1e-13 * first.Energy);
            Assert.Equal(first.Energy, fine.Energy, 1e-4 * first.Energy);
            Assert.Equal(first.Momentum, fine.Momentum, 1e-4 * first.Energy);
            if (Math.Abs(fine.Energy - first.Energy) > 1e-9 * first.Energy)
                Assert.InRange((coarse.Energy - first.Energy) / (fine.Energy - first.Energy), 3.4, 4.6);
        }
    }

    // The numbers come from the test, one for each count of steps, so only the rule of the halving is at work. The margin is 1.
    [Theory]
    [InlineData(32, new[] { 5.0, 5, 5 })]
    [InlineData(32, new[] { 5, 5.3, 5.39 })]
    // The last change is above 1/10 of the margin.
    [InlineData(64, new[] { 5, 5.3, 5.41, 5.41 })]
    // The change does not decrease. One below 1/1000 of the margin is nothing.
    [InlineData(64, new[] { 5, 5.09, 5.17, 5.17 })]
    [InlineData(32, new[] { 5, 5.0005, 5.0014 })]
    // The change before is above the margin, so a small change can be an accident.
    [InlineData(128, new[] { 5, 5, 7, 7.01, 7.01 })]
    // The numbers never settle: they go back and forth.
    [InlineData(0, new[] { 5.0, 6 })]
    public void A_Number_Settles_When_Its_Change_Is_Small_And_Decreases(int expected, double[] numbers)
    {
        SettledMotion With(double duration, params Func<int, double>[] numbersOf) => SettledMotion.Of(new(Sliding(1), [], []), Start([0]), [duration], duration, [.. numbersOf.Select(_ => 1.0)], (step, results) =>
        {
            var run = 0;
            while (8 << run < duration / (step.End.Time - step.Start.Time) - 0.5)
                run++;
            for (var i = 0; i < results.Length; i++)
                results[i] = numbersOf[i](run);
        });
        double Of(int run) => expected == 0 ? numbers[run % 2] : numbers[Math.Min(run, numbers.Length - 1)];
        var settled = With(1.0 / 128, Of);
        Assert.Equal((expected == 0 ? 256 : expected, expected == 0 ? MotionFault.NotSettled : null), (settled.Steps, settled.Fault));
        Assert.Equal(expected == 0 ? null : [Of((int)Math.Log2(settled.Steps / 8))], settled.Numbers);
        Assert.Equal(Math.Abs(Of((int)Math.Log2(settled.Steps / 8)) - Of((int)Math.Log2(settled.Steps / 16))), Assert.Single(settled.Changes));

        // One number that settles does not help another one. The third run of 1/1024 s is at the limit, and a shorter motion has no number.
        Assert.Equal((settled.Steps, settled.Fault), (With(1.0 / 128, _ => 3, Of).Steps, With(1.0 / 128, _ => 3, Of).Fault));
        Assert.Equal((32, expected == 32), (With(1.0 / 1024, Of).Steps, With(1.0 / 1024, Of).Fault is null));
        Assert.Equal((0, MotionFault.TooFast), (With(1.0 / 1025, Of).Steps, With(1.0 / 1025, Of).Fault));
    }

    // A push of 10 N that goes back and forth 64 times in 1 s moves the mass. The middles of 8, 16 or 32 steps all fall on an instant when it is 0, so the
    // caller gives the shortest time. The place after 1 s is the push divided by the mass and by the rate.
    [Fact]
    public void A_Push_That_Vibrates_Is_Not_Lost()
    {
        const double Rate = 64 * 2 * Math.PI;
        var motion = new MotionStep(Sliding(1), [], [new DragAndPush(1, default, 0, new(10, 0, 0), Rate)]);
        SettledMotion With(double shortest) => SettledMotion.Of(motion, Start([0]), [1], shortest, [1e-3], (step, numbers) => numbers[0] = step.End.Values[0]);
        Assert.Equal(10 / Rate, With(1.0 / 64).Numbers![0], 1e-4);
        Assert.Equal(0, With(1).Numbers![0], 1e-9);
        Assert.Equal((null, MotionFault.TooFast), (With(1e-5).Numbers, With(1e-300).Fault));
    }

    // A push of 10 N on 1 kg starts at 0.505 s, inside a step of each run. The numbers settle on a false place if nobody gives this instant.
    [Fact]
    public void A_Push_That_Starts_In_A_Step_Needs_Its_Instant()
    {
        const double Begin = 0.505;
        var motion = new MotionStep(Sliding(1), [], [new Given(new(1, null, default, new(10, 0, 0), default, null, null, null, "push", ValueState.Typed), (time, _) => time > Begin ? 1 : 0)]);
        SettledMotion With(params double[] ends) => SettledMotion.Of(motion, Start([0]), ends, 1, [1e-3, 1e-3], (step, numbers) => (numbers[0], numbers[1]) = (step.End.Values[0], step.End.Speeds[0]));
        var right = With(Begin, 1);
        Assert.Equal(5 * (1 - Begin) * (1 - Begin), right.Numbers![0], 1e-12);
        Assert.Equal(10 * (1 - Begin), right.Numbers[1], 1e-12);
        Assert.Equal(5, With(1).Numbers![1], 1e-12);

        // Each part has its steps: 11 in the first one, 24 in the second one and 8 in the shortest one. The third run has 4 times more.
        Assert.Equal((11 + 24 + 8) * 4, SettledMotion.Of(new(Sliding(1), [], []), Start([0]), [0.13, 0.43, 0.53], 1, [1], (_, _) => { }).Steps);
        Assert.Equal(MotionFault.TooFast, SettledMotion.Of(new(Sliding(1), [], []), Start([0]), [1.0 / 1000, 2.01 / 1000], 1, [1], (_, _) => { }).Fault);
    }

    // A jet pushes back a body of 1 kg that has 1 m/s. Its push goes from 0 at 0.49 m to 30 N at 0.5 m, and back to 0 at 0.51 m. The caller must count this
    // time in the shortest part: with 1 s the steps jump over the jet.
    [Fact]
    public void A_Force_At_One_Place_Needs_Its_Shortest_Time()
    {
        var jet = new Given(new(1, null, default, new(-30, 0, 0), default, null, null, null, "jet", ValueState.Typed), (_, place) => Math.Max(0, 1 - Math.Abs(place.X - 0.5) / 0.01));
        SettledMotion With(double shortest) => SettledMotion.Of(new(Sliding(1), [], [jet]), Start([0], [1]), [1], shortest, [0.01], (step, numbers) => numbers[0] = step.End.Speeds[0]);
        Assert.Equal(Math.Sqrt(1 - 2 * 30 * 0.01), With(0.01 / 3).Numbers![0], 1e-4);
        Assert.Equal(1, With(1).Numbers![0]);
    }

    // A turning part makes whole turns in the steps of the first runs, so its weight seems constant. No false speed comes out: the energy gives the right one.
    [Fact]
    public void A_Fast_Turn_Does_Not_Settle_On_A_False_Speed()
    {
        SettledMotion Turn(double angle, double turns, double duration, double margin) => SettledMotion.Of(new(Pendulum(1), [], []), Start([angle], [turns * 2 * Math.PI]), [duration], duration,
            [margin, margin], (step, numbers) => (numbers[0], numbers[1]) = (step.End.Speeds[0], step.End.Values[0]));
        double Right(double angle, double turns, double at) => Math.Sqrt(4 * Math.PI * Math.PI * turns * turns + 2 * Gravity * (Math.Cos(at) - Math.Cos(angle)));
        var fast = Turn(1, 64, 0.25, 0.1);
        Assert.Equal(Right(1, 64, fast.Numbers![1]), fast.Numbers[0], 1e-3);
        Assert.InRange(fast.Steps, 64 * 16, 8192);
        var random = new Random(24);
        for (var i = 0; i < 10; i++)
        {
            var (angle, turns, duration) = (6 * random.NextDouble(), 5 + 100 * random.NextDouble(), 0.05 + 0.1 * random.NextDouble());
            if (Turn(angle, turns, duration, 0.05) is { Numbers: [var speed, var end] })
                Assert.Equal(Right(angle, turns, end), speed, 0.05);
        }

        // Two discs on one axis, where the limit is 392.7 rad/s. The turn of a part counts, and not the speed of its joint.
        var disc = new LinkedPart(new(1, default, new(0.01, 0.01, 0.01, 0, 0, 0)), ValueState.Typed);
        var discs = new MotionStep(Row(default, (JointKind.Pivot, At(0), disc), (JointKind.Pivot, At(0), disc)), [], []);
        foreach (var (inner, outer, expected) in new (double, double, MotionFault?)[] { (390, -780, null), (400, -400, MotionFault.TooFast), (200, 200, MotionFault.TooFast), (200, 190, null) })
        {
            discs.Next(Start([0, 0], [inner, outer]), 1e-3, out var fault);
            Assert.Equal(expected, fault);
        }
    }

    [Fact]
    public void A_Motion_With_No_Right_Number_Gives_Its_Reason()
    {
        void Without(MotionFault fault, MotionStep motion, MotionState start, double duration = 0.01, CancellationToken stop = default)
        {
            // More steps do not help the first two, so there is one run.
            var settled = SettledMotion.Of(motion, start, [duration], duration, [1], (step, numbers) => numbers[0] = step.End.Values[^1], stop);
            Assert.Equal((null, fault, ValueState.Unknown), (settled.Numbers, settled.Fault, settled.Status));
            Assert.Equal(fault is MotionFault.Stopped or MotionFault.UnknownValue, settled.Steps == 8);
        }
        ForceRecord Push(double size, ValueState state) => new(1, null, default, new(size, 0, 0), default, null, null, null, "push", state);
        MotionStep Pushed(ForceRecord record) => new(Sliding(1), [], [new Given(record)]);

        // The steps are too long for the spring or for the damper, also when the motion starts at rest.
        Without(MotionFault.TooFast, new(Sliding(1), [Spring(1e12)], []), Start([1]));
        Without(MotionFault.TooFast, new(Sliding(1), [Spring(0, 1e6)], []), Start([0], [1]));
        Without(MotionFault.TooFast, Pushed(Push(0, ValueState.Typed) with { Stiffness = new(1e12, 0, 0, 0, 0, 0) }), Start([0]));
        Without(MotionFault.TooFast, Pushed(Push(0, ValueState.Typed) with { Damping = new(1e6, 0, 0, 0, 0, 0) }), Start([0]));

        Without(MotionFault.AlmostNoMass, new(Sliding(0), [], []), Start([0]));
        Without(MotionFault.UnknownValue, new(Row(default, (JointKind.Slider, new(default, AlongX), Point(1, default, ValueState.Unknown))), [], []), Start([0]));
        Without(MotionFault.UnknownValue, new(Sliding(1), [Spring(1) with { Status = ValueState.Unknown }], []), Start([0]));
        Without(MotionFault.UnknownValue, Pushed(Push(0, ValueState.Unknown)), Start([0]));
        Without(MotionFault.UnknownValue, Pushed(Push(double.NaN, ValueState.Unknown)), Start([0]));
        Without(MotionFault.UnknownValue, new(Row(default, (JointKind.Slider, new(default, AlongX), Point(0, default, ValueState.Unknown))), [], []), Start([0]));
        foreach (var size in new[] { 1e12, 1e200, double.NaN, double.PositiveInfinity })
            Without(MotionFault.TooLarge, Pushed(Push(size, ValueState.Typed)), Start([0]));
        Without(MotionFault.TooLarge, Pushed(Push(0, ValueState.Typed) with { Damping = new(double.NaN, 0, 0, 0, 0, 0) }), Start([0]));
        Without(MotionFault.TooLarge, new(Sliding(1), [], []), Start([0], [double.NaN]));
        Without(MotionFault.TooLarge, new(Sliding(1), [], []), Start([2e6]));
        foreach (var angle in new[] { 1e7, double.NaN })
            Without(MotionFault.TooLarge, new(Pendulum(1), [], []), Start([angle]));
        Assert.Null(Pushed(Push(1e12, ValueState.Typed)).Next(Start([0]), 1e-3, out var tooLarge));
        Assert.Equal(MotionFault.TooLarge, tooLarge);
        Without(MotionFault.Stopped, new(Sliding(1), [], []), Start([0]), stop: new(true));

        // The cart of case MOT-30 with 10 mg: the energy of its fast jumps is false.
        var cart = Row(Down, (JointKind.Slider, new(default, AlongX), Point(1e-5, default)), (JointKind.Pivot, At(0), Point(1, new(0, -1, 0))));
        Without(MotionFault.Energy, new(cart, [], []), Start([0, 0.1]), 0.05);
    }

    // Gives one record at each instant, or a part of its force for the instant and the place of the body.
    private sealed class Given(ForceRecord record, Func<double, Vector3D, double>? part = null) : IForceSource
    {
        public int StateSize => 0;

        public void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, ReadOnlySpan<double> state, List<ForceRecord> forces)
        {
            if (part is null)
                forces.Add(record);
            else if (part(time, bodies[record.Body].Position) is not 0 and var now)
                forces.Add(record with { Force = record.Force * now });
        }

        public void Advance(double time, double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state)
        {
        }
    }

    // A part that nobody knows, bolted to the held part, moves nothing: the force that holds it has the state "unknown", and the motion has its own.
    [Fact]
    public void A_Motion_Has_The_Weakest_State_Of_What_Its_Joints_Feel()
    {
        var linked = new LinkedParts([Base, Point(1, default, ValueState.Published), Point(1, default, ValueState.Unknown)],
            [new("slider", JointKind.Slider, 0, 1, At(0), At(0)), new("bolt", JointKind.Fixed, 0, 2, At(0), At(0))], 0, At(0), Down);
        var step = Step(new(linked, [Spring(1) with { Status = ValueState.Chosen }], []), Start([0, 0]), 0.01);
        Assert.Equal((ValueState.Chosen, ValueState.Unknown), (step.Status, step.Forces[1].Reaction.Status));
        Assert.Equal(ValueState.Published, Step(new(linked, [], []), Start([0, 0]), 0.01).Status);
    }

    // A machine in balance does not move, and the rounding is not a fault: a spring and the weight, then two equal arms.
    [Fact]
    public void A_Machine_In_Balance_Stays()
    {
        var hanging = Settle(new(Sliding(3, Gravity), [Spring(700)], []), Start([3 * Gravity / 700]), 1, 1e-3);
        Assert.Equal(3 * Gravity / 700, hanging.Numbers![0], 1e-15);
        var scale = Row(Down, (JointKind.Pivot, At(0), new(new BodyMass(0.7, new(0.3, 0, 0), default) + new BodyMass(0.3, new(-0.7, 0, 0), default), ValueState.Typed)));
        Assert.Equal(0, Settle(new(scale, [], []), Start([0]), 1, 1e-3).Numbers![0], 1e-12);

        // Three pushes that hold each other, on a line that leans, and two masses on an arm that turns about their centre.
        var random = new Random(4);
        for (var i = 0; i < 20; i++)
        {
            var (push, first, second) = (LinkedPartsTests.VectorOf(random, 1e4), random.NextDouble() + 0.1, random.NextDouble() + 0.1);
            var (arm, lean) = (LinkedPartsTests.VectorOf(random, 0.5), new JointFrame(LinkedPartsTests.VectorOf(random, 0.4), UnitQuaternion.About(LinkedPartsTests.VectorOf(random, 1).Unit(), 1)));
            IForceSource[] pushes = [.. new[] { 1, -0.3, -0.7 }.Select(part => new Given(new(1, null, default, push * part, default, null, null, null, "push", ValueState.Typed)))];
            Assert.Equal(0, Settle(new(Row(default, (JointKind.Slider, lean, Point(1 + first, default))), [], pushes), Start([0]), 1, 1e-3).Numbers![0], 1e-9);
            var scales = Row(LinkedPartsTests.VectorOf(random, 10), (JointKind.Pivot, lean, Point(first, arm)), (JointKind.Fixed, At(0), Point(second, arm * (-first / second))));
            Assert.Equal(1, Settle(new(scales, [], []), Start([1, 0]), 1, 1e-3).Numbers![0], 1e-9);
        }
    }

    // A step of a motion that the closed form gives: the four works, the energy, and the effort of the spring and the damper as a force.
    [Fact]
    public void A_Step_Gives_Its_Efforts_And_Its_Works()
    {
        var motion = new MotionStep(Sliding(2, Gravity), [Spring(100, 3), Spring(50) with { Rest = 0.1 }], [new Given(new(1, null, default, new(7, 0, 0), default, null, null, null, "push", ValueState.Typed))]);
        var step = Step(motion, Start([0.2], [1]), 1e-3);
        var (value, speed) = ((step.Start.Values[0] + step.End.Values[0]) / 2, (step.Start.Speeds[0] + step.End.Speeds[0]) / 2);
        var effort = -100 * value - 3 * speed + 50 * (0.1 - value);
        Assert.Equal(effort, step.Forces[0].Effort, 1e-6);
        Assert.Equal(effort, step.Forces[0].Drive.Force.X, 1e-6);
        Assert.Equal((effort + 2 * Gravity + 7) / 2, (step.End.Speeds[0] - 1) / 1e-3, 1e-6);
        Assert.Equal(1e-3, step.End.Time);
        var move = step.End.Values[0] - 0.2;
        double[] works = [2 * Gravity * move, (effort + 3 * speed) * move, 7 * move, -3 * speed * move];
        Assert.All(works.Zip([step.Work.Weight, step.Work.Springs, step.Work.Outside, step.Work.Dampers]), pair => Assert.Equal(pair.First, pair.Second, 1e-8));
        Assert.Equal(works[0] + (100 * value + 50 * (value - 0.1) + 3 * speed + 7) * move, step.Work.Gross, 1e-8);
        Assert.Equal(step.End.Speeds[0] * step.End.Speeds[0], step.Kinetic, 1e-15);
        Assert.Equal(step.Kinetic - 1, works.Sum(), 1e-8);
    }

    // Two parts that nothing else holds push each other. With straight lines, the rule has a closed form, so a wrong matrix shows at once.
    [Fact]
    public void Two_Parts_That_Push_Each_Other_Follow_The_Rule_Exactly()
    {
        // A spring of 300 N/m and a damper between 1 kg and 3 kg. One step of the rule for the distance d and its speed w, with k and c for 1 kg.
        const double Time = 0.004;
        var (stiffness, damping) = (300 * (1 + 1.0 / 3), 5 * (1 + 1.0 / 3));
        LinkedParts Free(JointKind kind, BodyMass first, BodyMass second) => new([Base, new(first, ValueState.Typed), new(second, ValueState.Typed)],
            [new("first", kind, 0, 1, new(default, AlongX), new(default, AlongX)), new("second", kind, 2, 0, new(default, AlongX), new(default, AlongX))], 0, At(0), default);
        var state = Start([1, 0], [0.5, 0]);
        var motion = new MotionStep(Free(JointKind.Slider, new(1, default, default), new(3, default, default)), [], [new SpringBetweenPoints(1, default, 2, default, 300, 0.4, 5)]);
        var (distance, speed, taken) = (1 - 0.4, 0.5, 0.0);
        for (var i = 0; i < 50; i++)
        {
            var step = Step(motion, state, Time);
            var next = ((1 - Time / 2 * damping - Time * Time / 4 * stiffness) * speed - Time * stiffness * distance) / (1 + Time / 2 * damping + Time * Time / 4 * stiffness);
            var middle = (speed + next) / 2;
            taken = Time * middle * (-300 * (distance + Time / 2 * middle) - 5 * middle);
            (distance, speed, state) = (distance + Time * middle, next, step.End);

            // The second joint has its child on the held side, so its value has the other sign.
            Assert.Equal(distance + 0.4, state.Values[0] + state.Values[1], 1e-12);
            Assert.Equal(speed, state.Speeds[0] + state.Speeds[1], 1e-11);
            Assert.Equal(taken, step.Work.Outside, 1e-11);
        }

        // A brake that turns between 1 and 3 kg.m2, about the same axis.
        SymmetricMatrix One(double size) => new(size, size, size, 0, 0, 0);
        var brake = new MotionStep(Free(JointKind.Pivot, new(1, default, One(1)), new(1, default, One(3))), [], [new Brake(1, 2, 40)]);
        var part = Time / 2 * 40 * (1 + 1.0 / 3);
        var turned = Step(brake, Start([0, 0], [2, 1]), Time);
        Assert.Equal(3 * (1 - part) / (1 + part), turned.End.Speeds[0] + turned.End.Speeds[1], 1e-13);
        Assert.Equal(-40 * Time * 9 / (1 + part) / (1 + part), turned.Work.Outside, 1e-13);
    }

    private sealed class Brake(int body, int against, double damping) : IForceSource
    {
        public int StateSize => 0;

        public void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, ReadOnlySpan<double> state, List<ForceRecord> forces) => forces.Add(new(
            body, against, default, default, (bodies[body].TurnRate - bodies[against].TurnRate) * -damping, null, null, new(damping, damping, damping, 0, 0, 0), "brake", ValueState.Typed));

        public void Advance(double time, double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state)
        {
        }
    }

    // With no medium there is no air, so the disc keeps its speed.
    [Fact]
    public void A_Disc_In_The_Vacuum_Keeps_Its_Speed() =>
        Assert.Equal(7, Step(new(Sliding(1), [], [new ForceSourceTests.DiscInTheWind(1, 1)]), Start([0], [7]), 0.1).End.Speeds[0]);

    // The run of 8 steps is too long for the spring, so the 3 runs that agree are the ones of 16, 32 and 64 steps. Each of two springs is slow enough,
    // and the two together are not.
    [Fact]
    public void A_Run_That_Stops_Has_No_Number_To_Compare()
    {
        double Stiffness(double stepsInAPeriod) => 4 * Math.PI * Math.PI / stepsInAPeriod / stepsInAPeriod;
        SettledMotion With(params JointSpring[] springs) => Settle(new(Row(default, (JointKind.Slider, At(0), Point(1, default)), (JointKind.Slider, new(default, AlongX), Point(1e-9, default))), springs, []), Start([0, 0]), 8, 1);
        Assert.Equal(64, With(Spring(Stiffness(15))).Steps);
        Assert.Equal(32, With(Spring(Stiffness(17))).Steps);
        Assert.Equal(64, With(Spring(Stiffness(17)), Spring(1e-9 * Stiffness(17), joint: 1)).Steps);

        // The second run alone meets an instant with no force. The runs of 32, 64 and 128 steps are the 3 that agree. A number that is no number is refused.
        var broken = new MotionStep(Sliding(1), [], [new Given(new(1, null, default, new(double.NaN, 0, 0), default, null, null, null, "push", ValueState.Typed), (time, _) => time == 1.0 / 32 ? 1 : 0)]);
        Assert.Equal((128, null), (Settle(broken, Start([0]), 1, 1).Steps, Settle(broken, Start([0]), 1, 1).Fault));
        Assert.Equal(MotionFault.TooLarge, SettledMotion.Of(new(Sliding(1), [], []), Start([0]), [1.0 / 1024], 1, [1], (_, numbers) => numbers[0] = double.NaN).Fault);
    }

    [Fact]
    public void A_Step_With_A_Wrong_Input_Is_Refused()
    {
        var linked = Row(default, (JointKind.Slider, At(0), Point(1, default)), (JointKind.Fixed, At(0), Point(1, default)));
        foreach (var joint in new[] { -1, 1, 2 })
            Assert.Throws<ArgumentException>(() => new MotionStep(linked, [Spring(1, joint: joint)], []));
        foreach (var wrong in new[] { Spring(-1), Spring(1, -1), Spring(double.NaN), Spring(1, double.PositiveInfinity), Spring(1) with { Rest = double.NaN } })
            Assert.Throws<ArgumentException>(() => new MotionStep(linked, [wrong], []));
        var motion = new MotionStep(linked, [], [new LatePush(1, 1, 1)]);
        foreach (var state in new[] { Start([0], [0, 0], 1), Start([0, 0], [0], 1), Start([0, 0, 0], [0, 0], 1), Start([0, 0], [0, 0, 0], 1), Start([0, 0]), Start([0, 0], memory: 2) })
            Assert.Throws<ArgumentException>(() => motion.Next(state, 1, out _));
        foreach (var time in new[] { 0, -1, double.NaN })
        {
            Assert.Throws<ArgumentException>(() => motion.Next(Start([0, 0], memory: 1), time, out _));
            Assert.Throws<ArgumentException>(() => Settle(motion, Start([0, 0], memory: 1), time, 1));
        }
        Assert.Throws<ArgumentException>(() => Settle(motion, Start([0, 0], memory: 1), double.PositiveInfinity, 1));
        foreach (var shortest in new[] { 0, double.NaN })
            Assert.Throws<ArgumentException>(() => SettledMotion.Of(motion, Start([0, 0], memory: 1), [1], shortest, [1], (_, _) => { }));
        foreach (var ends in new double[][] { [], [1, 1], [2, 1] })
            Assert.Throws<ArgumentException>(() => SettledMotion.Of(motion, Start([0, 0], memory: 1), ends, 1, [1], (_, _) => { }));
    }

    // The same bits on each system: the pipeline runs this test on three of them, and its macOS is arm64 (ADR-0801 item 1).
    [Fact]
    public void The_Motion_Has_The_Same_Bits_On_Each_System()
    {
        JointFrame Frame(double number) => new(new(0.1 * number, 0.2, -0.05 * number), UnitQuaternion.About(new(number, 1, -2), 0.7 * number));
        LinkedPart Part(int number) => new(new(0.1 + 0.3 * number, new(0.03, 0.01 * number, -0.02), new(0.002, 0.003 * number, 0.0035, 0.0001, -0.0002, 0.0003)), ValueState.Typed);
        var linked = new LinkedParts([.. Enumerable.Range(0, 6).Select(Part)],
            [
                new("a", JointKind.Pivot, 0, 1, Frame(1), Frame(2)), new("b", JointKind.Slider, 1, 2, Frame(3), Frame(4)), new("c", JointKind.Pivot, 3, 2, Frame(5), Frame(6)),
                new("d", JointKind.Fixed, 2, 4, Frame(7), Frame(8)), new("e", JointKind.Pivot, 4, 5, Frame(9), Frame(10)),
            ], 1, Frame(13), Down);
        var motion = new MotionStep(linked, [Spring(20, 0.3), Spring(200, 2, 1), Spring(5, 0.1, 4)],
            [new SpringBetweenPoints(0, new(0.1, 0, 0), 5, new(0, 0.1, 0), 40, 0.2, 1), new LatePush(3, 2, 0.1), new ForceSourceTests.DiscInTheWind(5, 0.1)], new ForceSourceTests.Wind(4));
        var numbers = new List<double>();
        var state = Start([0.3, 0.05, -0.4, 0, 1], [1, 0.1, -2, 0, 0.5], 1);
        for (var i = 0; i < 200; i++)
        {
            var step = Step(motion, state, 0.002);
            numbers.AddRange([.. step.End.Values, .. step.End.Speeds, .. step.End.Memory, step.Kinetic, step.Work.Weight, step.Work.Springs, step.Work.Outside, step.Work.Dampers, step.Work.Gross]);
            numbers.AddRange(step.Forces.SelectMany(force => new[] { force.Drive.Force, force.Drive.Moment, force.Reaction.Force, force.Reaction.Moment }).SelectMany(vector => new[] { vector.X, vector.Y, vector.Z }));
            state = step.End;
        }
        var settled = Settle(motion, Start([0.3, 0.05, -0.4, 0, 1], memory: 1), 0.1, 0.01);
        numbers.AddRange([.. settled.Numbers!, .. settled.Changes, settled.Steps]);
        var hash = Convert.ToHexString(SHA256.HashData(numbers.SelectMany(BitConverter.GetBytes).ToArray()));
        Assert.True(hash == "7B9773586832CE6220EE93E8ADC6084E2329DA12D251CCCF91A0F15CDE51E83C", $"The results changed: {hash}");
    }
}
