using System.Text.Json;
using Design.Contracts;
using Design.Core;
using Design.Contracts.Requirements;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Queries;

// Row B2.4 (TASK-0671): the wall requirement with its measure and its source (ADR-0307). ADR-0307 names this file in enforced-by. The expected
// answers are in Data/Cases/thin-wall.json, which was written before the code.
public sealed class WallRequirementTests
{
    private static readonly JsonElement[] Cases = [.. JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Data", "Cases", "thin-wall.json")).RootElement.GetProperty("cases").EnumerateArray()];

    private static JsonElement Case(string name) => Cases.First(item => item.GetProperty("case").GetString() == name);

    private static double[] Numbers(JsonElement item, string name) => [.. item.GetProperty(name).EnumerateArray().Select(number => number.GetDouble())];

    private static async Task<Guid> Part(PlantedObjects objects, JsonElement item)
    {
        if (item.TryGetProperty("sameShapeAs", out var same))
            item = Case(same.GetString()!);
        async Task<Guid> Block(JsonElement box)
        {
            var (low, high) = (Numbers(box, "from"), Numbers(box, "to"));
            return await objects.Block(low[0], high[0], low[1], high[1], low[2], high[2]);
        }

        return await objects.Cut(await Block(item.GetProperty("block")), await Block(item.GetProperty("pocket")));
    }

    private static AddRequirementCommand Wall(double value, params Guid[] bodies) => new()
    {
        Text = "The least wall of the print.",
        Value = value,
        Unit = "mm",
        Status = RequirementRecord.Measured,
        Measure = RequirementRecord.Wall,
        References = bodies.Length == 0 ? null : string.Join(",", bodies.Select(body => $"body:{body}")),
    };

    // The three cases of the file: the measure, its two points and the word. Nobody names the requirement in the query.
    [NativeManifoldTheory]
    [InlineData("DAT-21")]
    [InlineData("DAT-22")]
    [InlineData("DAT-23")]
    public async Task The_Limit_Of_The_Design_Gives_The_Word(string name)
    {
        var item = Case(name);
        using var objects = new PlantedObjects();
        var part = await Part(objects, item);
        var limit = item.GetProperty("limit").GetString();
        if (limit is not null)
            await objects.Made(Wall(double.Parse(limit, System.Globalization.CultureInfo.InvariantCulture)) with { Source = "The sheet of the printer." }, "requirementId");

        var info = await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery());

        var wall = Assert.Single(info.Walls);
        Assert.Equal(item.GetProperty("thickness").GetDouble(), wall.Thickness!.Value, 1e-6);
        Assert.Equal((part, item.GetProperty("complete").GetBoolean(), false), (wall.BodyId, wall.Complete, wall.MeshOnly));
        var (a, b) = (wall.PointA!, wall.PointB!);
        Assert.Equal(Numbers(item, "pointsX"), new[] { a.X, b.X }.Order(), (left, right) => Math.Abs(left - right) <= 1e-6);
        Assert.Equal((a.Y, a.Z), (b.Y, b.Z));
        Assert.InRange(a.Y, Numbers(item, "pointsY")[0], Numbers(item, "pointsY")[1]);
        Assert.InRange(a.Z, Numbers(item, "pointsZ")[0], Numbers(item, "pointsZ")[1]);
        if (limit is null)
        {
            Assert.Empty(info.Limits);
            Assert.Equal("not-verified", item.GetProperty("verdict").GetString());
            return;
        }

        var check = Assert.Single(info.Limits);
        Assert.Equal((LimitCheck.Wall, "The sheet of the printer.", false), (check.Measure, check.Source, check.Guess));
        Assert.Equal(item.GetProperty("verdict").GetString() == "refused" ? LimitCheck.Fail : LimitCheck.Pass, check.Outcome);
        Assert.Equal(item.GetProperty("missing").GetDouble(), Math.Max(0, check.Limit - wall.Thickness.Value), 1e-6);
    }

    // Item 2: with no reference the limit is for each printed part. With a reference it is for that body and for the body that a later step
    // makes from it. A limit for a body that is not in the query gives no line.
    [NativeManifoldFact]
    public async Task A_Limit_Is_For_The_Parts_That_It_Names()
    {
        using var objects = new PlantedObjects();
        var thin = await objects.Block(0, 10, 0, 10, 0, 1);
        var thick = await objects.Block(20, 30, 0, 10, 0, 5);
        var bought = await objects.Block(40, 50, 0, 10, 0, 1);
        await objects.Asked<BodyInfo>(new GetBodyInfoQuery { BodyId = bought });
        Assert.Equal(CommandStatus.Applied, (await objects.Session.Apply(new SetBodyRoleCommand { BodyId = bought, Role = BodyRecord.Context })).Status);
        var each = await objects.Made(Wall(2), "requirementId");
        var one = await objects.Made(Wall(3, thin), "requirementId");
        var moved = await objects.Moved(thin, 10, 0, 50);

        var info = await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery());
        Assert.Equal([each, one], info.Limits.Select(check => check.RequirementId));
        Assert.Equal(new[] { (moved, LimitCheck.Fail), (thick, LimitCheck.Pass) }.OrderBy(entry => entry.Item1), info.Limits[0].Items.Select(item => (item.BodyId, item.Outcome)).OrderBy(entry => entry.BodyId));
        Assert.Equal((moved, LimitCheck.Fail), (Assert.Single(info.Limits[1].Items).BodyId, info.Limits[1].Outcome));

