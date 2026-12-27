using System.Diagnostics;
using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Requirements;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Assembly;

// ADR-0267 (row R28, TASK-0583): the end-to-end scenario of the bookcase, with the criteria C1, C4, C5 and C9 of the design
// file of 2026-11-15 (ADR-0157 item 12). The agent is BookcaseModuleCase: a script of commands and queries. ADR-0267 names this file in
// its enforced-by field. The module is 600 wide inside, 300 deep and 700 high, of panels of 18 and a back of 6; the shelf is
// about the origin, and the copies are at 700 and 1400 along x.
public sealed class BookcaseScenarioTests
{
    private static readonly BookcaseModuleCase.Brief Brief = new();

    private static DesignHost NewHost() => new(new ManifoldGeometryBackend());

    private static async Task<Aabb> Box(DocumentSession session, Guid body)
        => ((Aabb)(await session.Query<object>(new GetBoundingBoxQuery { BodyId = body })).Result!);

    private static async Task<InterferenceInfo> Check(DocumentSession session, Guid? gapRule = null)
    {
        var result = await session.Query<InterferenceInfo>(new CheckInterferenceQuery { GapRequirementId = gapRule });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    private static async Task<ScrewCheck> Screw(DocumentSession session)
        => Assert.Single((await session.Query<ScrewChecksInfo>(new CheckScrewsQuery())).Result!.Screws);

    // The box of each panel of module k (0, 1 or 2) for an inside width: the shelf, the left side, the right side and the back.
    private static IReadOnlyList<Aabb> Expected(int k, double width)
    {
        var (x, w, p) = (k * Brief.Pitch, width / 2, Brief.Panel);
        return
        [
            new(x - w, -150, -9, x + w, 150, 9),
            new(x - w - p, -150, -350, x - w, 150, 350),
            new(x + w, -150, -350, x + w + p, 150, 350),
            new(x - w - p, 150, -350, x + w + p, 156, 350),
        ];
    }

    private static async Task<IReadOnlyList<Aabb>> Boxes(DocumentSession session, IReadOnlyList<Guid> panels)
    {
        var boxes = new List<Aabb>();
        foreach (var panel in panels)
            boxes.Add(await Box(session, panel));
        return boxes;
    }

    private static IReadOnlyList<Aabb> AllExpected(double width) => [.. Enumerable.Range(0, Brief.Modules).SelectMany(k => Expected(k, width))];

    // C1, C5 and C9: the agent builds three modules from the brief with 16 commands. Each box is the box of the brief, the check of
    // the 66 pairs finds no fault, each panel touches the panels of its module only, each gap passes the rule and each contact waits, the screw passes,
    // each result states its class, and the load of a shelf waits for its physical test.
    [NativeManifoldFact]
    public async Task The_Agent_Builds_Three_Modules_From_The_Brief_With_Commands_Only()
    {
        using var host = NewHost();
        var session = host.Session;
        var module = await BookcaseModuleCase.Build(session, Brief);
        Assert.Equal(16, module.Commands);
        var panels = await BookcaseModuleCase.Panels(session, module);
        Assert.Equal(12, panels.Count);
        Assert.Equal(AllExpected(Brief.Width), await Boxes(session, panels));

        var clock = Stopwatch.StartNew();
        var check = await Check(session, module.GapRule);
        clock.Stop();
        Assert.Equal(66, check.Pairs.Count);
        Assert.DoesNotContain(check.Pairs, pair => pair.Fault || pair.Class == PairClass.Overlapping);
        var touching = check.Pairs.Where(pair => pair.Class == PairClass.Touching).ToList();
        Assert.Equal(15, touching.Count);
        Assert.All(touching, pair => Assert.Equal(panels.IndexOf(pair.BodyIdA) / 4, panels.IndexOf(pair.BodyIdB) / 4));
        Assert.All(check.Pairs, pair => Assert.Equal(CheckBasis.Guaranteed, pair.Basis));
        // The 51 gaps pass, and the 15 contacts wait for their function (ADR-0303 item 5).
        Assert.Equal((LimitCheck.Undecided, CheckBasis.DependsOnData), (check.Gaps!.Outcome, check.Gaps.Basis));
        var passed = check.Gaps.Items.Where(item => item.Outcome == LimitCheck.Pass).ToList();
        Assert.Equal((51, 15), (passed.Count, check.Gaps.Items.Count(item => item.Outcome == LimitCheck.Undecided)));
        Assert.Equal(64, passed.Min(item => item.Value));
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(30), $"The check of 66 pairs took {clock.Elapsed}.");

        var screw = await Screw(session);
        Assert.Equal((CheckScrewsQueryHandler.Pass, true, false), (screw.Outcome, screw.HeadSeated, screw.TipBlocked));
        Assert.Equal([module.Back, module.Shelf], screw.Bodies.Select(crossing => crossing.BodyId));
        Assert.Equal(23.58, Math.Round(screw.Engagement, 9));

        var load = (await session.Query<RequirementsInfo>(new GetRequirementsQuery())).Result!.Requirements.Single(requirement => requirement.Id == module.Load);
        Assert.Equal((RequirementRecord.ToVerify, (RequirementVerification?)null), (load.Status, load.Verification));
        Assert.Equal([module.Shelf], load.References.Select(reference => reference.Id));
    }

    // C4: a seeded defect, a shelf 1 mm too long, gives an overlap with each side of each module, and nothing more.
    [NativeManifoldFact]
    public async Task A_Seeded_Shelf_One_Millimetre_Too_Long_Is_Found()
    {
        using var host = NewHost();
        var session = host.Session;
        var module = await BookcaseModuleCase.Build(session, Brief);
        var applied = await session.Apply(new SetBoxSizeCommand { BoxId = module.ShelfBox, SizeX = Brief.Width + 1, SizeY = Brief.Depth, SizeZ = Brief.Panel });
        Assert.Equal(CommandStatus.Applied, applied.Status);

        var panels = await BookcaseModuleCase.Panels(session, module);
        var faults = (await Check(session)).Pairs.Where(pair => pair.Fault).ToList();
        Assert.Equal(6, faults.Count);
        Assert.All(faults, pair => Assert.Equal(PairClass.Overlapping, pair.Class));
        var roles = faults.Select(pair => (panels.IndexOf(pair.BodyIdA) / 4, panels.IndexOf(pair.BodyIdB) / 4, Math.Min(panels.IndexOf(pair.BodyIdA) % 4, panels.IndexOf(pair.BodyIdB) % 4), Math.Max(panels.IndexOf(pair.BodyIdA) % 4, panels.IndexOf(pair.BodyIdB) % 4)));
        Assert.Equal([(0, 0, 0, 1), (0, 0, 0, 2), (1, 1, 0, 1), (1, 1, 0, 2), (2, 2, 0, 1), (2, 2, 0, 2)], roles.Order());
        Assert.All(faults, pair => Assert.Equal(0.5 * 300 * 18, Math.Round(pair.Volume, 6)));
    }
}
