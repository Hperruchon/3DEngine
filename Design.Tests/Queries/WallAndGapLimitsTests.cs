using Design.Contracts;
using Design.Contracts.Requirements;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Queries;

// Row K30b (TASK-0568): the limits of the walls and gaps (ADR-0252). ADR-0252 names this file in enforced-by. Each expected wall
// and gap comes from the faces of boxes placed by hand, as in CheckWallsAndGapsTests.
public sealed class WallAndGapLimitsTests
{
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string name)
        => result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");

    private static async Task<Guid> Box(DocumentSession session, double sx, double sy, double sz, double cx = 0, double cy = 0, double cz = 0)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }), "bodyId");
        return cx == 0 && cy == 0 && cz == 0
            ? box
            : Output(await Applied(session, new TranslateCommand { BodyId = box, Dx = cx, Dy = cy, Dz = cz }), "bodyId");
    }

    // A plate of 40 × 40 × 10 with a pocket of 20 × 20 × 8 from the top: its thinnest wall is the floor, 2 thick.
    private static async Task<Guid> Plate(DocumentSession session)
    {
        var plate = await Box(session, 40, 40, 10);
        var pocket = await Box(session, 20, 20, 8, 0, 0, 1);
        return Output(await Applied(session, new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = pocket }), "bodyId");
    }

    private static async Task<Guid> Requirement(DocumentSession session, double? value, string unit = "mm")
        => Output(await Applied(session, new AddRequirementCommand
        {
            Text = "A limit of the print.",
            Value = value,
            Unit = value is null ? "" : unit,
            Status = RequirementRecord.Estimated,
        }), "requirementId");

    private static async Task<WallsAndGapsInfo> Measures(DocumentSession session, Guid? wall = null, Guid? gap = null)
    {
        var result = await session.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { WallRequirementId = wall, GapRequirementId = gap });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    // Items 1, 3 and 5: the floor of 2 passes a limit of 1.5 and a limit of 2, and fails a limit of 2.5. The check names its
    // requirement, its limit and the body, with the class DependsOnData; the measures keep the class Guaranteed.
    [NativeManifoldFact]
    public async Task A_Wall_Passes_At_Or_Above_Its_Limit_And_Fails_Below_It()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var plate = await Plate(session);
        var below = await Requirement(session, 1.5);
        var equal = await Requirement(session, 2);
        var above = await Requirement(session, 2.5);

        var passed = await Measures(session, wall: below);
        var check = Assert.Single(passed.Limits);
        Assert.Equal((below, LimitCheck.Wall, 1.5, LimitCheck.Pass, CheckBasis.DependsOnData), (check.RequirementId, check.Measure, check.Limit, check.Outcome, check.Basis));
        var item = Assert.Single(check.Items);
        Assert.Equal((plate, (Guid?)null, (double?)2.0, LimitCheck.Pass, false), (item.BodyId, item.BodyIdB, item.Value, item.Outcome, item.MeshOnly));
        Assert.Equal(CheckBasis.Guaranteed, passed.Basis);

        Assert.Equal(LimitCheck.Pass, Assert.Single((await Measures(session, wall: equal)).Limits).Outcome);
        var failed = Assert.Single((await Measures(session, wall: above)).Limits);
        Assert.Equal((LimitCheck.Fail, LimitCheck.Fail), (failed.Outcome, Assert.Single(failed.Items).Outcome));
    }

    // Items 1, 4 and 5: two boxes 3 apart. The gap passes a limit of 2 and fails a limit of 4, with its two bodies. The wall check
    // comes first, and a wall check of a limit of 12 fails each of the two boxes, whose walls are 10.
    [NativeManifoldFact]
    public async Task A_Gap_Names_Its_Bodies_And_The_Wall_Check_Comes_First()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var a = await Box(session, 10, 10, 10);
        var b = await Box(session, 10, 10, 10, 13, 0, 0);
        var open = await Requirement(session, 2);
        var wide = await Requirement(session, 4);
        var thick = await Requirement(session, 12);

        var gap = Assert.Single((await Measures(session, gap: open)).Limits);
        Assert.Equal((LimitCheck.Gap, LimitCheck.Pass), (gap.Measure, gap.Outcome));
        var item = Assert.Single(gap.Items);
        Assert.Equal((a, (Guid?)b, (double?)3.0, LimitCheck.Pass), (item.BodyId, item.BodyIdB, item.Value, item.Outcome));

        var both = await Measures(session, wall: thick, gap: wide);
        Assert.Equal([LimitCheck.Wall, LimitCheck.Gap], both.Limits.Select(check => check.Measure));
        Assert.Equal([LimitCheck.Fail, LimitCheck.Fail], both.Limits.Select(check => check.Outcome));
        Assert.Equal([a, b], both.Limits[0].Items.Select(wall => wall.BodyId));
        Assert.All(both.Limits[0].Items, wall => Assert.Equal(LimitCheck.Fail, wall.Outcome));
    }

    // ADR-0299 item 1: two boxes that touch and one that is 3 from them. The smallest gap passes, and the contact leaves the check undecided.
    // An overlap fails, until the Document declares it. The planted error, a contact with no item, gives a pass.
    [NativeManifoldFact]
    public async Task A_Contact_Does_Not_Pass_And_An_Overlap_Fails()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var a = await Box(session, 10, 10, 10);
        var b = await Box(session, 10, 10, 10, 10, 0, 0);
        await Box(session, 10, 10, 10, 23, 0, 0);
        var limit = await Requirement(session, 2);

        var touch = Assert.Single((await Measures(session, gap: limit)).Limits);
        Assert.Equal([LimitCheck.Pass, LimitCheck.Undecided], touch.Items.Select(item => item.Outcome));
        Assert.Equal((LimitCheck.Undecided, a, (Guid?)b, (double?)0), (touch.Outcome, touch.Items[1].BodyId, touch.Items[1].BodyIdB, touch.Items[1].Value));

        var c = await Box(session, 10, 10, 10, 0, 9, 0);
        Assert.Equal(LimitCheck.Fail, Assert.Single((await Measures(session, gap: limit)).Limits).Outcome);
        await Applied(session, new AddIntendedContactCommand { BodyIdA = a, BodyIdB = c, Note = "A hook." });
        Assert.DoesNotContain(Assert.Single((await Measures(session, gap: limit)).Limits).Items, item => item.BodyId == a && item.Outcome == LimitCheck.Fail);
    }

    // ADR-0401 item 6: one body has no gap, so the gap check measured nothing and is undecided. A query with no requirement gives no check.
    [NativeManifoldFact]
    public async Task No_Gap_Is_Undecided_And_No_Requirement_Gives_No_Check()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        await Plate(session);
        var gap = await Requirement(session, 0.4);

        var check = Assert.Single((await Measures(session, gap: gap)).Limits);
        Assert.Equal((LimitCheck.Gap, LimitCheck.Undecided, 0), (check.Measure, check.Outcome, check.Items.Count));
        Assert.Empty((await Measures(session)).Limits);
    }

    // Item 2: a requirement that the Document does not hold gives E-REQUIREMENT-NOT-FOUND. A requirement with a unit that is not mm,
    // or with no value, gives E-CHECK-LIMIT-INVALID.
    [NativeManifoldFact]
    public async Task A_Requirement_That_Is_No_Length_Is_Refused()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        await Plate(session);
        var mass = await Requirement(session, 5, "g");
        var none = await Requirement(session, null);

        async Task<string?> Code(Guid? wall, Guid? gap)
            => (await session.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { WallRequirementId = wall, GapRequirementId = gap })).Error?.Code;

        Assert.Equal(DiagnosticCodes.RequirementNotFound, await Code(Guid.NewGuid(), null));
        Assert.Equal(DiagnosticCodes.CheckLimitInvalid, await Code(mass, null));
        Assert.Equal(DiagnosticCodes.CheckLimitInvalid, await Code(null, none));
    }

    // Item 3: a wall below the limit fails even when the search is not complete; a wall at or above the limit is undecided when the
    // search is not complete. ADR-0305 item 1: a body with no wall was not measured, so it is undecided.
    [Fact]
    public void An_Incomplete_Wall_Fails_Below_The_Limit_And_Is_Undecided_Above_It()
    {
        var body = Guid.NewGuid();
        WallMeasure Wall(double? thickness, bool complete) => new(body, thickness, null, null, complete, false);

        Assert.Equal(LimitCheck.Fail, CheckWallsAndGapsQueryHandler.WallOutcome(Wall(1, false), 2));
        Assert.Equal(LimitCheck.Undecided, CheckWallsAndGapsQueryHandler.WallOutcome(Wall(3, false), 2));
        Assert.Equal(LimitCheck.Pass, CheckWallsAndGapsQueryHandler.WallOutcome(Wall(3, true), 2));
        Assert.Equal(LimitCheck.Undecided, CheckWallsAndGapsQueryHandler.WallOutcome(Wall(null, true), 2));
        Assert.Equal(LimitCheck.Undecided, CheckWallsAndGapsQueryHandler.WallOutcome(Wall(null, false), 2));
    }

    // ADR-0401 item 5: a plate from 1.6 to 2.8 measures 1.1999999999999997 and is good for a limit of 1.2. A gap of the same size is good
    // too. A wall of 1.19999 fails.
    [NativeManifoldFact]
    public async Task A_Drawn_Length_On_Its_Limit_Passes()
    {
        using var objects = new PlantedFaults.PlantedObjects();
        await objects.Block(0, 10, 0, 10, 1.6, 2.8);
        await objects.Block(0, 10, 0, 10, 4, 14);
        var limit = await objects.Limit(1.2);

        var info = await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { WallRequirementId = limit, GapRequirementId = limit });

        Assert.True(info.Walls[0].Thickness < 1.2 && info.Gap!.Gap <= 1.2);
        Assert.Equal([LimitCheck.Pass, LimitCheck.Pass], info.Limits.Select(check => check.Outcome));
        Assert.Equal(LimitCheck.Fail, CheckWallsAndGapsQueryHandler.WallOutcome(new WallMeasure(Guid.NewGuid(), 1.19999, null, null, true, false), 1.2));
    }

    // ADR-0401 item 7: a body that the person excluded has no check, unless the query names it.
    [NativeManifoldFact]
    public async Task An_Excluded_Body_Is_Left_Out()
    {
        using var objects = new PlantedFaults.PlantedObjects();
        var plate = await objects.Block(0, 10, 0, 10, 0, 2);
        var tool = await objects.Block(0, 10, 0, 10, 2.02, 3);
        await Applied(objects.Session, new SetBodyRoleCommand { BodyId = tool, Role = BodyRecord.Excluded });

        var (wall, gap, info) = await objects.Measures();
        var named = await objects.Asked<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{plate},{tool}", GapRequirementId = await objects.Limit(0.07) });

        Assert.Equal([plate], info.BodyIds);
        Assert.Equal((LimitCheck.Pass, LimitCheck.Undecided), (wall.Outcome, gap.Outcome));
        Assert.Equal(LimitCheck.Fail, Assert.Single(named.Limits).Outcome);
    }
}
