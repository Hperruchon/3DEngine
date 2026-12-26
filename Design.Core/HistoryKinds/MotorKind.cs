using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.HistoryKinds;

// The motors of the joints (ADR-0807 item 1).
internal sealed class MotorKind : RecordKind<MotorRecord>
{
    public override string Name => "motor";

    public override string Decisions => "ADR-0807 item 1";

    protected override Dictionary<string, object?> CreatedFields(MotorRecord motor)
        => new()
        {
            ["motorId"] = motor.Id,
            ["jointId"] = motor.JointId,
            ["sheetId"] = motor.SheetId,
            ["reverse"] = motor.Reverse,
            ["componentId"] = motor.ComponentId,
        };
}
