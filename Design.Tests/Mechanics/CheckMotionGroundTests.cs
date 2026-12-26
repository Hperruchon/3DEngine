using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Mechanics;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Values;
using Xunit;
using Xunit.Abstractions;

namespace Design.Tests.Mechanics;

// Row S7.18 (TASK-1652, ADR-0821): the ground in CheckMotion. Each expected number is calculated by hand from the laws of the fall, of the friction and of the momentum.
public sealed class CheckMotionGroundTests(ITestOutputHelper output)
{
    private const double G = 9.81;
    private const double Degree = Math.PI / 180;

    // A motion that does nothing for a time.
    private const string Short = "[{'do':'wait','for':'0.2'}]";

    // A floor of steel. With no sheet, nobody knows its friction.
    private static async Task<MachineReaderTests.Project> Floor(double height = 0, bool isKnown = true, string? bounce = null, bool isSure = true)
    {
        var project = new MachineReaderTests.Project();
        await project.Do(new SetFloorCommand { Height = height, NormalX = 0, NormalY = 0, NormalZ = 1, Surface = "steel" });
        if (!isKnown)
            return project;
        var sheet = await project.Do(new AddDataSheetCommand { Sheet = (await project.Session.Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets.Single(sheet => sheet.Key == "pla+steel").Text }, "sheetId");
        if (bounce is not null)
            await project.Do(new SetDataValueCommand { SheetId = sheet, Key = "bounce", Value = bounce, Low = bounce, High = bounce, Unit = "1", State = "measured", Source = "Written for the test." });
        if (!isSure)
            await project.Do(new SetDataValueCommand { SheetId = sheet, Key = "friction", Value = "0.3", Low = "0.3", High = "0.3", Unit = "1", State = "unconfirmed", Source = "Written for the test." });
        return project;
    }

    private static async Task<Guid> Box(MachineReaderTests.Project project, (double X, double Y, double Z) low, (int X, int Y, int Z) size, string mass = "100")
    {
        var body = await project.Box(low, size, mass);
        await project.Do(new SetContactShapeCommand { BodyId = body, Kind = ContactShapeRecord.Faces, Surface = "pla" });
        return body;
    }

    // An arm on the side of a box. The mass centres of the two bodies are on the axis of the pivot, so the arm turns the box and does not push it.
    private static async Task<(MachineReaderTests.Project Project, Guid Pivot, Guid Motion)> Arm(double height, string mass = "50", string to = "10")
    {
        var project = await Floor(height);
        var box = await Box(project, (0, 0, 0), (20, 20, 20));
        var pivot = await project.Join(JointRecord.Pivot, box, "+y", await Box(project, (-20, 20, 5), (60, 10, 10), mass));
        await project.Do(new AddMotorCommand
        {
            JointId = pivot,
            SheetId = await project.Do(new AddDataSheetCommand { Sheet = MotorRecordTests.Text("component", string.Join(',', CheckMotionTests.Motor("0.4", "750", "1/min", "0.2")), "\"reference\":\"ST-3215-C046\",") }, "sheetId"),
        }, "motorId");
        return (project, pivot, await project.Motion([], $"[{{'do':'moveTo','axis':'joint:{pivot}','to':'{to}','unit':'deg','in':'0.1'}}]"));
    }

    private async Task<CalculationAnswer> Check(MachineReaderTests.Project project, Guid motion)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var answer = await project.Session.Query<CalculationAnswer>(new CheckMotionQuery { MotionId = motion });
        Assert.Null(answer.Error);
        output.WriteLine($"{watch.ElapsedMilliseconds} ms, {Verdicts.Token(answer.Result!.Verdict)}");
        foreach (var line in answer.Result.Lines)
            output.WriteLine($"  {line.Name}: {Verdicts.Token(line.Verdict)}, {line.Reason}; {string.Join(", ", line.Numbers.Select(number => $"{number.Name} {number.Value:g8} {number.Unit}"))}");
        output.WriteLine("  " + string.Join("\n  ", answer.Result.NotCounted));
        return answer.Result;
    }

    private static ResultLine Line(CalculationAnswer answer, string start = MotionGround.Line) => Assert.Single(answer.Lines, line => line.Name.StartsWith(start, StringComparison.Ordinal));

