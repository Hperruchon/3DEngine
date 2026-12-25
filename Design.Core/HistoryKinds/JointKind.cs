using Design.Contracts;
using Design.Contracts.Joints;

namespace Design.Core.HistoryKinds;

// The joints. ADR-0193 item 6: the record of a joint is small, so its events carry it. The list RecordKinds has the bodies first, so a
// subscriber has the placement of each child before the events of the joints of the same step.
internal sealed class JointKind : RecordKind<JointRecord>
{
    public override string Name => "joint";

    public override string Decisions => "ADR-0193 item 6";

    protected override Dictionary<string, object?> CreatedFields(JointRecord joint) => new()
    {
        ["jointId"] = joint.Id,
        ["kind"] = joint.Kind,
        ["parentBodyId"] = joint.ParentBodyId,
        ["parent"] = joint.Parent,
        ["childBodyId"] = joint.ChildBodyId,
        ["child"] = joint.Child,
        ["value"] = joint.Value,
        ["limits"] = joint.Limits,
        // ADR-0194 item 1 (phase P11b, TASK-0489): "tight" or "loose".
        ["state"] = joint.State,
        // ADR-0231 item 1 (phase P11c2, TASK-0543): "opposite" or "same".
        ["alignment"] = joint.Alignment,
        // ADR-0232 item 1 (phase R38a, TASK-0544): true for a joint as placed.
        ["asPlaced"] = joint.AsPlaced,
    };
}
