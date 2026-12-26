using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;
using static Design.Tests.Mechanics.MotionInTimeTests;
using static Design.Tests.Mechanics.MotorTests;

namespace Design.Tests.Mechanics;

// The errors that the review of row S2.6 found: each one gave a false "good" or a false "refused".
public class MotorLimitsTests
{
    private const double Degree = SineCosine.Degree;

    private static JointOrder From(double first, double last, double duration) => JointOrder.Hold(first * Degree).GoTo(last * Degree, duration);

    // A force at the end of the arm, upright to it in the plane of the motion.
    private sealed class PushAtTheEnd(Func<double, double> force) : IForceSource
    {
        public int StateSize => 0;

        public void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, ReadOnlySpan<double> state, List<ForceRecord> forces)
        {
            if (force(time) is not 0 and var now)
                forces.Add(new(1, null, default, default, new(0, 0, 0.2 * now), null, null, null, "push", ValueState.Typed));
        }

        public void Advance(double time, double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state)
        {
        }
    }

    // A push of a few milliseconds, at once or little by little. The arm is late by more than 0.2 degrees, and the steps with no push would not see it.
    [Theory]
    [InlineData(0.1032, 0.003, 40, false)]
    [InlineData(0.1032, 0.003, 40, true)]
    public void A_Short_Push_Is_Seen(double at, double duration, double push, bool smooth)
    {
        double Force(double time)
        {
            var part = (time - at) / duration;
            return part is <= 0 or >= 1 ? 0 : smooth ? -push * 6 * part * (1 - part) : -push;
        }
        var motion = new MotionStep(Arm, [], [new PushAtTheEnd(Force)], motors: [Servo(JointOrder.Hold(0))]);
        var outside = smooth ? new OutsideTimes([], duration) : new OutsideTimes([at, at + duration], double.PositiveInfinity);
        // A lag needs more than two margins above the limit.
        var follow = Follow(motion, outside, 0.2, 0.04 * Degree, 0);
        Assert.InRange(follow.LargestLag / Degree, 0.2, 3);
        Assert.True(follow.Share > 1.5);
        Assert.Equal(Verdict.Refused, follow.Word(null, 0.1 * Degree));
    }

    // A number that somebody supposed, or that nobody confirmed, in the motor or in the mass.
    [Theory]
    [InlineData(ValueState.Typed, ValueState.Typed, Verdict.Good)]
    [InlineData(ValueState.Supposed, ValueState.Typed, Verdict.Depends)]
    [InlineData(ValueState.Typed, ValueState.Supposed, Verdict.Depends)]
    [InlineData(ValueState.Unconfirmed, ValueState.Typed, Verdict.NotVerified)]
    [InlineData(ValueState.Typed, ValueState.Unconfirmed, Verdict.NotVerified)]
    public void The_Weakest_Number_Decides(ValueState motor, ValueState mass, Verdict word)
    {
        var arm = Row(new(0, -9.81, 0), (JointKind.Pivot, At(0), new(new BodyMass(0.5, new(0.2, 0, 0), default), mass)));
        Assert.Equal(word, Follow(With(arm, Servo(From(0, 90, 1.5)) with { Status = motor }), OutsideTimes.None, 1.5, 0.1 * Degree, 0).Word(null, 0.5 * Degree));
    }

    // The motor brakes the arm that comes down. So the low friction is bad, and only the corner with the weak motor and no friction fails.
    [Fact]
    public void A_Low_Friction_Can_Be_The_Bad_Side()
    {
        LowHigh[] numbers = [new(0.9, 1, 1.1, ValueState.Sheet), new(0, 0.05, 0.1, ValueState.Sheet)];
        var runs = LowAndHighRuns.Of(numbers, values =>
        {
            var follow = Follow(With(Arm, Servo(From(90, -90, 6), values[0], values[1], stall: 1.1746)), OutsideTimes.None, 6, 0.05 * Degree, 90 * Degree);
            return new(follow.Word(0.05 * Degree, 0.05 * Degree), follow.Share!.Value);
        });
        Assert.Equal(Verdict.Depends, runs.Word);
        Assert.Equal([5], Enumerable.Range(0, runs.Runs.Count).Where(run => runs.Runs[run].Word == Verdict.Refused));
        Assert.Equal(1.0200, runs.Runs[5].Worst, 1e-4);
    }

    // With no uncertainty that somebody tried, no word is good.
    [Fact]
    public void One_Value_For_The_Two_Sides_Is_Not_Good()
    {
        Verdict Word(params LowHigh[] numbers) => LowAndHighRuns.Of(numbers, _ => new(Verdict.Good, 0.5)).Word;
        var spread = new LowHigh(0.9, 1, 1.1, ValueState.Sheet);
        Assert.Equal((Verdict.Good, Verdict.Depends, Verdict.Depends), (Word(spread), Word(spread, new(1, 1, 1, ValueState.Sheet)), Word()));
        Assert.Equal((Verdict.Good, Verdict.NotVerified), (Word([.. Enumerable.Repeat(spread, 10)]), Word([.. Enumerable.Repeat(spread, 11)])));
    }

    // The load of the arm against its formula at 40,000 instants: 0.2 to 16 turns, and a limit just below the highest effort.
    [Fact]
    public void The_Load_Of_The_Arm_Is_That_Of_Each_Instant()
    {
        const double moment = 9.81 * (0.0992 * 0.1 + 0.5 * 0.2), inertia = 0.0992 * ((0.04 + 0.0004) / 12 + 0.01) + 0.5 * 0.04 + 0.024;
        const int count = 40_000;
        var random = new Random(26);
        for (var i = 0; i < 8; i++)
        {
            var (first, turns, duration, friction) = (360 * random.NextDouble(), (i < 5 ? 2 : 16) * (0.1 + 0.9 * random.NextDouble()), 60 * (0.4 + random.NextDouble()), 0.1 * random.NextDouble());
            var order = From(first, first + 360 * turns, duration);
            var motor = Servo(order, friction: friction);
            var efforts = new double[count];
            var (highest, share) = (0.0, 0.0);
            for (var k = 0; k < count; k++)
            {
                var time = (k + 0.5) / count * duration;
                var (value, speed, acceleration) = order.Wanted(time, time)!.Value;
                var effort = moment * Math.Cos(value) + inertia * acceleration + friction;
                efforts[k] = Math.Abs(effort);
                highest = Math.Max(highest, Math.Abs(effort));
                share = Math.Max(share, Math.Abs(effort) / (effort > 0 ? motor.Line.Stall * (1 - speed / motor.Line.LastSpeed) : motor.Line.Stall));
            }
            var load = MotorLoad.Of(With(Arm, motor), OutsideTimes.None, duration, out _)![0]!;
            Assert.InRange(load.Highest, highest * (1 - 1e-7), highest * (1 + 1e-5));
            Assert.InRange(load.Share!.Value, share * (1 - 1e-7), share * (1 + 1e-5));
            Assert.Equal(load.Highest, load.Efforts.Max(part => Math.Abs(part.Effort)));

            // The longest time above a limit is never too short, and not longer than that of a limit that is 1/100 lower.
            double Longest(double limit)
            {
                var (longest, now) = (0, 0);
                foreach (var effort in efforts)
                    longest = Math.Max(longest, now = effort > limit ? now + 1 : 0);
                return (double)longest / count * duration;
            }
            var limit = highest * (0.8 + 0.18 * random.NextDouble());
            Assert.InRange(EffortInTime.LongestAbove(load.Efforts, limit), Longest(limit) - 2 * duration / count, Longest(limit - highest / 100) + 2 * duration / count);
        }
    }

    // The peak is between two of the 16 points of a third of the motion, and 16 turns have many peaks. The numbers are those of the review.
    [Fact]
    public void No_Peak_Hides_Between_Two_Points()
    {
        MotorLoad Load(double first, double turns, double duration, double stall, double friction) =>
            MotorLoad.Of(With(Arm, Servo(From(first, first + 360 * turns, duration), stall: stall, friction: friction)), OutsideTimes.None, duration, out _)![0]!;
        var load = Load(195, 3, 60, 10, 0.05);
        Assert.Equal((1.1294, 1.1294), (Math.Round(load.Highest, 4), Math.Round(load.Efforts.Max(part => Math.Abs(part.Effort)), 4)));
        Assert.InRange(Load(90, 16, 100, 1.4902, 0.05).Share!.Value, 1.046, 1.047);
    }

    // The arm comes to level and brakes until the end: the motor needs more to stay there than to come.
    [Fact]
    public void The_Last_Place_Is_Held_Also_When_The_Motion_Ends_There()
    {
        double? Share(JointOrder order, double end) =>
            MotorLoad.Of(With(Arm, new JointMotor(0, new(0.024, 0), SpeedLine.Of(1.074, 1000), order, ValueState.Typed)), OutsideTimes.None, end, out _)![0]!.Share;
        var hold = 1.0783152 / 1.074;
        Assert.Equal(hold, Share(From(-90, 0, 3), 4)!.Value, 1e-6);
        Assert.Equal(hold, Share(From(-90, 0, 3), 3)!.Value, 1e-6);
        // The first place too.
        Assert.Equal(hold, Share(From(0, -90, 3), 3)!.Value, 1e-6);
    }

    // The order releases the motor at the end: then the motor holds nothing, and its load is that of the motion. When another motor still holds, nobody knows its load.
    [Fact]
    public void A_Release_At_The_End_Holds_Nothing()
    {
        var order = From(0, 90, 1.5);
        Assert.Equal(Verdict.Good, Follow(With(Arm, Servo(order.Release(1))), OutsideTimes.None, 1.5, 0.02 * Degree, 0).Word(null, 0.1 * Degree));
        // The arm comes up to level: it needs more to stay there than to come.
        double Share(JointOrder up) =>
            MotorLoad.Of(With(Arm, new JointMotor(0, new(0.024, 0), SpeedLine.Of(1.074, 1000), up, ValueState.Typed)), OutsideTimes.None, 3, out _)![0]!.Share!.Value;
        var up = From(-90, 0, 3);
        Assert.InRange(Share(up.Release(1)), 0.5, Share(up) - 0.001);

        var two = Row(new(0, -9.81, 0), (JointKind.Pivot, At(0), new(new BodyMass(0.5, new(0.2, 0, 0), default), ValueState.Typed)),
            (JointKind.Pivot, At(0.4), new(new BodyMass(0.1, new(0.1, 0, 0), default), ValueState.Typed)));
        MotorLoad?[]? Loads(JointOrder second) => MotorLoad.Of(With(two, Servo(order), Servo(second) with { Joint = 1 }), OutsideTimes.None, 1.5, out _);
        Assert.NotNull(Loads(JointOrder.Hold(0)));
        Assert.Null(Loads(JointOrder.Hold(0).GoTo(0.1, 1.5).Release(1)));
    }

    // The load pulls the motor above its free speed. There, the motor brakes with its line or more, and never with less.
    [Fact]
    public void Above_Its_Free_Speed_A_Motor_Cannot_Brake_Less_Than_Its_Line()
    {
        var motor = new JointMotor(0, new(0, 0), SpeedLine.Of(200, 0.1), JointOrder.Hold(0).GoTo(0.2, 1), ValueState.Typed);
        // At 1.5 times the free speed, the line gives -100 N. At 3 times, it stays at the blocked effort.
        Assert.Equal((4, 1, 0.75, 1, double.PositiveInfinity), (Rounded(-25, 0.15), Rounded(-100, 0.15), Rounded(-150, 0.15), Rounded(200, -0.3), Rounded(0, 0.15)));
        Assert.Equal((0.5, 0.25), (Rounded(-100, 0.05), Rounded(50, 0)));
        double Rounded(double effort, double speed) => Math.Round(motor.Share(effort, speed)!.Value, 9);

        // 5 kg that 100 N pull, up to 0.3 m/s: the motor would have to brake with 100 N, and its line gives 200 N.
        var motion = With(Sliding(5, 20), motor);
        var follow = Follow(motion, OutsideTimes.None, 1, 3e-2, 0);
        Assert.InRange(follow.Share!.Value, 1.5, 2.5);
        Assert.True(follow.LagAtEnds > 0.01);
        Assert.Equal(Verdict.Refused, follow.Word(null, null));
        // A curve that ends says nothing after its last speed, also for a motor that brakes.
        Assert.Null((motor with { Line = new SpeedLine((0, 2), (0.1, 1)) }).Share(-1, 0.15));
    }
}
