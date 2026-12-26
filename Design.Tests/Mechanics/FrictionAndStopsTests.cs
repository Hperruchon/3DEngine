using System.Security.Cryptography;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Values;
using static Design.Tests.Mechanics.MotionInTimeTests;

namespace Design.Tests.Mechanics;

// The friction and the stops of the joints, and the solver of their pushes (row S2.5): the cases MOT-04, MOT-05, MOT-17, MOT-20 to MOT-22 and MOT-49, a
// second calculation on random trees, and each instant that the step must find.
public class FrictionAndStopsTests
{
    private const double Gravity = 9.81;

    private static JointFriction Friction(double hold, double slide, int joint = 0) => new(joint, hold, slide, ValueState.Typed);

    private static JointRange Range(double low, double high = double.PositiveInfinity, int joint = 0) => new(joint, low, high, ValueState.Typed);

    // The parts of each step of a motion.
    private static List<StepResult> Parts(MotionStep motion, MotionState state, double duration, int steps)
    {
        var all = new List<StepResult>();
        for (var i = 0; i < steps; i++)
        {
            var parts = motion.Next(state, duration / steps, out var fault);
            Assert.Null(fault);
            all.AddRange(parts!);
            state = all[^1].End;
        }
        return all;
    }

    private static MotionStep SpringOnTheGround => new(Sliding(1), [Spring(100)], [], null, [Friction(2, 2)]);

    [Fact]
    public void A_Spring_With_Friction_Stops_As_In_Case_MOT_04()
    {
        var parts = Parts(SpringOnTheGround, Start([0.1]), 1, 40);
        double[] turns = [.. parts.Where(part => part.Start.Speeds[0] != 0 && part.End.Speeds[0] == 0).Select(part => part.End.Values[0] * 1000)];
        Assert.Equal(2, turns.Length);
        MotionCase.Judge("MOT-04.json", new()
        {
            ["first turn"] = turns[0], ["second turn, where it stays"] = parts[^1].End.Values[0] * 1000, ["speed after the second turn"] = parts[^1].End.Speeds[0],
        });
        Assert.Equal(turns[1], parts[^1].End.Values[0] * 1000);
        // The spring pushes with 2 N to the left, and the friction holds it.
        Assert.Equal(2, parts[^1].Pushes[0], 1e-9);
    }

    [Fact]
    public void A_Block_On_The_Ground_Moves_As_In_Case_MOT_05()
    {
        static List<StepResult> Pushed(double force, double speed, double duration, int steps) =>
            Parts(new(Sliding(1, force), [], [], null, [Friction(0.3 * Gravity, 0.2 * Gravity)]), Start([0], [speed]), duration, steps);
        var thrown = Pushed(0, 1, 1, 7);
        MotionCase.Judge("MOT-05.json", new()
        {
            ["push 2.9 N: speed after 1 s"] = Pushed(2.9, 0, 1, 8)[^1].End.Speeds[0],
            ["push 3.0 N: speed after 1 s"] = Pushed(3, 0, 1, 8)[^1].End.Speeds[0],
            ["thrown at 1 m/s: distance"] = thrown[^1].End.Values[0] * 1000,
            ["thrown at 1 m/s: time"] = thrown.First(part => part.End.Speeds[0] == 0).End.Time,
            ["thrown at 1 m/s: energy lost"] = -thrown.Sum(part => part.Work.Friction),
        });
    }

    [Fact]
    public void An_Arm_That_Is_Level_Holds_As_In_Case_MOT_17()
    {
        static MotionStep Arm(double part) => new(LinkedPartsTests.Leg(LinkedPartsTests.Bar(0.1), LinkedPartsTests.Bar(0.1)), [], [], null,
            [Friction(part * 0.1962, part * 0.1962), Friction(part * 0.04905, part * 0.04905, 1)]);
        var held = Parts(Arm(1.01), Start([0, 0]), 10, 100);
        var first = Parts(Arm(0.99), Start([0, 0]), 1e-6, 1)[0].End;
        MotionCase.Judge("MOT-17.json", new()
        {
            ["1 % above: largest speed in 10 s"] = held.Max(part => part.End.Speeds.Max(Math.Abs)),
            ["1 % below: first acceleration of the hip"] = first.Speeds[0] / 1e-6,
            ["1 % below: first acceleration of the elbow"] = first.Speeds[1] / 1e-6,
        });
    }

