using Design.Electric;
using Design.Mechanics;
using Design.Mechanics.Motion;
using Design.Mechanics.Motors;
using Design.Values;
using static Design.Tests.Mechanics.MotionInTimeTests;

namespace Design.Tests.Mechanics;

// The numbers of the sheet of a motor and the words of its efforts (row S2.6): cases DAT-101 to DAT-103, MOT-26 and MOT-35 to MOT-38. The numbers of the servo
// STS3215 are plain numbers of the test.
public class MotorWordTests
{
    private const double Degree = SineCosine.Degree;
    private const double OneKilogramCentimetre = 0.0980665;

    private static readonly MotorRow Servo = new(7.4, 2.5, 1.9123, 0.15, 312.5 * Degree), ServoAt6 = new(6, 2, 1.6181, 0.13, 252.1 * Degree);

    // The rated effort of the servo at each voltage.
    private static double RatedOf(MotorRow row) => (row == Servo ? 5 : 4) * OneKilogramCentimetre;

    // The usual spread of an effort, when the sheet has no tolerance.
    internal static LowHigh WithSpread(double least, double? most = null) => new(0.9 * least, null, 1.1 * (most ?? least), ValueState.Sheet);

    // The two protections of the servo: above 80 % of its blocked effort, or above 2 A, for 2 s. The sheet prints 8 kg.cm for each ampere.
    private static TimedLimit[] Protections(MotorRow row) => [new(WithSpread(0.8 * row.StallTorque), 2), new(WithSpread((2 - row.FreeAmps) * 8 * OneKilogramCentimetre, (2 - row.FreeAmps) * row.TorquePerAmp), 2)];

    private static string Word(Verdict? word) => word is { } known ? Verdicts.Token(known) : "does not act";

    [Fact]
    public void The_Row_Of_A_Servo_Gives_The_Numbers_Of_Case_DAT_101()
    {
        // The line of the row of 7.4 V at 6 V.
        var amps = 6 / Servo.Ohm;
        var (stall, free) = (Servo.TorquePerAmp * (amps - Servo.FreeAmps), (6 - Servo.FreeAmps * Servo.Ohm) / Servo.VoltsPerSpeed);
        MotionCase.Judge("DAT-101.json", new()
        {
            ["resistance"] = Servo.Ohm,
            ["effort for each ampere"] = Servo.TorquePerAmp,
            ["voltage for each speed"] = Servo.VoltsPerSpeed,
            ["6 V: blocked current"] = amps,
            ["6 V: blocked effort"] = stall,
            ["6 V: free speed"] = free / Degree,
        });
        Assert.True(stall < ServoAt6.StallTorque && free < ServoAt6.FreeSpeed);
    }

    // Case DAT-102: the rule of 2 A for 2 s, with an effort of 3 s.
    [Fact]
    public void The_Protection_Of_A_Servo_Has_The_Words_Of_Case_DAT_102()
    {
        var rule = Protections(Servo)[1];
        MotionCase.Judge("DAT-102.json", new() { ["low limit"] = rule.Effort.Low!.Value, ["high limit"] = rule.Effort.High!.Value },
            new[] { 1.25, 1.45, 1.52, 1.70 }.ToDictionary(effort => FormattableString.Invariant($"{effort:F2} N.m: word of the time rule"), effort => Word(rule.Word((effort, 3)))));
        Assert.Null(rule.Word((1.52, 1)));
        // The last instant of the rule counts, also as a sum of small times.
        Assert.Equal(Verdict.Refused, rule.Word([.. Enumerable.Repeat((1.7, 0.1), 20)]));
        Assert.Equal((1.3769, 1.6828), (Math.Round(0.9 * 0.8 * Servo.StallTorque, 4), Math.Round(Protections(Servo)[0].Effort.High!.Value, 4)));
    }

    [Fact]
    public void The_Rated_Effort_Of_A_Servo_Has_The_Words_Of_Case_DAT_103()
    {
        LowHigh Rated(MotorRow row) => WithSpread(RatedOf(row));
        string WordOf(double effort, MotorRow row) => Word(EffortInTime.Word([(effort, 1)], ValueState.Typed, Rated(row), [], noEnd: true));
        MotionCase.Judge("DAT-103.json", new()
        {
            ["7.4 V: low limit"] = Rated(Servo).Low!.Value,
            ["7.4 V: high limit"] = Rated(Servo).High!.Value,
            ["6 V: high limit"] = Rated(ServoAt6).High!.Value,
        }, new Dictionary<string, string>
        {
            ["0.43 N.m at 7.4 V: word"] = WordOf(0.43, Servo),
            ["0.45 N.m at 7.4 V: word"] = WordOf(0.45, Servo),
            ["0.45 N.m at 6 V: word"] = WordOf(0.45, ServoAt6),
        });
    }

