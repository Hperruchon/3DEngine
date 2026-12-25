using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;

namespace Design.Core.HistoryKinds;

// ADR-0807 item 4 (row S3.2, TASK-1626): a joint that leaves takes its motor, its springs and its transmissions with it, in the same step. So one Undo
// gives all of them back, and no record names a joint that is gone.
internal static class MechanicsFollow
{
    public static IReadOnlyList<RecordEdit> With(IDocumentView document, RecordKinds kinds, IReadOnlyList<RecordEdit> edits)
    {
        var gone = edits.Where(edit => edit is { Before: JointRecord, After: null }).Select(edit => edit.Id).ToHashSet();
        return gone.Count == 0
            ? edits
            :
            [
                .. edits,
                .. document.Records<MotorRecord>().Where(motor => gone.Contains(motor.JointId)).Select(Removed),
                .. document.Records<SpringRecord>().Where(spring => gone.Contains(spring.JointId)).Select(Removed),
                .. document.Records<TransmissionRecord>().Where(item => gone.Contains(item.DriverJointId) || gone.Contains(item.DrivenJointId)).Select(Removed),
            ];

        RecordEdit Removed(IDesignRecord record) => new(kinds.Of(record.GetType()), record.Id, record, null);
    }
}
