using System.Security.Cryptography;
using Design.Electric;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;
using static Design.Tests.Mechanics.MotionInTimeTests;

namespace Design.Tests.Mechanics;

// The motor with its transmission and the driver that follows an order (row S2.6): the numbers of the cases MOT-08 to MOT-14, 23 to 26, 28, 32, 39, 40, 42, 46,
// 48 and 50. The words of the efforts are in MotorWordTests, and the search of the pieces is in GearedPushesTests.
public class MotorTests
{
    private const double Gravity = 9.81;
    private const double Degree = SineCosine.Degree;

    // A driver that wants this speed gives all that the motor has.
    private const double Fast = 1e4;

    private static JointOrder Turning(double speed) => JointOrder.Hold(0).Turn(speed, 1);

    internal static SpeedLine Constant(double effort) => new((0, effort), (2 * Fast, effort), (3 * Fast, 0));

    internal static JointMotor Motor(Transmission transmission, SpeedLine line, double rotor, JointOrder order, double friction = 0, int joint = 0)
    {
        var (side, atJoint) = transmission.AtJoint(line, rotor, friction);
        return new(joint, side, atJoint, order, ValueState.Typed);
    }

    internal static MotionStep With(LinkedParts linked, params JointMotor[] motors) => new(linked, [], [], motors: motors);

    private static StepResult Step(MotionStep motion, MotionState state, double step = 1e-6)
    {
        var parts = motion.Next(state, step, out var fault);
        Assert.Null(fault);
        return parts![^1];
    }

    private static double Acceleration(MotionStep motion, double speed = 0)
    {
        var step = Step(motion, Start([0], [speed]));
        return (step.End.Speeds[0] - step.Start.Speeds[0]) / (step.End.Time - step.Start.Time);
    }

    private static double[] Settle(MotionStep motion, MotionState start, double duration, double margin, Func<StepResult, double[]> numbers)
    {
        var settled = SettledMotion.Of(motion, start, [duration], duration, [.. Enumerable.Repeat(margin, numbers(Step(motion, start)).Length)], (step, all) => numbers(step).CopyTo(all, 0));
        Assert.Null(settled.Fault);
        return settled.Numbers!;
    }

    // Case MOT-08: a small motor of 12 V, 2 ohms and 0.02 N.m for each ampere.
    private static readonly MotorRow Small = new(12, 6, 0.12, 0, 600);
    private static readonly SpeedLine SmallLine = SpeedLine.Of(Small.StallTorque, Small.FreeSpeed);
    private const double SmallRotor = 1e-5;

    internal static LinkedParts Wheel(double inertia) => Row(default, (JointKind.Pivot, At(0), new(new(1, default, new(0, 0, inertia, 0, 0, 0)), ValueState.Typed)));

    [Fact]
    public void A_Motor_Alone_Speeds_Up_As_In_Case_MOT_08()
    {
        var motion = With(Wheel(0), Motor(new(1), SmallLine, SmallRotor, Turning(Fast)));
        MotionCase.Judge("MOT-08.json", new()
        {
            ["stall effort"] = SmallLine.Stall,
            ["speed with no load"] = Settle(motion, Start([0], [599.99]), 0.6, 1e-2, step => [step.End.Speeds[0]])[0],
            ["speed after 0.05 s"] = Settle(motion, Start([0]), 0.05, 1e-2, step => [step.End.Speeds[0]])[0],
        });
        Assert.Equal((2, 0.02, 0.02), (Small.Ohm, Small.TorquePerAmp, Small.VoltsPerSpeed));
    }

    // Cases MOT-09 and MOT-10: 5 kg on a drum with a radius of 20 mm, and a ratio of 30.
    private static Transmission Drum(double efficiency) => new(0.02 / 30, efficiency, efficiency);

    // The smallest effort, held for a moment, that this one can give.
    private static double Limit(Func<double, bool> isAbove) => LimitSearch.Smallest(0.01, isAbove)!.Value;

    [Fact]
    public void A_Hoist_Holds_And_Lifts_As_In_Case_MOT_09()
    {
        var load = Sliding(5, -Gravity);
        double Of(double effort) => Acceleration(With(load, Motor(Drum(1), Constant(effort), SmallRotor, Turning(Fast))));
        var hold = Limit(effort => Of(effort) > 0);
        MotionCase.Judge("MOT-09.json", new()
        {
            ["effort to hold"] = hold,
            ["current"] = hold / Small.TorquePerAmp,
            ["steady speed up"] = Settle(With(load, Motor(Drum(1), SmallLine, SmallRotor, Turning(Fast))), Start([0]), 3, 2e-9, step => [step.End.Speeds[0]])[0],
            ["acceleration at stall effort"] = Of(0.12),
        });
    }