    private static double Number(ResultLine line, string start) => Assert.Single(line.Numbers, number => number.Name.StartsWith(start, StringComparison.Ordinal)).Value;

    private static void Says(CalculationAnswer answer, Verdict word, string reason)
    {
        Assert.Equal(word, Line(answer).Verdict);
        Assert.StartsWith(reason, Line(answer).Reason!, StringComparison.Ordinal);
        Assert.Equal(word == Verdict.Depends, Line(answer).Numbers.Count > 0);
        Assert.NotEqual(Verdict.Good, answer.Verdict);
    }

    // Nobody holds the box. On a flat floor it stays, and one run never gives "good".
    [Fact]
    public async Task A_Box_On_The_Floor_Stays_At_Its_Place()
    {
        var project = await Floor();
        await Box(project, (0, 0, 0), (20, 20, 20));
        var answer = await Check(project, await project.Motion([], Short));
        Says(answer, Verdict.Depends, MotionGround.OneRun);
        Assert.All(Line(answer).Numbers, number => Assert.InRange(number.Value, 0, 0.01));
        Assert.Contains(MotionGround.OwnJoint, answer.NotCounted);
        Assert.DoesNotContain(answer.Lines, line => line.Verdict == Verdict.Good);
    }

    // Two boxes on each other, held by a fixed joint. The lower one stands on the floor, as the first or as the second body of the machine.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Each_Body_Of_A_Machine_Touches_At_Its_Own_Place(bool isLowerFirst)
    {
        var project = await Floor();
        var (lower, upper) = (await Box(project, (0, 0, 0), (20, 20, 20)), await Box(project, (0, 0, 20), (20, 20, 20)));
        await (isLowerFirst ? project.Join(JointRecord.Fixed, lower, "+z", upper) : project.Join(JointRecord.Fixed, upper, "-z", lower));
        var answer = await Check(project, await project.Motion([], Short));
        Says(answer, Verdict.Depends, MotionGround.OneRun);
        Assert.All(Line(answer).Numbers, number => Assert.InRange(number.Value, 0, 0.01));
    }

    // The weight leans by 45 degrees: the box slides by g (sin - friction cos) t^2 / 2 in 0.2 s.
    [Fact]
    public async Task A_Box_Slides_As_Its_Friction_Says()
    {
        var project = await Floor();
        var box = await Box(project, (0, 0, 0), (40, 40, 10));
        var motion = await project.Do(new AddMotionCommand { MotionName = "Slide", Orders = Short.Replace('\'', '"'), HeldBodyIds = "", WeightX = 1, WeightY = 0, WeightZ = -1 }, "motionId");
        var friction = (await Reading(project, motion)).Contacts.Single(contact => contact.BodyId == box).Slide;
        var line = Line(await Check(project, motion));
        var way = G * Math.Sqrt(0.5) * (1 - (friction.Low!.Value + friction.High!.Value) / 2) * 0.2 * 0.2 / 2 * 1000;
        Assert.InRange(Number(line, "distance"), way - 0.2, way + 0.2);
        Assert.InRange(Number(line, "longest slip"), way - 0.2, way + 0.2);
        Assert.InRange(Number(line, "largest tilt"), 0, 0.01);
    }

    // The floor is 1 m lower. The machine falls by g t^2 / 2, and the arm turns the box back by its part of the inertia: no other thing turns the machine.
    [Fact]
    public async Task A_Machine_In_The_Air_Falls_And_Turns_Against_Its_Arm()
    {
        var (project, _, motion) = await Arm(-1000);
        var answer = await Check(project, motion);
        Says(answer, Verdict.Depends, MotionGround.OneRun);
        const double box = 100 * (400 + 400) / 12.0, arm = 50 * (3600 + 100) / 12.0;
        Assert.InRange(Number(Line(answer), "largest tilt"), 10 * arm / (box + arm) - 0.1, 10 * arm / (box + arm) + 0.1);
        Assert.InRange(Number(Line(answer), "distance"), G * 0.01 / 2 * 1000 - 0.5, G * 0.01 / 2 * 1000 + 0.5);
        Assert.InRange(Number(Line(answer, "motor"), "largest gap"), 0, 0.5);
        Assert.Equal(Verdict.Depends, Line(answer, "motor").Verdict);
        Assert.Equal(Verdict.Depends, Line(answer, MotionContact.Line).Verdict);
    }

