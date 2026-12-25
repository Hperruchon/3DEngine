using Design.Contracts;
using Design.Contracts.Making;

namespace Design.Core.HistoryKinds;

// How each body is made (ADR-0604 items 5 and 6).
internal sealed class MakingKind : RecordKind<MakingRecord>
{
    public override string Name => "making";

    public override string IdField => "bodyId";

    public override bool OneForEachThing => true;

    public override string Decisions => "ADR-0604 item 6, ADR-0610 item 1, ADR-0805 item 1";

    protected override Dictionary<string, object?> CreatedFields(MakingRecord making) => new()
    {
        [IdField] = making.BodyId,
        ["materialId"] = making.MaterialId,
        ["filling"] = making.Filling,
        ["mass"] = making.Mass, // ADR-0805 item 1, TASK-1622
        ["massGeometry"] = making.MassGeometry, // ADR-0805 item 2, TASK-1622
        ["processId"] = making.ProcessId, // ADR-0610 item 1, TASK-1216
        ["down"] = making.Down, // ADR-0610 item 1, TASK-1216
    };
}
