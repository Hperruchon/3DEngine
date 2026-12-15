using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Core;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Assembly;

// Row K10b (TASK-0466): the support of the lamp as the second case of K10. The builder is LampSupportCase.
// docs/proposals/2026-11-25-the-lamp-support-case-of-k10.md gives the table of the bodies; the fixture ScenarioFixtures.Lamp holds
// the same table as criteria, apart from the builder, so a wrong size or place in the builder fails a criterion (ADR-0244).
//
// The tests use the native backend, because only that backend turns a body (ADR-0112 item 4). In continuous integration
// they cannot skip (NativeManifoldFact).
public sealed class LampSupportCaseTests
{
    private static DocumentSession NewSession(IGeometryBackend backend) => new(EngineHosting.CreateDefault(backend));

    // ADR-0244 item 4 (phase P28, TASK-0557): the names, the boxes, the envelope, the class of each pair at 0 degrees and the save
    // and open of the lamp are criteria of the fixture ScenarioFixtures.Lamp, which ScenarioHarnessTests runs.

    // TASK-0473 (finding T200 of the codebase review of 2026-11-25): until TASK-0493 the bound of work refused the check of 8
    // pairs, so the pair check of the table checked them by their boxes only. The test stays as a check of the answer of the owned kernel
    // with the intersection of Manifold: each of the 8 pairs shares no volume: the intersection of its two bodies is
    // refused with "share no volume", or it gives a body of no volume (Manifold gives a flat solid for two bodies that touch on
    // a face, ADR-0181 item 3). A builder that moves the shaft of the knob into the arm or into the lug gives a volume, and this
    // test fails. An Undo after each intersection gives the two bodies back for the next pair.
    [NativeManifoldFact]
    public async Task Each_Pair_That_The_Bound_Refuses_Shares_No_Volume()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var built = await LampSupportCase.Build(session);
        HashSet<string> refused = new(StringComparer.Ordinal)
        {
            Key(LampSupportCase.Crossbar, LampSupportCase.Bracket), Key(LampSupportCase.Crossbar, LampSupportCase.Arm),
            Key(LampSupportCase.Crossbar, LampSupportCase.Knob), Key(LampSupportCase.Crossbar, LampSupportCase.Lamp),
            Key(LampSupportCase.Crossbar, LampSupportCase.Cable), Key(LampSupportCase.Bracket, LampSupportCase.Arm),
            Key(LampSupportCase.Bracket, LampSupportCase.Knob), Key(LampSupportCase.Arm, LampSupportCase.Knob),
        };
        var names = built.Keys.ToList();
        var checkedPairs = 0;
        for (var i = 0; i < names.Count; i++)
        {
            for (var j = i + 1; j < names.Count; j++)
            {
                var key = Key(names[i], names[j]);
                if (!refused.Contains(key))
                    continue;
                var command = new Engine.Core.Commands.IntersectCommand { FirstBodyId = built[names[i]], SecondBodyId = built[names[j]] };
                var result = await session.Apply(command);
                checkedPairs++;
                if (result.Status != CommandStatus.Applied)
                {
                    Assert.True(result.Error?.Code == DiagnosticCodes.GeomNativeOp && result.Error.Message.Contains("share no volume", StringComparison.Ordinal),
                        $"{key}: the intersection gave {result.Error?.Code} {result.Error?.Message}");
                    continue;
                }

                var mass = await session.Query<MassProperties>(new GetMassPropertiesQuery { BodyId = command.CommandId });
                Assert.True(mass.Error is null, $"{key}: {mass.Error?.Code} {mass.Error?.Message}");
                Assert.True(Math.Abs(mass.Result!.Volume) < 1e-6, $"{key}: the two bodies share {mass.Result.Volume} mm³.");
                Assert.Equal(CommandStatus.Applied, (await session.Apply(new Engine.Core.Commands.UndoCommand())).Status);
            }
        }

        session.Close();
        Assert.Equal(8, checkedPairs);
    }

    // A key of a pair that does not depend on the order of the two names.
    private static string Key(string a, string b) => string.CompareOrdinal(a, b) < 0 ? $"{a} · {b}" : $"{b} · {a}";
}