    // The word of an effort that a function holds. The list of a hold with no duration has no known time, so no rule of 2 s acts.
    private static string Held(double effort, bool noEnd, MotorRow row) =>
        Word(EffortInTime.Word([(effort, 0)], ValueState.Typed, WithSpread(RatedOf(row)), Protections(row), noEnd));

    [Fact]
    public void A_Held_Mass_Has_The_Words_Of_Case_MOT_35()
    {
        double Effort(double mass) => Row(new(0, -9.81, 0), (JointKind.Pivot, At(0), Point(mass, new(0.15, 0, 0)))).Forces([default], [])[0].Effort;
        double Low(MotorRow row) => Protections(row).Min(rule => rule.Effort.Low!.Value);
        double High(MotorRow row) => Protections(row).Min(rule => rule.Effort.High!.Value);
        MotionCase.Judge("MOT-35.json", new()
        {
            ["1.2 kg: effort"] = Effort(1.2),
            ["0.5 kg: effort"] = Effort(0.5),
            ["0.2 kg: effort"] = Effort(0.2),
            ["6 V: low limit for 2 s"] = Low(ServoAt6),
            ["6 V: high limit for 2 s"] = High(ServoAt6),
            ["6 V: low limit with no end"] = WithSpread(RatedOf(ServoAt6)).Low!.Value,
            ["6 V: high limit with no end"] = WithSpread(RatedOf(ServoAt6)).High!.Value,
        }, new Dictionary<string, string>
        {
            ["1.2 kg: word"] = Held(Effort(1.2), true, Servo),
            ["0.5 kg, no duration: word"] = Held(Effort(0.5), false, Servo),
            ["0.5 kg, with no end: word"] = Held(Effort(0.5), true, Servo),
            ["0.2 kg, with no end: word"] = Held(Effort(0.2), true, Servo),
        });
    }

    private static readonly LinkedParts Arm = Row(new(0, -9.81, 0), (JointKind.Pivot, At(0),
        new(new BodyMass(0.0992, new(0.1, 0, 0), new(0, 0, 0.0992 * (0.2 * 0.2 + 0.02 * 0.02) / 12, 0, 0, 0)) + new BodyMass(0.5, new(0.2, 0, 0), default), ValueState.Typed)));

    private static JointMotor Motor(JointOrder order, int joint = 0) => new(joint, new(0.024, 0.05), SpeedLine.Of(Servo.StallTorque, Servo.FreeSpeed), order, ValueState.Typed);

    [Fact]
    public void An_Arm_That_Comes_To_Level_Has_The_Words_Of_Case_MOT_36()
    {
        // The arm goes down slowly and stays there.
        var order = JointOrder.Hold(Math.PI / 2).GoTo(0, 60).Wait(1);
        var load = MotorLoad.Of(new MotionStep(Arm, [], [], motors: [Motor(order)]), OutsideTimes.None, 61, out _)![0]!;
        var effort = Math.Abs(load.Efforts[^1].Effort);
        MotionCase.Judge("MOT-36.json", new() { ["effort, level"] = effort, ["part of the rated effort"] = effort / RatedOf(Servo) },
            new Dictionary<string, string> { ["no duration: word"] = Held(effort, false, Servo), ["with no end: word"] = Held(effort, true, Servo) });
        // At « relâche » the arm falls.
        var motion = new MotionStep(Arm, [], [], motors: [Motor(JointOrder.Hold(0).Release(1))]);
        Assert.True(motion.Next(Start([0]), 0.01, out _)![^1].End.Speeds[0] < 0);
    }

    [Fact]
    public void A_Short_Effort_Has_The_Words_Of_Case_MOT_37()
    {
        (double, double)[] efforts = [(1, 1), (0.2, 9)];
        var rated = WithSpread(0.4903);
        var squares = efforts.Sum(part => part.Item1 * part.Item1 * part.Item2) / efforts.Sum(part => part.Item2);
        MotionCase.Judge("MOT-37.json", new() { ["mean"] = Math.Sqrt(squares) }, new Dictionary<string, string>
        {
            ["word"] = Word(EffortInTime.Word(efforts, ValueState.Typed, rated, Protections(Servo), noEnd: false)),
            ["1 N.m for 2 s is typed: word for the effort"] = Word(EffortInTime.Word(efforts, ValueState.Typed, rated, Protections(Servo), noEnd: false, new ShortEffort(1, 2))),
        });
        // The store of 1 N.m for 1 s is too small: the 0.2 N.m of the 9 s take a part of it.
        Assert.Equal(Verdict.Depends, EffortInTime.Word(efforts, ValueState.Typed, rated, Protections(Servo), noEnd: false, new ShortEffort(1, 1)));
    }

