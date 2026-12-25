using Design.Contracts;
using Design.Contracts.Making;

namespace Design.Core.HistoryKinds;

// How each body is made (ADR-0604 items 5 and 6).
internal sealed class MakingKind : RecordKind<MakingRecord>
{
    public override string Name => "making";

    public override string IdField => "bodyId";

    public override bool OneForEachThing => true;

    public override string Decisions => "ADR-0604 item 6";

    protected override Dictionary<string, object?> CreatedFields(MakingRecord making) => new()
    {
        [IdField] = making.BodyId,
        ["materialId"] = making.MaterialId,
        ["filling"] = making.Filling,
    };
}
