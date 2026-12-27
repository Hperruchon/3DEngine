using Design.Contracts;
using Design.Contracts.Fasteners;

namespace Design.Core.HistoryKinds;

// The hardware (ADR-0876 item 2).
internal sealed class HardwareKind : RecordKind<HardwareRecord>
{
    public override string Name => "hardware";

    public override string Decisions => "ADR-0876 item 2";

    protected override Dictionary<string, object?> CreatedFields(HardwareRecord hardware) => new()
    {
        ["hardwareId"] = hardware.Id,
        ["kind"] = hardware.Kind,
        ["sheetId"] = hardware.SheetId,
        ["size"] = hardware.Size,
        ["length"] = hardware.Length,
        ["bodyId"] = hardware.BodyId,
        ["hole"] = hardware.Hole,
        ["seat"] = hardware.Seat,
        ["offset"] = hardware.Offset,
        ["turn"] = hardware.Turn,
        ["flip"] = hardware.Flip,
    };
}