        Assert.Equal([each], (await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{thick}" })).Limits.Select(check => check.RequirementId));
        Assert.Empty((await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{bought}" })).Limits);
    }

    // Item 3: a value that nobody confirmed never gives "pass", and a wall below it still fails. A requirement with no measure keeps its use by
    // its name and gives no limit by itself.
    [NativeManifoldFact]
    public async Task A_Guess_Never_Passes()
    {
        using var objects = new PlantedObjects();
        await objects.Block(0, 10, 0, 10, 0, 2);
        var tested = new { Date = "2026-12-25" };
        (AddRequirementCommand Command, string Low, string High)[] all =
        [
            (Wall(1), LimitCheck.Pass, LimitCheck.Fail),
            (Wall(1) with { Status = RequirementRecord.Verified, Date = tested.Date, Result = "pass" }, LimitCheck.Pass, LimitCheck.Fail),
            (Wall(1) with { Status = RequirementRecord.Verified, Date = tested.Date, Result = "fail" }, LimitCheck.Undecided, LimitCheck.Fail),
            (Wall(1) with { Status = RequirementRecord.Estimated }, LimitCheck.Undecided, LimitCheck.Fail),
            (Wall(1) with { Status = RequirementRecord.ToVerify }, LimitCheck.Undecided, LimitCheck.Fail),
            (Wall(1) with { Kind = RequirementRecord.Assumption }, LimitCheck.Undecided, LimitCheck.Fail),
        ];
        foreach (var (command, low, high) in all)
        {
            var ids = new[] { await objects.Made(command, "requirementId"), await objects.Made(command with { CommandId = Guid.NewGuid(), Value = 3 }, "requirementId") };
            var named = await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { WallRequirementId = ids[0] });
            var info = await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery());
            Assert.Equal([low, high], ids.Select(id => info.Limits.Single(check => check.RequirementId == id).Outcome));
            Assert.Equal((low, low != LimitCheck.Pass), (Assert.Single(named.Limits).Outcome, named.Limits[0].Guess));
            foreach (var id in ids)
                await objects.Session.Apply(new RemoveRequirementCommand { RequirementId = id });
        }

        var plain = await objects.Limit(1);
        Assert.Empty((await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery())).Limits);
        Assert.Equal(LimitCheck.Pass, Assert.Single((await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { WallRequirementId = plain })).Limits).Outcome);
    }

    // Item 4: the drawn wall beside a hole is thicker than the true one, and the drawn wall of a shaft is thinner. The hole has a radius of 5 and
    // its centre is 6 from the side: the true wall is 1. A flat wall on the limit stays good beside a hole that is far.
    [NativeManifoldFact]
    public async Task A_Round_Wall_Has_The_Word_Of_The_True_Shape()
    {
        using var objects = new PlantedObjects();
        var plate = await objects.Cut(await objects.Block(-6, 20, -20, 20, 0, 10), await objects.Bar(10, 0, 0, -1, 11));
        var far = await objects.Cut(await objects.Block(100, 101, -20, 20, 0, 40), await objects.Bar(10, 100.5, 0, 41, 50));
        var holed = await objects.Cut(await objects.Cut(await objects.Block(200, 240, -20, 20, 0, 21), await objects.Block(201, 239, -19, 19, 1, 22)), await objects.Bar(4, 220, 0, -1, 5));
        var drawn = (await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{plate}" })).Walls[0].Thickness!.Value;
        Assert.InRange(drawn, 1 - 1e-9, 1.0125);

        async Task<string> Word(Guid body, double limit)
        {
            var id = await objects.Made(Wall(limit, body), "requirementId");
            var word = Assert.Single((await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{body}" })).Limits).Outcome;
            await objects.Session.Apply(new RemoveRequirementCommand { RequirementId = id });
            return word;
        }

        Assert.Equal([LimitCheck.Pass, LimitCheck.Undecided, LimitCheck.Fail], [await Word(plate, 0.98), await Word(plate, 1), await Word(plate, 1.03)]);
        Assert.Equal([LimitCheck.Pass, LimitCheck.Fail], [await Word(far, 1), await Word(far, 1.001)]);
        Assert.Equal([LimitCheck.Pass, LimitCheck.Fail], [await Word(holed, 1), await Word(holed, 1.001)]);

        // A tube with a true wall of 1: the drawn wall is thinner.
        var tube = await objects.Cut(await objects.Bar(22, 0, 100, 0, 30), await objects.Bar(20, 0, 100, -1, 31));
        Assert.Equal([LimitCheck.Pass, LimitCheck.Undecided, LimitCheck.Fail], [await Word(tube, 0.95), await Word(tube, 1), await Word(tube, 1.05)]);
    }

    // Item 3: nobody knows if a face of an STL file is round, so its wall can fail but never pass. A requirement with no measure keeps its word.
    [NativeManifoldFact]
    public async Task A_Wall_Of_Triangles_Never_Passes()
    {
        using var objects = new PlantedObjects();
        await objects.MeshCube(0, 0, 0, 4);
        var ids = new[] { await objects.Made(Wall(3), "requirementId"), await objects.Made(Wall(5), "requirementId") };
        var limits = (await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery())).Limits;
        Assert.Equal([LimitCheck.Undecided, LimitCheck.Fail], ids.Select(id => limits.Single(check => check.RequirementId == id).Outcome));
        var plain = await objects.Limit(3);
        Assert.Equal(LimitCheck.Pass, Assert.Single((await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { WallRequirementId = plain })).Limits).Outcome);
    }

    // The word against a second way: the smallest of the five walls of a box with a pocket, on random sizes with a fixed start.
    [NativeManifoldFact]
    public async Task The_Word_Agrees_With_The_Sizes_Of_A_Box()
    {
        var random = new Random(2404);
        using var objects = new PlantedObjects();
        var expected = new Dictionary<Guid, (double Least, double Limit)>();
        for (var i = 0; i < 24; i++)
        {
            double Next() => random.Next(2, 12) / 4.0;
            var (x0, x1, y0, y1, z0, at) = (Next(), Next(), Next(), Next(), Next(), i * 50.0);
            var part = await objects.Cut(await objects.Block(at, at + 30, 0, 30, 0, 20), await objects.Block(at + x0, at + 30 - x1, y0, 30 - y1, z0, 21));
            var limit = Next();
            await objects.Made(Wall(limit, part), "requirementId");
            expected.Add(part, (new[] { x0, x1, y0, y1, z0 }.Min(), limit));
        }

        foreach (var (part, (least, limit)) in expected)
        {
            var info = await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{part}" });
            Assert.Equal((least, least < limit ? LimitCheck.Fail : LimitCheck.Pass), (Math.Round(info.Walls[0].Thickness!.Value, 9), Assert.Single(info.Limits).Outcome));
        }

        Assert.Equal(2, expected.Values.Select(item => item.Least < item.Limit).Distinct().Count());
    }

    // Item 1: the log holds a measure and a source only when the command gives them. A wrong measure and a wrong source are refused, and a limit
    // of a wall is no limit of a gap.
    [NativeManifoldFact]
    public async Task The_Record_Keeps_The_Measure_And_The_Source()
    {
        using var objects = new PlantedObjects();
        var part = await objects.Block(0, 10, 0, 10, 0, 2);
        var handler = new AddRequirementCommandHandler();
        var plain = Wall(1) with { Measure = null };
        Assert.False(handler.Encode(plain).ContainsKey("measure") || handler.Encode(plain).ContainsKey("source"));

        var id = await objects.Made(Wall(1) with { Source = new string('s', 200) }, "requirementId");
        await objects.Session.Apply(new SetRequirementStatusCommand { RequirementId = id, Status = RequirementRecord.Estimated });
        var record = await objects.Session.Read((document, _) => document.Requirements.Single());
        Assert.Equal((RequirementRecord.Wall, new string('s', 200)), (record.Measure, record.Source));

        foreach (var wrong in new[]
        {
            Wall(1) with { Measure = "gap" }, Wall(1) with { Measure = "" }, Wall(0), Wall(-1), Wall(1) with { Unit = "g" }, Wall(1) with { Value = null, Unit = "" },
            Wall(1) with { References = $"face:{part}:+x" }, Wall(1) with { Source = " " }, Wall(1) with { Source = new string('s', 201) },
            plain with { Value = null, Unit = "", Source = "A person." },
        })
        {
            Assert.Equal(DiagnosticCodes.RequirementInvalid, (await objects.Session.Apply(wrong)).Error?.Code);
        }

        var refused = await objects.Session.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { GapRequirementId = id });
        Assert.Equal(DiagnosticCodes.CheckLimitInvalid, refused.Error?.Code);
    }
}