    // The case counts the knee in the other direction, as in case 25: a positive knee bends against the hip.
    [Fact]
    public void A_Leg_With_Friction_Falls_As_In_Case_MOT_21()
    {
        var bar = LinkedPartsTests.Bar(0.0496, 0.02);
        var leg = new MotionStep(LinkedPartsTests.Leg(bar + new BodyMass(0.055, new(0.1, 0, 0), default), bar), [], [], null, [Friction(0.01, 0.01), Friction(0.01, 0.01, 1)]);
        var settled = SettledMotion.Of(leg, Start([1 - Math.PI / 2, 0.5]), [1], 1, [4e-4, 4e-4], (part, numbers) => part.End.Values.CopyTo(numbers, 0));
        Assert.Null(settled.Fault);
        MotionCase.Judge("MOT-21.json", new() { ["hip"] = settled.Numbers![0] + Math.PI / 2, ["knee"] = -settled.Numbers[1] });
    }

    // The arm of 200 mm falls from level on a stop below.
    private static List<StepResult> ArmOnAStop(int steps) =>
        Parts(new(Row(new(0, -Gravity, 0), (JointKind.Pivot, At(0), Point(0.5, new(0.2, 0, 0)))), [], [], null, null, [Range(-Math.PI / 2)]), Start([0]), 0.5, steps);

    [Fact]
    public void An_Arm_Falls_On_A_Stop_As_In_Case_MOT_22()
    {
        var parts = ArmOnAStop(400);
        var shock = Assert.Single(parts.SelectMany(part => part.Shocks));
        MotionCase.Judge("MOT-22.json", new()
        {
            ["speed at the stop"] = -shock.Speed, ["energy lost"] = shock.Lost, ["speed after the stop"] = parts[^1].End.Speeds[0],
        });
        Assert.Equal(-Math.PI / 2, parts[^1].End.Values[0]);
        // Straight down, the weight has no arm: the stop holds nothing.
        Assert.Equal(0, parts[^1].Pushes[0], 1e-12);
    }

    // The effort times the time of each part, with the friction that goes against the speed at each instant, is the change of the motion.
    [Fact]
    public void A_Cut_Step_Agrees_With_Its_Efforts_As_In_Case_MOT_49()
    {
        const double Step = 1.0 / 40;
        double SpringRest(double late)
        {
            var parts = Parts(SpringOnTheGround, Start([0.1]), 1, 40);
            var turn = parts.First(part => part.End.Speeds[0] == 0);
            var (from, to) = (turn.Start, turn.End);
            // A cut that is late goes on with the same acceleration.
            var (time, more) = (to.Time - from.Time, late * Step);
            var speed = -from.Speeds[0] / time * more;
            var place = to.Values[0] + speed * more / 2;
            var effort = -100 * (from.Values[0] + place) / 2 * (time + more) + 2 * time - 2 * more;
            return Math.Abs(effort - (speed - from.Speeds[0])) / (Step * 100 * 0.1);
        }
        var fall = ArmOnAStop(400);
        var hit = fall.Single(part => part.Shocks.Length > 0);
        var stop = hit.Shocks[0].Impulse;
        var weight = -0.5 * Gravity * 0.2 * Math.Cos((hit.Start.Values[0] + hit.End.Values[0]) / 2) * (hit.End.Time - hit.Start.Time);
        MotionCase.Judge("MOT-49.json", new()
        {
            ["case 22: effort times time of the stop"] = stop,
            ["case 4: rest of the check in the cut step"] = SpringRest(0),
            ["case 22: rest of the check in the cut step"] = (stop + weight - 0.02 * (hit.End.Speeds[0] - hit.Start.Speeds[0])) / 0.198,
        });
        Assert.Equal(0.004, SpringRest(0.01), 1e-4);
    }

