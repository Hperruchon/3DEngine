using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Values;
using Xunit.Abstractions;

namespace Design.Tests.Mechanics;

// ADR-0408 (row S4.3, TASK-0823): a machine with several motors gives its worst motor first, with its instant.
public sealed class SeveralMotorsTests(ITestOutputHelper output)
{
    private static string Value(string key, string value, string unit, bool withVolts = false) => MotorRecordTests.Value(key, value, unit, withVolts ? "7.4 V" : null);

    // The servo of the case MOT-25 at 7.4 V, with the friction and the inertia of the rotor that the case gives.
    private static string[] Servo() =>
    [
        Value("stallTorque", "1.912", "N.m", true), Value("stallAmps", "2.5", "A", true), Value("freeSpeed", "312.5", "deg/s", true), Value("freeAmps", "0.15", "A", true), Value("ratedTorque", "0.490", "N.m", true),
        Value("rotorInertia", "0.022", "kg.m2"), Value("gearRatio", "1", "1"), Value("holdFriction", "0.05", "N.m"), Value("slideFriction", "0.05", "N.m"), Value("play", "0.001", "deg"), Value("gearLimit", "100", "N.m"),
    ];

    private static string Gears(string limit) => limit.Split('/') is { Length: 2 } sides
        ? MotorRecordTests.Value("gearLimit", $"{sides[1]}\",\"low\":\"{sides[0]}\",\"high\":\"{sides[1]}", "N.m", sides: false) : Value("gearLimit", limit, "N.m");

    private sealed record Leg(MachineReaderTests.Project Project, Guid HipMotor, Guid KneeMotor, Guid Motion);

    // The leg of the case MOT-25 hangs from a trunk: two bars of 100 x 20 x 20 mm, and a cube of 2 mm for the servo, which is a point in the case. The two pivots turn about +y.
    // One of the three steps is enough: they are equal, and the largest effort is in each of them.
    private static async Task<Leg> Build()
    {
        var project = new MachineReaderTests.Project();
        var trunk = await project.Box((-10, -10, 190), (20, 20, 20));
        var thigh = await project.Box((-10, -10, 100), (20, 20, 100), "49.6");
        var servo = await project.Box((-1, -1, 99), (2, 2, 2), "55");
        var shin = await project.Box((-10, -10, 0), (20, 20, 100), "49.6");
        var hip = await project.Join(JointRecord.Pivot, trunk, "+y", thigh);
        await project.Join(JointRecord.Fixed, thigh, "-z", servo);
        var knee = await project.Join(JointRecord.Pivot, servo, "+y", shin);
        async Task<Guid> Motor(Guid joint) => await project.Do(new AddMotorCommand { SheetId = await project.Sheet("component", Servo()), JointId = joint }, "motorId");
        var (hipMotor, kneeMotor) = (await Motor(hip), await Motor(knee));
        return new(project, hipMotor, kneeMotor, await project.Motion([trunk], Step(hip, knee)));
    }

    private static string Step(Guid hip, Guid knee)
    {
        string To(Guid joint, int place, string seconds) => $"{{'do':'moveTo','axis':'joint:{joint}','to':'{place}','unit':'deg','in':'{seconds}'}}";
        string Start(Guid joint, int place) => $"{{'do':'start','axis':'joint:{joint}','at':'{place}','unit':'deg'}}";
        return $"[{Start(hip, -5)},{Start(knee, -30)},{{'do':'together','lines':[[{To(hip, 35, "0.4")},{To(hip, -5, "0.4")}],[{To(knee, -70, "0.2")},{To(knee, -30, "0.2")},{{'do':'wait','for':'0.4'}}]]}}]";
    }

