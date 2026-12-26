using Design.Contracts.View;
using Design.Core.Commands;

namespace Design.Core.HistoryKinds;

internal sealed class SavedViewKind : RecordKind<SavedViewRecord>
{
    public override string Name => "saved-view";
    public override string IdField => "savedViewId";
    public override string Decisions => "ADR-0317 item 1";

    protected override Dictionary<string, object?> CreatedFields(SavedViewRecord record) => new(SavedViewResults.Encode(record)) { ["savedViewId"] = record.Id, ["lens"] = record.Lens, ["height"] = record.Height, ["followsBodyId"] = record.FollowsBodyId };
}
