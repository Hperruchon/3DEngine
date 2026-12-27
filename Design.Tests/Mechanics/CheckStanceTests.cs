using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Mechanics;
using Design.Values;
using Xunit.Abstractions;

namespace Design.Tests.Mechanics;

// ADR-0818 (row S7.12, TASK-1648): "does it stand?", from the commands of an agent to the word. The numbers of each box come from its sizes, by hand.
public sealed class CheckStanceTests(ITestOutputHelper output)
{
    private const double Degree = Math.PI / 180;

    // A floor of steel, and the sheet of its friction with PLA. Each box is of PLA for the floor.
    internal static async Task<MachineReaderTests.Project> Floor(double slope = 0, bool isKnown = true, double height = 0)
    {
        var project = new MachineReaderTests.Project();
        await project.Do(new SetFloorCommand { Height = height, NormalX = Math.Sin(slope * Degree), NormalY = 0, NormalZ = Math.Cos(slope * Degree), Surface = "steel" });
        if (isKnown)
            await project.Do(new AddDataSheetCommand { Sheet = (await project.Session.Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets.Single(sheet => sheet.Key == "pla+steel").Text }, "sheetId");
        return project;
    }

    private static async Task<Guid> Pla(MachineReaderTests.Project project, Guid body)
    {
        await project.Do(new SetContactShapeCommand { BodyId = body, Kind = ContactShapeRecord.Faces, Surface = "pla" });
        return body;
    }

    internal static async Task<Guid> Box(MachineReaderTests.Project project, (double X, double Y, double Z) low, (int X, int Y, int Z) size, string mass = "100", string? least = null, string? most = null)
    {
        var body = await project.Box(low, size, mass);
        if (least is not null && (least != mass || most is not null && most != mass))
            await project.Do(new SetBodyMassCommand { BodyId = body, Mass = mass, MassLow = least, MassHigh = most ?? mass, State = "measured", Source = "Written for the test." });
        return await Pla(project, body);
    }

    private async Task<CalculationAnswer> Check(MachineReaderTests.Project project, Guid body)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var answer = await project.Session.Query<CalculationAnswer>(new CheckStanceQuery { BodyId = body });
        Assert.Null(answer.Error);
        output.WriteLine($"{watch.ElapsedMilliseconds} ms");
        foreach (var line in answer.Result!.Lines)
            output.WriteLine($"  {line.Name}: {Verdicts.Token(line.Verdict)}, {line.Reason}; {string.Join(", ", line.Numbers.Select(number => $"{number.Name} {number.Value:g8} {number.Unit}"))}");
        Assert.All(answer.Result.SelfChecks, check => Assert.True(check.Passed));
        return answer.Result;
    }

    // The first line is the whole answer: its word is the word of the check.
    private static void Says(CalculationAnswer answer, Verdict word, string start)
    {
        Assert.Equal((StanceCheck.Stands, word, word), (answer.Lines[0].Name, answer.Lines[0].Verdict, answer.Verdict));
        Assert.StartsWith(start, answer.Lines[0].Reason, StringComparison.Ordinal);
    }

    private static ResultLine Line(CalculationAnswer answer, string start) => Assert.Single(answer.Lines, line => line.Name.StartsWith(start, StringComparison.Ordinal));

    private static double Number(CalculationAnswer answer, string line, string name) => Assert.Single(Line(answer, line).Numbers, number => number.Name.StartsWith(name, StringComparison.Ordinal)).Value;

    [Fact]
    public async Task A_Box_Stands_And_Says_What_It_Can_Take()
    {
        var project = await Floor();
        var answer = await Check(project, await Box(project, (-10, -20, 0), (20, 40, 60)));
        Says(answer, Verdict.Good, "It stands: it tips when the floor leans 18.4 deg more");

        // The side is at 10 mm from the mass centre, and the mass centre is 30 mm high: atan(1/3), and one third of the weight.
        Assert.Equal((18.4, 10, 0.32), (Number(answer, StanceCheck.Limits, "the floor can lean"), Number(answer, StanceCheck.Limits, "the margin"), Number(answer, StanceCheck.Limits, "the push at the mass centre that tips")));
        // The lowest friction of the sheet is 0.2.
        Assert.Equal(0.19, Number(answer, StanceCheck.Limits, "the push at the mass centre that makes it slide"));
        Assert.Equal(0.01, Number(answer, StanceCheck.Grip, "the friction that it needs"));
        Assert.NotEmpty(answer.SelfChecks);
    }