    [Fact]
    public void A_Stepper_Has_The_Words_Of_Case_MOT_38()
    {
        // A curve of two points, from 0.4 N.m to 0.1 N.m at 60 rad/s. The effort is 1 % above it at 20 rad/s.
        var motor = new JointMotor(0, new(0, 0), new SpeedLine((0, 0.4), (60, 0.1)), JointOrder.Hold(0), ValueState.Sheet) { IsStepper = true };
        MotionCase.Judge("MOT-38.json", [], new Dictionary<string, string>
        {
            ["with a curve: word"] = Word(EffortInTime.StepperWord(motor.Share(1.01 * 0.3, -20))),
            ["no curve: word"] = Word(EffortInTime.StepperWord(null)),
        });
        Assert.Equal((Verdict.Good, Verdict.NotVerified), (EffortInTime.StepperWord(motor.Share(0.29, 20)), EffortInTime.StepperWord(motor.Share(0.05, 61))));
    }

    // Case MOT-26: the rotor has no number. The share of the motor is then the smallest one that is possible, and the word waits for the number.
    [Fact]
    public void A_Motor_With_No_Rotor_Has_The_Word_Of_Case_MOT_26()
    {
        var leg = LinkedPartsTests.Leg(LinkedPartsTests.Bar(0.0496, 0.02) + new BodyMass(0.055, new(0.1, 0, 0), default), LinkedPartsTests.Bar(0.0496, 0.02));
        JointMotor[] Motors(double rotor) =>
        [
            Motor(JointOrder.Hold(-95 * Degree).GoTo(-55 * Degree, 0.4).GoTo(-95 * Degree, 0.4)) with { Side = new(rotor, 0.05) },
            Motor(JointOrder.Hold(-30 * Degree).GoTo(-70 * Degree, 0.2).GoTo(-30 * Degree, 0.2).Wait(0.4), 1) with { Side = new(rotor, 0.05) },
        ];
        double Share(double rotor) => MotorLoad.Of(new MotionStep(leg, [], [], motors: Motors(rotor)), OutsideTimes.None, 0.8, out _)![1]!.Share!.Value;
        var runs = LowAndHighRuns.Of([new(null, null, null, ValueState.Unknown)], numbers => new(Verdict.Good, Share(numbers[0])));
        MotionCase.Judge("MOT-26.json", new() { ["share of the knee"] = 100 * Share(0) }, new Dictionary<string, string> { ["word"] = Word(runs.Word) });
        // The same motors with an unknown state give no word in the motion.
        var motion = new MotionStep(leg, [], [], motors: [.. Motors(0).Select(motor => motor with { Status = ValueState.Unknown })]);
        Assert.Equal((null, MotionFault.UnknownValue), FollowedOrder.Of(motion, OutsideTimes.None, Start([-95 * Degree, -30 * Degree]), 0.8, 0.01));
    }

