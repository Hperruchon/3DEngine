// The form of the conditions of the motions in the history (ADR-0854, S6.1, TASK-1700).

using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.HistoryKinds;

internal sealed class MotionConditionsKind : RecordKind<MotionConditionsRecord>
{
    public override string Name => "motion-conditions";

    public override string IdField => "conditionsId";

    public override bool OneForEachThing => true;

    public override string Decisions => "ADR-0854 item 1";

    protected override Dictionary<string, object?> CreatedFields(MotionConditionsRecord conditions) => new()
    {
        [IdField] = MotionConditionsRecord.Only,
        ["gravity"] = conditions.Gravity,
        ["frictionLow"] = conditions.FrictionLow,
        ["frictionHigh"] = conditions.FrictionHigh,
        ["acceptedDelay"] = conditions.AcceptedDelay,
    };
}