    // K46: a floor that nobody knows never gives "good", and the sentence has the condition.
    [Fact]
    public async Task With_An_Unknown_Floor_The_Word_Is_It_Depends_With_The_Friction()
    {
        var project = await Floor(isKnown: false);
        var answer = await Check(project, await Box(project, (-10, -20, 0), (20, 40, 60)));
        Says(answer, Verdict.Depends, "It stands if the floor grips at 0.01 or more: it tips when the floor leans 18.4 deg more. A push of 0.32 N tips it");
        Assert.DoesNotContain(Line(answer, StanceCheck.Limits).Numbers, number => number.Name.Contains("slide", StringComparison.Ordinal));
    }

    // A friction that somebody only supposes is not a proof.
    [Fact]
    public async Task With_A_Supposed_Friction_The_Word_Is_It_Depends()
    {
        var project = await Floor(isKnown: false);
        var sheet = (await project.Session.Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets.Single(one => one.Key == "pla+steel").Text;
        await project.Do(new AddDataSheetCommand { Sheet = sheet.Replace("\"published\"", "\"supposed\"", StringComparison.Ordinal) }, "sheetId");
        Says(await Check(project, await Box(project, (-10, -20, 0), (20, 40, 60))), Verdict.Depends, "It stands if the floor grips at 0.01 or more: ");
    }

    // The box leans with its floor. It tips at atan(1/3) = 18.43 degrees, and it slides at the angle of its friction.
    [Theory]
    [InlineData(5, Verdict.Good, "It stands: it tips when the floor leans 13.4 deg more")]
    [InlineData(15, Verdict.Depends, "It stands if the floor grips at 0.27 or more: it tips when the floor leans 3.4 deg more")]
    [InlineData(18.4, Verdict.Depends, "It depends: a small change of its place")]
    [InlineData(20, Verdict.Refused, "It falls: ")]
    public async Task A_Slope_Makes_The_Box_Tip_Or_Slide(double slope, Verdict word, string start)
    {
        var project = await Floor(slope, isKnown: slope != 18.4);
        var body = await Box(project, (-10, -20, 0), (20, 40, 60));
        var half = slope / 2 * Degree;
        body = await project.Do(new PlaceBodyCommand { BodyId = body, Qw = Math.Cos(half), Qx = 0, Qy = Math.Sin(half), Qz = 0, Dx = 30 * Math.Sin(slope * Degree), Dy = 0, Dz = 30 * Math.Cos(slope * Degree) }) is var moved && moved != Guid.Empty ? moved : body;
        var answer = await Check(project, body);
        Says(answer, word, start);
        Assert.Equal(slope, Number(answer, StanceCheck.Limits, "the slope of the floor"), 0.011);
        if (slope < 18)
            Assert.Equal(18.4, Number(answer, StanceCheck.Limits, "the slope at which it tips"));
    }

    // The base holds the arm with a motor. The arm and its load need 0.0992 kg at 100 mm and 0.5 kg at 200 mm: 1.078 N.m.
    [Theory]
    [InlineData("1.2", "500", Verdict.Good, "It stands: ", Verdict.Good)]
    [InlineData("0.8", "500", Verdict.Refused, "It does not hold: the motor cannot hold the joint: it needs up to 1.0784 N.m", Verdict.Refused)]
    [InlineData("1.2", "400", Verdict.Depends, "It depends: the motor holds the joint in some cases only: it needs up to 1.2746 N.m", Verdict.Depends)]
    [InlineData(null, "500", Verdict.NotVerified, "Not known: " + MotionCheck.NoMotor, Verdict.NotVerified)]
    public async Task A_Motor_Must_Hold_Its_Joint(string? rated, string least, Verdict word, string start, Verdict hold)
    {
        var project = await Floor();
        var ground = await Box(project, (0, 0, 0), (40, 40, 40), "20000");
        var beam = await Box(project, (20, 40, 10), (200, 20, 20), "99.2");
        var pivot = await project.Join(JointRecord.Pivot, ground, "+y", beam);
        await project.Join(JointRecord.Fixed, beam, "+x", await Box(project, (210, 40, 10), (20, 20, 20), "500", least, least == "500" ? "500" : "600"));
        if (rated is not null)
            await project.Do(new AddMotorCommand { SheetId = await project.Sheet("component", CheckMotionTests.Motor("3", "60", "1/min", rated)), JointId = pivot }, "motorId");
        var answer = await Check(project, ground);
        Says(answer, word, start);
        Assert.Equal(hold, Line(answer, "the hold of a joint: " + pivot).Verdict);
        Assert.Equal(Verdict.Good, Line(answer, StanceCheck.Limits).Verdict);

        // Each body of the machine gives the same answer.
        Assert.Equal(answer.Lines[0].Reason, (await Check(project, beam)).Lines[0].Reason);
    }

    // Each thing here can change the word of the numbers, so the check names it. The arm needs 1.0784 N.m, and its load is over (210 to 230, 40 to 60).
    [Fact]
    public async Task What_Can_Change_The_Word_Of_A_Joint_Is_Never_Forgotten()
    {
        async Task<(MachineReaderTests.Project Project, Guid Base, Guid Beam)> Arm(string? rated)
        {
            var project = await Floor();
            var (ground, beam) = (await Box(project, (0, 0, 0), (40, 40, 200), rated is null ? "100" : "20000"), await Box(project, (20, 40, 90), (200, 20, 20), rated is null ? "500" : "99.2"));
            var pivot = await project.Join(JointRecord.Pivot, ground, "+y", beam);
            if (rated is null)
                return (project, ground, beam);
            await project.Join(JointRecord.Fixed, beam, "+x", await Box(project, (210, 40, 90), (20, 20, 20), "500"));
            await project.Do(new AddMotorCommand { SheetId = await project.Sheet("component", CheckMotionTests.Motor("3", "60", "1/min", rated)), JointId = pivot }, "motorId");
            return (project, ground, beam);
        }

        // The arm falls when it is alone, and a joint with no motor can still be stiff.
        var (loose, foot, _) = await Arm(null);
        Says(await Check(loose, foot), Verdict.NotVerified, "Not known: " + MotionCheck.NoMotor);

        // The motor is too weak, and a body under the load can carry it.
        var (weak, stand, _) = await Arm("0.8");
        Says(await Check(weak, stand), Verdict.Refused, "It does not hold: ");
        var support = await Box(weak, (210, 40, 0), (20, 20, 90));
        Says(await Check(weak, stand), Verdict.NotVerified, "Not known: " + StanceCheck.Neighbour);

        // A person took this body out: the check answers with no regard to it, and says so.
        await weak.Do(new SetBodyRoleCommand { BodyId = support, Role = "excluded" });
        var without = await Check(weak, stand);
        Says(without, Verdict.Refused, "It does not hold: ");
        Assert.Contains($"{StanceCheck.LeftOut}: {support}", without.NotCounted);

        // A joined body with this role has a mass, and the mass does not count.
        var (heavy, root, beam) = await Arm("1.2");
        Says(await Check(heavy, root), Verdict.Good, "It stands: ");
        var block = await Box(heavy, (0, -40, 100), (40, 40, 40), "90000");
        await heavy.Join(JointRecord.Fixed, root, "-y", block);
        await heavy.Do(new SetBodyRoleCommand { BodyId = block, Role = "excluded" });
        foreach (var body in new[] { root, beam })
            Says(await Check(heavy, body), Verdict.Depends, "It depends: " + StanceCheck.NoRole);

        // The motor is too weak for each mass, and the body with no counted mass can change it.
        var (thin, post, _) = await Arm("0.8");
        var card = await Box(thin, (0, -40, 100), (40, 40, 40));
        await thin.Join(JointRecord.Fixed, post, "-y", card);
        await thin.Do(new SetBodyRoleCommand { BodyId = card, Role = "context" });
        Assert.EndsWith("it needs up to 1.0784 N.m, and another line can change this", Line(await Check(thin, post), "the hold of a joint").Reason, StringComparison.Ordinal);
    }

    // The mass centre is 30 mm below the centre of the ball and 1 mm beside it: the body turns by atan(1/30) and stays. Over the centre of the ball, it falls.
    // The wide body is 2 mm over the floor: it turns by atan(2/31), 3.7 degrees, and its own edge stops it.
    [Theory]
    [InlineData(30, 50, 10, Verdict.Depends, "It depends: it can roll on its round face")]
    [InlineData(-10, 5, 10, Verdict.Refused, "It falls: ")]
    [InlineData(-7, 5, 30, Verdict.Depends, "It depends: ")]
    public async Task A_Ball_With_A_Low_Mass_Centre_Rolls_Back(double centre, double radius, int half, Verdict word, string start)
    {
        var project = await Floor();
        var body = await Box(project, (-half, -half, radius - centre - 10), (2 * half, 2 * half, 20));
        await project.Do(new SetContactShapeCommand { BodyId = body, Kind = "ball", CentreX = 1, CentreY = 0, CentreZ = centre, Radius = radius, Surface = "pla" });
        Says(await Check(project, body), word, start);
    }

    // R-0703. The box of one wheel of radius 50 goes to the height low over the floor. Nearer than 1 mm, nobody can say that only the wheel touches. A box of 14 x 99 is inside the wheel:
    // half of its diagonal is 49.99 mm. It is wider than a wheel of 4 mm. On the slope of 10 degrees, the wheel is alone, and the low corner of its box is (low + 0.7713) cos 10 - 20 sin 10 over the floor: 0.73 mm and 1.23 mm.
    [Theory]
    [InlineData(-20, 20, 10, 0, Verdict.NotVerified, "Not known: " + StanceCheck.FacesInTheWay)]
    [InlineData(0.5, 20, 10, 0, Verdict.NotVerified, "Not known: " + StanceCheck.FacesInTheWay)]
    [InlineData(0.5, 14, 4, 0, Verdict.NotVerified, "Not known: " + StanceCheck.FacesInTheWay)]
    [InlineData(0.5, 14, 10, 0, Verdict.Good, "It stands: ")]
    [InlineData(2, 40, 10, 0, Verdict.Good, "It stands: ")]
    [InlineData(3.5, 40, 10, 10, Verdict.NotVerified, "Not known: " + StanceCheck.FacesInTheWay)]
    [InlineData(4, 40, 10, 10, Verdict.Depends, "It depends: ")]
    public async Task The_Faces_Beside_A_Given_Wheel_Count(double low, int wide, double width, double slope, Verdict word, string start)
    {
        var project = await Floor(slope, height: 50 - 50 / Math.Cos(slope * Degree));
        async Task<Guid> Wheel(double x, double y, double from, int size, double width)
        {
            var wheel = await project.Box((x - size / 2, y - 5, from), (size, 10, (int)(100 - 2 * from)), "10");
            await project.Do(new SetContactShapeCommand { BodyId = wheel, Kind = "wheel", CentreX = 0, CentreY = 0, CentreZ = 0, AxisX = 0, AxisY = 1, AxisZ = 0, Radius = 50, Width = width, Surface = "pla" });
            return wheel;
        }
        var last = await Wheel(slope == 0 ? 40 : 0, slope == 0 ? 30 : 0, low, wide, width);
        if (slope == 0)
        {
            var frame = await Box(project, (-10, -10, 40), (20, 20, 20));
            foreach (var wheel in new[] { last, await Wheel(-40, -30, 45, 10, 10), await Wheel(40, -30, 45, 10, 10), await Wheel(-40, 30, 45, 10, 10) })
                await project.Join(JointRecord.Fixed, frame, "+x", wheel);
        }
        var answer = await Check(project, last);
        Says(answer, word, start);
        if (word == Verdict.NotVerified)
            Assert.Contains(last.ToString(), Line(answer, StanceCheck.FacesInTheWay).Name, StringComparison.Ordinal);
    }

    // A wheel with a hole in its tread: the round face is cut, and the whole wheel is around it.
    [Fact]
    public async Task A_Cut_Round_Face_Is_Inside_Its_Given_Wheel()
    {
        var project = new MachineReaderTests.Project(own: new ManifoldGeometryBackend());
        var lies = new UnitQuaternion(Math.Sqrt(0.5), Math.Sqrt(0.5), 0, 0);
        async Task<Guid> Lying(Guid body)
            => await project.Do(new PlaceBodyCommand { BodyId = body, Qw = lies.W, Qx = lies.X, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = 0 }) is var moved && moved != Guid.Empty ? moved : body;
        var hole = await Lying(await project.Do(new CreateCylinderCommand { Radius = 3, Height = 100 }));
        var body = await Lying(await project.Do(new SubtractCommand { MinuendBodyId = await project.Do(new CreateCylinderCommand { Radius = 20, Height = 20 }), SubtrahendBodyId = hole }));
        await project.Do(new SetContactShapeCommand { BodyId = body, Kind = "wheel", CentreX = 0, CentreY = 0, CentreZ = 0, Radius = 20, AxisX = 0, AxisY = 0, AxisZ = 1, Width = 20, Surface = "pla" });
        var beside = await project.Session.Read((document, _) => FacesBeside.Of(SectionView.Live(document), new ManifoldGeometryBackend(), document.Bodies.Single(one => one.Handle.Id == body)));
        Assert.Null(beside!.Word);
        Assert.All(beside.Places!, place => Assert.True(place.Lowest(new(0, 0, 1)) > -0.0101, "only the wall of the hole is beside"));
    }

    // Three feet with 3 mm around the mass centre, and one foot is 0.01 mm high. The first one is under a bar of 400 mm, 1.1 mm over the floor: it can touch when the machine rocks.
    [Theory]
    [InlineData(400, Verdict.Depends)]
    [InlineData(4, Verdict.Good)]
    public async Task Feet_With_An_Error_Can_Rock_Onto_The_Faces_Beside(int length, Verdict word)
    {
        var project = await Floor();
        var bodies = new List<Guid>();
        foreach (var (x, y, size, low, error) in new[] { (0.0, -6.0, length, 1.1, 0.0), (-8, 3, 4, 5, 0), (8, 3, 4, 5, 0.01) })
        {
            var body = await project.Box((x - size / 2, y - 2, low), (size, 4, 4), "100");
            await project.Do(new SetContactShapeCommand { BodyId = body, Kind = "ball", CentreX = 0, CentreY = 0, CentreZ = 3 + error - low, Radius = 5, Surface = "pla" });
            bodies.Add(body);
        }
        foreach (var other in bodies.Skip(1))
            await project.Join(JointRecord.Fixed, bodies[0], "+x", other);
        Assert.Equal(word, (await Check(project, bodies[0])).Verdict);
    }

    // Four wheels with their axes along y. The machine rolls along x only, so a heavy box at the side makes it fall over the edges of the wheels.
    [Fact]
    public async Task A_Machine_On_Wheels_Falls_To_The_Side_Of_Its_Wheels()
    {
        var project = await Floor();
        var frame = await Box(project, (-10, -10, 40), (20, 20, 20));
        foreach (var (x, y) in new[] { (-40, -30), (40, -30), (-40, 30), (40, 30) })
        {
            var wheel = await project.Box((x - 5, y - 5, 45), (10, 10, 10), "10");
            await project.Do(new SetContactShapeCommand { BodyId = wheel, Kind = "wheel", CentreX = 0, CentreY = 0, CentreZ = 0, AxisX = 0, AxisY = 1, AxisZ = 0, Radius = 50, Width = 10, Surface = "pla" });
            await project.Join(JointRecord.Fixed, frame, "+x", wheel);
        }
        Says(await Check(project, frame), Verdict.Good, "It stands: ");
        await project.Join(JointRecord.Fixed, frame, "+y", await Box(project, (-10, 80, 10), (20, 20, 20), "2000"));
        Says(await Check(project, frame), Verdict.Refused, "It falls: ");
    }

    [Fact]
    public async Task A_Supposed_Mass_Gives_The_Numbers_And_The_Word_It_Depends()
    {
        var project = await Floor();
        Says(await Check(project, await Pla(project, await project.Box((-10, -20, 0), (20, 40, 60), "100", "supposed"))), Verdict.Depends,
            "It depends: one of the values is only supposed. With it, it tips when the floor leans 18.4 deg more");
    }

    // The second box is beside the first one and does not touch the floor. The mass centre goes over the edge when it is heavier than the first one.
    [Theory]
    [InlineData("90", null, null, 10, Verdict.Good, "It stands: ")]
    [InlineData("99.5", null, null, 10, Verdict.Depends, "It depends: a small change of its place")]
    [InlineData("90", "80", "120", 10, Verdict.Depends, "It depends: a small change of its place or of its masses")]
    [InlineData("150", "110", "200", 10, Verdict.Refused, "It falls: ")]
    [InlineData("200", null, null, 1, Verdict.Depends, "It depends: it rocks by 2.9 deg onto another place")]
    public async Task A_Mass_Beside_The_Foot_Decides(string mass, string? least, string? most, double height, Verdict word, string start)
    {
        var project = await Floor();
        var foot = await Box(project, (0, 0, 0), (20, 20, 20));
        await project.Join(JointRecord.Fixed, foot, "+x", await Box(project, (20, 0, height), (20, 20, 10), mass, least, most));
        var answer = await Check(project, foot);
        Says(answer, word, start);

        var runs = answer.Lines.SingleOrDefault(line => line.Name == StanceCheck.Runs);
        Assert.Equal(answer.Lines[0].Reason!.Contains("small change", StringComparison.Ordinal), runs is not null);
        if (runs is not null)
        {
            Assert.InRange(Number(answer, StanceCheck.Runs, "falls"), 1, 59);
            Assert.InRange(Number(answer, StanceCheck.Runs, "falls") / 60 * 100, Number(answer, StanceCheck.Runs, "lowest risk"), Number(answer, StanceCheck.Runs, "highest risk"));
            Assert.Equal(runs.Reason, Line(await Check(project, foot), StanceCheck.Runs).Reason);
        }
    }

    [Fact]
    public async Task What_Is_Not_Known_Is_Named_And_Is_Never_Good()
    {
        var project = new MachineReaderTests.Project();
        var body = await Box(project, (0, 0, 1), (20, 20, 20));
        Says(await Check(project, body), Verdict.NotVerified, "Not known: " + StanceCheck.NoFloor);
        await project.Do(new SetFloorCommand { Height = 0, NormalX = 0, NormalY = 0, NormalZ = 1, Surface = "steel" });
        Says(await Check(project, body), Verdict.NotVerified, $"Not known: {StanceCheck.OverTheFloor}: the lowest place is 1 mm over");
        await project.Do(new SetFloorCommand { Height = 1.5, NormalX = 0, NormalY = 0, NormalZ = 1, Surface = "steel" });
        Says(await Check(project, body), Verdict.NotVerified, $"Not known: {StanceCheck.InTheFloor}: the lowest place is 0.5 mm deep");

        // A wheel alone rolls, and a body beside it can hold it.
        await project.Do(new SetFloorCommand { Height = -4, NormalX = 0, NormalY = 0, NormalZ = 1, Surface = "steel" });
        await project.Do(new SetContactShapeCommand { BodyId = body, Kind = "wheel", CentreX = 0, CentreY = 0, CentreZ = 0, AxisX = 0, AxisY = 1, AxisZ = 0, Radius = 15, Width = 5, Surface = "pla" });
        Says(await Check(project, body), Verdict.Depends, "It depends: it touches the floor on one line");
        var wall = await Box(project, (20.5, 0, 1), (20, 20, 20), "100");
        var beside = await Check(project, body);
        Says(beside, Verdict.NotVerified, "Not known: " + StanceCheck.Neighbour);
        Assert.Contains(wall.ToString(), Line(beside, StanceCheck.Neighbour).Name, StringComparison.Ordinal);

        await project.Do(new SetFloorCommand { Height = 1, NormalX = 0, NormalY = 0, NormalZ = 1, Surface = "steel" });

        // A machine that falls when it is alone, with a body near its heavy end that can hold it.
        var foot = await Box(project, (400, 0, 1), (20, 20, 20));
        var arm = await Box(project, (420, 0, 11), (20, 20, 10), "200");
        await project.Join(JointRecord.Fixed, foot, "+x", arm);
        Says(await Check(project, foot), Verdict.Refused, "It falls: ");
        await Box(project, (420, 0, 1), (20, 20, 10));
        Says(await Check(project, foot), Verdict.NotVerified, "Not known: " + StanceCheck.Neighbour);

        // A body with no mass, and a body whose mass does not count.
        var heavy = await project.Box((100, 0, 1), (20, 20, 20), null);
        Says(await Check(project, heavy), Verdict.NotVerified, "Not known: ");
        var tall = await Box(project, (200, 0, 1), (20, 20, 20));
        var card = await Box(project, (220, 0, 5), (20, 20, 10));
        await project.Join(JointRecord.Fixed, tall, "+x", card);
        await project.Do(new SetBodyRoleCommand { BodyId = card, Role = "context" });
        Assert.EndsWith(". It also depends on this: " + StanceCheck.NoRole, (await Check(project, tall)).Lines[0].Reason, StringComparison.Ordinal);

        var none = await project.Session.Query<CalculationAnswer>(new CheckStanceQuery { BodyId = Guid.NewGuid() });
        Assert.Equal(DiagnosticCodes.GeomBodyNotFound, none.Error!.Code);
    }

    // The second way: the outside of the feet seen from 3600 directions, for each corner of the masses. No word of the check may be better than this.
    [Fact]
    public async Task The_Words_Agree_With_A_Search_Over_Directions_And_Masses()
    {
        var random = new Random(1648);
        var (good, falls, depends) = (0, 0, 0);
        for (var round = 0; round < 24; round++)
        {
            var project = await Floor();
            var boxes = new List<((double X, double Y, double Z) Low, (int X, int Y, int Z) Size, double Least, double Most)>();
            Guid? first = null;
            for (var i = 0; i < 3; i++)
            {
                (int X, int Y, int Z) size = (random.Next(10, 40), random.Next(10, 40), random.Next(10, 40));
                (double, double, double) low = i == 0 ? (0, 0, 0) : (random.Next(-40, 40), i * 50, random.Next(0, 3) == 0 ? 0 : 15);
                double least = random.Next(50, 400), most = random.Next(0, 2) == 0 ? least : least * (1 + random.NextDouble());
                boxes.Add((low, size, least, most));
                var body = await Box(project, low, size, Text((least + most) / 2), Text(least), Text(most));
                if (first is { } root)
                    await project.Join(JointRecord.Fixed, root, "+x", body);
                first ??= body;
            }
            var answer = await Check(project, first!.Value);

            var feet = boxes.Where(box => box.Low.Z == 0).SelectMany(box => new[] { 0, 1 }.SelectMany(x => new[] { 0, 1 }.Select(y => (X: box.Low.X + x * box.Size.X, Y: box.Low.Y + y * box.Size.Y)))).ToList();
            var (least1, most1, leanest) = (double.PositiveInfinity, double.NegativeInfinity, double.PositiveInfinity);
            for (var corner = 0; corner < 8; corner++)
            {
                double[] masses = [.. boxes.Select((box, i) => (corner >> i & 1) == 1 ? box.Most : box.Least)];
                double Mean(Func<((double X, double Y, double Z) Low, (int X, int Y, int Z) Size, double, double), double> of) => boxes.Select((box, i) => of(box) * masses[i]).Sum() / masses.Sum();
                var (x, y, z) = (Mean(box => box.Low.X + box.Size.X / 2.0), Mean(box => box.Low.Y + box.Size.Y / 2.0), Mean(box => box.Low.Z + box.Size.Z / 2.0));
                var margin = Enumerable.Range(0, 3600).Select(step => (X: Math.Cos(step * Degree / 10), Y: Math.Sin(step * Degree / 10)))
                    .Min(way => feet.Max(foot => foot.X * way.X + foot.Y * way.Y) - x * way.X - y * way.Y);
                (least1, most1, leanest) = (Math.Min(least1, margin), Math.Max(most1, margin), Math.Min(leanest, Math.Atan2(margin, z) / Degree));
            }
            var said = Line(answer, StanceCheck.Limits);
            if (said.Verdict == Verdict.Good)
            {
                Assert.True(least1 > 0);
                var lean = said.Numbers.Single(number => number.Name.StartsWith("the floor can lean", StringComparison.Ordinal)).Value;
                Assert.InRange(lean, leanest - 0.25, leanest + 0.01);
                good++;
            }
            else if (said.Verdict == Verdict.Refused)
            {
                Assert.True(most1 < 0);
                falls++;
            }
            else
            {
                Assert.Equal(Verdict.Depends, said.Verdict);
                Assert.True(least1 < 0.5);
                depends++;
            }
        }
        output.WriteLine($"{good} {falls} {depends}");
        Assert.True(good > 3 && falls > 3 && depends > 1);

        static string Text(double number) => number.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    }
}