    [Fact]
    public void A_Loss_Works_In_The_Two_Directions_In_Case_MOT_10()
    {
        var load = Sliding(5, -Gravity);
        MotionStep Of(double effort) => With(load, Motor(Drum(0.7), Constant(effort), SmallRotor, Turning(Fast)));
        MotionCase.Judge("MOT-10.json", new()
        {
            ["rises above"] = Limit(effort => Acceleration(Of(effort)) > 0),
            ["falls below"] = Limit(effort => Acceleration(Of(effort)) >= 0),
            ["height after 1 s with 0.1 N.m"] = Settle(Of(0.1), Start([0]), 1, 1e-8, step => [step.End.Values[0]])[0],
        });
    }

    [Fact]
    public void A_Screw_Has_The_Efficiencies_Of_Case_MOT_11()
    {
        var results = new Dictionary<string, double>();
        foreach (var lead in new[] { 2, 8 })
        {
            var screw = Transmission.ScrewWithFriction(lead * 1e-3, 7e-3, 0.2);
            var side = screw.AtJoint(Constant(1), 0, 0).Side;
            results[$"lead {lead} mm: efficiency"] = screw.Forward;
            results[$"lead {lead} mm: efficiency back"] = screw.Back;
            results[$"lead {lead} mm: effort to raise"] = side.NeededEffort(50, new(0, 1, 0)) * Math.Abs(screw.Ratio);
            results[$"lead {lead} mm: effort to {(lead == 2 ? "lower" : "hold back")}"] = Math.Abs(side.NeededEffort(50, new(0, -1, 0))) * Math.Abs(screw.Ratio);
            results[$"lead {lead} mm: friction where it begins to hold"] = Limit(friction => Transmission.ScrewWithFriction(lead * 1e-3, 7e-3, friction).Back <= 0);
            Assert.Equal(lead == 2, side.NeededEffort(50, default) == 0);
        }
        MotionCase.Judge("MOT-11.json", results);
        Assert.Throws<ArgumentException>(() => Transmission.ScrewWithFriction(0.02, 5e-3, 1));
    }

    [Fact]
    public void A_Screw_Goes_Down_Alone_As_In_Case_MOT_12()
    {
        var motion = With(Sliding(50 / Gravity, Gravity), Motor(Transmission.ScrewWithFriction(8e-3, 7e-3, 0.2), Constant(1), 1e-6, JointOrder.Hold(0).Release(1)));
        MotionCase.Judge("MOT-12.json", new()
        {
            ["acceleration down"] = Acceleration(motion),
            ["fall after 1 s"] = Settle(motion, Start([0]), 1, 1e-6, step => [step.End.Values[0]])[0],
        });
        // The screw of 2 mm holds alone, and nothing moves.
        Assert.Equal(0, Acceleration(With(Sliding(50 / Gravity, Gravity), Motor(Transmission.ScrewWithFriction(2e-3, 7e-3, 0.2), Constant(1), 1e-6, JointOrder.Hold(0).Release(1)))));
    }

    [Fact]
    public void A_Belt_Changes_The_Speed_As_In_Case_MOT_13()
    {
        var driven = Acceleration(With(Wheel(2e-4), Motor(Transmission.Belt(1, 3), Constant(0.02), 1e-5, Turning(Fast))));
        MotionCase.Judge("MOT-13.json", new()
        {
            ["inertia seen by the motor"] = 0.02 / (3 * driven),
            ["acceleration of the motor"] = 3 * driven,
            ["acceleration of the driven part"] = driven,
        });
    }

    // Case MOT-14. The friction of 12 N is on the carriage, after the loss of the screw: the motor side gives 24 N for it.
    private static MotionStep Carriage(JointOrder order) => With(Sliding(2), Motor(Transmission.Screw(8e-3, 0.5, 1), SpeedLine.Of(0.4, 750 / 60.0 * 2 * Math.PI), 0, order, 24 * 8e-3 / (2 * Math.PI)));

    private static readonly JointOrder CarriageOrder = JointOrder.Hold(0.04).GoTo(0.14, 0.5);

    [Fact]
    public void A_Carriage_Does_Not_Arrive_In_Case_MOT_14()
    {
        var (motors, _) = FollowedOrder.Of(Carriage(CarriageOrder), OutsideTimes.None, Start([0.04]), 0.5, 5e-5);
        MotionCase.Judge("MOT-14.json", new() { ["missing at 0.5 s"] = 1000 * motors![0]!.LagAtEnds },
            new Dictionary<string, string> { ["word"] = Verdicts.Token(motors[0]!.Word(null, null)) }, "steady speed", "place at 0.5 s", "arrival");
    }

