using Design.Contracts;
using Design.Contracts.Data;

namespace Design.Core.HistoryKinds;

// The data sheets of the project (ADR-0604 item 2). The events do not carry the text of a sheet, which can have 64 KiB.
internal sealed class DataSheetKind : RecordKind<DataSheetRecord>
{
    public override string Name => "data-sheet";

    public override string IdField => "sheetId";

    public override string Decisions => "ADR-0604 item 2";

    // Only the values that a person gives can change.
    protected override bool Keeps(DataSheetRecord before, DataSheetRecord after) => after with { Changes = before.Changes } == before;

    public override bool Same(DataSheetRecord before, DataSheetRecord after) => Keeps(before, after) && before.Changes.SequenceEqual(after.Changes);

    protected override Dictionary<string, object?> CreatedFields(DataSheetRecord sheet) => new()
    {
        [IdField] = sheet.Id,
        ["family"] = sheet.Family,
        ["key"] = sheet.Key,
        ["version"] = sheet.Version,
        ["name"] = sheet.Name,
        ["hash"] = sheet.Hash,
        ["changes"] = sheet.Changes,
    };
}
