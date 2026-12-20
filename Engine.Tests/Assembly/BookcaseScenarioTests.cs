using System.Diagnostics;
using System.Text.Json;
using Engine.Api.Http;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Requirements;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Proposing;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Assembly;

// ADR-0267 (row R28, TASK-0583): the end-to-end scenario of the bookcase, with the criteria C1 to C11 of the design file of
// 2026-11-15 (ADR-0157 item 12). The agent is BookcaseModuleCase: a script of commands and queries. ADR-0267 names this file in
// its enforced-by field. The module is 600 wide inside, 300 deep and 700 high, of panels of 18 and a back of 6; the shelf is
// about the origin, and the copies are at 700 and 1400 along x.
public sealed class BookcaseScenarioTests
{
    private static readonly BookcaseModuleCase.Brief Brief = new();

    private static EngineHost NewHost() => new(new ManifoldGeometryBackend(), forks: () => new ManifoldGeometryBackend());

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
    // the 66 pairs finds no fault, each panel touches the panels of its module only, each gap passes the rule, the screw passes,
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
        Assert.Equal((LimitCheck.Pass, CheckBasis.DependsOnData, 51), (check.Gaps!.Outcome, check.Gaps.Basis, check.Gaps.Items.Count));
        Assert.Equal(64, check.Gaps.Items.Min(item => item.Value));
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(30), $"The check of 66 pairs took {clock.Elapsed}.");

        var screw = await Screw(session);
        Assert.Equal((CheckScrewsQueryHandler.Pass, true, false), (screw.Outcome, screw.HeadSeated, screw.TipBlocked));
        Assert.Equal([module.Back, module.Shelf], screw.Bodies.Select(crossing => crossing.BodyId));
        Assert.Equal(24, Math.Round(screw.Engagement, 9));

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

    // C3, C6 and C10 (one Undo for one proposal): the agent proposes an inside width of 650. The preview gives the box of each body
    // that changes, and the accept at the version of the preview gives the same boxes. Each panel keeps its identifier, the screw
    // still passes, the gap of 14 between two modules passes the rule of 10, and the load still names the shelf. One Undo takes the
    // whole proposal back.
    [NativeManifoldFact]
    public async Task The_Proposal_Of_A_Wider_Module_Previews_Its_Result_And_Keeps_Each_Reference()
    {
        using var host = NewHost();
        var session = host.Session;
        var module = await BookcaseModuleCase.Build(session, Brief);
        var panels = await BookcaseModuleCase.Panels(session, module);
        var id = await Propose(host, module, 650);

        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(120));
        var preview = await host.Proposals.Preview(id, limit.Token);
        Assert.Equal(PreviewStates.Ready, preview!.State);
        var previewed = preview.Measures!.ToDictionary(change => change.BodyId, change => change.After.Box);
        Assert.Equal(12, previewed.Count);

        var accepted = await host.Proposals.Accept(id, preview.DocumentVersion, limit.Token);
        Assert.Equal((ProposalStates.Accepted, (Engine.Contracts.ErrorDetail?)null), (accepted!.State, accepted.Held));
        Assert.Equal(panels, await BookcaseModuleCase.Panels(session, module));
        var after = await Boxes(session, panels);
        Assert.Equal(AllExpected(650), after);
        Assert.Equal(panels.Select(panel => previewed[panel]), after.Cast<Aabb?>());

        var check = await Check(session, module.GapRule);
        Assert.DoesNotContain(check.Pairs, pair => pair.Fault);
        Assert.Equal((LimitCheck.Pass, 14.0), (check.Gaps!.Outcome, check.Gaps.Items.Min(item => item.Value!.Value)));
        Assert.Equal(CheckScrewsQueryHandler.Pass, (await Screw(session)).Outcome);
        var load = (await session.Query<RequirementsInfo>(new GetRequirementsQuery())).Result!.Requirements.Single(requirement => requirement.Id == module.Load);
        Assert.Equal([module.Shelf], load.References.Select(reference => reference.Id));

        Assert.Equal(CommandStatus.Applied, (await session.Apply(new UndoCommand())).Status);
        Assert.Equal(AllExpected(Brief.Width), await Boxes(session, panels));
    }

    // C7: a change after the preview with no effect on the result (a new assumption) lets the accept apply; a change with an effect
    // (a deeper back) holds the accept with W-API-PROPOSAL-RESULT-CHANGED and opens the proposal again with the new preview.
    [Trait(OneSystem.Trait, OneSystem.Linux)]
    [NativeManifoldFact]
    public async Task A_Stale_Proposal_Asks_Again_Only_When_Its_Result_Differs()
    {
        using var host = NewHost();
        var session = host.Session;
        var module = await BookcaseModuleCase.Build(session, Brief);
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(120));

        var same = await Propose(host, module, 650);
        var seen = await host.Proposals.Preview(same, limit.Token);
        Assert.Equal(CommandStatus.Applied, (await session.Apply(new AddRequirementCommand { Text = "The floor is flat", Status = RequirementRecord.Estimated, Kind = RequirementRecord.Assumption })).Status);
        Assert.Equal(ProposalStates.Accepted, (await host.Proposals.Accept(same, seen!.DocumentVersion, limit.Token))!.State);

        var other = await Propose(host, module, 640);
        seen = await host.Proposals.Preview(other, limit.Token);
        Assert.Equal(CommandStatus.Applied, (await session.Apply(new SetBoxSizeCommand { BoxId = module.BackBox, SizeX = 686, SizeY = 8, SizeZ = Brief.Height })).Status);
        var held = await host.Proposals.Accept(other, seen!.DocumentVersion, limit.Token);
        Assert.Equal((ProposalStates.Open, DiagnosticCodes.ApiProposalResultChanged), (held!.State, held.Held?.Code));
    }

    private static async Task<Guid> Propose(EngineHost host, BookcaseModuleCase.Module module, double width)
    {
        var commands = await BookcaseModuleCase.Widen(host.Session, module, Brief, width);
        var texts = commands.Select(command => (new ProposedCommand(command.Name, command.SchemaVersion, new Dictionary<string, JsonElement>(), command.CommandId, null), command)).ToList();
        var added = await host.Session.Read((document, _) => host.Proposals.Add($"An inside width of {width}", texts, document));
        return added!.Id;
    }
}