    [Fact]
    public void A_Carriage_Has_The_Speed_Of_Case_MOT_14() => MotionCase.Judge("MOT-14.json", new()
    {
        ["steady speed"] = 1000 * Settle(Carriage(Turning(Fast)), Start([0]), 0.5, 1e-7, step => [step.End.Speeds[0]])[0],
    }, "missing at 0.5 s", "place at 0.5 s", "arrival", "word");

    [Fact]
    public void A_Carriage_Arrives_Late_In_Case_MOT_14()
    {
        // The carriage goes at its steady speed from 0.5 s to its brake. The second run starts at 0.9 s, on this line.
        var place = Settle(Carriage(CarriageOrder), Start([0.04]), 0.5, 2e-4, step => [step.End.Values[0]])[0];
        const double Steady = 0.0923605627316;
        var settled = SettledMotion.Of(Carriage(CarriageOrder), Start([place + 0.4 * Steady], [Steady]) with { Time = 0.9 }, [0.3], 0.3, [2e-2], (step, numbers) =>
            // A carriage that brakes evenly needs 2 * gap / speed to arrive.
            numbers[0] = step.End.Values[0] < 0.14 - 1e-5 && step.End.Speeds[0] > 0 ? step.End.Time + 2 * (0.14 - step.End.Values[0]) / step.End.Speeds[0] : numbers[0]);
        Assert.Null(settled.Fault);
        MotionCase.Judge("MOT-14.json", new()
        {
            ["place at 0.5 s"] = 1000 * place,
            ["arrival"] = settled.Numbers![0],
        }, "missing at 0.5 s", "steady speed", "word");
    }

    // Case MOT-23: an arm of 200 mm on the servo STS3215 at 7.4 V, from level to upright.
    private const double Stall = 1.9123;
    private const double Free = 312.5 * Degree;
    internal static readonly LinkedParts Arm = Row(new(0, -Gravity, 0), (JointKind.Pivot, At(0),
        new(new BodyMass(0.0992, new(0.1, 0, 0), new(0, 0, 0.0992 * (0.2 * 0.2 + 0.02 * 0.02) / 12, 0, 0, 0)) + new BodyMass(0.5, new(0.2, 0, 0), default), ValueState.Typed)));

    internal static JointMotor Servo(JointOrder order, double strength = 1, double friction = 0.05, double rotor = 0.024, int joint = 0, double stall = Stall) =>
        new(joint, new(rotor, friction), SpeedLine.Of(strength * stall, strength * Free), order, ValueState.Typed);

    private static JointOrder Up(double duration) => JointOrder.Hold(0).GoTo(Math.PI / 2, duration);

    private static MotorLoad LoadOf(MotionStep motion, double end, int joint = 0)
    {
        var loads = MotorLoad.Of(motion, OutsideTimes.None, end, out var fault);
        Assert.Null(fault);
        return loads![joint]!;
    }

    private static FollowedOrder Follow(LinkedParts linked, double end, double margin, params JointMotor[] motors) =>
        Follow(With(linked, motors), OutsideTimes.None, end, margin, [.. motors.Select(motor => motor.Order.Wanted(0, 0)!.Value.Value)]);

    internal static FollowedOrder Follow(MotionStep motion, OutsideTimes outside, double end, double margin, params double[] first)
    {
        var (follows, fault) = FollowedOrder.Of(motion, outside, Start(first), end, margin);
        Assert.Null(fault);
        return follows![^1]!;
    }

    private static double LagOfTheArm(double duration, double strength = 1, double friction = 0.05, double rotor = 0.024) =>
        Follow(Arm, duration, 0.01 * Degree, Servo(Up(duration), strength, friction, rotor)).LargestLag / Degree;

    [Fact]
    public void The_Arm_Of_Case_MOT_23_Follows_Its_Order()
    {
        var follow = Follow(Arm, 1, 0.01 * Degree, Servo(Up(1)));
        MotionCase.Judge("MOT-23.json", new()
        {
            ["level effort"] = Arm.Forces([default], [])[0].Effort,
            ["inertia about the joint"] = Arm.MassMatrix(Arm.Bodies([default]))[0, 0],
            ["1.5 s: largest share of the motor"] = 100 * LoadOf(With(Arm, Servo(Up(1.5))), 1.5).Share!.Value,
            ["1 s: largest share of the motor"] = 100 * follow.Share!.Value,
            ["1 s: largest lag"] = follow.LargestLag / Degree,
            ["1 s: lag at the planned end"] = follow.LagAtEnds / Degree,
        });
    }

