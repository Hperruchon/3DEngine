using Design.Contracts;
using Design.Contracts.Requirements;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Queries;

// Row P13b, step 1 (TASK-0569): the rule of a gap in the pair check (ADR-0253). ADR-0253 names this file in enforced-by. Three
// boxes of 10 on the x axis: a at 0, b at 13 (a gap of 3 to a) and c at 23 (b and c touch, a gap of 13 from a to c).
public sealed class GapRuleTests
{
    private static async Task<Guid> Made(DocumentSession session, Command command, string output)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : throw new InvalidOperationException($"No output {output}.");
    }

    private static async Task<Guid> Box(DocumentSession session, double cx)
    {
        var box = await Made(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }, "bodyId");
        return cx == 0 ? box : await Made(session, new TranslateCommand { BodyId = box, Dx = cx, Dy = 0, Dz = 0 }, "bodyId");
    }

    private static Task<Guid> Requirement(DocumentSession session, double? value, string unit = "mm")
        => Made(session, new AddRequirementCommand
        {
            Text = "The gap of the process.",
            Value = value,
            Unit = value is null ? "" : unit,
            Status = RequirementRecord.Estimated,
        }, "requirementId");

    private static async Task<InterferenceInfo> Check(DocumentSession session, Guid? rule, string? intended = null)
    {
        var result = await session.Query<InterferenceInfo>(new CheckInterferenceQuery { GapRequirementId = rule, IntendedPairs = intended });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!;
    }

    // Items 2 and 3: each pair gets one item, in the order of the pairs. The gap of 3 fails 4, the gap of 13 passes it, and the pair that
    // touches is undecided. So the rule fails, with the class DependsOnData. The pairs do not change.
    [NativeManifoldFact]
    public async Task Each_Pair_Is_Judged_And_A_Contact_Is_Undecided()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var (a, b, c) = (await Box(session, 0), await Box(session, 13), await Box(session, 23));
        var rule = await Requirement(session, 4);

        var info = await Check(session, rule);

        var gaps = info.Gaps!;
        Assert.Equal((rule, LimitCheck.Gap, 4.0, LimitCheck.Fail, CheckBasis.DependsOnData), (gaps.RequirementId, gaps.Measure, gaps.Limit, gaps.Outcome, gaps.Basis));
        Assert.Equal(
            [(a, (Guid?)b, (double?)3.0, LimitCheck.Fail), (a, c, 13.0, LimitCheck.Pass), (b, c, 0.0, LimitCheck.Undecided)],
            gaps.Items.Select(item => (item.BodyId, item.BodyIdB, item.Value, item.Outcome)));
        Assert.Equal(3, info.Pairs.Count);
        Assert.All(info.Pairs, pair => Assert.False(pair.Fault));
    }

    // Item 2: an intended pair is judged too, because the rule is a gap of the process. A smaller value passes each pair. A check
    // with no requirement gives no rule.
    [NativeManifoldFact]
    public async Task An_Intended_Pair_Is_Judged_And_No_Requirement_Gives_No_Rule()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var (a, b) = (await Box(session, 0), await Box(session, 13));
        var wide = await Requirement(session, 4);
        var narrow = await Requirement(session, 2);

        Assert.Equal(LimitCheck.Fail, (await Check(session, wide, $"{a}:{b}")).Gaps!.Outcome);
        Assert.Equal(LimitCheck.Pass, (await Check(session, narrow)).Gaps!.Outcome);
        Assert.Null((await Check(session, null)).Gaps);
    }

    // Item 2: with no pair below the value, a contact is undecided and an overlap fails. A declared overlap is undecided.
    [NativeManifoldFact]
    public async Task A_Contact_Does_Not_Pass_And_An_Overlap_Fails()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        var (a, b) = (await Box(session, 0), await Box(session, 10));
        var rule = await Requirement(session, 2);

        Assert.Equal(LimitCheck.Undecided, (await Check(session, rule)).Gaps!.Outcome);
        b = await Made(session, new TranslateCommand { BodyId = b, Dx = -1, Dy = 0, Dz = 0 }, "bodyId");
        Assert.Equal(LimitCheck.Fail, (await Check(session, rule)).Gaps!.Outcome);
        Assert.Equal(LimitCheck.Undecided, (await Check(session, rule, $"{a}:{b}")).Gaps!.Outcome);
    }

    // Item 1: the requirement has the rule of ADR-0252 item 2.
    [NativeManifoldFact]
    public async Task A_Requirement_That_Is_No_Length_Is_Refused()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend));
        await Box(session, 0);
        await Box(session, 13);
        var force = await Requirement(session, 10, "N");

        async Task<string?> Code(Guid rule)
            => (await session.Query<InterferenceInfo>(new CheckInterferenceQuery { GapRequirementId = rule })).Error?.Code;

        Assert.Equal(DiagnosticCodes.RequirementNotFound, await Code(Guid.NewGuid()));
        Assert.Equal(DiagnosticCodes.CheckLimitInvalid, await Code(force));
    }
}
