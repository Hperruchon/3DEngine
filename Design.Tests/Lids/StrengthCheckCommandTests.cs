using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Strength;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Tests.Geometry;
using Design.Tests.Queries.PlantedFaults;

namespace Design.Tests.Lids;

// ADR-0814 items 1 to 3 (row B5.6, TASK-1639): the three commands of a question about the strength, and the list of the questions.
public sealed class StrengthCheckCommandTests
{
    [NativeManifoldFact]
    public async Task A_Question_Is_Kept_Changed_And_Removed_And_Follows_A_Cut()
    {
        using var objects = new PlantedObjects();
        var (lid, box) = (await objects.Block(0, 10, 0, 10, 0, 10), await objects.Block(20, 30, 0, 10, 0, 10));
        var add = new AddStrengthCheckCommand { CheckName = "Lid", Kind = StrengthCheckRecord.Catch, BodyId = lid, OtherBodyId = box, ContentsMass = "0.5" };
        var id = await objects.Made(add, "strengthCheckId");
        async Task<IReadOnlyList<StrengthCheckInfo>> Checks() => (await objects.Asked<StrengthChecksInfo>(new GetStrengthChecksQuery())).Checks;
        var record = (await Checks()).Single().Check;
        var (firstLid, firstBox) = (record.BodyId, record.OtherBodyId!.Value);
        Assert.Equal([new(new(id, "Lid", StrengthCheckRecord.Catch, firstLid, firstBox, "0.5"), lid, box)], await Checks());

        var cut = await objects.Cut(lid, await objects.Block(-1, 5, -1, 5, -1, 5));
        Assert.Equal([new(record, cut, box)], await Checks());
        await CheckCatchTests.Sent(objects, new RemoveBodyCommand { BodyId = box });
        Assert.Equal([new(record, cut, null)], await Checks());
        await CheckCatchTests.Sent(objects, new UndoCommand());

        // The live body has another identifier after the cut, and the record keeps the first one.
        var set = new SetStrengthCheckCommand { StrengthCheckId = id, CheckName = "Box", Kind = StrengthCheckRecord.Catch, BodyId = box, OtherBodyId = cut };
        await CheckCatchTests.Sent(objects, set);
        Assert.Equal([new(new(id, "Box", StrengthCheckRecord.Catch, firstBox, firstLid, null), box, cut)], await Checks());

        async Task Refused(Command command, string code) => Assert.Equal(code, (await objects.Session.Apply(command with { CommandId = Guid.NewGuid() })).Error?.Code);
        await Refused(set, DiagnosticCodes.StrengthInvalid);
        await Refused(set with { StrengthCheckId = box }, DiagnosticCodes.StrengthNotFound);
        await Refused(new RemoveStrengthCheckCommand { StrengthCheckId = box }, DiagnosticCodes.StrengthNotFound);
        foreach (var wrong in new[]
        {
            add with { CheckName = " " }, add with { BodyId = cut, Kind = "bending" }, add with { BodyId = cut, OtherBodyId = null }, add with { BodyId = cut, OtherBodyId = cut }, add,
            add with { BodyId = cut, OtherBodyId = id }, add with { BodyId = cut, ContentsMass = "-1" }, add with { BodyId = cut, ContentsMass = "a lot" }, add with { BodyId = cut, ContentsMass = "1000001" },
        })
        {
            await Refused(wrong, DiagnosticCodes.StrengthInvalid);
        }
        Assert.Equal(DiagnosticCodes.StrengthIdInUse, await objects.Session.Read((document, _) => StrengthCheckResults.Add(add with { BodyId = cut, CommandId = id }, SectionView.Live(document)).Error?.Code));

        await CheckCatchTests.Sent(objects, new RemoveStrengthCheckCommand { StrengthCheckId = id });
        Assert.Empty(await Checks());
        await CheckCatchTests.Sent(objects, new UndoCommand());
        Assert.Equal("Box", (await Checks()).Single().Check.Name);
        Assert.Equal(DiagnosticCodes.StrengthNotFound, (await objects.Session.Query<CatchCheckInfo>(new CheckCatchQuery { StrengthCheckId = box })).Error?.Code);
    }
}