    [Theory]
    [InlineData("no loss, no rotor", 0, 0)]
    [InlineData("rotor and friction", 0.024, 0.05)]
    public void The_Arm_Of_Case_MOT_24_Falls_With_No_Current(string name, double rotor, double friction)
    {
        var motion = With(Arm, Servo(JointOrder.Hold(0).Release(1), friction: friction, rotor: rotor));
        // The arm is down when its turn is -90 degrees. The step that contains the instant gives it, with a change of speed that is constant.
        var settled = SettledMotion.Of(motion, Start([0]), [0.45], 0.45, [2.6e-6, 6.6e-5], (step, numbers) =>
        {
            var (before, after) = (step.Start.Values[0] + Math.PI / 2, step.End.Values[0] + Math.PI / 2);
            if (before <= 0 || after > 0)
                return;
            var (first, change) = (-step.Start.Speeds[0], (step.Start.Speeds[0] - step.End.Speeds[0]) / (step.End.Time - step.Start.Time));
            var time = 2 * before / (first + Math.Sqrt(first * first + 2 * change * before));
            (numbers[0], numbers[1]) = (step.Start.Time + time, first + change * time);
        });
        Assert.Null(settled.Fault);
        var other = rotor == 0 ? "rotor and friction" : "no loss, no rotor";
        MotionCase.Judge("MOT-24.json", new() { [name + ": time"] = settled.Numbers![0], [name + ": speed"] = settled.Numbers[1] }, other + ": time", other + ": speed");
    }

    // Row S4.3: a wheel of 1 kg.m2 waits 1 s, then it goes 1 rad in 3 s and comes back. In the first third it speeds up by 0.5 rad/s2 and needs 0.5 N.m. The motor gives
    // 1 - speed / 0.8 N.m, so it is too weak above 0.4 rad/s, at 1.8 s, and its worst moment is at 0.5 rad/s, at 2 s. The way back is the same, and it does not count.
    [Fact]
    public void The_Load_Of_A_Motor_Has_Its_Instants()
    {
        var instants = LoadOf(With(Wheel(1), new JointMotor(0, new(0, 0), SpeedLine.Of(1, 0.8), JointOrder.Hold(0).Wait(1).GoTo(1, 3).GoTo(0, 3), ValueState.Typed)), 7).Instants;
        Assert.Equal((2.0, 1.0, 1.8), (Math.Round(instants.Share!.Value, 4), Math.Round(instants.Highest, 6), Math.Round(instants.Over!.Value, 4)));

        var strong = LoadOf(With(Wheel(1), new JointMotor(0, new(0, 0), SpeedLine.Of(2, 0.8), JointOrder.Hold(0).Wait(1).GoTo(1, 3), ValueState.Typed)), 4);
        Assert.Null(strong.Instants.Over);
    }

    // The leg of case MOT-25: three steps. The times are parts of one step.
    internal static readonly LinkedParts Leg = LinkedPartsTests.Leg(
        LinkedPartsTests.Bar(0.0496, 0.02) + new BodyMass(0.055, new(0.1, 0, 0), default), LinkedPartsTests.Bar(0.0496, 0.02));

    internal static JointMotor[] LegMotors(double duration, double strength = 1, double friction = 0.05, double rotor = 0.024, int steps = 3)
    {
        var step = duration / steps;
        var (hip, knee) = (JointOrder.Hold(-95 * Degree), JointOrder.Hold(-30 * Degree));
        for (var i = 0; i < steps; i++)
        {
            hip = hip.GoTo(-55 * Degree, step / 2).GoTo(-95 * Degree, step / 2);
            knee = knee.GoTo(-70 * Degree, step / 4).GoTo(-30 * Degree, step / 4).Wait(step / 2);
        }
        return [Servo(hip, strength, friction, rotor), Servo(knee, strength, friction, rotor, 1)];
    }

    // The duration is that of three steps. The load of the wanted motion is the same in each step, so one step gives it.
    private static double LegShare(double duration, double strength = 1, double friction = 0.05, double rotor = 0.024) =>
        LoadOf(With(Leg, LegMotors(duration / 3, strength, friction, rotor, 1)), duration / 3, 1).Share!.Value;

    private static double ShortestTime(double strength = 1, double friction = 0.05, double rotor = 0.024) =>
        LimitSearch.Smallest(4, duration => LegShare(duration, strength, friction, rotor) <= 1)!.Value;

    private static readonly string[] Leg25 =
    [
        "rotor 0.022: peak at the hip", "rotor 0.022: peak at the knee", "2.4 s: word", "shortest time, rotor 0.022", "shortest time, rotor 0.024", "shortest time, rotor 0.026",
        "2.4 s, rotor 0.024: the knee is 0.1 degree late at", "2.4 s, rotor 0.024: largest lag of the knee",
    ];

