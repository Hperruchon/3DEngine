using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Mechanics;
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
    private static string[] Servo(string mostFriction = "0.05", bool hasRotor = true) =>
    [
        Value("stallTorque", "1.912", "N.m", true), Value("stallAmps", "2.5", "A", true), Value("freeSpeed", "312.5", "deg/s", true), Value("freeAmps", "0.15", "A", true), Value("ratedTorque", "0.490", "N.m", true),
        .. hasRotor ? [Value("rotorInertia", "0.022", "kg.m2")] : Array.Empty<string>(), Value("gearRatio", "1", "1"), Value("holdFriction", mostFriction, "N.m"), Value("slideFriction", mostFriction, "N.m"), Value("play", "0.001", "deg"), Value("gearLimit", "100", "N.m"),
    ];

    private static string Gears(string limit) => limit.Split('/') is { Length: 2 } sides
        ? MotorRecordTests.Value("gearLimit", $"{sides[1]}\",\"low\":\"{sides[0]}\",\"high\":\"{sides[1]}", "N.m", sides: false) : Value("gearLimit", limit, "N.m");

    private sealed record Leg(MachineReaderTests.Project Project, Guid HipMotor, Guid KneeMotor, Guid Motion);

    // The leg of the case MOT-25 hangs from a trunk: two bars of 100 x 20 x 20 mm, and a cube of 2 mm for the servo, which is a point in the case. The two pivots turn about +y.
    // The first half of one step is enough: the three steps are equal, and the largest effort of each motor is in the first half.
    // Time is the time of the three steps, in s.
    private static async Task<Leg> Build(decimal time = 2.4m, string[]? sheet = null)
    {
        var project = new MachineReaderTests.Project();
        var trunk = await project.Box((-10, -10, 190), (20, 20, 20));
        var thigh = await project.Box((-10, -10, 100), (20, 20, 100), "49.6");
        var servo = await project.Box((-1, -1, 99), (2, 2, 2), "55");
        var shin = await project.Box((-10, -10, 0), (20, 20, 100), "49.6");
        var hip = await project.Join(JointRecord.Pivot, trunk, "+y", thigh);
        await project.Join(JointRecord.Fixed, thigh, "-z", servo);
        var knee = await project.Join(JointRecord.Pivot, servo, "+y", shin);
        async Task<Guid> Motor(Guid joint) => await project.Do(new AddMotorCommand { SheetId = await project.Sheet("component", sheet ?? Servo()), JointId = joint }, "motorId");
        var (hipMotor, kneeMotor) = (await Motor(hip), await Motor(knee));
        return new(project, hipMotor, kneeMotor, await project.Motion([trunk], Step(hip, knee, time / 12)));
    }

    private static string Step(Guid hip, Guid knee, decimal quarter)
    {
        string Times(int parts) => (parts * quarter).ToString(System.Globalization.CultureInfo.InvariantCulture);
        string To(Guid joint, int place, string seconds) => $"{{'do':'moveTo','axis':'joint:{joint}','to':'{place}','unit':'deg','in':'{seconds}'}}";
        string Start(Guid joint, int place) => $"{{'do':'start','axis':'joint:{joint}','at':'{place}','unit':'deg'}}";
        return $"[{Start(hip, -5)},{Start(knee, -30)},{{'do':'together','lines':[[{To(hip, 35, Times(2))}],[{To(knee, -70, Times(1))},{To(knee, -30, Times(1))}]]}}]";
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

    private static List<ResultLine> Motors(CalculationAnswer answer) => [.. answer.Lines.Where(line => line.Name.StartsWith("motor", StringComparison.Ordinal))];

    // An arm of 100 mm on one side of a trunk of 20 mm, with its motor. It goes from the axis at x = 10 to x = 100, so its middle is 40 mm away.
    private static async Task<(Guid Body, Guid Motor)> Arm(MachineReaderTests.Project project, Guid trunk, string face, int side, string mass, string[] sheet)
    {
        var body = await project.Box((0, side, 5), (100, 10, 10), mass);
        var pivot = await project.Join(JointRecord.Pivot, trunk, face, body);
        return (body, await project.Do(new AddMotorCommand { SheetId = await project.Sheet("component", sheet), JointId = pivot }, "motorId"));
    }

    private static Task<Guid> Hold(MachineReaderTests.Project project, Guid trunk, string orders, string permitted = "1", double? delay = null)
        => project.Do(new AddMotionCommand { MotionName = "Hold", Orders = orders, HeldBodyIds = trunk.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1, AllowedTurn = permitted, AcceptedDelay = delay }, "motionId");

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

    // Cases MOT-26 and MOT-50: a rotor with no number stays "not verified", and the line gives the largest one with which the weakest motor follows. In 2.4 s, the knee is too weak with each rotor.
    [Theory]
    [InlineData("4.5", true)]
    [InlineData("2.4", false)]
    public async Task A_Motor_With_No_Rotor_Gives_The_Largest_One_That_Follows(string time, bool isGiven)
    {
        var leg = await Build(decimal.Parse(time, System.Globalization.CultureInfo.InvariantCulture), Servo("0.1", hasRotor: false));
        var answer = await Check(leg.Project, leg.Motion);
        var knee = answer.Lines.Single(line => line.Name == "motor " + leg.KneeMotor);
        Assert.Equal(isGiven, knee.Numbers.Any(number => number.Name == MotionCheck.LargestInertia));
        MotionCase.Judge("MOT-26.json", [], new Dictionary<string, string> { ["word"] = Verdicts.Token(knee.Verdict) }, "share of the knee");
        if (isGiven)
            MotionCase.Judge("MOT-50.json", new() { ["4.5 s: largest rotor with which the knee follows"] = Number(knee, MotionCheck.LargestInertia) }, "shortest time, best values", "shortest time, bad values",
                "2.4 s: word", "4.5 s: word", "5.7 s: word", "4.5 s, bad values: highest effort", "5.7 s, bad values: highest effort");
    }

    // The review of S4.4: the inertia that the line gives, typed in the sheet, takes all of the weakest motor or all of the limit that acts at once, and no more. A motor that brakes a mass
    // against its weight gives more with a good efficiency, so the two sides of the efficiency count: that arm swings through its lowest place.
    [Theory]
    [InlineData("100", false)]
    [InlineData("1.2", false)]
    [InlineData("100", true)]
    public async Task The_Largest_Rotor_Is_At_A_Limit(string gears, bool hasTransmission)
    {
        async Task<ResultLine> With(string? rotor)
        {
            var project = new MachineReaderTests.Project();
            var trunk = await project.Box((-10, -10, -10), (20, 20, 20));
            var pivot = await project.Join(JointRecord.Pivot, trunk, "+y", await project.Box((0, 10, -10), (100, 20, 20), "2038.7"));
            string[] sheet = [.. CheckMotionTests.Without(CheckMotionTests.Without(CheckMotionTests.Motor("1.6666667", "100000", "1/min", "1"), "gearLimit"), "rotorInertia"), Gears(gears),
                .. rotor is null ? Array.Empty<string>() : [Value("rotorInertia", rotor, "kg.m2")]];
            var motor = await project.Do(new AddMotorCommand { SheetId = await project.Sheet("component", sheet), JointId = pivot }, "motorId");
            if (hasTransmission)
                await project.Do(new AddTransmissionCommand
                {
                    SheetId = await project.Sheet("transmission", MotorRecordTests.Value("eta", "0.7\",\"low\":\"0.5\",\"high\":\"0.9", "1", sides: false), Value("etaBack", "0.8", "1"), Value("turnPlay", "0.001", "deg")),
                    DriverJointId = pivot, DrivenJointId = pivot, RatioTop = "1", RatioBottom = "1",
                });
            var answer = await Check(project, await Hold(project, trunk, $$"""[{"do":"start","axis":"joint:{{pivot}}","at":"{{(hasTransmission ? 30 : -60)}}","unit":"deg"},{"do":"moveTo","axis":"joint:{{pivot}}","to":"{{(hasTransmission ? 130 : 40)}}","unit":"deg","in":"0.6"}]"""));
            return answer.Lines.Single(line => line.Name == "motor " + motor);
        }

        var inertia = Number(await With(null), MotionCheck.LargestInertia);
        var typed = await With(inertia.ToString("0.##########", System.Globalization.CultureInfo.InvariantCulture));
        var (part, limit) = gears == "100" ? (Number(typed, MotionCheck.PartOfWeakest), 1) : (Number(typed, "highest effort of the motor with the values that are not exact"), 1.2);
        Assert.InRange(part, 0.999 * limit, 1.00001 * limit);
    }

    // The review of S4.3: the arm arrives 5.94 degrees late, and the function permits 5.935. The first calculation, which is less exact, puts the lag of the strongest run at 0.103676 rad
    // with a change of 0.0000045, and the exact one at 0.103540, below the limit of 0.103585. So "refused" is false.
    // The second arm is the one of E307: also its exact calculation was false, by 1.6 times its margin.
    [Theory]
    [InlineData("5.934", "depends")]
    [InlineData("5.936", "depends")]
    [InlineData("2", "refused")]
    [InlineData("1.3980", "depends", true)]
    [InlineData("1", "refused", true)]
    public async Task A_Less_Exact_Calculation_Does_Not_Refuse_Near_The_Limit(string permitted, string word, bool second = false)
    {
        var (stall, speed, rotor, from, time) = second
            ? ("0.04095685764", "49.04767836", "0.0000113716", "-93", "0.1269760571") : ("0.0406370273", "45.0321685", "0.00001286", "-91", "0.12768604");
        var project = new MachineReaderTests.Project();
        var trunk = await project.Box((-10, -10, -10), (20, 20, 20));
        var pivot = await project.Join(JointRecord.Pivot, trunk, "+y", await project.Box((0, 10, -10), (100, 20, 20), "100"));
        await project.Do(new AddMotorCommand { SheetId = await project.Sheet("component", CheckMotionTests.Motor(stall, speed, "1/min", "5", rotor)), JointId = pivot }, "motorId");
        var orders = $$"""[{"do":"start","axis":"joint:{{pivot}}","at":"{{from}}","unit":"deg"},{"do":"moveTo","axis":"joint:{{pivot}}","to":"-128","unit":"deg","in":"{{time}}"}]""";
        Assert.Equal(word, Verdicts.Token(Motors(await Check(project, await Hold(project, trunk, orders, permitted, 10)))[0].Verdict));
    }

    // Two arms that stand still. The run that the motors with room have together takes the high mass of the light arm, 120 g, and its motor is too weak for it. So this motor has a
    // check with its own run and its middle mass.
    [Fact]
    public async Task Each_Check_Of_The_Program_Has_A_Real_Motor()
    {
        var project = new MachineReaderTests.Project();
        var trunk = await project.Box((0, 0, 0), (20, 20, 20));
        await Arm(project, trunk, "+y", 20, "187.5", CheckMotionTests.Motor("5", "60", "1/min", "3"));
        var (light, _) = await Arm(project, trunk, "-y", -10, "62.5", CheckMotionTests.Motor("0.03", "60", "1/min", "3"));
        await project.Do(new SetBodyMassCommand { BodyId = light, MassLow = "5", MassHigh = "120", State = "measured", Source = "Written for the test." });
        var answer = await Check(project, await Hold(project, trunk, "[]"));

        Assert.Equal(2, answer.SelfChecks.Count);
        Assert.All(answer.SelfChecks, check => Assert.True(check.Passed, check.Name));
    }

    // With no effort with no end in the two sheets, the part of the blocked effort gives the order: 0.02 for the heavy arm of 5 kg, and 1.2 for the light one.
    [Fact]
    public async Task A_Sheet_With_No_Rated_Effort_Has_Its_Place_From_The_Blocked_Effort()
    {
        var project = new MachineReaderTests.Project();
        var trunk = await project.Box((0, 0, 0), (20, 20, 20));
        string[] Sheet(string stall) => CheckMotionTests.Without(CheckMotionTests.Motor(stall, "60", "1/min", "1"), "ratedTorque");
        await Arm(project, trunk, "+y", 20, "5000", Sheet("100"));
        var light = await Arm(project, trunk, "-y", -10, "62.5", Sheet("0.02"));
        var motors = Motors(await Check(project, await Hold(project, trunk, "[]")));
        Assert.Equal(["not-verified", "not-verified"], motors.Select(line => Verdicts.Token(line.Verdict)));
        Assert.Equal("motor " + light.Motor, motors[0].Name);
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
        Assert.Equal(["refused", "depends"], Motors(answer).Select(line => Verdicts.Token(line.Verdict)));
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
            string[] Sheet(string rated, string gears) => [.. CheckMotionTests.Without(CheckMotionTests.Motor("5", "60", "1/min", rated), "gearLimit"), Gears(gears)];
            async Task<Guid> Heavy() => (await Arm(project, trunk, "+y", 20, "187.5", Sheet(heavyRated, heavyGears))).Motor;
            async Task<Guid> Light() => (await Arm(project, trunk, "-y", -10, "62.5", Sheet(lightRated, lightGears))).Motor;
            Guid[] added = isTurned ? [await Light(), await Heavy()] : [await Heavy(), await Light()];
            var motors = Motors(await Check(project, await Hold(project, trunk, "[]")));
            Assert.Equal("motor " + added[first == "heavy" == isTurned ? 1 : 0], motors[0].Name);
            Assert.Equal(words, string.Join(' ', motors.Select(line => Verdicts.Token(line.Verdict))));
        }
    }
}
