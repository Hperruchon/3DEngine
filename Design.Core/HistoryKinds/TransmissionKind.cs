using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.HistoryKinds;

// The transmissions between the joints (ADR-0807 item 3).
internal sealed class TransmissionKind : RecordKind<TransmissionRecord>
{
    public override string Name => "transmission";

    public override string Decisions => "ADR-0807 item 3";

    protected override Dictionary<string, object?> CreatedFields(TransmissionRecord transmission) => new()
    {
        ["transmissionId"] = transmission.Id,
        ["sheetId"] = transmission.SheetId,
        ["driverJointId"] = transmission.DriverJointId,
        ["drivenJointId"] = transmission.DrivenJointId,
        ["ratioTop"] = transmission.RatioTop,
        ["ratioBottom"] = transmission.RatioBottom,
        ["lead"] = transmission.Lead,
    };
}