    private static void JudgeLeg(string name, double result) => MotionCase.Judge("MOT-25.json", new() { [name] = result }, [.. Leg25.Where(other => other != name)]);

    // The efforts that another motor left have the same bits as new ones, and those of another order, or of other parts, never count. The load of one joint alone is the load of this joint.
    [Fact]
    public void Kept_Efforts_Change_No_Load()
    {
        var kept = new KeptEfforts();
        var slow = LegMotors(4.5 / 3, steps: 1);
        // The two joints change their orders, so the instants stay the same.
        JointMotor[] turned = [slow[0] with { Order = slow[1].Order }, slow[1] with { Order = slow[0].Order }];
        JointMotor[] weak = [.. slow.Select(motor => motor with { Side = motor.Side with { RotorInertia = 0.03, Friction = 0.1 } })];
        var heavy = LinkedPartsTests.Leg(LinkedPartsTests.Bar(0.0992, 0.02), LinkedPartsTests.Bar(0.0992, 0.02));
        foreach (var (parts, motors) in new[] { (Leg, slow), (Leg, weak), (Leg, turned), (heavy, slow), (Leg, slow) })
        {
            double[] Loads(KeptEfforts? efforts, int? only) => [.. MotorLoad.Of(new MotionStep(parts, [], [], motors: motors, kept: efforts), OutsideTimes.None, 0.8, out _, default, only)!
                .OfType<MotorLoad>().SelectMany(load => new[] { load.Share!.Value, load.Highest, load.Instants.Highest, load.Instants.Over ?? -1 })];
            Assert.Equal(Loads(null, null), Loads(kept, null));
            var (all, alone) = (Loads(null, null), Loads(kept, 1));
            Assert.Equal(4, alone.Length);
            Assert.Equal(all[4], alone[0], 1e-5 * all[4]);
            Assert.Equal(all[5], alone[1], 1e-5 * all[5]);
        }
    }

    [Theory]
    [InlineData(0.022)]
    [InlineData(0.024)]
    [InlineData(0.026)]
    public void The_Leg_Of_Case_MOT_25_Needs_More_Time(double rotor) => JudgeLeg(FormattableString.Invariant($"shortest time, rotor {rotor}"), ShortestTime(rotor: rotor));

    private static double KneeOf25(double end, double margin, Func<double, StepResult, double, double> number)
    {
        var motors = LegMotors(2.4);
        var limits = motors.SelectMany(motor => motor.Order.Instants).Where(time => time > 0 && time < end).Append(end).Distinct().Order().ToArray();
        var settled = SettledMotion.Of(With(Leg, motors), Start([-95 * Degree, -30 * Degree]), limits, 1, [margin], (step, numbers) =>
            numbers[0] = number(numbers[0], step, motors[1].Lag(step)!.Value / Degree));
        Assert.Null(settled.Fault);
        return settled.Numbers![0];
    }

    // The lag at a motor that is too weak depends on how the driver catches up, and it settles slowly. The case accepts 0.4 degrees.
    [Fact]
    public void The_Knee_Of_Case_MOT_25_Comes_Late() => JudgeLeg("2.4 s, rotor 0.024: largest lag of the knee", KneeOf25(2.4, 2, (worst, _, lag) => Math.Max(worst, lag)));

    [Fact]
    public void The_Knee_Of_Case_MOT_25_Is_Late_At_Once() =>
        JudgeLeg("2.4 s, rotor 0.024: the knee is 0.1 degree late at", KneeOf25(0.1, 1e-3, (first, step, lag) => first == 0 && lag > 0.1 ? step.End.Time : first));

    // Case MOT-28: the same leg, 1.8 times slower, with 1,536 equal steps for each step of the leg.
    [Fact]
    public void The_Work_Of_The_Leg_Of_Case_MOT_28_Goes_Into_The_Friction()
    {
        var motion = With(Leg, LegMotors(2.4 * 1.8, rotor: 0.024));
        var state = Start([-95 * Degree, -30 * Degree]);
        var (friction, work) = (0.0, 0.0);
        // Two halves of a step of the leg are the same motion in the other direction only for the friction, so the work needs the whole step. The three steps are equal.
        const int Steps = 1536;
        for (var i = 0; i < Steps; i++)
        {
            foreach (var part in motion.Next(state with { Time = 1.44 * i / Steps }, 1.44 / Steps, out _)!)
            {
                (friction, work) = (friction - 3 * part.Work.Friction, work + 3 * part.Work.Motors);
                state = part.End;
            }
        }
        MotionCase.Judge("MOT-28.json", new() { ["work lost in friction"] = friction, ["work of the motors, 1,536 steps for each cycle"] = work });
    }

