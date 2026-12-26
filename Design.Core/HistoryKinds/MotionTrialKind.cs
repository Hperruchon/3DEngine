// The form of a kept trial of a motion in the history (ADR-0854, S6.1, TASK-1700).

using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.HistoryKinds;

internal sealed class MotionTrialKind : RecordKind<MotionTrialRecord>
{
    public override string Name => "motion-trial";

    public override string IdField => "trialId";

    public override string Decisions => "ADR-0854 item 3";

    public override bool CommandChanges => false;

    protected override Dictionary<string, object?> CreatedFields(MotionTrialRecord trial) => new()
    {
        [IdField] = trial.Id,
        ["name"] = trial.Name,
        ["motionId"] = trial.MotionId,
        ["resultKey"] = trial.ResultKey,
    };
}
