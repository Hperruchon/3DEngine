using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Mechanics;
using Design.Contracts.Joints;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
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
    private const string Lift = "[{'do':'moveTo','axis':'joint:@','to':'42','unit':'mm','in':'0.1'}]";
    private const string Short = "[{'do':'wait','for':'0.2'}]";

    // A floor of steel. With no sheet, nobody knows its friction.
    private static async Task<MachineReaderTests.Project> Floor(double height = 0, bool isKnown = true, string? bounce = null, bool isSure = true, string friction = "0.3", string state = "measured", IGeometryBackend? backend = null, string? lowest = null, string? middle = null)
    {
        var project = new MachineReaderTests.Project(own: backend);
        await project.Do(new SetFloorCommand { Height = height, NormalX = 0, NormalY = 0, NormalZ = 1, Surface = "steel" });
        if (!isKnown)
            return project;
        var sheet = await project.Do(new AddDataSheetCommand { Sheet = (await project.Session.Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets.Single(sheet => sheet.Key == "pla+steel").Text }, "sheetId");
        if (bounce is not null)
            await project.Do(new SetDataValueCommand { SheetId = sheet, Key = "bounce", Value = bounce, Low = bounce, High = bounce, Unit = "1", State = "measured", Source = "Written for the test." });
        if (!isSure || friction != "0.3")
            await project.Do(new SetDataValueCommand { SheetId = sheet, Key = "friction", Value = middle ?? friction, Low = lowest ?? friction, High = friction, Unit = "1", State = isSure ? state : "unconfirmed", Source = "Written for the test." });
        return project;
    }

    private static async Task<Guid> Box(MachineReaderTests.Project project, (double X, double Y, double Z) low, (int X, int Y, int Z) size, string mass = "100")
    {
        var body = await project.Box(low, size, mass);
        await project.Do(new SetContactShapeCommand { BodyId = body, Kind = ContactShapeRecord.Faces, Surface = "pla" });
        return body;
    }

    // An arm on the side of a box. The mass centres of the two bodies are on the axis of the pivot, so the arm turns the box and does not push it.
    private static async Task<(MachineReaderTests.Project Project, Guid Pivot, Guid Motion)> Arm(double height, string mass = "50", string to = "10", string stall = "0.4", string rated = "0.2", bool isShort = false)
    {
        var project = await Floor(height);
        var box = await Box(project, (0, 0, 0), (20, 20, 20));
        var pivot = await project.Join(JointRecord.Pivot, box, "+y", await Box(project, (isShort ? 0 : -20, 20, 5), (isShort ? 20 : 60, 10, 10), mass));
        await project.Do(new AddMotorCommand
        {
            JointId = pivot,
            SheetId = await project.Do(new AddDataSheetCommand { Sheet = MotorRecordTests.Text("component", string.Join(',', CheckMotionTests.Motor(stall, "750", "1/min", rated)), "\"reference\":\"ST-3215-C046\",") }, "sheetId"),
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
        Assert.Equal(word == Verdict.Depends || reason == MotionGround.UnknownFriction, Line(answer).Numbers.Count > 0);
        Assert.NotEqual(Verdict.Good, answer.Verdict);
    }

    // Nobody holds the wedge, and it slides on a slope of 0.41 with no effort. It is "good" only when its slip stays below the gap for each friction, bounce and order of the
    // shocks. The judge is the slide of a block: half of g (sin - friction cos) t2, with the lowest friction that the data permit.
    [NativeManifoldTheory]
    [InlineData("0.31", "0.31", "measured", "0", "0.02", 1.4, Verdict.Good)]
    [InlineData("0.31", "0.31", "published", "0", "0.02", 1.4, Verdict.Good)] // The lowest friction is 0.31 / 1.2.
    [InlineData("0", "0.41", "measured", "0", "0.04", 2.9, Verdict.Depends)] // The slip is 1.49 mm with the middle friction, and 2.98 mm with no friction.
    [InlineData("0.31", "0.31", "measured", "0", "0.02", 1.1, Verdict.Depends)] // The gap must leave 1 mm to the first run.
    [InlineData("0.31", "0.31", "unconfirmed", "0", "0.02", 50, Verdict.NotVerified)]
    [InlineData("0.31", "0.31", "measured", "0.3", "0.02", 50, Verdict.Depends)]
    [InlineData("0.31", "0.31", "measured", null, "0.02", 50, Verdict.Depends)]
    [InlineData("0.31", "0.31", "measured", "0", "0.02", 50, Verdict.Depends, true)] // A joint that its motor holds: nobody calculates its effort during a slide.
    public async Task A_Slide_Is_Good_Only_For_Each_Friction_Bounce_And_Order(string low, string high, string state, string? bounce, string time, double gap, Verdict word, bool hasMotor = false)
    {
        using var backend = new ManifoldGeometryBackend();
        var project = await Floor(bounce: bounce, friction: high, state: state, backend: backend, lowest: low, middle: low == high ? high : "0.205");
        var wedge = await Wedge(project, 5, (0, 0), (40, 15), (5, 40));
        if (hasMotor)
            await BallArm(project, wedge, (10, 10, 5), "5", face: await Top(project, wedge));
        var size = Math.Sqrt(1 + 0.41 * 0.41);
        var motion = await project.Do(new AddMotionCommand { MotionName = "Slide", Orders = $"[{{\"do\":\"wait\",\"for\":\"{time}\"}}]", HeldBodyIds = "", WeightX = 0.41 / size, WeightY = 0, WeightZ = -1 / size, AllowedGap = gap }, "motionId");
        var answer = await Check(project, motion);
        Assert.Equal(word, answer.Verdict);
        if (word != Verdict.Good)
            return;
        Assert.StartsWith(MotionGround.Walks, Line(answer).Reason!, StringComparison.Ordinal);
        var slip = 0.5 * G * 1000 * (0.41 - 0.31) / size * 0.02 * 0.02;
        Assert.InRange(Number(Line(answer), "longest slip"), 0.99 * slip, 1.01 * slip);
    }

    // A corner of the wedge starts 0.9 mm above the floor and lands. The top of its pole of 600 mm then moves 605 x 0.9 / 120 = 4.5 mm: this way decides, and not the one of the mass centre.
    [NativeManifoldTheory]
    [InlineData(1.8, Verdict.Depends)]
    [InlineData(4.5, Verdict.Depends)]
    [InlineData(50, Verdict.Good)]
    public async Task A_High_Body_That_Lands_Moves_By_The_Way_Of_Its_Top(double gap, Verdict word)
    {
        using var backend = new ManifoldGeometryBackend();
        var project = await Floor(bounce: "0", backend: backend);
        const double X = 0.9 / 120;
        var z = Math.Sqrt(1 - X * X);
        await project.Do(new SetFloorCommand { Height = 0, NormalX = X, NormalY = 0, NormalZ = z, Surface = "steel" });
        var wedge = await Wedge(project, 5, (0, -60), (120, 1), (5, 60));
        await project.Join(JointRecord.Fixed, wedge, await Top(project, wedge), await Box(project, (35, -5, 5), (10, 10, 600), "1"));
        var motion = await project.Do(new AddMotionCommand { MotionName = "Land", Orders = "[{\"do\":\"wait\",\"for\":\"0.02\"}]", HeldBodyIds = "", WeightX = -X, WeightY = 0, WeightZ = -z, AllowedGap = gap }, "motionId");
        Assert.Equal(word, Line(await Check(project, motion)).Verdict);
    }

    private static async Task<string> Top(MachineReaderTests.Project project, Guid wedge)
        => (await project.Session.Query<ConnectorsInfo>(new GetConnectorsQuery { BodyId = wedge })).Result!.Faces.First(each => each.Reference.ItemId is null).Reference.Element;

    // A flat body with three corners that touch the floor. No side is parallel to an axis of the floor, so a tilted one comes down on one corner after the other.
    private static async Task<Guid> Wedge(MachineReaderTests.Project project, double height, params (double X, double Y)[] corners)
    {
        var sketch = await project.Do(new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        List<Guid> points = [];
        foreach (var (x, y) in corners)
            points.Add(await project.Do(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId"));
        for (var at = 0; at < points.Count; at++)
            await project.Do(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[at], EndPointId = points[(at + 1) % points.Count] }, "lineId");
        var body = await project.Do(new ExtrudeCommand { SketchId = sketch, Distance = height });
        await project.Do(new SetBodyMaterialCommand { BodyId = body, Filling = "full" });
        await project.Do(new SetBodyMassCommand { BodyId = body, Mass = "100", MassLow = "100", MassHigh = "100", State = "measured", Source = "Written for the test." });
        await project.Do(new SetContactShapeCommand { BodyId = body, Kind = ContactShapeRecord.Faces, Surface = "pla" });
        return body;
    }

    // Nobody holds the box. On a flat floor it stays, for each friction of the floor.
    [Fact]
    public async Task A_Box_On_The_Floor_Stays_At_Its_Place()
    {
        var project = await Floor();
        await Box(project, (0, 0, 0), (20, 20, 20));
        var answer = await Check(project, await project.Motion([], Short));
        Assert.Equal((Verdict.Good, Verdict.Good), (Line(answer).Verdict, answer.Verdict));
        Assert.All(Line(answer).Numbers, number => Assert.InRange(number.Value, 0, 0.01));
        Assert.Contains(MotionGround.OwnJoint, answer.NotCounted);
    }

    // Row S7.21. The weight leans, as on a slope: the box of 20 mm needs a friction that is its tangent, and its load comes to 10 mm - 10 mm * tangent from the border. The friction of the library
    // is published, from 0.14 to 0.23, so the tangent must stay below 0.14 / 1.2 = 0.117. The high box is 4 mm wide: its load is 0.4 mm inside, and a small lift turns it over.
    [Theory]
    [InlineData("0.3", "measured", 0.26, 20, Verdict.Good, StandCase.Stands)]
    [InlineData("0.3", "published", 0.1, 20, Verdict.Good, StandCase.Stands)]
    [InlineData("0.3", "published", 0.13, 20, Verdict.Depends, StandCase.NearSlip)]
    [InlineData("0.3", "published", 0.16, 20, Verdict.Depends, GroundScene.Slips)]
    [InlineData("0.31", "published", 0.27, 20, Verdict.Depends, StandCase.NearSlip)]
    [InlineData("0.31", "supposed", 0.1, 20, Verdict.Depends, StandCase.IsSupposed)]
    [InlineData("0.31", "measured", 0.33, 20, Verdict.Depends, MotionGround.OneRun)]
    [InlineData("1.6", "measured", 0.1, 20, Verdict.Depends, StandCase.OutsideTested)]
    [InlineData("0.31", "measured", 0.08, 4, Verdict.Depends, StandCase.NearBorder)]
    public async Task A_Box_On_A_Slope_Needs_Its_Friction(string friction, string state, double tangent, int width, Verdict word, string reason)
    {
        // The library has 0.14 to 0.23, and "measured" with 0.3 writes the number.
        var project = await Floor(friction: friction == "0.3" && state == "measured" ? "0.30" : friction, state: state);
        await Box(project, (0, 0, 0), (width, 20, width == 4 ? 40 : 20));
        var motion = await project.Do(new AddMotionCommand { MotionName = "Slope", Orders = "[{\"do\":\"wait\",\"for\":\"0.03\"}]", HeldBodyIds = "", WeightX = tangent, WeightY = 0, WeightZ = -1 }, "motionId");
        var answer = await Check(project, motion);
        Assert.Equal((word, word), (Line(answer).Verdict, answer.Verdict));
        Assert.EndsWith(reason, Line(answer).Reason!, StringComparison.Ordinal);
        if (reason != MotionGround.OneRun)
            Assert.InRange(Number(Line(answer), "friction that the machine needs"), tangent - 1e-6, tangent + 1e-6);
    }

    // The machine of the box and the arm stands, so its motor has the check of a held machine. A motor that is too weak is refused, and the floor is not alone.
    // Another start rocks the machine by some millimetres. Another object at 2 mm is too near for this.
    [Theory]
    [InlineData("0.4", "0.2", 40, Verdict.Good, Verdict.Good)]
    [InlineData("0.4", "0.2", 2, Verdict.Depends, Verdict.Depends)]
    [InlineData("0.000002", "0.000001", 40, Verdict.Refused, Verdict.Depends)]
    public async Task A_Machine_That_Stands_Has_The_Check_Of_Its_Motors(string stall, string rated, int gap, Verdict motor, Verdict floor)
    {
        var (project, pivot, _) = await Arm(0, "10", stall: stall, rated: rated, isShort: true);
        await project.Box((0, -20 - gap, 0), (20, 20, 20));
        var orders = $"[{{'do':'moveTo','axis':'joint:{pivot}','to':'1','unit':'deg','in':'0.05'}}]".Replace('\'', '"');
        var motion = await project.Do(new AddMotionCommand { MotionName = "Turn", Orders = orders, HeldBodyIds = "", WeightX = 0, WeightY = 0, WeightZ = -1, AllowedGap = 0.1, AllowedTurn = "0.1" }, "motionId");
        var answer = await Check(project, motion);
        Assert.Equal((motor, floor, motor), (Line(answer, "motor").Verdict, Line(answer).Verdict, answer.Verdict));
    }

    // Row S7.22 (ADR-0843). A box of 100 g between two feet, each on its own motor. One foot can have all the weight of 1.96 N at its far corner, with the force leaning by the highest friction:
    // sqrt(1 + 1.5²) * 1.96 N * (sqrt(30² + 15²) mm + 1 mm) = 0.122 N.m. The motor holds it with 0.147 N.m (1.2 times more), or the two words are not "good".
    [Theory]
    [InlineData("0.4", "0.2", "wait", Verdict.Good, Verdict.Good)]
    [InlineData("0.4", "0.13", "wait", Verdict.Depends, Verdict.Depends)]
    [InlineData("0.4", "0.2", "leg", Verdict.Depends, Verdict.Depends)]
    public async Task A_Machine_On_Two_Motorised_Feet_Stands(string stall, string rated, string what, Verdict motor, Verdict floor)
    {
        var project = await Floor();
        var body = await Box(project, (0, 0, 5), (20, 20, 20));
        var left = await Foot(20, "+y");
        await Foot(-10, "-y");
        var orders = (what == "leg" ? $"[{{'do':'moveTo','axis':'joint:{left}','to':'5','unit':'deg','in':'0.03'}}]" : "[{'do':'wait','for':'0.03'}]").Replace('\'', '"');
        var answer = await Check(project, await project.Do(new AddMotionCommand { MotionName = "Stand", Orders = orders, HeldBodyIds = "", WeightX = 0, WeightY = 0, WeightZ = -1, AllowedGap = 0.1, AllowedTurn = "0.1" }, "motionId"));
        Assert.Equal((floor, motor), (Line(answer).Verdict, answer.Verdict));
        Assert.Contains(answer.Lines, line => line.Name.StartsWith("motor", StringComparison.Ordinal) && line.Verdict == motor);

        async Task<Guid> Foot(int y, string face)
        {
            var pivot = await project.Join(JointRecord.Pivot, body, face, await Box(project, (-20, y, 0), (60, 10, 10), "50"));
            await project.Do(new AddMotorCommand { JointId = pivot, SheetId = await project.Do(new AddDataSheetCommand { Sheet = MotorRecordTests.Text("component", string.Join(',', CheckMotionTests.Motor(stall, "750", "1/min", rated)), "\"reference\":\"ST-3215-C046\",") }, "sheetId") }, "motorId");
            return pivot;
        }
    }

    // The review of S7.22. The two motors of the leg turn against each other, so the machine stands still on its wide foot. Each motor turns at up to 9 turns a minute, and it gives almost nothing there when its
    // free speed is 10: it cannot hold the machine alone, although it holds it when it does not turn.
    [Theory]
    [InlineData("750", Verdict.Good)]
    [InlineData("10", Verdict.Depends)]
    public async Task A_Leg_That_Turns_Has_The_Effort_Of_Its_Speed(string free, Verdict word)
    {
        var project = await Floor();
        var body = await Box(project, (0, 0, 15), (20, 20, 20), "10");
        List<string> lines = [];
        var middle = await Box(project, (0, 20, 15), (20, 5, 20), "20");
        await Turns(body, middle, "1");
        await Turns(middle, await Box(project, (-20, -20, 0), (60, 60, 10), "80"), "-1");

        var orders = $"[{{\"do\":\"together\",\"lines\":[{string.Join(',', lines)}]}}]";
        var answer = await Check(project, await project.Do(new AddMotionCommand { MotionName = "Turn", Orders = orders, HeldBodyIds = "", WeightX = 0, WeightY = 0, WeightZ = -1, AllowedGap = 0.1, AllowedTurn = "0.1" }, "motionId"));
        Assert.Equal((word, word), (Line(answer).Verdict, answer.Verdict));
        Assert.All(answer.Lines.Where(line => line.Name.StartsWith("motor", StringComparison.Ordinal)), line => Assert.Equal((word, word == Verdict.Good ? null : MotionCheck.OneLegCarries), (line.Verdict, line.Reason)));

        async Task Turns(Guid parent, Guid child, string to)
        {
            var pivot = await project.Join(JointRecord.Pivot, parent, "+y", child);
            await project.Do(new AddMotorCommand { JointId = pivot, SheetId = await project.Do(new AddDataSheetCommand { Sheet = MotorRecordTests.Text("component", string.Join(',', CheckMotionTests.Motor("0.4", free, "1/min", "0.3")), "\"reference\":\"ST-3215-C046\",") }, "sheetId") }, "motorId");
            lines.Add($"[{{\"do\":\"moveTo\",\"axis\":\"joint:{pivot}\",\"to\":\"{to}\",\"unit\":\"deg\",\"in\":\"0.03\"}}]");
        }
    }

    // The review of S7.21. A light foot with a heavy box above it, held by a fixed joint. The weight leans, so its way to the border is less than the one on the floor: a start of 0.1 mm and
    // 0.1 degrees has more energy than it needs to turn over (0.135 mm against 0.112 mm in the first case, calculated by the reviewer).
    [Theory]
    [InlineData("1.5", 1.45, 80, 15.041, 40)]
    [InlineData("1.5", 1.45, 120, 23.464, 60)]
    [InlineData("1.4", 1.3, 80, -6.218, 60)]
    public async Task A_Start_That_Can_Turn_A_Leaning_Machine_Over_Is_Not_Good(string friction, double tangent, int width, double middle, int height)
    {
        var project = await Floor(friction: friction, bounce: "0.5");
        var foot = await Box(project, (0, 0, 0), (width, 20, 5), "5");
        await project.Join(JointRecord.Fixed, foot, "+z", await Box(project, (middle - 5, 5, height - 5), (10, 10, 10), "500"));
        var motion = await project.Do(new AddMotionCommand { MotionName = "Lean", Orders = "[{\"do\":\"wait\",\"for\":\"0.03\"}]", HeldBodyIds = "", WeightX = tangent, WeightY = 0, WeightZ = -1 }, "motionId");
        Says(await Check(project, motion), Verdict.Depends, $"{MotionGround.NoFall}; {StandCase.NearBorder}");
    }

    // The review of S7.21. A slider lifts 500 g by 10 mm above a foot of 10 mm, with 0.77 of the weight on the floor at the least. With the size of the start, 24 mm, it has 0.51 mm to
    // turn over and needs 0.42 mm. With the largest one, 33 mm, it has 0.38 mm and needs 0.47 mm, and more for the energy that the slider can add.
    [Fact]
    public async Task A_Machine_That_Becomes_High_Is_Not_Good()
    {
        var project = await Floor(bounce: "0.5");
        var slider = await project.Join(JointRecord.Slider, await Box(project, (0, 0, 0), (10, 10, 5), "5"), "+z", await Box(project, (0, 0, 10), (10, 10, 10), "500"));
        await project.Do(new AddMotorCommand
        {
            JointId = slider,
            SheetId = await project.Do(new AddDataSheetCommand { Sheet = MotorRecordTests.Text("component", string.Join(',', CheckMotionTests.Motor("4", "60000", "1/min", "2")), "\"reference\":\"ST-3215-C046\",") }, "sheetId"),
        }, "motorId");
        await project.Do(new AddTransmissionCommand
        {
            SheetId = await project.Sheet("transmission", MotorRecordTests.Value("eta", "0.9", "1"), MotorRecordTests.Value("etaBack", "0.9", "1"), MotorRecordTests.Value("play", "0.001", "mm")),
            DriverJointId = slider, DrivenJointId = slider, Lead = "8",
        }, "transmissionId");
        Says(await Check(project, await project.Motion([], $"[{{'do':'moveTo','axis':'joint:{slider}','to':'10','unit':'mm','in':'0.14'}}]")), Verdict.Depends, $"{MotionGround.NoFall}; {StandCase.NearBorder}");
    }

    // A foot of 20 mm and 100 g, with a box beside its middle: the load comes (20 mass / (100 + mass)) mm nearer to the border at 10 mm. The low side and the high side of the mass have
    // their runs: with 6 g nothing changes, and with 12 g the load is too near.
    [Theory]
    [InlineData("6", Verdict.Good, StandCase.Stands)]
    [InlineData("12", Verdict.Depends, StandCase.NearBorder)]
    public async Task Both_Ends_Of_A_Mass_Must_Stand(string high, Verdict word, string reason)
    {
        var project = await Floor();
        var foot = await Box(project, (0, 0, 0), (20, 20, 20));
        var beside = await Box(project, (10, 5, 20), (40, 10, 10), "5");
        await project.Join(JointRecord.Fixed, foot, "+z", beside);
        await project.Do(new SetBodyMassCommand { BodyId = beside, Mass = "5", MassLow = "5", MassHigh = high, State = "measured", Source = "Written for the test." });
        var line = Line(await Check(project, await project.Motion([], "[{'do':'wait','for':'0.03'}]")));
        Assert.Equal(word, line.Verdict);
        Assert.EndsWith(reason, line.Reason!, StringComparison.Ordinal);
    }

    // A ball of 100 g and of 10 mm falls by 2 mm on the floor. Softest leg: 2 m g. Hardest: the laws of Hertz for the stiffest PLA of the library, and 2.5 m g. With no material, no highest one.
    // A ball that is not around the mass centre can turn during a soft shock, so its lowest force is 0 (the review of S7.21).
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(false, 3)]
    public async Task The_Force_Of_A_Shock_Is_A_Range(bool hasMaterial, double beside = 0)
    {
        var project = await Floor(-2, bounce: "0");
        var ball = await project.Box((0, 0, 0), (20, 20, 20), "100");
        await project.Do(new SetContactShapeCommand { BodyId = ball, Kind = ContactShapeRecord.Ball, CentreX = beside, CentreY = 0, CentreZ = 0, Radius = 10, Surface = "pla" });
        if (hasMaterial)
            await project.Do(new SetBodyMaterialCommand
            {
                BodyId = ball,
                MaterialId = await project.Do(new AddDataSheetCommand { Sheet = (await project.Session.Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets.Single(sheet => sheet.Key == "pla-basic").Text }, "sheetId"),
                Filling = "full",
            });
        var answer = await Check(project, await project.Motion([], "[{'do':'wait','for':'0.05'}]"));
        var line = Line(answer, MotionGround.ShockLine);
        const double weight = 0.1 * G, energy = 1.25 * 0.1 * 2 * G * 0.002;
        Assert.Equal((Verdict.Depends, hasMaterial ? MotionGround.Softness : MotionGround.NoHighest), (line.Verdict, line.Reason));
        Assert.InRange(Number(line, "lowest force"), beside > 0 ? 0 : 2 * weight * 0.999, beside > 0 ? 0 : 2 * weight * 1.001);
        Assert.Equal(hasMaterial ? 2 : 1, line.Numbers.Count);
        if (hasMaterial)
        {
            var stiffness = 4.0 / 3 * 2910e6 / (1 - 0.43 * 0.43) * Math.Sqrt(0.01);
            var highest = Math.Pow(stiffness * stiffness * energy * energy * energy, 0.2) + 2.5 * weight;
            Assert.InRange(Number(line, "highest force"), highest * 0.999, highest * 1.001);
        }

        Assert.Contains(MotionGround.PushInShock, answer.NotCounted);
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
        var answer = await Check(project, await project.Motion([], "[{'do':'wait','for':'0.03'}]"));

        // Each other start lands on one corner after the other, and nobody knows the shock. It is too slow to turn the boxes over.
        Assert.Equal((Verdict.Good, Verdict.Good), (Line(answer).Verdict, answer.Verdict));
        Assert.All(Line(answer).Numbers.Take(3), number => Assert.InRange(number.Value, 0, 0.01));
        Assert.Equal(0, Number(Line(answer), "falls"));
        Assert.InRange(Number(Line(answer), "runs with no answer"), 50, 60);
    }

    private static async Task<(MachineReaderTests.Project Project, Guid Foot)> BallFoot((int X, int Y, int Z) size, double radius, string mass, string state = "measured")
    {
        var project = await Floor(bounce: "0", friction: "0.9", state: state);
        var foot = await Box(project, (0, 0, 0), size, mass);
        await project.Do(new SetContactShapeCommand { BodyId = foot, Kind = ContactShapeRecord.Ball, CentreX = 0, CentreY = 0, CentreZ = 0, Radius = radius, Surface = "pla" });
        return (project, foot);
    }

    // An arm of 100 mm with a ball at its end, and its motor.
    private static async Task<Guid> BallArm(MachineReaderTests.Project project, Guid parent, (double X, double Y, double Z) low, string mass, string stall = "0.4", string rated = "0.2", string face = "+y")
    {
        var arm = await Box(project, low, (100, 10, 10), mass);
        await project.Do(new SetContactShapeCommand { BodyId = arm, Kind = ContactShapeRecord.Ball, CentreX = 45, CentreY = 0, CentreZ = 0, Radius = 5, Surface = "pla" });
        var pivot = await project.Join(JointRecord.Pivot, parent, face, arm);
        await project.Do(new AddMotorCommand { JointId = pivot, SheetId = await project.Do(new AddDataSheetCommand { Sheet = MotorRecordTests.Text("component", string.Join(',', CheckMotionTests.Motor(stall, "750", "1/min", rated)), "\"reference\":\"ST-3215-C046\",") }, "sheetId") }, "motorId");
        return pivot;
    }

    // A foot with a ball of 2 mm, and a plate with its middle 1.6 mm beside it. The motion of a ball that rolls, calculated on its own, brings the plate to the floor after 0.0506 s.
    private static async Task<(MachineReaderTests.Project Project, Guid Motion)> Leaning(string time, string state = "measured", double from = -1.4)
    {
        var (project, foot) = await BallFoot((4, 4, 4), 2, "1", state);
        await project.Join(JointRecord.Fixed, foot, "+z", await Box(project, (from, -3, 4), (10, 10, 3), "41"));
        return (project, await project.Motion([], $"[{{'do':'wait','for':'{time}'}}]"));
    }

    // ADR-0829: GND-24 (K24) for the query. No start falls, the start decides, and each start falls.
    [Theory]
    [InlineData("0.04", "measured", Verdict.Depends, MotionGround.NoFall, 0, 0)]
    [InlineData("0.0506", "measured", Verdict.Depends, MotionGround.StartDecides, 1, 59)]
    [InlineData("0.061", "measured", Verdict.Refused, MotionGround.EachFalls, 60, 60)]
    [InlineData("0.061", "supposed", Verdict.Depends, MotionGround.EachFallsSupposed, 60, 60)]
    public async Task Sixty_Starts_Say_If_A_Machine_Falls(string time, string state, Verdict word, string reason, int least, int most)
    {
        var (project, motion) = await Leaning(time, state);
        var answer = await Check(project, motion);
        var line = Line(answer);
        Assert.Equal((word, reason), (line.Verdict, line.Reason!.Split(';')[0] == MotionGround.NoFall ? MotionGround.NoFall : line.Reason));
        Assert.InRange(Number(line, "falls"), least, most);
        Assert.Equal(0, Number(line, "runs with no answer"));
        Assert.Equal(least > 0, line.Numbers.Any(number => number.Name == "first run that falls"));
        if (most == 0)
            Assert.Equal(4.87, Number(line, "highest risk"), 0.01);
        Assert.Contains(MotionGround.MiddleInRuns, answer.NotCounted);
    }

    // A counterweight on the leaning foot. With 13 g the machine does not fall, and the runs take the whole range from 2 g to 13 g.
    [Theory]
    [InlineData("2", "2", Verdict.Refused, MotionGround.EachFalls)]
    [InlineData("2", "13", Verdict.Depends, MotionGround.StartDecides)]
    public async Task The_Runs_Take_The_Range_Of_A_Mass(string mass, string high, Verdict word, string reason)
    {
        var (project, foot) = await BallFoot((4, 4, 4), 2, "1");
        await project.Join(JointRecord.Fixed, foot, "+z", await Box(project, (-1.4, -3, 4), (10, 10, 3), "41"));
        var weight = await Box(project, (-5, 0, 8), (4, 4, 4), mass);
        await project.Join(JointRecord.Fixed, foot, "+z", weight);
        if (mass != high)
            await project.Do(new SetBodyMassCommand { BodyId = weight, Mass = mass, MassLow = mass, MassHigh = high, State = "measured", Source = "Written for the test." });
        var line = Line(await Check(project, await project.Motion([], "[{'do':'wait','for':'0.065'}]")));
        Assert.Equal((word, reason), (line.Verdict, line.Reason));
    }

    // A light arm on a heavy foot that is a ball. Its motor puts the arm on the floor, and that is no fall.
    [Fact]
    public async Task A_Limb_That_Its_Motor_Lowers_Does_Not_Fall()
    {
        var (project, foot) = await BallFoot((40, 40, 40), 20, "5000");
        var pivot = await BallArm(project, foot, (-10, 40, 15), "1");
        var line = Line(await Check(project, await project.Motion([], $"[{{'do':'moveTo','axis':'joint:{pivot}','to':'12','unit':'deg','in':'0.03'}}]")));
        Assert.Equal(Verdict.Depends, line.Verdict);
        Assert.DoesNotContain(line.Numbers, number => number.Name == "falls" && number.Value > 0);
    }

    // The plate has its middle beside a flat foot.
    private static async Task<(MachineReaderTests.Project Project, Guid Motion)> FlatFoot()
    {
        var project = await Floor(bounce: "0.3");
        var foot = await Box(project, (0, 0, 0), (20, 20, 20), "10");
        await project.Join(JointRecord.Fixed, foot, "+z", await Box(project, (-6, -20, 20), (60, 60, 10), "1000"));
        return (project, await project.Motion([], Short));
    }

    // Some starts have a shock that nobody knows before they fall, so the machine is not refused.
    [Fact]
    public async Task A_Run_With_No_Answer_Refuses_Nothing()
    {
        var (project, motion) = await FlatFoot();
        var line = Line(await Check(project, motion));
        Assert.Equal((Verdict.Depends, MotionGround.SomeFall), (line.Verdict, line.Reason));
        Assert.Equal(60, Number(line, "falls") + Number(line, "runs with no answer"));
        Assert.InRange(Number(line, "falls"), 30, 59);
    }

    // The arm of a held machine has a ball at its end, and it touches the floor at 11.5 degrees. The floor stops it, and its motor asks for more. A motor that is too weak
    // above the floor is refused. When the ground has no numbers, the motor keeps its own check.
    [Theory]
    [InlineData("11", "0", "0.4", Verdict.Depends, Verdict.Depends, 0, 0.001)]
    [InlineData("13", "0", "0.4", Verdict.Depends, Verdict.Depends, 1, 2)]
    [InlineData("10.5", "0", "0.001", Verdict.Depends, Verdict.Refused, 0, 0)]
    [InlineData("13", "0", "0.001", Verdict.Depends, Verdict.Depends, 1, 180)]
    [InlineData("13", null, "0.4", Verdict.NotVerified, Verdict.Depends, 0, 0)]
    public async Task A_Held_Machine_Can_Touch_The_Floor(string to, string? bounce, string stall, Verdict word, Verdict motor, double least, double most)
    {
        var project = await Floor(-10, bounce: bounce);
        var box = await Box(project, (0, 0, 0), (20, 20, 20));
        var pivot = await BallArm(project, box, (-10, 20, 5), "5", stall, stall == "0.4" ? "0.2" : "0.0005");
        var answer = await Check(project, await project.Motion([box], $"[{{'do':'moveTo','axis':'joint:{pivot}','to':'{to}','unit':'deg','in':'0.05'}}]"));
        Assert.Equal((word, motor), (Line(answer).Verdict, Line(answer, "motor").Verdict));
        Assert.Equal(motor == Verdict.Refused, answer.Verdict == Verdict.Refused);
        if ((word, motor) == (Verdict.Depends, Verdict.Depends))
            Assert.InRange(Number(Line(answer, "motor"), "largest gap"), least, most);
        Assert.DoesNotContain(Line(answer).Numbers, number => number.Name.StartsWith("largest tilt", StringComparison.Ordinal));
    }

    // The floor stops the arm, and its spring gets more than it can hold (0.1 N.m/rad for 13 degrees). A strong spring is not "good", because the floor is not in its word.
    [Theory]
    [InlineData("0.001", Verdict.Refused)]
    [InlineData("2", Verdict.Depends)]
    public async Task A_Spring_On_The_Floor_Keeps_Its_Largest_Effort(string largest, Verdict word)
    {
        var project = await Floor(-10, bounce: "0");
        var box = await Box(project, (0, 0, 0), (20, 20, 20));
        var pivot = await BallArm(project, box, (-10, 20, 5), "5");
        await project.Do(new AddSpringCommand { SheetId = await project.Sheet("spring", MotorRecordTests.Value("turnStiffness", "0.1", "N.m/rad"), MotorRecordTests.Value("turnDamping", "0", "N.m.s/rad"), MotorRecordTests.Value("largestTorque", largest, "N.m")), JointId = pivot, FreePlace = "0" }, "springId");
        var answer = await Check(project, await project.Motion([box], $"[{{'do':'moveTo','axis':'joint:{pivot}','to':'13','unit':'deg','in':'0.05'}}]"));
        Assert.Equal((word, word), (Line(answer, "spring").Verdict, answer.Verdict));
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

    // Row S7.22. The box slides on a slope with the tangent 0.3 for 0.05 s, so its slip is g cos (tangent - friction) t^2 / 2, and the friction that it needs comes from the permitted slip.
    [Theory]
    [InlineData(false, "0.31", "published", 1.0, Verdict.NotVerified, MotionGround.UnknownFriction)]
    [InlineData(true, "0.3", "supposed", 1.0, Verdict.Depends, MotionGround.FrictionDecides)]
    [InlineData(true, "0.3", "published", 1.5, Verdict.Depends, MotionGround.FrictionDecides)]
    [InlineData(true, "0.3", "published", 3.0, Verdict.Depends, MotionGround.EachFriction)]
    public async Task A_Slide_Gives_The_Friction_That_The_Motion_Needs(bool isKnown, string friction, string state, double gap, Verdict word, string reason)
    {
        const double tangent = 0.3;
        var project = await Floor(isKnown: isKnown, friction: friction, state: state);
        await Box(project, (0, 0, 0), (40, 40, 10));
        var motion = await project.Do(new AddMotionCommand { MotionName = "Slide", Orders = "[{\"do\":\"wait\",\"for\":\"0.05\"}]", HeldBodyIds = "", WeightX = tangent, WeightY = 0, WeightZ = -1, AllowedGap = gap }, "motionId");
        var answer = await Check(project, motion);
        Says(answer, word, reason);
        var need = Math.Max(tangent - gap / 1000 / (G / Math.Sqrt(1 + tangent * tangent) * 0.05 * 0.05 / 2), state == "published" && isKnown ? 0.14 : 0);
        Assert.InRange(Number(Line(answer), "lowest friction with which the slip"), need - 0.001, need + 0.003);
    }

    // The review of S7.22. The upper body never touches the floor, so nobody needs its friction there.
    [Fact]
    public async Task A_Body_That_Does_Not_Touch_The_Floor_Has_No_Friction_To_Try()
    {
        var project = await Floor();
        var foot = await Box(project, (0, 0, 0), (40, 40, 10));
        var upper = await project.Box((10, 10, 10), (20, 20, 10), "10");
        await project.Do(new SetContactShapeCommand { BodyId = upper, Kind = ContactShapeRecord.Faces, Surface = "rubber" });
        await project.Join(JointRecord.Fixed, foot, "+z", upper);
        var line = Line(await Check(project, await project.Do(new AddMotionCommand { MotionName = "Slide", Orders = "[{\"do\":\"wait\",\"for\":\"0.05\"}]", HeldBodyIds = "", WeightX = 0.3, WeightY = 0, WeightZ = -1 }, "motionId")));
        Assert.InRange(Number(line, "lowest friction with a run"), 0.1399, 0.1401);
        Assert.InRange(Number(line, "highest friction with a run"), 0.2299, 0.2301);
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

    // A spring of 0.2 N.m/rad wants the arm at 30 degrees, and its damping takes each swing away. The motor of 0.02 N.m wants 0. So the arm goes to 30 degrees less motor / stiffness, or to
    // its stop. When the load drives, half of the losses are with the motor: it holds 0.02 / 0.5 N.m.
    [Theory]
    [InlineData("spring", 30 - 0.02 / 0.2 / Degree)]
    [InlineData("stop", 5)]
    [InlineData("gear", 30 - 0.04 / 0.2 / Degree)]
    public async Task A_Spring_A_Stop_And_A_Gear_Move_The_Joint(string what, double gap)
    {
        static string Value(string key, string value, string unit) => MotorRecordTests.Value(key, value, unit, null, "sheet", true);
        var project = await Floor(bounce: "0", friction: "0.29", state: "supposed");
        // The stop is hit in the air: a hit that goes to four corners with friction has no single answer (MotionFault.Shock).
        var up = what == "stop" ? 300 : 0;
        var box = await Box(project, (0, 0, up), (40, 20, 40), "5000");
        var pivot = await project.Join(JointRecord.Pivot, box, "+y", await Box(project, (-10, 20, up + 15), (60, 10, 10), "50"));
        await project.Do(new AddMotorCommand
        {
            JointId = pivot,
            SheetId = await project.Do(new AddDataSheetCommand { Sheet = MotorRecordTests.Text("component", string.Join(',', CheckMotionTests.Motor("0.02", "750", "1/min", "0.02")), "\"reference\":\"ST-3215-C046\",") }, "sheetId"),
        }, "motorId");
        await project.Do(new AddSpringCommand { SheetId = await project.Sheet("spring", Value("turnStiffness", "0.2", "N.m/rad"), Value("turnDamping", "0.004", "N.m.s/rad")), JointId = pivot, FreePlace = "30" }, "springId");
        if (what == "stop")
            await project.Do(new SetJointLimitsCommand { JointId = pivot, LowerCos = Math.Cos(5 * Degree), LowerSin = -Math.Sin(5 * Degree), UpperCos = Math.Cos(5 * Degree), UpperSin = Math.Sin(5 * Degree) });
        if (what == "gear")
            await project.Do(new AddTransmissionCommand { SheetId = await project.Sheet("transmission", Value("eta", "0.5", "1"), Value("etaBack", "0.5", "1"), Value("turnPlay", "0.001", "deg")), DriverJointId = pivot, DrivenJointId = pivot, RatioTop = "1", RatioBottom = "1" }, "transmissionId");
        var answer = await Check(project, await project.Motion([], "[{'do':'wait','for':'0.12'}]"));
        Assert.Equal(Verdict.Depends, Line(answer).Verdict);
        Assert.Equal(gap, Number(Line(answer, "motor "), "largest gap"), 0.1);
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
        var box = await Box(project, (0, 0, 0), (20, 20, 20));
        var orders = Short;
        if (what is "spring" or "motor" or "mass")
        {
            var arm = await Box(project, (10, 20, 5), (60, 10, 10));
            var pivot = await project.Join(JointRecord.Pivot, box, "+y", arm);
            if (what == "mass")
                await project.Do(new SetBodyRoleCommand { BodyId = arm, Role = BodyRecord.Excluded });
            if (what == "spring")
                await project.Do(new AddSpringCommand { SheetId = await project.Sheet("spring", MotorRecordTests.Value("turnStiffness", "0.01", "N.m/rad", null, "unconfirmed", true)), JointId = pivot, FreePlace = "0" }, "springId");
            if (what == "motor")
                orders = $"[{{'do':'moveTo','axis':'joint:{pivot}','to':'1','unit':'deg','in':'0.1'}}]";
        }

        // The wheel was given for a smaller box.
        if (what == "shape")
        {
            await project.Do(new SetContactShapeCommand { BodyId = box, Kind = ContactShapeRecord.Wheel, CentreX = 0, CentreY = 0, CentreZ = 0, AxisX = 0, AxisY = 1, AxisZ = 0, Radius = 10, Width = 20, Surface = "pla" });
            await project.Do(new SetBoxSizeCommand { BoxId = box, SizeX = 20, SizeY = 20, SizeZ = 21 });
        }
        Says(await Check(project, await project.Motion([], orders)), Verdict.NotVerified, reason);
    }

    // The machine that a person holds is calculated with no floor when its bodies stay above it, with the gap of the motion. If not, the floor is in the calculation.
    [Theory]
    [InlineData(-1.05, Verdict.Depends)]
    [InlineData(-1.2, Verdict.Good)]
    public async Task A_Held_Machine_Must_Stay_Above_The_Floor(double height, Verdict word)
    {
        var project = await Floor(height);
        var carriage = await CheckMotionTests.Build(given: project, order: Lift);
        // The lowest face of the carriage is at 0. It needs the 1 mm between two places and the 0.1 mm that the motion permits.
        var answer = await Check(project, carriage.Motion);
        Assert.Equal(word, Line(answer).Verdict);
    }

    // The carriage of the test before, 1.2 mm above the floor, with a ball that a person gave. Its faces count still, and a ball that is larger than the body too.
    [Theory]
    [InlineData(5, 2, 20, Verdict.Depends, MotionGround.OneRun)]
    [InlineData(-1.2, 2, 20, Verdict.Good, "")]
    [InlineData(-1.2, 12, 20, Verdict.NotVerified, MotionGround.StartsBelow)]
    [InlineData(-1.2, 2, 21, Verdict.NotVerified, MachineWords.OldContactShape)]
    public async Task A_Given_Ball_Does_Not_Hide_The_Body(double height, double radius, double size, Verdict word, string reason)
    {
        var project = await Floor(height);
        var carriage = await CheckMotionTests.Build(given: project, order: Lift);
        await project.Do(new SetContactShapeCommand { BodyId = carriage.Body, Kind = ContactShapeRecord.Ball, CentreX = 0, CentreY = 0, CentreZ = 0, Radius = radius, Surface = "pla" });
        if (size != 20)
            await project.Do(new SetBoxSizeCommand { BoxId = carriage.Body, SizeX = 20, SizeY = 20, SizeZ = size });
        var line = Line(await Check(project, carriage.Motion));
        Assert.Equal(word, line.Verdict);
        Assert.StartsWith(reason, line.Reason ?? string.Empty, StringComparison.Ordinal);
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

    // Row S6.2 (ADR-0854 item 1). The factors of the conditions also make the friction between two bodies wider, and the key holds it.
    [Fact]
    public async Task The_Conditions_Reach_The_Friction_Between_Two_Bodies()
    {
        var project = await Floor();
        var body = await Box(project, (0, 0, 5), (20, 20, 20));
        var sheets = (await project.Session.Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets;
        foreach (var (y, face, material) in new[] { (20, "+y", "pla-basic"), (-10, "-y", "s235jr") })
        {
            var foot = await Box(project, (-20, y, 0), (60, 10, 10), "50");
            await project.Join(JointRecord.Pivot, body, face, foot);
            var sheet = await project.Do(new AddDataSheetCommand { Sheet = sheets.Single(sheet => sheet.Key == material).Text }, "sheetId");
            await project.Do(new SetBodyMaterialCommand { BodyId = foot, MaterialId = sheet, Filling = "full" });
        }

        var motion = await project.Motion([], "[{'do':'wait','for':'0.03'}]");
        var keys = new List<string>();
        foreach (var (low, high) in new[] { (1.0, 1.0), (0.5, 1), (1, 2) })
        {
            await project.Do(new SetMotionConditionsCommand { Gravity = 9.81, FrictionLow = low, FrictionHigh = high });
            var reading = await Reading(project, motion);
            var inputs = new CalculationInputs("Test", 1);
            (await project.Session.Read((view, _) => MotionGround.Begin(SectionView.Live(view), project.Backend, reading, null, CancellationToken.None)!)).AddTo(inputs);
            keys.Add(inputs.Key());
        }

        Assert.Equal(3, keys.Distinct().Count());
    }

    // GND-48 (K48): the size of a slice and the count of workers change no byte of the answer, and a stop is quick.
    [Fact]
    public async Task The_Slices_Change_No_Byte()
    {
        var (project, motion) = await Leaning("0.04", from: 1);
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
        string Answer(int slice, int workers, CancellationToken stop = default)
        {
            var count = 0;
            var answer = MotionCheck.Answer(machine, record, orders, query, contact, ground, null, (_, _) => count++, stop, slice, workers);
            told.Add(count);
            return JsonSerializer.Serialize(answer);
        }

        var one = Answer(1000, 1);
        Assert.Contains("first run that falls", one, StringComparison.Ordinal);
        Assert.Equal(one, Answer(25, 8));
        Assert.True(told[0] < told[1], string.Join(", ", told));
        using var source = new CancellationTokenSource();
        source.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => Answer(250, 8, source.Token));
    }
}