    private async Task<CalculationAnswer> Check(MachineReaderTests.Project project, Guid motion)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var answer = await project.Session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = motion });
        Assert.Null(answer.Error);
        output.WriteLine($"{watch.ElapsedMilliseconds} ms, {Verdicts.Token(answer.Result!.Verdict)}");
        foreach (var line in answer.Result.Lines)
            output.WriteLine($"  {line.Name}: {Verdicts.Token(line.Verdict)}, {line.Reason}; {string.Join(", ", line.Numbers.Select(number => $"{number.Name} {number.Value:g8} {number.Unit}"))}");
        return answer.Result;
    }

    // The function permits 1 degree.
    private static Task<Guid> Hold(MachineReaderTests.Project project, Guid trunk, string orders)
        => project.Do(new AddMotionCommand { MotionName = "Hold", Orders = orders, HeldBodyIds = trunk.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1, AllowedTurn = "1" }, "motionId");

    private static double Number(ResultLine line, string name) => Assert.Single(line.Numbers, number => number.Name == name).Value;

    [Fact]
    public async Task The_Leg_Of_Case_MOT_25_Has_Its_Knee_First()
    {
        var leg = await Build();
        var answer = await Check(leg.Project, leg.Motion);
        const string Highest = "highest effort of the motor with the values that are not exact";
        var (knee, hip) = (answer.Lines[0], answer.Lines.Last(line => line.Name.StartsWith("motor", StringComparison.Ordinal)));
        Assert.Equal(("motor " + leg.KneeMotor, "motor " + leg.HipMotor), (knee.Name, hip.Name));
        MotionCase.Judge("MOT-25.json", new() { ["rotor 0.022: peak at the hip"] = Number(hip, Highest), ["rotor 0.022: peak at the knee"] = Number(knee, Highest) },
            new Dictionary<string, string> { ["2.4 s: word"] = Verdicts.Token(knee.Verdict) }, "shortest time, rotor 0.022", "shortest time, rotor 0.024", "shortest time, rotor 0.026",
            "2.4 s, rotor 0.024: the knee is 0.1 degree late at", "2.4 s, rotor 0.024: largest lag of the knee");

        // It fails at once, and the hip never does.
        const string Over = "first instant at which the motion asks more than the weakest motor gives";
        Assert.Equal(0, Number(knee, Over), 1e-9);
        Assert.DoesNotContain(hip.Numbers, number => number.Name == Over);
        Assert.All(answer.SelfChecks, check => Assert.True(check.Passed, check.Name));
    }

    // An arm of two bars of 100 g is held level. The motor of the knee is much too weak, so the second bar falls. At the bottom it pulls with 2.5 times its weight, and the hip then
    // needs 0.29 N.m, which is more than its 0.24 N.m. The order asks 0.2 N.m from it, so the hip alone has room, and the check of the program must not fail.
    [Fact]
    public async Task A_Joint_That_Falls_Does_Not_Disturb_The_Check_Of_The_Others()
    {
        var project = new MachineReaderTests.Project();
        var trunk = await project.Box((-10, -10, -10), (20, 20, 20));
        var first = await project.Box((0, -10, -10), (100, 20, 20), "100");
        var end = await project.Box((99, -1, -1), (2, 2, 2), "0.001");
        var second = await project.Box((100, -10, -10), (100, 20, 20), "100");
        var hip = await project.Join(JointRecord.Pivot, trunk, "+y", first);
        await project.Join(JointRecord.Fixed, first, "+x", end);
        var knee = await project.Join(JointRecord.Pivot, end, "+y", second);
        foreach (var (joint, stall) in new[] { (hip, "0.24"), (knee, "0.01") })
            await project.Do(new AddMotorCommand { SheetId = await project.Sheet("component", CheckMotionTests.Motor(stall, "300", "1/min", "5")), JointId = joint }, "motorId");

        var answer = await Check(project, await Hold(project, trunk, """[{"do":"wait","for":"0.3"}]"""));
        Assert.Equal(["refused", "depends"], answer.Lines.Where(line => line.Name.StartsWith("motor", StringComparison.Ordinal)).Select(line => Verdicts.Token(line.Verdict)));
        Assert.All(answer.SelfChecks, check => Assert.True(check.Passed, check.Name));
        Assert.Single(answer.SelfChecks);
    }

    // Two pivots on the two sides of one trunk, and an arm of 100 mm on each one that stands still. The heavy arm asks 0.0736 N.m from its motor, and the light one 0.0245 N.m.
    //
    // rated  the effort that the motor gives with no end, in N.m
    // gears  the effort that breaks its gears, in N.m, or its two sides
    // first  the motor that must be the first one
    // words  the words of the two motors, the first line first
    [Theory]
    [InlineData("0.05", "100", "0.05", "100", "heavy", "depends depends")]  // 1.5 times its limit, against 0.5 times
    [InlineData("0.06", "100", "0.01", "100", "light", "depends depends")]  // 1.2 times, against 2.5 times
    [InlineData("0.01", "100", "0.02", "0.02", "light", "refused depends")] // broken gears come before a motor that uses more of its limit
    [InlineData("0.2", "100", "0.05", "100", "light", "good good")]         // 0.37 times, against 0.49 times
    [InlineData("0.2", "100", "1", "0.02/0.03", "light", "depends depends")] // the heavy one is good alone, and the light one can break its gears
    public async Task The_Motor_That_Is_Worse_Is_First(string heavyRated, string heavyGears, string lightRated, string lightGears, string first, string words)
    {
        foreach (var isTurned in new[] { false, true })
        {
            var project = new MachineReaderTests.Project();
            var trunk = await project.Box((0, 0, 0), (20, 20, 20));
            async Task<Guid> Arm(string face, int side, string mass, string rated, string gears)
            {
                var pivot = await project.Join(JointRecord.Pivot, trunk, face, await project.Box((0, side, 5), (100, 10, 10), mass));
                return await project.Do(new AddMotorCommand { SheetId = await project.Sheet("component", [.. CheckMotionTests.Without(CheckMotionTests.Motor("5", "60", "1/min", rated), "gearLimit"), Gears(gears)]), JointId = pivot }, "motorId");
            }

            // The arm goes from the axis at x = 10 to x = 100, so its middle is 40 mm away.
            Task<Guid> Heavy() => Arm("+y", 20, "187.5", heavyRated, heavyGears);
            Task<Guid> Light() => Arm("-y", -10, "62.5", lightRated, lightGears);
            Guid[] added = isTurned ? [await Light(), await Heavy()] : [await Heavy(), await Light()];
            var motors = (await Check(project, await Hold(project, trunk, "[]"))).Lines.Where(line => line.Name.StartsWith("motor", StringComparison.Ordinal)).ToList();
            Assert.Equal("motor " + added[first == "heavy" == isTurned ? 1 : 0], motors[0].Name);
            Assert.Equal(words, string.Join(' ', motors.Select(line => Verdicts.Token(line.Verdict))));
        }
    }
}