    // The word of the efforts against a list of slots of 1 s: the judge looks at each window of the duration of a limit.
    [Fact]
    public void The_Word_Of_The_Efforts_Is_That_Of_Each_Window_Of_Time()
    {
        var random = new Random(35);
        var seen = new Dictionary<Verdict, int>();
        for (var i = 0; i < 20000; i++)
        {
            double[] slots = [.. Enumerable.Range(0, 1 + random.Next(6)).Select(_ => (double)(random.Next(2) == 0 ? 1 : -1) * random.Next(12))];
            LowHigh Limit(int least) => new(least + 0.5, null, least + 0.5 + random.Next(3), random.Next(12) == 0 ? ValueState.Supposed : ValueState.Sheet);
            var rated = Limit(1 + random.Next(3));
            // A setting of a protection can be below the effort with no end.
            TimedLimit[] timed = [.. Enumerable.Range(0, random.Next(3)).Select(_ => new TimedLimit(Limit(random.Next(9)), 1 + random.Next(4)))];
            var noEnd = random.Next(4) == 0;
            var typed = random.Next(2) == 0 ? new ShortEffort(4 + random.Next(8), 1 + random.Next(4)) : (ShortEffort?)null;
            var status = random.Next(9) == 0 ? ValueState.Supposed : ValueState.Typed;
            double[] first = random.Next(3) == 0 ? [random.Next(12)] : [], last = random.Next(3) == 0 ? [random.Next(12)] : [];

            // For each limit, the smallest effort of the worst window. A limit that is longer than the motion has no window. A hold is no slot, or many.
            Verdict Judge(TimedLimit limit, int held)
            {
                double[] all = [.. Enumerable.Repeat(first, held).SelectMany(hold => hold), .. slots, .. Enumerable.Repeat(last, held).SelectMany(hold => hold)];
                var worst = all.Length < limit.Seconds ? -1 : Enumerable.Range(0, all.Length - (int)limit.Seconds + 1).Max(at => all.Skip(at).Take((int)limit.Seconds).Min(Math.Abs));
                return worst > limit.Effort.High ? Verdict.Refused : worst > limit.Effort.Low || worst >= 0 && limit.Effort.State == ValueState.Supposed ? Verdict.Depends : Verdict.Good;
            }
            double[] holds = [.. first, .. last];
            var highest = slots.Concat(holds).Max(Math.Abs);
            var always = highest <= rated.Low && rated.State != ValueState.Supposed;
            var stored = typed is { } store && highest <= store.Effort && slots.Sum(slot => slot * slot) <= store.Effort * store.Effort * store.Seconds && holds.All(hold => hold <= rated.Low);
            var expected = noEnd
                ? timed.Select(limit => limit.Effort).Append(rated).Any(limit => highest > limit.High) ? Verdict.Refused
                    : always && timed.All(limit => highest <= limit.Effort.Low && limit.Effort.State != ValueState.Supposed) ? Verdict.Good : Verdict.Depends
                : timed.Any(limit => Judge(limit, 0) == Verdict.Refused) ? Verdict.Refused
                : (always || stored) && timed.All(limit => Judge(limit, 0) == Verdict.Good && Judge(limit, holds.Length > 0 ? 9 : 0) == Verdict.Good) ? Verdict.Good
                : Verdict.Depends;
            if (expected == Verdict.Good && status == ValueState.Supposed)
                expected = Verdict.Depends;

            // The same efforts with slots that are cut in two.
            var word = EffortInTime.Word([.. first.Select(hold => (hold, 0.0)), .. slots.SelectMany(slot => new[] { (slot, 0.25), (slot, 0.75) }), .. last.Select(hold => (hold, 0.0))], status, rated, timed, noEnd, typed);
            Assert.True(expected == word, $"{expected}, not {word}: {string.Join(' ', slots)} held {string.Join(' ', holds)}, no end {noEnd}");
            seen[word] = seen.GetValueOrDefault(word) + 1;
        }
        Assert.All([Verdict.Good, Verdict.Depends, Verdict.Refused], word => Assert.True(seen[word] > 1000, $"{word}: {seen[word]}"));
    }

    // The word of the runs against all the corners of the uncertain numbers.
    [Fact]
    public void The_Runs_Say_Good_Only_When_Each_Corner_Is_Good()
    {
        var random = new Random(39);
        var seen = new HashSet<Verdict>();
        for (var i = 0; i < 5000; i++)
        {
            var size = Enumerable.Range(0, 1 + random.Next(4)).Select(_ => 0.05 + random.NextDouble()).ToArray();
            LowHigh[] numbers = [.. size.Select((_, at) => new LowHigh(1 - random.NextDouble(), 1, 1 + random.NextDouble(), at == 0 && random.Next(9) == 0 ? ValueState.Supposed : ValueState.Sheet))];
            // The number that goes to its limit rises with each bad side, and two numbers together make it worse.
            double Number(double[] values) => values.Select((value, at) => 1 + size[at] * (at % 2 == 0 ? 2 / value : value * value)).Aggregate((a, b) => a * b);
            var limit = Number([.. size.Select(_ => 1.0)]) * (0.4 + 2.2 * random.NextDouble());
            Verdict WordOf(double[] values) => Number(values) <= limit ? Verdict.Good : Verdict.Refused;
            var runs = LowAndHighRuns.Of(numbers, values => new(WordOf(values), Number(values)));
            var corners = Enumerable.Range(0, 1 << size.Length)
                .Select(corner => WordOf([.. numbers.Select((number, at) => (corner >> at) % 2 == 0 ? number.Low!.Value : number.High!.Value)])).ToHashSet();
            var expected = corners.Count == 2 || corners.Contains(Verdict.Good) && numbers[0].State == ValueState.Supposed ? Verdict.Depends : corners.Single();
            Assert.Equal(expected, runs.Word);
            seen.Add(runs.Word);
        }
        Assert.Equal(3, seen.Count);
    }

