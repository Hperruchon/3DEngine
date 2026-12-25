using Design.Contracts;
using Design.Contracts.Sketch;

namespace Design.Core.HistoryKinds;

// The datums. ADR-0051 item 9: a client reads the frame and the fault of a datum with GetDatum.
internal sealed class DatumKind : RecordKind<DatumRecord>
{
    public override string Name => "datum";

    public override string Decisions => "ADR-0051 item 4";

    // Only an Undo removes a record of this kind.
    public override bool CommandRemoves => false;

    // ADR-0051 item 4: a rebuild changes only the frame and the fault, so a change keeps the reference.
    protected override bool Keeps(DatumRecord before, DatumRecord after) => before.Reference == after.Reference;

    protected override Dictionary<string, object?> CreatedFields(DatumRecord datum) => new()
    {
        ["datumId"] = datum.Id,
        ["name"] = datum.Name,
    };

    protected override Dictionary<string, object?> ChangedFields(DatumRecord datum) => new() { ["datumId"] = datum.Id };
}
