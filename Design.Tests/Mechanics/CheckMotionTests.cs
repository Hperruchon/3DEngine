using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Values;
using Xunit.Abstractions;

namespace Design.Tests.Mechanics;

// ADR-0815 (row S3.6, TASK-1640): the lines of CheckMotion, from the commands of an agent to the word.
public sealed class CheckMotionTests(ITestOutputHelper output)
{
    private const double G = 9.81;

    private static string Value(string key, string value, string unit, string? condition = null, string state = "sheet", bool sides = true) => MotorRecordTests.Value(key, value, unit, condition, state, sides);

    // The values of a motor with no loss, whose sheet names each limit that it does not have as a large one.
    internal static string[] Motor(string stall, string speed, string speedUnit, string rated, string rotor = "0.000001", params string[] more) =>
    [
        Value("stallTorque", stall, "N.m", "7.4 V"), Value("stallAmps", "3", "A", "7.4 V"), Value("freeSpeed", speed, speedUnit, "7.4 V"), Value("freeAmps", "0.000001", "A", "7.4 V"),
        Value("ratedTorque", rated, "N.m", "7.4 V"), Value("rotorInertia", rotor, "kg.m2"), Value("gearRatio", "1", "1"), Value("holdFriction", "0.000000001", "N.m"), Value("slideFriction", "0.000000001", "N.m"),
        Value("gearLimit", "100", "N.m"), Value("play", "0.001", "deg"), .. more,
    ];

    // The carriage of the case MOT-14 on its screw, at 40 mm. A tilt of the weight gives the 12 N against the motion.
    internal sealed record Carriage(MachineReaderTests.Project Project, Guid Rail, Guid Body, Guid Slider, Guid Motor, Guid Motion);

    internal static async Task<Carriage> Build(string stall = "0.4", bool block = false, string? mass = "2000", string massState = "measured", string? order = null, IReadOnlyList<string>? sheet = null, double? gap = 0.1, MachineReaderTests.Project? given = null, string kind = "servo", string tables = "")
    {
        var project = given ?? new MachineReaderTests.Project();
        var rail = await project.Box((0, 0, 0), (20, 20, 20));
        var body = await project.Box((20, 0, 0), (20, 20, 20), mass, massState);
        var slider = await project.Join(JointRecord.Slider, rail, "+x", body);
        await project.Do(new SetJointValueCommand { JointId = slider, Distance = 40 });
        if (block)
            await project.Join(JointRecord.Fixed, rail, "-x", await project.Box((130, 0, 0), (20, 20, 20)));
        var motor = await project.Do(new AddMotorCommand { SheetId = await project.Do(new AddDataSheetCommand { Sheet = MotorRecordTests.Text("component", string.Join(',', sheet ?? Motor(stall, "750", "1/min", "0.2")), "\"reference\":\"ST-3215-C046\",").Replace("\"servo\",", $"\"{kind}\",{tables}") }, "sheetId"), JointId = slider }, "motorId");
        await project.Do(new AddTransmissionCommand
        {
            SheetId = await project.Sheet("transmission", Value("eta", "0.5", "1"), Value("etaBack", "0.5", "1"), Value("play", "0.001", "mm")), DriverJointId = slider, DrivenJointId = slider, Lead = "8",
        }, "transmissionId");
        var tilt = 12 / (2 * G);
        var motion = await project.Do(new AddMotionCommand
        {
            MotionName = "Lift", HeldBodyIds = rail.ToString(), WeightX = -tilt, WeightY = 0, WeightZ = -Math.Sqrt(1 - tilt * tilt), AllowedGap = gap, AllowedTurn = "1",
            Orders = (order ?? "[{'do':'moveTo','axis':'joint:@','to':'140','unit':'mm','in':'2'}]").Replace("@", slider.ToString()).Replace('\'', '"'),
        }, "motionId");
        return new(project, rail, body, slider, motor, motion);
    }