    // Each random tree has frictions, stops and free joints. The list of all states has one answer, and it is the one of the solver.
    [Fact]
    public void The_Pushes_Are_The_One_Answer_Of_The_List_As_In_Case_MOT_20()
    {
        var random = new Random(1620);
        var (one, largest) = (0, 0.0);
        for (var i = 0; i < 3000; i++)
        {
            var count = 1 + i % 4;
            var (matrix, efforts) = Tree(random, count);
            PushRange[] ranges = [.. Enumerable.Range(0, count).Select(_ => random.Next(6) switch
            {
                0 => PushRange.Of(2 * random.NextDouble() - 1),
                1 => new(0, double.PositiveInfinity, 0, double.PositiveInfinity),
                2 => new(double.NegativeInfinity, 0, double.NegativeInfinity, 0),
                _ when 2 * random.NextDouble() is var most => new PushRange(-most, most, -most, most),
                _ => default,
            })];
            var answer = BoundedPushes.Of(matrix, efforts, ranges, new double[count], out var fault);
            Assert.Null(fault);

            var answers = Inverse(matrix);
            var states = LimitedMotionJudge.All(Times(answers, efforts), answers, [.. ranges.Select(range => (range.Low, range.High))], 0);
            var size = answer!.Moves.Concat(answer.Pushes).Max(Math.Abs);
            double Difference((double[] Pushes, double[] Moves, bool[] Held) state) =>
                state.Pushes.Zip(answer.Pushes).Concat(state.Moves.Zip(answer.Moves)).Max(pair => Math.Abs(pair.First - pair.Second)) / size;
            if (states.Count != 1 || !states[0].Held.Zip(answer.Held).All(pair => pair.First == pair.Second))
                continue;
            one++;
            largest = Math.Max(largest, Difference(states[0]));

            // A third way: the solver of the ground, that turns around the answer until its error is small.
            if (i % 10 != 0)
                continue;
            int[] rows = [.. Enumerable.Range(0, count).Where(joint => ranges[joint].Low != ranges[joint].High)];
            if (rows.Length == 0)
                continue;
            double[] known = [.. ranges.Select(range => range.Low == range.High ? range.Low : 0)];
            var free = Times(answers, [.. efforts.Zip(known, (effort, push) => effort + push)]);
            double Side(int joint) => double.IsNegativeInfinity(ranges[joint].Low) ? -1 : 1;
            var third = ContactSolver.Solve(Part(rows, (row, column) => Side(row) * Side(column) * answers[row, column]), [.. rows.Select(row => Side(row) * free[row])],
                [.. rows.Select(row => double.IsFinite(ranges[row].Low + ranges[row].High) ? new Push(PushKind.Bounded, ranges[row].High) : new Push(PushKind.OneSided))], ValueState.Typed);
            Assert.True(third.IsSolved);
            for (var row = 0; row < rows.Length; row++)
                Assert.Equal(answer.Pushes[rows[row]], Side(rows[row]) * third.Pushes[row], 1e-5 * Math.Max(1, size));
        }
        MotionCase.Judge("MOT-20.json", new() { ["trees with one answer that the solver finds"] = one, ["largest relative difference"] = largest });
    }

    // The matrix of a tree of masses that slide on each other: each joint feels the parts that it carries.
    private static (double[,] Matrix, double[] Efforts) Tree(Random random, int count)
    {
        int[] parents = [.. Enumerable.Range(0, count).Select(part => part == 0 ? -1 : random.Next(-1, part))];
        double[] masses = [.. parents.Select(_ => 0.05 + random.NextDouble())];
        Vector3D[] ways = [.. parents.Select(_ => LinkedPartsTests.VectorOf(random, 1).Unit())];
        bool Carries(int joint, int part) => part >= 0 && (part == joint || Carries(joint, parents[part]));
        var matrix = Part([.. Enumerable.Range(0, count)], (row, column) =>
            ways[row].Dot(ways[column]) * Enumerable.Range(0, count).Where(part => Carries(row, part) && Carries(column, part)).Sum(part => masses[part]));
        return (matrix, [.. parents.Select(_ => LinkedPartsTests.Number(random, 2))]);
    }

    private static double[,] Part(int[] rows, Func<int, int, double> number)
    {
        var matrix = new double[rows.Length, rows.Length];
        for (var row = 0; row < rows.Length; row++)
            for (var column = 0; column < rows.Length; column++)
                matrix[row, column] = number(rows[row], rows[column]);
        return matrix;
    }

    private static double[] Times(double[,] matrix, double[] numbers) =>
        [.. numbers.Select((_, row) => numbers.Select((number, column) => matrix[row, column] * number).Sum())];

    private static double[,] Inverse(double[,] matrix)
    {
        var count = matrix.GetLength(0);
        var inverse = new double[count, count];
        for (var column = 0; column < count; column++)
        {
            var lines = new double[count, count + 1];
            for (var row = 0; row < count; row++)
            {
                lines[row, count] = row == column ? 1 : 0;
                for (var other = 0; other < count; other++)
                    lines[row, other] = matrix[row, other];
            }
            var solved = LimitedMotionJudge.Solved(lines);
            for (var row = 0; row < count; row++)
                inverse[row, column] = solved[row];
        }
        return inverse;
    }

    // A push along x that changes with the time.
    private sealed class TimedPush(Func<double, double> force, int body = 1) : IForceSource
    {
        public int StateSize => 0;

        public void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, ReadOnlySpan<double> state, List<ForceRecord> forces) =>
            forces.Add(new(body, null, default, new(force(time), 0, 0), default, null, null, null, "timed push", ValueState.Typed));