    [Fact]
    public void A_Motor_Turns_A_Load_Of_The_Air_As_In_Case_MOT_32()
    {
        const double Size = 0.2;
        var power = 1.4921860e-7 * 4 * Math.PI * Math.PI * 2 * Math.PI / (1.225 * Size * Size * Size * Size * Size);
        var motion = new MotionStep(Wheel(0), [], [new Propeller(1, Size, 0, power)], new ForceSourceTests.Wind(0), motors: [Motor(new(1), SpeedLine.Of(0.12, 1200), 2e-5, Turning(Fast))]);
        MotionCase.Judge("MOT-32.json", new()
        {
            ["motor: speed after 0.05 s"] = Settle(motion, Start([0]), 0.05, 1e-2, step => [step.End.Speeds[0]])[0],
            ["motor: steady speed"] = Settle(motion, Start([0], [622]), 0.6, 1e-3, step => [step.End.Speeds[0]])[0],
        }, "fall: speed after 2 s", "fall: distance after 2 s", "fall: limit speed");
    }

    // Case MOT-40: a screw that holds alone, and its motor lowers 5 kg.
    [Fact]
    public void A_Screw_That_Holds_Alone_Is_Lowered_Or_Jams_In_Case_MOT_40()
    {
        var screw = Transmission.ScrewWithFriction(2e-3, 7e-3, 0.2);
        MotionStep Of(double rotor, double effort) => With(Sliding(5, Gravity), Motor(screw, Constant(effort), rotor, Turning(Fast)));
        var side = screw.AtJoint(Constant(1), 1e-6, 0).Side;
        var steady = Limit(effort => Acceleration(Of(1e-6, effort), 0.001) > 0);
        Assert.Null(Of(5e-7, 0.03).Next(Start([0], [0.001]), 1e-5, out var fault));
        Assert.Equal(MotionFault.Jams, fault);
        var (follow, reason) = FollowedOrder.Of(With(Sliding(5, Gravity), Motor(screw, SmallLine, 5e-7, JointOrder.Hold(0).GoTo(0.01, 1))), OutsideTimes.None, Start([0]), 1, 1e-4);
        Assert.Equal((null, MotionFault.Jams), (follow, reason));
        MotionCase.Judge("MOT-40.json", new()
        {
            ["rotor 1e-6: seen as"] = side.RotorInertia,
            ["limit"] = 5 * -screw.Back,
            ["rotor 5e-7: seen as"] = screw.AtJoint(Constant(1), 5e-7, 0).Side.RotorInertia,
            ["constant descent: effort"] = -steady,
            ["with -0.03 N.m: acceleration"] = -Acceleration(Of(1e-6, 0.03), 0.001),
        }, new Dictionary<string, string> { ["rotor 5e-7: word"] = Verdicts.Token(follow?[0]!.Word(null, null) ?? Verdict.NotVerified) });
    }

    [Fact]
    public void The_Driver_Does_Not_Ring_In_Case_MOT_42()
    {
        double Lag(double duration, int steps, out int jumps)
        {
            var motor = Servo(Up(duration));
            var (motion, state) = (With(Arm, motor), Start([0]));
            var (lag, last) = (0.0, (double?)null);
            jumps = 0;
            for (var i = 0; i < steps; i++)
            {
                foreach (var part in motion.Next(state with { Time = duration * i / steps }, duration / steps, out _)!)
                {
                    jumps += last is { } before && Math.Abs(part.Motors[0] - before) > 0.6 ? 1 : 0;
                    (state, last) = (part.End, part.Motors[0]);
                }
                lag = Math.Max(lag, Math.Abs(motor.Order.Wanted(state.Time, state.Time)!.Value.Value - state.Values[0]));
            }
            return lag / Degree;
        }

        Lag(1, 1024, out var many);
        Assert.InRange(many, 0, 19);
        MotionCase.Judge("MOT-42.json", new()
        {
            ["1.5 s, 32 steps: lag"] = Lag(1.5, 32, out _),
            ["1.5 s, 64 steps: lag"] = Lag(1.5, 64, out _),
            ["1.5 s, 128 steps: lag"] = Lag(1.5, 128, out _),
        });
    }

    // The three uncertain numbers of the servo: its strength, its friction and its rotor.
    private static readonly LowHigh[] Spread =
    [
        new(0.9, 1, 1.1, ValueState.Sheet), new(0, 0.05, 0.1, ValueState.Sheet), new(0.022, 0.024, 0.026, ValueState.Sheet),
    ];

