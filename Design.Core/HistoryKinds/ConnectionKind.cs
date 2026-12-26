using Design.Contracts.Wiring;

namespace Design.Core.HistoryKinds;

internal sealed class ConnectionKind : RecordKind<ConnectionRecord>
{
    public override string Name => "connection";
    public override string Decisions => "ADR-0813 item 1";

    protected override Dictionary<string, object?> CreatedFields(ConnectionRecord record) => new()
    {
        ["connectionId"] = record.Id,
        ["componentA"] = record.ComponentA,
        ["pinA"] = record.PinA,
        ["componentB"] = record.ComponentB,
        ["pinB"] = record.PinB,
        ["name"] = record.Name,
        ["carrier"] = record.Carrier,
        ["wireSheetId"] = record.WireSheetId,
        ["cableId"] = record.CableId,
        ["lengthMillimetres"] = record.LengthMillimetres,
        ["color"] = record.Color,
    };
}