    // A ball that falls by 2 mm meets the floor. A shock with no known bounce has no number, and a bounce of 0 leaves the ball on the floor.
    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    public async Task A_Shock_Needs_Its_Bounce(string? bounce)
    {
        var project = await Floor(-2, bounce: bounce);
        await project.Do(new SetContactShapeCommand { BodyId = await project.Box((0, 0, 0), (20, 20, 20), "100"), Kind = ContactShapeRecord.Ball, CentreX = 0, CentreY = 0, CentreZ = 0, Radius = 10, Surface = "pla" });
        var answer = await Check(project, await project.Motion([], Short));
        Says(answer, bounce is null ? Verdict.NotVerified : Verdict.Depends, bounce is null ? MotionGround.NoBounce : MotionGround.OneRun);
        if (bounce is not null)
            Assert.InRange(Number(Line(answer), "distance"), 1.99, 2.01);
    }

    // Each thing that the run on the ground does not know.
    [Theory]
    [InlineData("friction", MotionGround.UnknownFriction)]
    [InlineData("below", MotionGround.StartsBelow)]
    [InlineData("near", MachineWords.CanTouch)]
    [InlineData("in the ball", MachineWords.CanTouch)]
    [InlineData("spring", MotionGround.HasSpring)]
    [InlineData("mass", MotionGround.NoMassHere)]
    [InlineData("shape", MachineWords.OldContactShape)]
    [InlineData("motor", "joint ")]
    [InlineData("stop", MotionGround.PassesStop)]
    public async Task What_Is_Not_Known_Is_Not_Verified(string what, string reason)
    {
        if (what == "near")
        {
            // The order says which machine the motion speaks of. The wall is 0.5 mm away.
            var (arm, _, turn) = await Arm(0, "5", "5");
            await arm.Box((0, -20.5, 0), (20, 20, 20));
            Says(await Check(arm, turn), Verdict.NotVerified, reason);
            return;
        }

        // The wall is 10 mm away from the box, and the ball that a person gave to the box goes 30 mm out of it.
        if (what == "in the ball")
        {
            var (arm, _, turn) = await Arm(-30, "5", "5");
            var ball = await arm.Session.Read((view, _) => SectionView.Live(view).Bodies.First().Handle.Id);
            await arm.Do(new SetContactShapeCommand { BodyId = ball, Kind = ContactShapeRecord.Ball, CentreX = 0, CentreY = 0, CentreZ = 0, Radius = 40, Surface = "pla" });
            await arm.Box((0, -30, 0), (20, 20, 20));
            Says(await Check(arm, turn), Verdict.NotVerified, reason);
            return;
        }

        var project = await Floor(what is "below" ? 1 : 0, what != "friction");
        var box = await Box(project, (0, 0, 0), (20, 20, what == "stop" ? 100 : 20));
        var orders = Short;
        if (what is "spring" or "motor" or "mass")
        {
            var arm = await Box(project, (10, 20, 5), (60, 10, 10));
            var pivot = await project.Join(JointRecord.Pivot, box, "+y", arm);
            if (what == "mass")
                await project.Do(new SetBodyRoleCommand { BodyId = arm, Role = BodyRecord.Excluded });
            if (what == "spring")
                await project.Do(new AddSpringCommand { SheetId = await project.Sheet("spring", MotorRecordTests.Value("turnStiffness", "0.01", "N.m/rad", null, "sheet", true)), JointId = pivot, FreePlace = "0" }, "springId");
            if (what == "motor")
                orders = $"[{{'do':'moveTo','axis':'joint:{pivot}','to':'1','unit':'deg','in':'0.1'}}]";
        }

        // The wheel was given for a smaller box.
        if (what == "shape")
        {
            await project.Do(new SetContactShapeCommand { BodyId = box, Kind = ContactShapeRecord.Wheel, CentreX = 0, CentreY = 0, CentreZ = 0, AxisX = 0, AxisY = 1, AxisZ = 0, Radius = 10, Width = 20, Surface = "pla" });
            await project.Do(new SetBoxSizeCommand { BoxId = box, SizeX = 20, SizeY = 20, SizeZ = 21 });
        }

        // The arm hangs on a tall box and swings down to its stop at 5 degrees.
        if (what == "stop")
        {
            var swing = await project.Join(JointRecord.Pivot, box, "+y", await Box(project, (10, 20, 45), (60, 10, 10), "5"));
            await project.Do(new SetJointLimitsCommand { JointId = swing, LowerCos = Math.Cos(5 * Degree), LowerSin = -Math.Sin(5 * Degree), UpperCos = Math.Cos(5 * Degree), UpperSin = Math.Sin(5 * Degree) });
        }
        Says(await Check(project, await project.Motion([], orders)), Verdict.NotVerified, reason);
    }

