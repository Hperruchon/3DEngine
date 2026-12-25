using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.HistoryKinds;

// The motions that a person wants (ADR-0808 item 1).
internal sealed class MotionKind : RecordKind<MotionRecord>
{
    public override string Name => "motion";

    public override string Decisions => "ADR-0808 item 1";

    protected override Dictionary<string, object?> CreatedFields(MotionRecord motion) => new()
    {
        ["motionId"] = motion.Id,
        ["name"] = motion.Name,
        ["orders"] = motion.Orders,
        ["heldBodyIds"] = motion.HeldBodyIds,
        ["weightX"] = motion.WeightX,
        ["weightY"] = motion.WeightY,
        ["weightZ"] = motion.WeightZ,
        ["acceptedDelay"] = motion.AcceptedDelay,
        ["allowedGap"] = motion.AllowedGap,
        ["allowedTurn"] = motion.AllowedTurn,
    };
}