    private async Task<CalculationAnswer> Check(MachineReaderTests.Project project, Guid motion, double? volts = null)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var answer = await project.Session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = motion, Volts = volts });
        Assert.Null(answer.Error);
        var found = answer.Result!;
        output.WriteLine($"{watch.ElapsedMilliseconds} ms, {Verdicts.Token(found.Verdict)}");
        foreach (var line in found.Lines)
            output.WriteLine($"  {line.Name}: {Verdicts.Token(line.Verdict)}, {line.Reason}; {string.Join(", ", line.Numbers.Select(number => $"{number.Name} {number.Value:g8} {number.Unit}"))}");
        output.WriteLine("  checks: " + string.Join(", ", found.SelfChecks));
        return found;
    }

    private static ResultLine Line(CalculationAnswer answer, string start) => Assert.Single(answer.Lines, line => line.Name.StartsWith(start, StringComparison.Ordinal));

    private static double Number(ResultLine line, string start) => Assert.Single(line.Numbers, number => number.Name.StartsWith(start, StringComparison.Ordinal)).Value;

    [Fact]
    public async Task Case_45_A_Contact_On_The_Way_Is_On_The_Card()
    {
        var carriage = await Build(block: true);
        var answer = await Check(carriage.Project, carriage.Motion);
        var (motor, contact) = (Line(answer, "motor"), Line(answer, "contact"));
        MotionCase.Judge("MOT-45.json", new()
        {
            ["highest effort of the motor"] = Assert.Single(motor.Numbers, number => number.Name == "highest effort of the motor").Value,
            ["effort that the weakest motor gives at the top speed"] = Number(motor, "effort that the weakest"),
            ["place"] = Number(contact, "place of the joint"),
            ["instant"] = Number(contact, "instant"),
        }, new Dictionary<string, string>
        {
            ["motor: word"] = Verdicts.Token(motor.Verdict),
            ["contact: word"] = Verdicts.Token(contact.Verdict),
            ["colour of the card"] = Verdicts.Token(answer.Verdict),
            ["check not finished, contact: word"] = await NotFinished(carriage),
        });
    }

    [Fact]
    public async Task A_Free_Way_And_A_Strong_Motor_Are_Good()
    {
        var carriage = await Build();
        var answer = await Check(carriage.Project, carriage.Motion);
        Assert.Equal(["good", "good"], answer.Lines.Select(line => Verdicts.Token(line.Verdict)));
    }

    // Sheet pieces-reliees, section 4: with no curve, a stepper is never good. The same numbers are good for another motor.
    [Fact]
    public async Task A_Stepper_With_No_Curve_Is_Not_Verified()
    {
        var carriage = await Build(kind: "stepper");
        var motor = Line(await Check(carriage.Project, carriage.Motion), "motor");
        Assert.Equal(("not-verified", MotionCheck.NoCurve), (Verdicts.Token(motor.Verdict), motor.Reason));
    }

    // Case 38 in the answer of the query. The parts are of the effort that the motion needs, at rest and at 3000 and 4000 deg/s. The motion comes to 3375 deg/s, and it needs its highest effort there.
    [Theory]
    [InlineData(2, 1.13, 1.13, "good", null)]
    [InlineData(2, 1.05, 1.05, "depends", "it depends on the curve of the stepper")]
    [InlineData(2, 1 / 1.01, 1 / 1.01, "refused", MotionCheck.LosesPlace)]
    // The torque at rest does not help at a speed.
    [InlineData(20, 5, 0, "good", null)]
    [InlineData(20, 1.2, 0, "refused", MotionCheck.LosesPlace)]
    [InlineData(2, 2, 2, "not-verified", MotionCheck.AboveCurve, "3300")]
    // One step is 0.2 mm on the screw, and the motion permits 0.1 mm.
    [InlineData(2, 2, 2, "depends", MotionCheck.HasPlay, "4000", "9")]
    [InlineData(2, 2, 2, "depends", MotionCheck.Supposed, "4000", "1.8", "supposed")]
    [InlineData(2, 2, 2, "not-verified", MotionCheck.Supposed, "4000", "1.8", "unconfirmed")]
    public async Task A_Stepper_Keeps_Its_Place_Below_Its_Curve(double rest, double middle, double end, string word, string? reason, string last = "4000", string step = "1.8", string state = "sheet")
    {
        const double needed = 0.0305577; // 12 N on the screw of 8 mm with an efficiency of 0.5.
        var line = Line(await Check(await StepperOf(1, 1, 1)), "motor");
        var most = Number(line, "highest effort of the motor with");
        Assert.InRange(most, needed, 1.1 * needed);
        line = Line(await Check(await StepperOf(rest * most, middle * most, end * most, last, step, state)), "motor");
        Assert.Equal((word, reason), (Verdicts.Token(line.Verdict), line.Reason));

        async Task<CalculationAnswer> Check(Carriage carriage) => await this.Check(carriage.Project, carriage.Motion);
    }

    // Two sheets that give no sure motor: one voltage with two texts and two motors, and a stepper with a protection at a current.
    [Fact]
    public async Task A_Sheet_With_One_Voltage_Two_Times_Or_A_Protection_Of_A_Stepper_Is_Not_Verified()
    {
        var strong = Motor("0.4", "750", "1/min", "0.2");
        var weak = Motor("0.01", "750", "1/min", "0.005").Where(value => value.Contains("7.4 V", StringComparison.Ordinal)).Select(value => value.Replace("7.4 V", "7.40 V", StringComparison.Ordinal));
        Assert.Equal(("not-verified", MotionCheck.SameVoltage), await WordOf(await Build(sheet: [.. strong, .. weak]), 7.4));
        Assert.Equal(("not-verified", MotionCheck.StepperProtection), await WordOf(await StepperOf(2, 2, 2, more: Value("protectionAmps", "3", "A")), null));

        async Task<(string, string?)> WordOf(Carriage carriage, double? volts)
        {
            var line = Line(await Check(carriage.Project, carriage.Motion, volts), "motor");
            return (Verdicts.Token(line.Verdict), line.Reason);
        }
    }

    private static Task<Carriage> StepperOf(double rest, double middle, double end, string last = "4000", string step = "1.8", string state = "sheet", params string[] more)
    {
        // It has no gears, so its sheet gives no limit for them.
        string Row(string speed, double torque) => FormattableString.Invariant($"[\"{speed}\",\"{torque:F12}\"]");
        return Build(kind: "stepper", sheet: [.. Motor("0.4", "750", "1/min", "0.2").Where(value => !value.Contains("7.4 V", StringComparison.Ordinal) && !value.Contains("gearLimit", StringComparison.Ordinal)), .. more, Value("step", step, "deg"), Value("ratedAmps", "2", "A")],
            tables: $$""" "tables":[{"key":"curve","condition":"24 V","columns":[{"key":"speed","unit":"deg/s"},{"key":"torque","unit":"N.m"}],"rows":[{{Row("0", rest)}},{{Row("3000", middle)}},{{Row(last, end)}}],"state":"{{state}}","source":"Test."}], """);
    }

    // The part of the answer that a client sees when the motors have their words and the contact has none yet.
    private static async Task<string> NotFinished(Carriage carriage)
    {
        var plan = await Plan(carriage.Project, carriage.Motion);
        CalculationAnswer? partial = null;
        plan.Work((_, some) => partial ??= some, CancellationToken.None);
        Assert.Equal("not-verified", Verdicts.Token(partial!.Verdict));
        return Verdicts.Token(Line(partial, "contact").Verdict);
    }

    private static Task<CalculationPlan> Plan(MachineReaderTests.Project project, Guid motion, double? volts = null) => project.Session.Read((view, _) =>
        new CheckMotionQueryHandler().Begin(new CheckMotionQuery { MotionId = motion, Volts = volts }, SectionView.Live(view), project.Backend, CancellationToken.None).Plan!);

    // The words of section 4, each one from its cause.
    [Theory]
    [InlineData("0.4", "2000", "measured", null, "good", "good", null)]
    // The motor cannot lift the load: 0.0312 N.m is above 0.03 with its 10 %.
    [InlineData("0.025", "2000", "measured", null, "refused", "not-verified", MotionCheck.DoesNotFollow)]
    // The spread of the blocked effort decides.
    [InlineData("0.125", "2000", "measured", "[{'do':'moveTo','axis':'joint:@','to':'60','unit':'mm','in':'0.4'}]", "depends", "depends", MotionCheck.IsLate)]
    [InlineData("0.4", "2000", "supposed", null, "depends", "depends", null)]
    [InlineData("0.4", "2000", "unconfirmed", null, "not-verified", "not-verified", null)]
    [InlineData("0.4", null, "measured", null, "not-verified", "not-verified", null)]
    // Also a motor with no order holds, and a motor that waits too.
    [InlineData("0.4", "2000", "measured", "[]", "good", "good", null)]
    // The load needs 0.0153 N.m. The friction of the gears takes half of it, but not always.
    [InlineData("0.012", "2000", "measured", "[]", "depends", "depends", MotionCheck.IsLate)]
    [InlineData("0.005", "2000", "measured", "[]", "refused", "not-verified", MotionCheck.DoesNotFollow)]
    [InlineData("0.4", "2000", "measured", "[{'do':'moveTo','axis':'joint:@','to':'50','unit':'mm','in':'0.05'}]", "refused", "not-verified", MotionCheck.DoesNotFollow)]
    public async Task Each_Word_Of_A_Motor(string stall, string? mass, string state, string? order, string motor, string contact, string? reason)
    {
        var carriage = await Build(stall, mass: mass, massState: state, order: order);
        var answer = await Check(carriage.Project, carriage.Motion);
        Assert.Equal(contact, Verdicts.Token(Line(answer, "contact").Verdict));
        Assert.Equal(Verdicts.Worst([.. answer.Lines.Select(line => line.Verdict)]), answer.Verdict);
        var line = answer.Lines.SingleOrDefault(item => item.Name == $"motor {carriage.Motor}") ?? Line(answer, "motion");
        Assert.Equal(motor, Verdicts.Token(line.Verdict));
        Assert.True(line.Verdict == Verdict.Good || line.Reason!.Length > 5);
        if (reason is not null)
            Assert.StartsWith(reason, line.Reason, StringComparison.Ordinal);
    }

    internal static string[] Without(string[] values, params string[] keys) => [.. values.Where(value => !keys.Any(key => value.Contains($"\"{key}\"", StringComparison.Ordinal)))];

    // The motor gives 0.0306 N.m for 2 s, and then it holds 0.0153 N.m. One line of its sheet changes the word (E301, E302).
    [Theory]
    [InlineData("0.2", "", "good", null)]
    [InlineData("0.02", "", "depends", MotionCheck.TooMuchEffort)]
    [InlineData("0.02", "shortTorque 1 N.m,shortTime 10 s", "good", null)]
    [InlineData("0.02", "shortTorque 0.04 N.m,shortTime 1 s", "depends", MotionCheck.TooMuchEffort)]
    [InlineData("0.014", "shortTorque 1 N.m,shortTime 10 s", "depends", MotionCheck.TooMuchEffort)]
    [InlineData("0.2", "protectionAmps 0.15 A,protectionAmpsTime 5 s", "good", null)]
    [InlineData("0.2", "protectionAmps 0.15 A,protectionAmpsTime 0.5 s", "refused", MotionCheck.TooMuchEffort)]
    [InlineData("0.02", "shortTorque 1 N.m,shortTime 10 s,protectionAmps 0.15 A,protectionAmpsTime 0.5 s", "refused", MotionCheck.TooMuchEffort)]
    [InlineData("0.2", "protectionPart 0.05 1,protectionTime 0.5 s", "refused", MotionCheck.TooMuchEffort)]
    [InlineData("0.2", "gearLimit 0.02 N.m", "refused", MotionCheck.TooMuchEffort)]
    // The low side of a value of the sheet decides, also through a current or a part of the blocked effort: 0.4 N.m / 3 A x 0.22 A = 0.0293 N.m.
    [InlineData("0.2", "ratedAmps 0.22/0.28/0.34 A", "depends", MotionCheck.TooMuchEffort)]
    [InlineData("0.2", "ratedAmps 0.4 A,stallAmps 1/3/9 A", "depends", MotionCheck.TooMuchEffort)]
    [InlineData("0.2", "ratedAmps 0.4 A,freeAmps 0.1/0.2/3 A", "not-verified", MotionCheck.NoEffortForCurrent)]
    [InlineData("0.2", "protectionAmps 0.1/0.5/0.9 A", "depends", MotionCheck.TooMuchEffort)]
    [InlineData("0.2", "protectionPart 0.03/0.2/0.3 1", "depends", MotionCheck.TooMuchEffort)]
    [InlineData("0.2", "protectionAmps 0.15 A,protectionAmpsTime 0.5/5/9 s", "depends", MotionCheck.TooMuchEffort)]
    [InlineData("0.0306", "", "depends", MotionCheck.TooMuchEffort)]
    [InlineData("-", "", "not-verified", MotionCheck.NoRatedEffort)]
    [InlineData("0.2", "-play", "depends", MotionCheck.HasPlay)]
    [InlineData("0.2", "-gap", "depends", MotionCheck.HasPlay)]
    [InlineData("0.2", "holdFriction 0.5 N.m", "depends", "it depends on the friction")]
    [InlineData("0.2", "voltsHigh 8 V supposed", "depends", MotionCheck.Supposed)]
    [InlineData("0.2", "-rotorInertia", "not-verified", MotionCheck.NoInertiaValue)]
    [InlineData("0.2", "-gearRatio", "not-verified", MotionCheck.NoInertiaValue)]
    [InlineData("0.2", "-holdFriction", "not-verified", MotionCheck.NoFrictionValue)]
    public async Task Each_Line_Of_The_Sheet_Has_Its_Word(string rated, string lines, string word, string? reason)
    {
        var keys = lines.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var more = keys.Where(key => key[0] != '-').Select(key => key.Split(' ')).ToList();
        string[] sheet = [.. Without(Motor("0.4", "750", "1/min", rated == "-" ? "1" : rated), [.. keys.Where(key => key[0] == '-').Select(key => key[1..]), .. more.Select(line => line[0]), .. rated == "-" ? ["ratedTorque"] : Array.Empty<string>()]),
            .. more.Select(line => Value(line[0], line[1].Split('/') is { Length: 3 } sides ? $"{sides[1]}\",\"low\":\"{sides[0]}\",\"high\":\"{sides[2]}" : line[1], line[2], line[0] is "stallAmps" or "freeAmps" ? "7.4 V" : null,
                line.Length > 3 ? line[3] : "sheet", sides: !line[1].Contains('/', StringComparison.Ordinal)))];
        var carriage = await Build(sheet: sheet, gap: keys.Contains("-gap") ? null : 0.1);
        var line = Line(await Check(carriage.Project, carriage.Motion), "motor");
        Assert.Equal((word, reason), (Verdicts.Token(line.Verdict), line.Reason));
    }

    // Two pivots on one line turn in opposite ways. The far end of the bar comes back to its place, and between the two instants it goes through a body.
    [Fact]
    public async Task A_Contact_Between_Two_Equal_Places_Is_Seen()
    {
        var project = new MachineReaderTests.Project();
        var rail = await project.Box((0, 0, 0), (20, 20, 20));
        var hand = await project.Box((20, 6, 6), (4, 8, 8), "1");
        var bar = await project.Box((24, 6, 2), (4, 20, 6), "1");
        await project.Join(JointRecord.Fixed, rail, "-x", await project.Box((24, 20, -18.39), (4, 20, 20)));
        var (one, two) = (await project.Join(JointRecord.Pivot, rail, "+x", hand), await project.Join(JointRecord.Pivot, hand, "+x", bar));
        var motion = await project.Motion([rail], ("[{'do':'together','lines':[[{'do':'wait','for':'1'},{'do':'moveTo','axis':'joint:@one','to':'9','unit':'deg','in':'3'}],"
            + "[{'do':'moveTo','axis':'joint:@two','to':'-4.5','unit':'deg','in':'3'}]]}]").Replace("@one", one.ToString(), StringComparison.Ordinal).Replace("@two", two.ToString(), StringComparison.Ordinal));
        var contact = Line(await Check(project, motion), "contact");
        Assert.Equal("refused", Verdicts.Token(contact.Verdict));
        // By hand: the bar turns by -1.125 degrees at 1 s and at 2 s, and by -1.6875 degrees at 1.5 s. Its corner is then at 1.69 mm and at 1.53 mm, and the top of the body is at 1.61 mm.
        Assert.InRange(Number(contact, "instant"), 1.1, 1.5);
    }

    [Fact]
    public async Task A_Run_With_No_File_Says_That_Nobody_Kept_It()
    {
        var carriage = await Build(order: "[]");
        var runs = carriage.Project.Session.Runs;
        var (started, _) = await runs.Start(carriage.Project.Session, new CheckMotionQuery { MotionId = carriage.Motion });
        var run = started!;
        for (var look = 0; run.State != RunState.Done; look++)
        {
            Assert.True(look < 3000, $"The run stays {run.State}.");
            await Task.Delay(5);
            run = (await runs.Get(run.Id))!;
        }

        Assert.StartsWith(DiagnosticCodes.MotionResultNotSaved, run.NotSaved, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_Sheet_With_Two_Voltages_Needs_The_One_To_Use()
    {
        var one = Motor("0.4", "750", "1/min", "0.2");
        var carriage = await Build(sheet: [.. one, .. one.Where(value => value.Contains("7.4 V", StringComparison.Ordinal)).Select(value => value.Replace("7.4 V", "6 V", StringComparison.Ordinal).Replace("\"0.4\"", "\"0.02\"", StringComparison.Ordinal))]);
        async Task<(string, string?)> At(double? volts) => Line(await Check(carriage.Project, carriage.Motion, volts), "motor") is var line ? (Verdicts.Token(line.Verdict), line.Reason) : default;
        Assert.Equal(("not-verified", MotionCheck.ChooseVoltage), await At(null));
        Assert.Equal(("good", null), await At(7.4));
        Assert.Equal(("refused", MotionCheck.DoesNotFollow), await At(6));
        Assert.Equal(("not-verified", MotionCheck.OtherVoltage), await At(12));
        // The key of a kept result has the voltage.
        Assert.NotEqual((await Plan(carriage.Project, carriage.Motion, 6)).Inputs.Key(), (await Plan(carriage.Project, carriage.Motion, 7.4)).Inputs.Key());
    }

    // The travel of the order is exact: its last place is the stop.
    [Theory]
    [InlineData(140, "good", "good")]
    [InlineData(139, "refused", "not-verified")]
    public async Task An_Order_Can_End_At_A_Stop_And_Not_After_It(double upper, string word, string contact)
    {
        var carriage = await Build();
        await carriage.Project.Do(new SetJointLimitsCommand { JointId = carriage.Slider, LowerDistance = 40, UpperDistance = upper });
        var answer = await Check(carriage.Project, carriage.Motion);
        Assert.Equal((word, contact), (Verdicts.Token(answer.Lines[0].Verdict), Verdicts.Token(Line(answer, "contact").Verdict)));
    }

    // A joint that nobody drives, and a motor that is good next to one that is not.
    [Fact]
    public async Task Each_Joint_Of_The_Machine_Counts()
    {
        var carriage = await Build();
        var hand = await carriage.Project.Box((20, 20, 0), (10, 10, 10));
        var pivot = await carriage.Project.Join(JointRecord.Pivot, carriage.Body, "+y", hand);
        var answer = await Check(carriage.Project, carriage.Motion);
        var free = Line(answer, "joint " + pivot);
        Assert.Equal(("not-verified", MotionCheck.NoMotor), (Verdicts.Token(free.Verdict), free.Reason));
        Assert.Equal(("depends", MotionCheck.OthersNotGood), Line(answer, "motor") is var motor ? (Verdicts.Token(motor.Verdict), motor.Reason) : default);

        await carriage.Project.Do(new AddMotorCommand { SheetId = await carriage.Project.Sheet("component", Motor("5", "60", "1/min", "3")), JointId = pivot }, "motorId");
        answer = await Check(carriage.Project, carriage.Motion);
        Assert.Equal(["good", "good", "good"], answer.Lines.Select(line => Verdicts.Token(line.Verdict)));
    }

    // The second way: the efforts of the three parts of the move by hand, for each side of each value. A share above 1 is a motor that cannot follow.
    //
    // good      each combination has room
    // refused   no combination has room
    [Theory]
    [InlineData(1, 6)]
    public async Task The_Word_Agrees_With_The_Formula_For_Random_Motors(int seed, int count)
    {
        var random = new Random(seed);
        var words = new Dictionary<string, int>();
        for (var number = 0; number < count; number++)
        {
            string Text(double low, double high) => (low + (high - low) * random.NextDouble()).ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
            var (mass, stall, friction, rotor, way, time) = (Text(1000, 3000), Text(0.02, 0.3), Text(0.0001, 0.01), Text(0.000001, 0.00001), Text(4, 12), Text(0.05, 0.3));
            string[] sheet = [.. Without(Motor(stall, "750", "1/min", "50", rotor), "holdFriction", "slideFriction"), Value("holdFriction", friction, "N.m"), Value("slideFriction", friction, "N.m")];
            double Read(string text) => double.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
            var carriage = await Build(mass: mass, sheet: sheet, order: $"[{{'do':'moveTo','axis':'joint:@','to':'{(40 + Read(way)).ToString(System.Globalization.CultureInfo.InvariantCulture)}','unit':'mm','in':'{time}'}}]");
            var word = Verdicts.Token(Line(await Check(carriage.Project, carriage.Motion), "motor").Verdict);

            var turn = 2 * Math.PI / 0.008;
            var speed = 1.5 * Read(way) / 1000 / Read(time);
            var change = 4.5 * Read(way) / 1000 / (Read(time) * Read(time));
            var weight = 6 * Read(mass) / 1000;
            List<double> shares = [];
            foreach (var strong in new[] { 0.9, 1.1 })
            foreach (var fast in new[] { 0.9, 1.1 })
            foreach (var rubs in new[] { 0, Read(friction) })
            {
                var line = strong * Read(stall) * (1 - speed * turn / (fast * 750 * 2 * Math.PI / 60));
                double Effort(double acceleration) => weight + Read(mass) / 1000 * acceleration is var push ? push / turn * (push > 0 ? 2 : 0.5) + rubs + Read(rotor) * turn * acceleration : 0;
                shares.Add(line <= 0 ? 10 : new[] { Effort(change), Effort(0), Math.Abs(Effort(-change)) }.Max() / line);
                shares.Add(weight / turn / (strong * Read(stall)));
            }

            // The shares go in pairs: the move, and the hold.
            var runs = shares.Chunk(2).Select(pair => pair.Max()).ToList();
            output.WriteLine($"  formula: {string.Join(" ", runs.Select(share => share.ToString("0.000")))} -> {word}");
            Assert.True(word != "good" || runs.All(share => share < 1.0001), "A false good.");
            Assert.True(word != "refused" || runs.All(share => share > 0.9999), "A false refused.");
            Assert.True(word == "good" || runs.Any(share => share > 0.9999), "A good that is lost.");
            words[word] = words.GetValueOrDefault(word) + 1;
        }

        output.WriteLine(string.Join(", ", words));
    }

    // The calculation of this motion takes some seconds. The stop comes in the steps of the motor, or in the check of the contacts.
    [Theory]
    [InlineData("0.125", 0)]
    [InlineData("5", 60)]
    public async Task A_Stop_Ends_The_Work_At_Once(string stall, double percent)
    {
        var carriage = await Build(stall, order: "[{'do':'moveTo','axis':'joint:@','to':'440','unit':'mm','in':'7'}]");
        var plan = await Plan(carriage.Project, carriage.Motion);
        var best = TimeSpan.MaxValue;
        for (var look = 0; look < 3 && best > TimeSpan.FromSeconds(0.1); look++)
        {
            var source = new CancellationTokenSource();
            var watch = new System.Diagnostics.Stopwatch();
            var asked = false;
            source.Token.Register(watch.Start);
            Assert.ThrowsAny<OperationCanceledException>(() => plan.Work((now, _) =>
            {
                if (now >= percent && !asked)
                {
                    asked = true;
                    if (percent > 0)
                        source.Cancel();
                    else
                        new Thread(() => { Thread.Sleep(10); source.Cancel(); }).Start(); // not CancelAfter: its timer waits for a free thread of the pool, and the calculation uses them all
                }
            }, source.Token));
            best = watch.Elapsed < best ? watch.Elapsed : best;
        }

        Assert.True(best < TimeSpan.FromSeconds(0.2), $"The stop took {best}.");
    }

    // A motor that moves another joint waits for its row: no word is "good" without it. The floor is far away, and it is not good while the motor is not.
    [Fact]
    public async Task What_The_Calculation_Does_Not_Know_Is_A_Line()
    {
        var carriage = await Build();
        var project = carriage.Project;
        var spring = await project.Do(new AddSpringCommand { SheetId = await project.Sheet("spring", Value("stiffness", "0.01", "N/mm")), JointId = carriage.Slider, FreePlace = "40" }, "springId");
        var answer = await Check(project, carriage.Motion);
        Assert.Contains(answer.Lines, line => line.Name.Contains(spring.ToString(), StringComparison.Ordinal));
        Assert.NotEqual(Verdict.Good, Line(answer, "motor").Verdict);

        await project.Do(new SetFloorCommand { Height = -100, NormalX = 0, NormalY = 0, NormalZ = 1, Surface = "wood" });
        answer = await Check(project, carriage.Motion);
        Assert.Contains(answer.Lines, line => line.Name == MotionGround.Line && line.Verdict == answer.Lines.First(other => other.Name.StartsWith("motor", StringComparison.Ordinal)).Verdict);

        var hand = await project.Box((20, 20, 0), (10, 10, 10));
        var pivot = await project.Join(JointRecord.Pivot, carriage.Body, "+y", hand);
        var finger = await project.Join(JointRecord.Pivot, hand, "+y", await project.Box((20, 40, 0), (10, 10, 10)));
        await project.Do(new AddTransmissionCommand { SheetId = await project.Sheet("transmission", Value("eta", "0.5", "1")), DriverJointId = pivot, DrivenJointId = finger, RatioTop = "1", RatioBottom = "1" }, "transmissionId");
        answer = await Check(project, carriage.Motion);
        Assert.Contains(answer.Lines, line => line.Reason == MotionCheck.MovesAnother);
        Assert.DoesNotContain(answer.Lines, line => line.Name.StartsWith("motor", StringComparison.Ordinal) && line.Verdict == Verdict.Good);
    }
}