    // The machine that a person holds is calculated with no floor, so its bodies must stay above it, with the gap of the motion.
    [Theory]
    [InlineData(-1.05, Verdict.NotVerified)]
    [InlineData(-1.2, Verdict.Good)]
    public async Task A_Held_Machine_Must_Stay_Above_The_Floor(double height, Verdict word)
    {
        var project = await Floor(height);
        var carriage = await CheckMotionTests.Build(given: project);
        // The lowest face of the carriage is at 0. It needs the 1 mm between two places and the 0.1 mm that the motion permits.
        var answer = await Check(project, carriage.Motion);
        Assert.Equal(word, Line(answer).Verdict);
    }

    // The carriage of the test before, 1.2 mm above the floor, with a ball that a person gave. Its faces count still, and a ball that is larger than the body too.
    [Theory]
    [InlineData(5, 2, 20, FloorWalk.TooNear)]
    [InlineData(-1.2, 2, 20, null)]
    [InlineData(-1.2, 12, 20, FloorWalk.TooNear)]
    [InlineData(-1.2, 2, 21, MachineWords.OldContactShape)]
    public async Task A_Given_Ball_Does_Not_Hide_The_Body(double height, double radius, double size, string? reason)
    {
        var project = await Floor(height);
        var carriage = await CheckMotionTests.Build(given: project);
        await project.Do(new SetContactShapeCommand { BodyId = carriage.Body, Kind = ContactShapeRecord.Ball, CentreX = 0, CentreY = 0, CentreZ = 0, Radius = radius, Surface = "pla" });
        if (size != 20)
            await project.Do(new SetBoxSizeCommand { BoxId = carriage.Body, SizeX = 20, SizeY = 20, SizeZ = size });
        var line = Line(await Check(project, carriage.Motion));
        Assert.Equal(reason is null ? Verdict.Good : Verdict.NotVerified, line.Verdict);
        Assert.StartsWith(reason ?? string.Empty, line.Reason ?? string.Empty, StringComparison.Ordinal);
    }

    // The leg turns and its long end goes about 10 mm below the floor. The ball that the person gave is at its short end.
    [Fact]
    public async Task A_Leg_That_Turns_Into_The_Floor_Is_Never_Good()
    {
        var project = await Floor(-60);
        var hip = await project.Box((0, 0, 0), (20, 20, 20));
        var leg = await project.Box((-90, 20, 5), (110, 10, 10), "5");
        var joint = await project.Join(JointRecord.Pivot, hip, "+y", leg);
        await project.Do(new SetContactShapeCommand { BodyId = leg, Kind = ContactShapeRecord.Ball, CentreX = 50, CentreY = 0, CentreZ = 0, Radius = 5, Surface = "pla" });
        var motion = await project.Do(new AddMotionCommand { MotionName = "Leg", HeldBodyIds = hip.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1, AllowedGap = 1, AllowedTurn = "1",
            Orders = $"[{{\"do\":\"moveTo\",\"axis\":\"joint:{joint}\",\"to\":\"-50\",\"unit\":\"deg\",\"in\":\"0.2\"}}]" }, "motionId");
        Says(await Check(project, motion), Verdict.NotVerified, FloorWalk.TooNear);
    }

