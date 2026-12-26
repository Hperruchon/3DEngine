using Design.Contracts;
using Design.Contracts.Requirements;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Making;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Making;

// ADR-0615 (row B7.4, TASK-1224): the plate and the wall of each part in CheckMaking. The answers are those of Design.Tests/Making/Cases.
public sealed class PlateAndWallTests
{
    private static readonly (double X, double Y, double Z) Under = (0, 0, -1);

    private static readonly string[] Plate = [Value("plateX", 256), Value("plateY", 256), Value("plateZ", 250)];

    private static readonly string[] Corner = [Value("cornerX", 18), Value("cornerY", 28)];

    private static string Value(string key, double number, string state = "typed", double? high = null)
        => FormattableString.Invariant($"{{ \"key\": \"{key}\", {(high is null ? $"\"value\": \"{FormattableString.Invariant($"{number}")}\"" : FormattableString.Invariant($"\"low\": \"{number}\", \"high\": \"{high}\""))}, \"unit\": \"mm\", \"state\": \"{state}\", \"source\": \"Test.\" }}");

    private static Task<Guid> Printer(PlantedObjects objects, params string[] values) => objects.Made(new AddDataSheetCommand
    {
        Sheet = $"{{ \"format\": 1, \"family\": \"process\", \"key\": \"test-{Guid.NewGuid()}\", \"version\": 1, \"name\": \"Test\", \"values\": [{string.Join(", ", values)}], \"errors\": [] }}",
    }, "sheetId");

    private static async Task<Guid> Printed(PlantedObjects objects, Guid body, Guid? process, (double X, double Y, double Z)? down)
    {
        Assert.Null((await objects.Session.Apply(new SetBodyProcessCommand { BodyId = body, ProcessId = process, DownX = down?.X, DownY = down?.Y, DownZ = down?.Z })).Error);
        return body;
    }

    private static async Task<PartCheck> Asked(PlantedObjects objects, Guid body)
        => Assert.Single((await objects.Asked<MakingCheckInfo>(new CheckMakingQuery { BodyIds = $"{body}" })).Parts);

    private static async Task<PlateLine> OnPlate(PlantedObjects objects, Guid process, Guid body) => (await Asked(objects, await Printed(objects, body, process, Under))).Plate;

    private static async Task<PlateLine> Block(PlantedObjects objects, Guid process, double p, double q, double height = 10)
        => await OnPlate(objects, process, await objects.Block(5, 5 + p, -3, q - 3, 40, 40 + height));

    // M7-10, with the two halves of the rail.
    [NativeManifoldFact]
    public async Task The_Closed_Corner_Has_The_Words_Of_The_Case()
    {
        using var objects = new PlantedObjects();
        var printer = await Printer(objects, [.. Plate, .. Corner]);
        var ten = MakingCase.Read("M7-10");
        foreach (var (name, p, q) in new[] { ("106.4 x 66.4", 106.4, 66.4), ("146.4 x 66.4", 146.4, 66.4), ("256 x 238", 256, 238), ("220 x 40", 220, 40), ("230 x 40", 230, 40), ("256 x 239", 256, 239), ("256 x 256", 256, 256) })
        {
            var line = await Block(objects, printer, p, q);
            ten.Is($"{name}: answer", line.Verdict);
            Assert.Equal((p, q, 10.0, 0), (Math.Round(line.Length!.Value, 9), Math.Round(line.Width!.Value, 9), Math.Round(line.Height!.Value, 9), line.Missing.Count));
            if (name == "256 x 239")
                ten.Is("256 x 239: what decides", line.Reason);
        }

        ten.Whole();
    }

    // M7-11: the rail of 440 is refused, also when its ends are round.
    [NativeManifoldFact]
    public async Task A_Turned_Part_Has_The_Words_Of_The_Case()
    {
        using var objects = new PlantedObjects();
        var printer = await Printer(objects, [.. Plate, Value("cornerX", 0), Value("cornerY", 0)]);
        var eleven = MakingCase.Read("M7-11");
        foreach (var (p, q) in new[] { (257, 100), (257, 107), (257, 120), (300, 20), (342, 20), (345, 20), (440, 40) })
        {
            eleven.Is($"{p} x {q}: side that the plate needs", PrinterPlate.NeededSide(p, q, 256));
            var line = await Block(objects, printer, p, q);
            eleven.Is($"{p} x {q}: answer", line.Verdict);
            Assert.Equal(line.Verdict == "depends" ? MakingReason.TurnThePart : MakingReason.TooLarge, line.Reason);
        }

        var (low, high) = (20.0, 200.0);
        while (high - low > 1e-10)
            (low, high) = PrinterPlate.NeededSide(257, (low + high) / 2, 256) <= 256 ? ((low + high) / 2, high) : (low, (low + high) / 2);
        eleven.Is("widest part of 257 that enters", low);

        // PrinterPlateTests has the 20000 rectangles.
        eleven.Whole("20000 random rectangles");

        var rail = await objects.Joined(await objects.Joined(await objects.Block(0, 400, -20, 20, 0, 10), await objects.Bar(40, 0, 0, 0, 10)), await objects.Bar(40, 400, 0, 0, 10));
        var round = await OnPlate(objects, printer, rail);
        Assert.Equal(("refused", MakingReason.TooLarge), (round.Verdict, round.Reason));
    }

    // M7-12, with its two heights.
    [NativeManifoldFact]
    public async Task The_Height_Has_The_Words_Of_The_Case()
    {
        using var objects = new PlantedObjects();
        var printer = await Printer(objects, [.. Plate, Value("cornerX", 0), Value("cornerY", 0)]);
        var twelve = MakingCase.Read("M7-12");
        twelve.Is("250: answer", (await Block(objects, printer, 20, 20, 250)).Verdict);
        var above = await Block(objects, printer, 20, 20, 250.001);
        twelve.Is("250.001: answer", above.Verdict);
        twelve.Whole();
        Assert.Equal(MakingReason.TooHigh, above.Reason);
    }

    // A round part that stands has its true height, and its true sides count and not its facets.
    [NativeManifoldFact]
    public async Task A_Round_Part_Has_Its_True_Sides()
    {
        using var objects = new PlantedObjects();
        var printer = await Printer(objects, [.. Plate, Value("cornerX", 0), Value("cornerY", 0)]);
        Assert.Equal("good", (await OnPlate(objects, printer, await objects.Bar(100, 0, 0, 0, 250))).Verdict);
        var disc = await objects.Bar(256, 1000, 0, 0, 10);
        var near = await OnPlate(objects, printer, disc);
        Assert.Equal(("not-verified", MakingReason.NearLimit), (near.Verdict, near.Reason));
        var open = await OnPlate(objects, await Printer(objects, Plate), disc);
        Assert.Equal(("not-verified", "cornerX cornerY"), (open.Verdict, string.Join(' ', open.Missing.Select(item => item.Key))));
    }

    [NativeManifoldFact]
    public async Task A_Round_Part_That_Lies_On_Its_Side_Is_Near_The_Limit()
    {
        using var objects = new PlantedObjects();
        var printer = await Printer(objects, [.. Plate, Value("cornerX", 0), Value("cornerY", 0)]);
        var lying = await Asked(objects, await Printed(objects, await objects.Bar(250, 0, 0, 0, 10), printer, (1, 0, 0)));
        Assert.Equal(("not-verified", MakingReason.NearLimit), (lying.Plate.Verdict, lying.Plate.Reason));
    }

    // Found by the review. The drawn top of a slanted bar is at 249.98 and the true one at 250.1. The drawn tip beside a round cut is above 256 and the true one is at 255.9.
    [NativeManifoldFact]
    public async Task A_Cut_Through_A_Round_Face_Keeps_The_True_Height()
    {
        using var objects = new PlantedObjects();
        async Task<Guid> Turned(Guid body, double half, bool up) => await objects.Made(new RotateCommand { BodyId = body, Qw = Math.Cos(half), Qx = 0, Qy = up ? 0 : Math.Sin(half), Qz = up ? Math.Sin(half) : 0 });
        var plate = new[] { Value("plateX", 300), Value("plateY", 300), Value("cornerX", 0), Value("cornerY", 0) };
        var tool = await objects.Moved(await Turned(await objects.Block(-500, 500, -500, 500, 0, 1000), Math.PI / 8, false), 0, 0, 150.1);
        var slanted = await objects.Cut(await Turned(await objects.Bar(200, 0, 0, 0, 400), Math.PI / 128, true), tool);
        var bar = await OnPlate(objects, await Printer(objects, [.. plate, Value("plateZ", 250)]), slanted);
        Assert.InRange(bar.Height!.Value, 249, 250);
        Assert.Equal(("not-verified", MakingReason.NearLimit), (bar.Verdict, bar.Reason));

        var center = 255.9 + Math.Sqrt(10000 - (80 * 80));
        var tip = await objects.Cut(await objects.Block(0, center, 0, 50, 0, 20), await objects.Bar(200, center, 80, -10, 30));
        var beside = (await Asked(objects, await Printed(objects, tip, await Printer(objects, [.. plate, Value("plateZ", 255.95)]), (-1, 0, 0)))).Plate;
        Assert.True(beside.Height > 255.95, $"{beside.Height}");
        Assert.Equal(("not-verified", MakingReason.NearLimit), (beside.Verdict, beside.Reason));

        // The end of the block is at 256.02, and the true cut removes all of it. The drawn corner touches no facet of the cut.
        var end = await objects.Cut(await objects.Block(0, 256.02, 0, 50, 0, 20), await objects.Bar(200, 315.9, 80, -10, 30));
        var corner = (await Asked(objects, await Printed(objects, end, await Printer(objects, [.. plate, Value("plateZ", 256)]), (-1, 0, 0)))).Plate;
        Assert.Equal(("not-verified", MakingReason.NearLimit), (corner.Verdict, corner.Reason));
    }

    // Each value that is absent, guessed or not confirmed takes the word "good" away, and the line names what is missing.
    [NativeManifoldFact]
    public async Task A_Value_That_Nobody_Knows_Never_Gives_Good()
    {
        using var objects = new PlantedObjects();
        var part = await objects.Block(0, 50, 0, 40, 0, 30);
        async Task<PartCheck> With(params string[] values) => await Asked(objects, await Printed(objects, part, await Printer(objects, values), Under));
        void Is(string verdict, string? reason, string missing, PlateLine line)
            => Assert.Equal((verdict, reason, missing), (line.Verdict, line.Reason, string.Join(' ', line.Missing.Select(item => item.Key))));

        var whole = await With([.. Plate, .. Corner, Value("minWall", 1.2)]);
        Is("good", null, "", whole.Plate);
        Assert.Equal(("good", null, 30.0, 1.2), (whole.Wall.Verdict, whole.Wall.Reason, Math.Round(whole.Wall.Thickness!.Value, 9), whole.Wall.Limit));
        Is("not-verified", MakingReason.ValueMissing, "cornerX cornerY", (await With(Plate)).Plate);
        Is("not-verified", MakingReason.ValueMissing, "cornerY", (await With([.. Plate, Corner[0]])).Plate);
        var empty = await With([.. Plate[..2], .. Corner]);
        Is("not-verified", MakingReason.ValueMissing, "plateZ", empty.Plate);
        Assert.Equal((50.0, 40.0, 30.0), (empty.Plate.Length, empty.Plate.Width, empty.Plate.Height));
        Assert.Equal(("not-verified", "minWall"), (empty.Wall.Verdict, Assert.Single(empty.Wall.Missing).Key));
        Is("depends", MakingReason.Guessed, "", (await With([.. Plate, Corner[0], Value("cornerY", 28, "supposed")])).Plate);
        Is("depends", MakingReason.Guessed, "", (await With([.. Plate[1..], .. Corner, Value("plateX", 30, "supposed")])).Plate);
        Is("not-verified", MakingReason.NotConfirmed, "", (await With([.. Plate[1..], .. Corner, Value("plateX", 256, "unconfirmed")])).Plate);
        Is("not-verified", MakingReason.NearLimit, "", (await With([.. Plate[..2], .. Corner, Value("plateZ", 0, "typed", 40).Replace("\"low\": \"0\"", "\"low\": \"20\"", StringComparison.Ordinal)])).Plate);
        Is("refused", MakingReason.TooHigh, "", (await With([.. Plate[..2], Value("plateZ", 20)])).Plate);
        Is("depends", MakingReason.TurnThePart, "cornerX cornerY", await Block(objects, await Printer(objects, Plate), 257, 100));

        // Row B7.3 chooses the side that is down when nobody typed one, for a part that has a flat face for it. A file of triangles does not say which face is flat.
        var file = await objects.Mesh([[0, 0, 0, 0, 20, 0, 20, 0, 0], [0, 0, 0, 20, 0, 0, 0, 0, 20], [0, 0, 0, 0, 0, 20, 0, 20, 0], [20, 0, 0, 0, 20, 0, 0, 0, 20]]);
        Is("not-verified", MakingReason.ValueMissing, "down", (await Asked(objects, await Printed(objects, file, await Printer(objects, [.. Plate, .. Corner]), null))).Plate);
        var bare = await Asked(objects, await objects.Block(100, 120, 0, 20, 0, 20));
        Is("not-verified", MakingReason.NoProcess, "process down", bare.Plate);
        Assert.Equal(("not-verified", MakingReason.NoProcess), (bare.Wall.Verdict, bare.Wall.Reason));
    }

    // M7-24, and the order of the limits: a requirement of the person comes before the process.
    [NativeManifoldFact]
    public async Task A_Wall_Has_The_Word_Of_Its_Limit()
    {
        using var objects = new PlantedObjects();
        async Task<WallLine> Of(Guid body, params string[] values) => (await Asked(objects, await Printed(objects, body, await Printer(objects, values), Under))).Wall;

        var tetrahedron = MakingCase.Read("M7-24");
        var pointed = await Of(await objects.Mesh([[0, 0, 0, 0, 20, 0, 20, 0, 0], [0, 0, 0, 20, 0, 0, 0, 0, 20], [0, 0, 0, 0, 0, 20, 0, 20, 0], [20, 0, 0, 0, 20, 0, 0, 0, 20]]), Value("minWall", 1.2));
        tetrahedron.Is("wall: answer", pointed.Verdict);
        tetrahedron.Whole();
        Assert.Equal((MakingReason.NoOppositeSide, null), (pointed.Reason, pointed.Thickness));

        var thin = await objects.Block(0, 50, 0, 40, 0, 1);
        void Is(string verdict, string? reason, double limit, WallLine line)
            => Assert.Equal((verdict, reason, limit, 1.0), (line.Verdict, line.Reason, Math.Round(line.Limit!.Value, 9), Math.Round(line.Thickness!.Value, 9)));
        Is("refused", MakingReason.ThinWall, 1.2, await Of(thin, Value("minWall", 1.2)));
        Is("good", null, 1, await Of(thin, Value("minWall", 1)));
        Is("depends", MakingReason.Guessed, 1.2, await Of(thin, Value("minWall", 1.2, "supposed")));
        Is("depends", MakingReason.Guessed, 0.8, await Of(thin, Value("minWall", 0.8, "supposed")));
        Is("not-verified", MakingReason.NotConfirmed, 0.8, await Of(thin, Value("minWall", 0.8, "unconfirmed")));
        Is("not-verified", MakingReason.NearLimit, 1.2, await Of(thin, Value("minWall", 0.8, "typed", 1.2)));
        Is("refused", MakingReason.ThinWall, 1.1, await Of(thin, Value("minWall", 1.1, "typed", 1.2)));

        async Task<Guid> Limit(double value, string status) => await objects.Made(new AddRequirementCommand
        {
            Text = "A wall.", Value = value, Unit = "mm", Kind = RequirementRecord.Requirement, Status = status, Measure = RequirementRecord.Wall, References = $"body:{thin}",
        }, "requirementId");
        var strict = await Limit(0.9, RequirementRecord.Measured);
        var line = await Of(thin, Value("minWall", 1.2));
        Is("good", null, 0.9, line);
        Assert.Equal(strict, line.RequirementId);
        await Limit(0.8, RequirementRecord.Estimated);
        Is("not-verified", MakingReason.NotConfirmed, 0.8, await Of(thin));

        // A guess of a requirement can refuse, with the same word as CheckWallsAndGaps.
        await Limit(1.5, RequirementRecord.Estimated);
        Is("refused", MakingReason.ThinWall, 1.5, await Of(thin));
        await Limit(2, RequirementRecord.Measured);
        Is("refused", MakingReason.ThinWall, 2, await Of(thin, Value("minWall", 0.5)));
    }

    // A part of an STL file is printed as it is drawn, so its plate has a word. A bought part has no plate and no wall, and an excluded one neither.
    [NativeManifoldFact]
    public async Task Only_The_Parts_That_A_Person_Makes_Have_A_Line()
    {
        using var objects = new PlantedObjects();
        var printer = await Printer(objects, [.. Plate, .. Corner, Value("minWall", 1.2)]);
        var cube = await Printed(objects, await objects.MeshCube(0, 0, 0, 20), printer, Under);
        var info = await objects.Asked<MakingCheckInfo>(new CheckMakingQuery());
        var part = Assert.Single(info.Parts);
        Assert.Equal((cube, printer, "good", "not-verified", FitReason.MeshBody, "not-verified"), (part.BodyId, part.ProcessId, part.Plate.Verdict, part.Wall.Verdict, part.Wall.Reason, info.Verdict));

        await Printed(objects, cube, await Printer(objects, Value("outsideLow", -0.1), Value("outsideHigh", 0)), null);
        var block = await Printed(objects, await objects.Block(100, 120, 0, 20, 0, 20), printer, Under);
        info = await objects.Asked<MakingCheckInfo>(new CheckMakingQuery());
        Assert.Equal((block, "good"), (Assert.Single(info.Parts).BodyId, info.Verdict));

        Assert.Null((await objects.Session.Apply(new SetBodyRoleCommand { BodyId = block, Role = BodyRecord.Excluded })).Error);
        info = await objects.Asked<MakingCheckInfo>(new CheckMakingQuery());
        Assert.Equal((0, "not-verified"), (info.Parts.Count, info.Verdict));
    }
}