        public void Advance(double time, double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state)
        {
        }
    }

    // The stop holds 1 kg against 3 N until the push of 10 N/s is larger, at 0.3 s. A stop that pulls would hold it for ever. The one step sees the instant.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void A_Stop_Lets_Go_At_The_Instant_When_It_Has_Nothing_To_Push(int side)
    {
        var motion = new MotionStep(Sliding(1, -3 * side), [], [new TimedPush(time => 10 * side * time)], null, null, [side > 0 ? Range(0) : Range(double.NegativeInfinity, 0)]);
        var parts = Parts(motion, Start([0]), 1, 1);
        Assert.Equal((2, 0), (parts.Count, parts[0].End.Speeds[0]));
        Assert.Equal(0.3, parts[0].End.Time, 1e-6);
        Assert.Equal(1.5 * side, parts[0].Pushes[0], 1e-5);
        Assert.Equal(side * 5 * 0.7 * 0.7, parts[1].End.Speeds[0], 1e-9);
    }

    // The push goes from -10 N to 10 N. The stop holds it at first, and then the friction of 3 N.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void A_Block_On_Its_Stop_Starts_At_The_Instant_When_Its_Friction_No_Longer_Holds(int side)
    {
        var parts = Parts(new(Sliding(1), [], [new TimedPush(time => side * (10 * time - 10))], null, [Friction(3, 2)], [side > 0 ? Range(0) : Range(double.NegativeInfinity, 0)]), Start([0]), 2, 1);
        Assert.Equal((2, 0), (parts.Count, parts[0].End.Speeds[0]));
        Assert.Equal(1.3, parts[0].End.Time, 1e-5);
        Assert.Equal(side * (5 * 0.7 * 0.7 + 0.7), parts[1].End.Speeds[0], 1e-5);
        Assert.Equal(-2 * side, parts[1].Pushes[0]);
    }

    // A block of 1 kg rests on the stop of its cart of 1 kg. With the friction at rest of the two, the block leaves its stop. With the friction in motion, the
    // cart is faster and its stop pushes the block: 9 N for 2 kg. The stop must push more than the friction in motion.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void A_Cart_That_Starts_Takes_The_Block_On_Its_Stop(int side)
    {
        var carts = Row(default, (JointKind.Slider, new(default, AlongX), Point(1, default)), (JointKind.Slider, new(default, AlongX), Point(1, default)));
        var part = Assert.Single(Parts(new(carts, [], [new TimedPush(_ => 6 * side), new TimedPush(_ => 3 * side, 2)], null, [Friction(5, 0), Friction(0.5, 0.5, 1)],
            [side > 0 ? Range(0, joint: 1) : Range(double.NegativeInfinity, 0, 1)]), Start([0, 0]), 1, 1));
        Assert.Equal((4.5 * side, 0, 1.5 * side), (part.End.Speeds[0], part.End.Speeds[1], part.Pushes[1]));
    }

    // The two ends of the step hold. The peak is above the hold value by one part in 10,000, and the friction is then two times smaller.
    [Theory]
    [InlineData(0.6794, 1)]
    [InlineData(0.6794, -1)]
    [InlineData(0.55, 1)]
    [InlineData(0.9, 1)]
    public void A_Peak_Inside_A_Step_Starts_The_Block(double peak, int side)
    {
        const double Hold = 2.9997;
        var motion = new MotionStep(Sliding(1), [], [new TimedPush(time => side * 3 * Math.Cos(2 * (time - peak)))], null, [Friction(Hold, Hold / 2)]);
        var settled = SettledMotion.Of(motion, Start([0]), [1.2], Math.PI / 4, [0.01], (part, numbers) => numbers[0] = part.End.Values[0]);
        var early = -Math.Acos(Hold / 3) / 2;
        var (late, time) = (1.2 - peak, 1.2 - peak - early);
        var place = 0.75 * (Math.Cos(2 * early) - Math.Cos(2 * late)) - 1.5 * Math.Sin(2 * early) * time - Hold / 4 * time * time;
        Assert.True(settled.Numbers is not null && place > 0.05, $"{settled.Fault} {place}");
        Assert.Equal(side * place, settled.Numbers[0], 1e-3);
    }

    // Two blocks in one step. The friction holds the first one also at the peak of its push. The second one starts 10 ms before the peak of its push.
    // With the last peak, the push changes its sign in the step. The one step sees each peak: it has a cut, or it says that it does not find the instant.
    [Theory]
    [InlineData(0.2)]
    [InlineData(0.55)]
    [InlineData(0.9)]
    public void One_Step_Sees_The_Peak_Of_A_Push(double peak)
    {
        TimedPush Push(int body, double top) => new(time => 3 - 3 * (time - top) * (time - top) * (1 - 0.3 * (time - top)), body);
        MotionStep Held(double hold) => new(Beside(2), [], [Push(1, 0.6), Push(2, peak)], null, [Friction(3.0001, 1), Friction(hold, 1, 1)]);
        Assert.True(HasACut(Held(2.9997), 1.2));
        Assert.False(HasACut(Held(3.0001), 1.2));
        var parts = Parts(Held(2.9997), Start([0, 0]), 1.2, 256);
        Assert.Equal(peak - 0.01, parts.First(part => part.End.Speeds[1] > 0).Start.Time, 1e-4);
    }

    private static bool HasACut(MotionStep motion, double step)
    {
        var parts = motion.Next(Start([0, 0]), step, out var fault);
        Assert.True(fault is null or MotionFault.Limits);
        return parts is not { Count: 1 };
    }

    // The speed of the block on the cart is near 4 t (1 - t). Its damper pulls the cart with 0.5 N at 0.5 s, and with almost nothing at the two ends.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void A_Damper_With_A_Peak_Inside_A_Step_Starts_The_Cart(int side)
    {
        var carts = Row(default, (JointKind.Slider, new(default, AlongX), Point(1, default)), (JointKind.Slider, new(default, AlongX), Point(1, default)));
        var push = new TimedPush(time => side * (4 - 8 * time + 2 * time * (1 - time)), 2);
        MotionStep Held(double hold) => new(carts, [new(1, 0, 0, 0.5, ValueState.Typed)], [push], null, [Friction(hold, hold)]);
        Assert.True(HasACut(Held(0.4), 1));
        Assert.False(HasACut(Held(0.7), 1));
    }

    // The speed is 1 - 8.5 t + 17 t^2, and it is the same at the two ends of the step. It comes to 0 two times, but the friction at rest holds from the first.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void A_Block_That_Stops_Inside_A_Step_Stays(int side)
    {
        var parts = Parts(new(Sliding(1), [], [new TimedPush(time => side * (34 * (time - 0.25) + 9))], null, [Friction(20, 9)]), Start([0], [side]), 0.5, 1);
        Assert.Equal((8.5 - Math.Sqrt(4.25)) / 34, parts[0].End.Time, 1e-9);
        Assert.Equal((2, 0, parts[0].End.Values[0]), (parts.Count, parts[1].End.Speeds[0], parts[1].End.Values[0]));
    }

    // It starts at once, and it turns back in the same step. Its speed is 3 t - 5 t^2 until 0.6 s. The push is then -2 N, and it grows.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void A_Block_Starts_And_Turns_Back_In_One_Step(int side)
    {
        var parts = Parts(new(Sliding(1), [], [new TimedPush(time => side * (4 - 10 * time))], null, [Friction(1, 1)]), Start([0]), 1, 1);
        Assert.Equal((2, 0), (parts.Count, parts[0].End.Speeds[0]));
        Assert.Equal(0.6, parts[0].End.Time, 1e-9);
        Assert.Equal(-1.2 * side, parts[1].End.Speeds[0], 1e-9);
    }

    // An order jumps between two steps. Its value at the instant of the jump is the one before or the one after.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Push_That_Jumps_Between_Two_Steps_Starts_The_Block_There(bool isEarly)
    {
        var parts = Parts(new(Sliding(1), [], [new TimedPush(time => time < 0.5 || time == 0.5 && !isEarly ? 2.9 : 4)], null, [Friction(3, 2)]), Start([0]), 1, 2);
        Assert.Equal([0, 1], parts.Select(part => part.End.Speeds[0]));
    }

    // A load swings on a cart, which its friction holds. It pulls the cart with m g sin q (3 cos q - 2 cos 0.8): this comes from its energy. An order pushes
    // the cart too, and it becomes smaller while the load pulls more.
    [Theory]
    [InlineData(0)]
    [InlineData(0.5)]
    public void A_Swinging_Load_Starts_Its_Cart(double fall)
    {
        var linked = Row(new(0, -Gravity, 0), (JointKind.Slider, new(default, AlongX), Point(1, default)), (JointKind.Pivot, At(0), Point(0.5, new(0, -0.2, 0))));
        double Order(double time) => fall * (0.5 - time);
        var parts = Parts(new(linked, [], [new TimedPush(Order)], null, [Friction(2.9, 2)]), Start([0, 0.8]), 0.5, 500);
        var start = parts.First(part => part.End.Speeds[0] != 0).Start;
        Assert.True(start.Time > 0.01, $"{start.Time}");
        var angle = start.Values[1];
        Assert.Equal(2.9, 0.5 * Gravity * Math.Sin(angle) * (3 * Math.Cos(angle) - 2 * Math.Cos(0.8)) + Order(start.Time), 1e-4);
    }

    // The damper of the second cart pulls the first one with 4 N.
    [Fact]
    public void A_Damper_Starts_The_Cart_That_Its_Friction_Holds()
    {
        List<StepResult> Carts(double hold) => Parts(new(Row(default, (JointKind.Slider, new(default, AlongX), Point(1, default)), (JointKind.Slider, new(default, AlongX), Point(1, default))),
            [new(1, 0, 0, 1, ValueState.Typed)], [], null, [Friction(hold, 1)]), Start([0, 0], [0, 4]), 0.1, 10);
        Assert.Equal(0, Carts(4.1)[^1].End.Speeds[0]);
        var first = Carts(3.9)[0];
        Assert.Equal((4 - 1) * 0.01, first.End.Speeds[0], 1e-3);
    }

    // Each block comes to rest after v s, at v^2 / 2 m, and all this is in one step.
    [Fact]
    public void One_Step_Has_Some_Cuts()
    {
        var parts = Parts(new(Beside(6), [], [], null, [.. Enumerable.Range(0, 6).Select(i => Friction(1, 1, i))]), Start(new double[6], [0, 1, 2, 3, 4, 5]), 6, 1);
        Assert.Equal(6, parts.Count);
        for (var i = 0; i < 6; i++)
        {
            Assert.Equal(0, parts[^1].End.Speeds[i]);
            Assert.Equal(i * i / 2.0, parts[^1].End.Values[i], 1e-9);
        }
    }

    // The numbers see each part of a step that is cut, and also the part of the shock.
    [Fact]
    public void The_Numbers_See_Each_Part()
    {
        var motion = new MotionStep(Sliding(1), [], [], null, [Friction(1, 1)], [Range(-1, 0.1)]);
        var settled = SettledMotion.Of(motion, Start([0], [1]), [1], 1, [0.01, 0.01], (part, numbers) =>
        {
            numbers[0] += part.End.Time - part.Start.Time;
            numbers[1] += part.Shocks.Sum(shock => shock.Speed);
        });
        Assert.Equal(1, settled.Numbers![0], 1e-12);
        Assert.Equal(Math.Sqrt(0.8), settled.Numbers[1], 1e-9);
    }

    private static LinkedParts Beside(int count) => new([Base, .. Enumerable.Range(0, count).Select(_ => Point(1, default))],
        [.. Enumerable.Range(0, count).Select(i => new LinkedJoint($"mass {i}", JointKind.Slider, 0, i + 1, new(default, AlongX), At(0)))], 0, At(0), default);

    // A mass goes up and comes back in one step. Its highest place is 1 nm above the stop, or 1 nm below it.
    [Fact]
    public void A_Stop_Just_Below_The_Highest_Place_Is_Seen_In_One_Step()
    {
        List<StepResult> Thrown(double stop) => Parts(new(Sliding(1, -10), [], [], null, null, [Range(double.NegativeInfinity, stop)]), Start([0], [2]), 0.5, 1);
        var hit = Thrown(0.2 - 1e-9);
        var shock = Assert.Single(hit.SelectMany(part => part.Shocks));
        Assert.Equal(Math.Sqrt(2e-8), shock.Speed, 1e-9);
        Assert.Equal(-shock.Speed, shock.Impulse, 1e-12);
        Assert.Equal(-10 * (0.5 - shock.Time), hit[^1].End.Speeds[0], 1e-9);
        Assert.Empty(Thrown(0.2 + 1e-9).SelectMany(part => part.Shocks));
    }

    // Two carts, one on the other: 1 kg, then 2 kg. The first one comes to its stop at 3 m/s.
    [Fact]
    public void A_Shock_Moves_The_Cart_That_Its_Friction_Held()
    {
        var carts = Row(default, (JointKind.Slider, new(default, AlongX), Point(1, default)), (JointKind.Slider, new(default, AlongX), Point(2, default)));
        var loose = Parts(new(carts, [], [], null, [Friction(8, 6, 1)], [Range(-1, 0.1)]), Start([0, 0], [3, 0]), 2, 4);
        var shock = Assert.Single(loose.SelectMany(part => part.Shocks));
        Assert.Equal((0, 0.1), (shock.Joint, loose[^1].End.Values[0]));
        Assert.Equal((3, -3, 4.5), (shock.Speed, shock.Impulse, shock.Lost));
        Assert.Equal(3, loose.First(part => part.Shocks.Length > 0).End.Speeds[1], 1e-12);
        // 6 N stop 2 kg at 3 m/s in 1.5 m.
        Assert.Equal(1.5, loose[^1].End.Values[1], 1e-9);
        Assert.Equal(-9, loose.Sum(part => part.Work.Friction), 1e-9);

        // A fixed part has the speed of its cart.
        var fixedLoad = Row(default, (JointKind.Slider, new(default, AlongX), Point(1, default)), (JointKind.Fixed, At(0.1), Point(2, default)));
        Assert.Equal(-9, Parts(new(fixedLoad, [], [], null, null, [Range(-1, 0.1)]), Start([0, 0], [3, 0]), 1, 1).SelectMany(part => part.Shocks).Single().Impulse, 1e-9);
        Assert.Throws<ArgumentException>(() => new MotionStep(fixedLoad, [], [], null, [Friction(1, 1, 1)]));

        // The second cart is on its own stop: the two stop, and the stop of the first cart feels the two.
        var both = Parts(new(carts, [], [], null, null, [Range(-1, 0.1), Range(-1, 0, 1)]), Start([0, 0], [3, 0]), 1, 1);
        Assert.Equal([(0, -9.0), (1, -6.0)], both.SelectMany(part => part.Shocks).Select(hit => (hit.Joint, Math.Round(hit.Impulse, 9))));
        Assert.Equal([0, 0], both[^1].End.Speeds);
        Assert.Equal(-13.5, both.Sum(part => part.Work.Shocks), 1e-9);
    }

    // A spring whose end goes at 0.1 m/s pulls 1 kg. The block waits until 3 N, slides, and stays again when the spring gives 2 x 2 - 3 = 1 N.
    [Fact]
    public void A_Block_Sticks_And_Slips()
    {
        var parts = Parts(new(Sliding(1), [Spring(100)], [new TimedPush(time => 10 * time)], null, [Friction(3, 2)]), Start([0]), 1, 1000);
        var stops = parts.Where(part => part.Start.Speeds[0] != 0 && part.End.Speeds[0] == 0).Select(part => part.End).ToList();
        Assert.Equal(0.3, parts.First(part => part.End.Speeds[0] != 0).Start.Time, 1e-9);
        // From the start, 0.01 m and 0.1 m/s: the spring comes back to this speed after an angle of 2 (180 - 45) degrees.
        Assert.Equal(0.3 + 1.5 * Math.PI / 10, stops[0].Time, 1e-5);
        Assert.Equal(1, 10 * stops[0].Time - 100 * stops[0].Values[0], 1e-4);
        Assert.Equal(stops[0].Time + 0.2, parts.First(part => part.Start.Time > stops[0].Time && part.End.Speeds[0] != 0).Start.Time, 1e-5);
    }

    // Ten masses on the ground stop one after the other: one long step has too many cuts, and it gives no number.
    [Fact]
    public void A_Step_With_Too_Many_Cuts_Has_No_Number()
    {
        var motion = new MotionStep(Beside(10), [], [], null, [.. Enumerable.Range(0, 10).Select(i => Friction(1, 1, i))]);
        var start = Start(new double[10], [.. Enumerable.Range(0, 10).Select(i => 1.0 + i)]);
        Assert.Null(motion.Next(start, 100, out var fault));
        Assert.Equal(MotionFault.Limits, fault);
        var end = Parts(motion, start, 100, 200)[^1].End;
        Assert.All(end.Speeds, speed => Assert.Equal(0, speed));
    }

    [Fact]
    public void A_Joint_Between_Two_Equal_Stops_Stays()
    {
        var parts = Parts(new(Sliding(1, 5), [], [], null, null, [Range(0.2, 0.2)]), Start([0.2]), 1, 2);
        Assert.Equal((0.2, 0, -5), (parts[^1].End.Values[0], parts[^1].End.Speeds[0], parts[^1].Pushes[0]));
    }

    [Fact]
    public void A_Friction_Or_A_Stop_That_Nobody_Knows_Gives_No_Number()
    {
        foreach (var motion in new MotionStep[]
        {
            new(Sliding(1), [], [], null, [new(0, 1, 1, ValueState.Unknown)]), new(Sliding(1), [], [], null, null, [new(0, -1, 1, ValueState.Unknown)]),
            new(Row(default, (JointKind.Slider, At(0), Point(1, default, ValueState.Unknown))), [], [], null, [Friction(1, 1)]),
        })
        {
            Assert.Null(motion.Next(Start([0]), 0.1, out var fault));
            Assert.Equal(MotionFault.UnknownValue, fault);
        }
        var assumed = new MotionStep(Sliding(1), [], [], null, [new(0, 1, 1, ValueState.Supposed)]);
        Assert.Equal(ValueState.Supposed, Parts(assumed, Start([0]), 0.1, 1)[0].Status);
    }

    [Fact]
    public void A_Wrong_Friction_Or_Stop_Is_Refused()
    {
        foreach (var friction in new[] { Friction(1, 2), Friction(-1, -1), Friction(double.PositiveInfinity, 1), Friction(double.NaN, 1), Friction(1, 1, 1), Friction(1, 1, -1) })
            Assert.Throws<ArgumentException>(() => new MotionStep(Sliding(1), [], [], null, [friction]));
        foreach (var range in new[] { Range(1, 0), Range(double.NaN), Range(double.PositiveInfinity), Range(double.NegativeInfinity, double.NegativeInfinity), Range(0, 1, 1) })
            Assert.Throws<ArgumentException>(() => new MotionStep(Sliding(1), [], [], null, null, [range]));
        Assert.Throws<ArgumentException>(() => new MotionStep(Sliding(1), [], [], null, [Friction(1, 1), Friction(2, 2)]));
        var stops = new MotionStep(Sliding(1), [], [], null, null, [Range(0, 1)]);
        foreach (var start in new[] { Start([-1e-9]), Start([1.1]), Start([0], [-1]), Start([1], [1]) })
            Assert.Throws<ArgumentException>(() => stops.Next(start, 0.1, out _));
        Assert.NotNull(stops.Next(Start([0], [1]), 0.1, out _));
    }

    // Random trees with springs, a drag, a push that changes, frictions and stops. The judge has another matrix, another rule and another search.
    // Before the first commit, 700 machines of this sort agreed: each difference was below the last change plus 1e-5, or the judge had too long steps.
    [Theory]
    [InlineData(3)]
    [InlineData(8)]
    public void Random_Machines_With_Limits_Move_As_Their_Mass_Points(int seed)
    {
        var random = new Random(seed);
        var (turns, shocks, starts) = (0, 0, 0);
        for (var i = 0; i < 2; i++)
        {
            var (linked, judge, joints, _) = Machine(random, 2 + i % 3, LinkedPartsTests.VectorOf(random, 10), 0);
            int[] moving = [.. Enumerable.Range(0, joints.Length).Where(joint => joints[joint].Kind != JointKind.Fixed)];
            var drag = new DragAndPush(joints.Length, LinkedPartsTests.VectorOf(random, 0.3), 0.1, LinkedPartsTests.VectorOf(random, 20), 20);
            JointFriction[] frictions = [.. moving.Where(_ => random.Next(3) > 0).Select(joint => 2 * random.NextDouble() is var slide ? Friction(slide * (1 + random.Next(2) * random.NextDouble()), slide, joint) : default)];
            JointRange[] ranges = [.. moving.Where(_ => random.Next(3) > 0).Select(joint => Range(-0.05 - 0.2 * random.NextDouble(), 0.05 + 0.2 * random.NextDouble(), joint))];
            var speeds = moving.Aggregate(new double[joints.Length], (all, joint) => { all[joint] = random.Next(3) == 0 ? 0 : LinkedPartsTests.Number(random, 4); return all; });
            var other = new LimitedMotionJudge(judge, (time, _, _, places) => (new double[joints.Length], [drag.Push(time, places)]), frictions, ranges);
            var expected = other.Move(new double[joints.Length], speeds, 0.2, 20);
            (turns, shocks, starts) = (turns + other.Turns, shocks + other.Shocks, starts + other.Starts);

            var motion = new MotionStep(linked, [], [drag], null, frictions, ranges);
            var settled = SettledMotion.Of(motion, Start(new double[joints.Length], speeds), [0.2], 0.05, [.. joints.Select(_ => 0.01)], (part, numbers) => part.End.Values.CopyTo(numbers, 0));
            Assert.Null(settled.Fault);
            for (var joint = 0; joint < joints.Length; joint++)
                Assert.True(Math.Abs(expected.Values[joint] - settled.Numbers![joint]) < settled.Changes[joint] + 1e-5, $"{i} {joint}: {expected.Values[joint]} {settled.Numbers[joint]}");
        }
        Assert.True(turns > 0 && shocks > 0 && starts > 0, $"{seed}: {turns} {shocks} {starts}");
    }

    // The same bits on each system (ADR-0801 item 1).
    [Fact]
    public void The_Motion_With_Limits_Has_The_Same_Bits_On_Each_System()
    {
        var motion = new MotionStep(LinkedPartsTests.Leg(LinkedPartsTests.Bar(0.3, 0.02), LinkedPartsTests.Bar(0.2, 0.01)), [Spring(0.4, 0.001, 1)], [new LatePush(2, 1.5, 0.1)], null,
            [Friction(0.05, 0.03), Friction(0.02, 0.02, 1)], [Range(-1, 1), Range(-0.4, 0.3, 1)]);
        var parts = Parts(motion, Start([0.3, 0.2], [1, 2], 1), 1, 500);
        var shocks = parts.SelectMany(part => part.Shocks).ToList();
        Assert.True(shocks.Count > 1 && parts.Count > 505, $"{shocks.Count} {parts.Count}");
        double[] numbers = [.. parts.SelectMany(part => (double[])[.. part.End.Values, .. part.End.Speeds, .. part.Pushes, part.End.Time, part.Work.Friction, part.Work.Shocks]),
            .. shocks.SelectMany(shock => new[] { shock.Joint, shock.Time, shock.Speed, shock.Impulse, shock.Lost })];
        var hash = Convert.ToHexString(SHA256.HashData(numbers.SelectMany(BitConverter.GetBytes).ToArray()));
        Assert.True(hash == "2C276F2EC20E7642D9E1E4074DB611C2C012D86F470B59D00325AF9DEC47DE33", $"The results changed: {hash}");
    }
}