    // A flat landing: the order of its corners decides. The shock does not hide what nobody knows.
    [Theory]
    [InlineData("nothing", Verdict.Depends, MotionGround.HasShock)]
    [InlineData("friction", Verdict.NotVerified, MotionGround.UnknownFriction)]
    [InlineData("wall", Verdict.NotVerified, MachineWords.CanTouch)]
    [InlineData("far", Verdict.Depends, MotionGround.HasShock)]
    public async Task A_Shock_Hides_No_Unknown(string what, Verdict word, string reason)
    {
        var project = await Floor(-2, bounce: "0.3", isSure: what != "friction");
        var box = await Box(project, (0, 0, 0), (20, 20, 20));
        var orders = Short;
        if (what is "wall" or "far")
        {
            // The arm says which machine moves.
            var pivot = await project.Join(JointRecord.Pivot, box, "+y", await Box(project, (-20, 20, 5), (60, 10, 10), "5"));
            await project.Do(new AddMotorCommand { JointId = pivot, SheetId = await project.Do(new AddDataSheetCommand { Sheet = MotorRecordTests.Text("component", string.Join(',', CheckMotionTests.Motor("0.4", "750", "1/min", "0.2")), "\"reference\":\"ST-3215-C046\",") }, "sheetId") }, "motorId");
            await project.Box((0, what == "wall" ? -20.5 : -200, 0), (20, 20, 20));
            orders = $"[{{'do':'moveTo','axis':'joint:{pivot}','to':'5','unit':'deg','in':'0.1'}}]";
        }
        var answer = await Check(project, await project.Motion([], orders));
        Assert.Equal(word, Line(answer).Verdict);
        Assert.StartsWith(reason, Line(answer).Reason!, StringComparison.Ordinal);
        Assert.Equal(what == "far", answer.NotCounted.Any(text => text.StartsWith(MotionGround.AfterStop, StringComparison.Ordinal)));
    }

    // Two arms with no motor, and a transmission between them that the run does not have.
    [Fact]
    public async Task A_Transmission_With_No_Motor_Is_Not_Verified()
    {
        var project = await Floor();
        var box = await Box(project, (0, 0, 0), (60, 60, 60), "2000");
        var one = await project.Join(JointRecord.Pivot, box, "+y", await Box(project, (30, 60, 25), (60, 10, 10), "20"));
        var other = await project.Join(JointRecord.Pivot, box, "-y", await Box(project, (30, -10, 25), (60, 10, 10), "20"));
        await project.Do(new AddTransmissionCommand
        {
            SheetId = await project.Sheet("transmission", MotorRecordTests.Value("eta", "0.5", "1", null, "sheet", true), MotorRecordTests.Value("etaBack", "0.5", "1", null, "sheet", true)),
            DriverJointId = one,
            DrivenJointId = other,
            RatioTop = "1",
            RatioBottom = "1",
        }, "transmissionId");
        Says(await Check(project, await project.Motion([], "[{'do':'wait','for':'0.03'}]")), Verdict.NotVerified, MotionGround.HasCoupling);
    }

    private static Task<MachineReading> Reading(MachineReaderTests.Project project, Guid motion) => project.Session.Read((view, _) =>
        MachineReader.Begin(SectionView.Live(view), project.Backend, view.Records<MotionRecord>().Single(item => item.Id == motion), CancellationToken.None));

    // GND-48 (K48): the size of a slice changes no byte of the answer, and a stop is quick.
    [Fact]
    public async Task The_Slices_Change_No_Byte()
    {
        var (project, _, motion) = await Arm(0, "5", "5");
        var query = new CheckMotionQuery { MotionId = motion };
        var (machine, record, orders, contact, ground) = await project.Session.Read((view, _) =>
        {
            var document = SectionView.Live(view);
            var record = view.Records<MotionRecord>().Single();
            var reading = MachineReader.Begin(document, project.Backend, record, CancellationToken.None);
            var orders = MotionOrders.Of(record.Orders, reading.Joints);
            return (reading.Machine(CancellationToken.None), record, orders, MotionContact.Begin(document, project.Backend, reading, orders, null, CancellationToken.None),
                MotionGround.Begin(document, project.Backend, reading, null, CancellationToken.None)!);
        });
        var told = new List<int>();
        string Answer(int slice, CancellationToken stop = default)
        {
            var count = 0;
            var answer = MotionCheck.Answer(machine, record, orders, query, contact, ground, null, (_, _) => count++, stop, slice);
            told.Add(count);
            return JsonSerializer.Serialize(answer);
        }

        var one = Answer(1000);
        Assert.Contains("largest tilt", one, StringComparison.Ordinal);
        Assert.Equal(one, Answer(250));
        Assert.Equal(one, Answer(25));
        Assert.True(told[0] < told[2], string.Join(", ", told));
        using var source = new CancellationTokenSource();
        source.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => Answer(250, source.Token));
    }
}