    [Fact]
    public void The_Spread_Of_The_Motor_Of_Case_MOT_39_Decides()
    {
        var runs = LowAndHighRuns.Of(Spread, numbers =>
        {
            var follow = Follow(Arm, 1, 0.01 * Degree, Servo(Up(1), numbers[0], numbers[1], numbers[2]));
            return new(follow.Word(null, null), follow.LargestLag / Degree);
        });
        MotionCase.Judge("MOT-39.json", new()
        {
            ["motor -10 %: lag"] = runs.Runs[1].Worst,
            ["motor +10 %: lag"] = runs.Runs[2].Worst,
            ["friction 0: lag"] = runs.Runs[3].Worst,
            ["friction 0.1: lag"] = runs.Runs[4].Worst,
            ["rotor 0.022: lag"] = runs.Runs[5].Worst,
            ["rotor 0.026: lag"] = runs.Runs[6].Worst,
            ["all bad: lag"] = runs.Runs[7 + 0b110].Worst,
            ["all good: lag"] = runs.Runs[7 + 0b001].Worst,
            ["all bad, 1.5 s: lag"] = LagOfTheArm(1.5, 0.9, 0.1, 0.026),
        }, new Dictionary<string, string> { ["word"] = Verdicts.Token(runs.Word) });
        Assert.Equal(0, runs.Decides);
        Assert.DoesNotContain(runs.Runs, run => run.Word == Verdict.Refused);
    }

    [Fact]
    public void A_Margin_Of_Zero_Is_Not_Good_In_Case_MOT_46()
    {
        var follow = Follow(Arm, 1.5, 0.01 * Degree, Servo(Up(1.5), stall: 1.669422876));
        MotionCase.Judge("MOT-46.json", new() { ["largest share of the motor"] = 100 * follow.Share!.Value }, new Dictionary<string, string> { ["word"] = Verdicts.Token(follow.Word(null, 0.1 * Degree)) });
        // With the motor of the sheet and an accepted delay, the same motion is good.
        Assert.Equal(Verdict.Good, Follow(Arm, 1.5, 0.01 * Degree, Servo(Up(1.5))).Word(null, 0.1 * Degree));
    }

    [Fact]
    public void The_Time_That_The_App_Writes_Is_Sufficient_In_Case_MOT_48()
    {
        double Shortest(double strength, double friction, double rotor) =>
            LimitSearch.Smallest(1, duration => LoadOf(With(Arm, Servo(Up(duration), strength, friction, rotor)), duration).Share <= 1)!.Value;
        var bad = Shortest(0.9, 0.1, 0.026);
        MotionCase.Judge("MOT-48.json", new()
        {
            ["shortest time, values of the sheet"] = Shortest(1, 0.05, 0.024),
            ["shortest time, all bad"] = bad,
            ["time that the app writes"] = LimitSearch.WrittenTime(bad),
        });
        Assert.InRange(LagOfTheArm(1.7, 0.9, 0.1, 0.026), 0, 0.5);
    }

    // The limits of the effort with no end, and with the smaller of the two rules for 2 s.
    private static readonly LowHigh NoEnd = MotorWordTests.WithSpread(0.4903325);
    private static readonly TimedLimit[] Timed = [new(new(1.306, null, 1.656, ValueState.Sheet), 2)];

    // The word of the leg in one run: the worst of the two motors, for the order and for the effort.
    // The duration is that of one step of the leg. The margin is the distance from the lag to the accepted 0.5 degrees, or less.
    private static LowAndHighRuns LegWord(double duration, double margin)
    {
        // The runs do not depend on each other: the test does them at the same time.
        var inputs = new List<double[]>();
        LowAndHighRuns.Of(Spread, numbers =>
        {
            inputs.Add(numbers);
            return default;
        });
        var runs = new Queue<RunWord>(inputs.AsParallel().AsOrdered().Select(numbers => LegRun(numbers, duration, margin)).ToList());
        return LowAndHighRuns.Of(Spread, _ => runs.Dequeue());
    }

    private static RunWord LegRun(double[] numbers, double duration, double margin)
    {
        var motion = With(Leg, LegMotors(duration, numbers[0], numbers[1], numbers[2], 1));
        var (follows, fault) = FollowedOrder.Of(motion, OutsideTimes.None, Start([-95 * Degree, -30 * Degree]), duration, margin * Degree);
        Assert.Null(fault);
        var efforts = MotorLoad.Of(motion, OutsideTimes.None, duration, out _)!.Select(load => EffortInTime.Word(load!.Efforts, load.Status, NoEnd, Timed, noEnd: false));
        return new(Verdicts.Worst([.. follows!.Select(follow => follow!.Word(null, 0.5 * Degree)), .. efforts]), follows!.Max(follow => follow!.Share!.Value));
    }

