using Design.Contracts.Strength;

namespace Design.Core.HistoryKinds;

internal sealed class StrengthCheckKind : RecordKind<StrengthCheckRecord>
{
    public override string Name => "strength-check";
    public override string IdField => "strengthCheckId";
    public override string Decisions => "ADR-0814 item 1, ADR-0837 item 1";

    protected override Dictionary<string, object?> CreatedFields(StrengthCheckRecord record) => new()
    {
        ["strengthCheckId"] = record.Id,
        ["name"] = record.Name,
        ["kind"] = record.Kind,
        ["bodyId"] = record.BodyId,
        ["otherBodyId"] = record.OtherBodyId,
        ["contentsMass"] = record.ContentsMass,
        ["heldFaces"] = record.HeldFaces,
        ["forces"] = record.Forces,
        ["motionId"] = record.MotionId,
    };
}
