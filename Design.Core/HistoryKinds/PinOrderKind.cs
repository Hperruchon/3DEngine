using Design.Contracts.Wiring;

namespace Design.Core.HistoryKinds;

internal sealed class PinOrderKind : RecordKind<PinOrderRecord>
{
    public override string Name => "pin-order";
    public override string IdField => "pinOrderId";
    public override string Decisions => "ADR-0813 item 2";

    protected override Dictionary<string, object?> CreatedFields(PinOrderRecord record) => new()
    {
        ["pinOrderId"] = record.Id,
        ["ownerId"] = record.OwnerId,
        ["connectorId"] = record.ConnectorId,
        ["sheetId"] = record.SheetId,
        ["method"] = record.Method,
        ["date"] = record.Date,
        ["note"] = record.Note,
    };
}