    // The words of one run, in the unit of the lag. The numbers are known to 0.001, so a limit nearer than 0.01 decides nothing.
    [Theory]
    [InlineData(0.0, 0.0, 0.0, 0.5, null, null, Verdict.Good)]
    [InlineData(1.0, 0.0, 0.0, 0.5, null, null, Verdict.Depends)] // it is late in the move, and nobody chose a delay
    [InlineData(1.0, 0.0, 0.0, 0.5, null, 2.0, Verdict.Good)]
    [InlineData(1.0, 0.0, 0.0, 0.5, 2.0, null, Verdict.Good)] // the gap of the function also permits it
    [InlineData(1.0, 0.0, 0.0, 0.5, null, 1.005, Verdict.Depends)]
    [InlineData(1.0, 0.0, 0.0, 0.5, 5.0, 0.5, Verdict.Refused)]
    [InlineData(1.0, 1.0, 0.0, 0.5, null, 2.0, Verdict.Depends)] // it is late at the end, and nobody knows the gap that the function permits
    [InlineData(1.0, 1.0, 1.0, 0.5, null, 2.0, Verdict.Refused)] // it is stuck
    [InlineData(1.0, 1.0, 1.0, 0.5, 2.0, 2.0, Verdict.Good)]
    [InlineData(1.0, 1.0, 0.0, 0.5, 0.5, 2.0, Verdict.Refused)]
    [InlineData(1.0, 1.0, 0.0, 0.5, 0.995, 2.0, Verdict.Depends)]
    [InlineData(0.0, 0.0, 0.0, 1.2, null, null, Verdict.Depends)]
    [InlineData(0.0, 0.0, 0.0, null, null, null, Verdict.NotVerified)]
    [InlineData(double.NaN, 0.0, 0.0, 0.5, null, null, Verdict.NotVerified)]
    public void A_Lag_Has_The_Word_Of_Its_Two_Limits(double largest, double atEnds, double stuck, double? share, double? gap, double? accepted, Verdict word)
    {
        var follow = new FollowedOrder(largest, atEnds, stuck, 0.001, share, ValueState.Sheet);
        Assert.Equal(word, follow.Word(gap, accepted));
        // The state of the numbers never makes a word better.
        Assert.Equal(word == Verdict.Good ? Verdict.Depends : word, (follow with { Status = ValueState.Supposed }).Word(gap, accepted));
        Assert.Equal(Verdict.NotVerified, (follow with { Status = ValueState.Unconfirmed }).Word(gap, accepted));
    }

    // E307: the brake of a late arm starts at the limit of a step, and at the same instant with half steps. So the last change is small and the lag is false by 1.6 and 2 margins.
    // The calculated lag of the first arm is too large and the one of the second is too small. Real is the lag with 262144 steps in each part. A limit between the two decides nothing.
    [Theory]
    [InlineData(0.045052543404, 5.64988695375174, 1.13716e-5, -93, -128, 0.1269760571, 0.0243301)]
    [InlineData(0.0448526810416452, 7.122340517509325, 4.591729673279762e-06, -32, 46, 0.16656877240937612, 0.2520900)]
    public void A_Limit_Between_The_Real_Lag_And_The_Calculated_One_Decides_Nothing(double stall, double free, double rotor, double from, double to, double time, double real)
    {
        var follow = LateArm(stall, free, rotor, from, to, time) with { Share = 0.5 };

        Assert.InRange(Math.Abs(follow.LagAtEnds - real), 1.5e-4, follow.Near);
        Verdict[] words = [.. new[] { real - 0.01, real, (real + follow.LagAtEnds) / 2, follow.LagAtEnds, real + 0.01 }.Select(gap => follow.Word(gap, 10))];
        Assert.Equal([Verdict.Refused, Verdict.Depends, Verdict.Depends, Verdict.Depends, Verdict.Good], words);
    }

