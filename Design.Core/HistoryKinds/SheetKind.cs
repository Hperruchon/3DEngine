using Design.Contracts;
using Design.Contracts.Drawing;

namespace Design.Core.HistoryKinds;

// The drawing sheets. ADR-0153 item 1: the record of a sheet is small, so its events carry it.
internal sealed class SheetKind : RecordKind<SheetRecord>
{
    public override string Name => "sheet";

    public override string Decisions => "ADR-0153 item 1";

    protected override Dictionary<string, object?> CreatedFields(SheetRecord sheet) => new()
    {
        ["sheetId"] = sheet.Id,
        ["name"] = sheet.Name,
        ["paper"] = sheet.Paper,
        ["landscape"] = sheet.Landscape,
        ["thirdAngle"] = sheet.ThirdAngle,
        ["views"] = sheet.Views,
        ["dimensions"] = sheet.Dimensions,
        // ADR-0179 item 3 (phase R30i, TASK-0428): the title block, null for a sheet with no SetSheetTitle.
        ["titleBlock"] = sheet.TitleBlock,
    };
}