    [Fact]
    public void The_Shortest_Times_Of_The_Leg_Are_Those_Of_Case_MOT_50()
    {
        MotionCase.Judge("MOT-50.json", new()
        {
            ["shortest time, best values"] = ShortestTime(1.1, 0, 0.022),
            ["shortest time, bad values"] = ShortestTime(0.9, 0.1, 0.026),
        }, [.. Words50, "4.5 s, bad values: highest effort", "5.7 s, bad values: highest effort", "4.5 s: largest rotor with which the knee follows"]);
    }

    private static readonly string[] Words50 = ["2.4 s: word", "4.5 s: word", "5.7 s: word"];

    [Fact]
    public void The_Highest_Efforts_Of_The_Leg_Are_Those_Of_Case_MOT_50()
    {
        double Highest(double duration) => LoadOf(With(Leg, LegMotors(duration, 0.9, 0.1, 0.026)), duration, 1).Highest;
        MotionCase.Judge("MOT-50.json", new()
        {
            ["4.5 s, bad values: highest effort"] = Highest(4.5),
            ["5.7 s, bad values: highest effort"] = Highest(5.7),
            ["4.5 s: largest rotor with which the knee follows"] = LimitSearch.Largest(0.024, rotor => LegShare(4.5, 0.9, 0.1, rotor) <= 1)!.Value,
        }, [.. Words50, "shortest time, best values", "shortest time, bad values"]);
    }

    [Theory]
    [InlineData("2.4 s: word", 0.8, 3)]
    [InlineData("4.5 s: word", 1.5, 0.5)]
    [InlineData("5.7 s: word", 1.9, 0.5)]
    public void The_Effort_Of_The_Leg_Gives_The_Words_Of_Case_MOT_50(string name, double step, double margin)
    {
        string[] all =
        [
            "shortest time, best values", "shortest time, bad values", "4.5 s, bad values: highest effort", "5.7 s, bad values: highest effort", "4.5 s: largest rotor with which the knee follows",
            "2.4 s: word", "4.5 s: word", "5.7 s: word",
        ];
        var word = new Dictionary<string, string> { [name] = Verdicts.Token(LegWord(step, margin).Word) };
        MotionCase.Judge("MOT-50.json", [], word, [.. all.Where(other => other != name)]);
        if (name == "2.4 s: word")
            MotionCase.Judge("MOT-25.json", [], word, [.. Leg25.Where(other => other != name)]);
    }

    // A screw that holds alone, a hoist with a loss both ways, and a motor on a part that turns: each kind of order, the friction and the loss together.
    [Fact]
    public void The_Same_Motors_Give_The_Same_Numbers_Bit_For_Bit()
    {
        var linked = Row(new(0, 0, -Gravity),
            (JointKind.Slider, At(0), Point(5, default)), (JointKind.Pivot, At(0), Point(0.3, new(0.2, 0, 0.1))), (JointKind.Pivot, At(0.2), Point(0.2, new(0.1, 0.05, 0))));
        MotionStep Of(JointOrder second) => new(linked, [], [], motors:
        [
            Motor(Transmission.ScrewWithFriction(2e-3, 7e-3, 0.2), SmallLine, 1e-5, JointOrder.Hold(0).GoTo(0.01, 0.1).GoTo(0, 0.1), 1e-3),
            Servo(second, joint: 1),
            Motor(new Transmission(1 / 30.0, 0.8, 0.7), SmallLine, SmallRotor, JointOrder.Hold(0.1).GoTo(0.5, 0.07).Wait(0.1), 1e-3, 2),
        ]);
        var motion = Of(JointOrder.Hold(0).Turn(1, 0.1).Release(0.1));
        var numbers = new List<double>();
        var state = Start([0, 0, 0.1]);
        for (var i = 0; i < 200; i++)
        {
            var step = Step(motion, state, 1e-3);
            numbers.AddRange([.. step.End.Values, .. step.End.Speeds, .. step.Motors.OfType<double>(), step.Work.Motors, step.Work.Friction]);
            state = step.End;
        }
        var (follows, fault) = FollowedOrder.Of(Of(JointOrder.Hold(0).GoTo(0.2, 0.2)), OutsideTimes.None, Start([0, 0, 0.1]), 0.2, 0.01);
        Assert.Null(fault);
        numbers.AddRange(follows!.SelectMany(follow => new[] { follow!.LargestLag, follow.LagAtEnds, follow.StuckAtEnds, follow.Share!.Value }));
        var hash = Convert.ToHexString(SHA256.HashData(numbers.SelectMany(BitConverter.GetBytes).ToArray()));
        Assert.True(hash == "ED05FA7E7A1448088389066392EAEA113F078B3ACCC96090227FAFA3C36ADD34", $"The results changed: {hash}");
    }
}