    // R-0710: the lag of these arms has an error above its estimate. Their motors are above their limit, so no limit gives "good".
    [Theory]
    [InlineData(0.07189713783192689, 26.159270130665842, 2.9669738470207792e-6, 166.37700022495216, 68.86024961660631, 0.16352941018743197, 0.085244)]
    [InlineData(0.020581235456595133, 13.160495724736784, 2.0236795222865862e-6, -129.02556647966875, -239.40821752855936, 0.6809841924209845, 0.292640)]
    public void A_Late_Motor_With_A_False_Lag_Is_Never_Good(double stall, double free, double rotor, double from, double to, double time, double real)
    {
        var follow = LateArm(stall, free, rotor, from, to, time);

        Assert.True(Math.Abs(follow.LagAtEnds - real) > follow.Near);
        Assert.All(new[] { real, (real + follow.LagAtEnds) / 2, follow.LagAtEnds, follow.LagAtEnds + 2 * follow.Near, 3 },
            gap => Assert.NotEqual(Verdict.Good, follow.Word(gap, 10)));
    }

    private static FollowedOrder LateArm(double stall, double free, double rotor, double from, double to, double time)
    {
        var part = new BodyMass(0.1, new(0.05, 0, 0), new(0, 0, 0.1 * (0.1 * 0.1 + 0.02 * 0.02) / 12, 0, 0, 0));
        var motion = new MotionStep(Row(new(0, 9.81, 0), (JointKind.Pivot, At(0), new(part, ValueState.Typed))), [], [],
            motors: [new(0, new(rotor, 1e-9), SpeedLine.Of(stall, free), JointOrder.Hold(from * SineCosine.Degree).GoTo(to * SineCosine.Degree, time), ValueState.Typed)]);
        return FollowedOrder.Of(motion, OutsideTimes.None, Start([from * SineCosine.Degree]), time, 1e-4).Motors![0]!;
    }

    // The error of a motion that settles at once is 0, and a rounding is still not a lag.
    [Fact]
    public void A_Rounding_Is_Not_A_Lag() =>
        Assert.Equal((Verdict.Good, Verdict.Depends), (new FollowedOrder(6.7e-16, 6.7e-16, 0, 0, 0.5, ValueState.Sheet).Word(null, null), new FollowedOrder(2e-9, 0, 0, 0, 0.5, ValueState.Sheet).Word(null, null)));

    // Two stages: the losses multiply. A last stage that holds alone holds the whole, and the first stage must then be driven down too. The sign says which way
    // the joint goes: a screw, a worm and a gear turn the motion, a rack and a belt do not.
    [Fact]
    public void Two_Stages_Multiply_Their_Ratios_And_Their_Losses()
    {
        static void Equal(Transmission expected, Transmission found)
        {
            Assert.Equal(expected.Ratio, found.Ratio, 1e-15);
            Assert.Equal(expected.Forward, found.Forward, 1e-15);
            Assert.Equal(expected.Back, found.Back, 1e-15);
        }

        var belt = Transmission.Belt(10, 40, 0.8, 0.7);
        Equal(new(0.25, 0.8, 0.7), belt);
        Equal(new(-0.125, 0.72, 0.42), belt.Then(Transmission.Gear(10, 20, 0.9, 0.6)));
        Equal(new(-0.25 / 40, 0.8 * 0.4, -0.5 / 0.8), belt.Then(Transmission.Worm(1, 40, 0.4, -0.5)));
        Equal(new(0.5 / 40, 0.9 * 0.4, 0.6 * 0.5), Transmission.Gear(10, 20, 0.9, 0.6).Then(Transmission.Worm(1, 40, 0.4, 0.5)));
        Equal(new(-0.25 * 0.002 / (2 * Math.PI), 0.4, 0.21), belt.Then(Transmission.Screw(0.002, 0.5, 0.3)));
        Equal(new(0.25 * 0.006, 0.72, 0.42), belt.Then(Transmission.Rack(0.012, 0.9, 0.6)));
    }

    // A number that is good at each limit alone and bad when all are at their bad side: only the run with all of them finds it.
    [Fact]
    public void The_Runs_Include_All_The_Bad_Sides_Together()
    {
        LowHigh[] numbers = [new(0.9, 1, 1.1, ValueState.Sheet), new(0.9, 1, 1.1, ValueState.Sheet)];
        Verdict Word(double limit) => LowAndHighRuns.Of(numbers, values => new(values[1] / values[0] <= limit ? Verdict.Good : Verdict.Refused, values[1] / values[0])).Word;
        Assert.Equal((Verdict.Good, Verdict.Depends, Verdict.Refused), (Word(1.23), Word(1.2), Word(0.8)));
    }
}
