using Design.Contracts;
using Design.Contracts.Joints;

namespace Design.Core.Queries;

// ADR-0193 item 7 (phase P11a, TASK-0479): the joints of the Document, as GetSheets gives the sheets.
public sealed record GetJointsQuery : Query
{
    public override string Name => "GetJoints";
    public override int SchemaVersion => 1;
}

// The result of GetJoints: each joint in the order of the log of its AddJoint, with its whole record. ADR-0259 item 1 (phase
// P0.223, TASK-0575): Unresolved holds the identifier of each joint whose parent or child is not a live body, in the same order.
// Such a joint keeps the state of its record, and gives no placement.
public sealed record JointsInfo(IReadOnlyList<JointRecord> Joints)
{
    public IReadOnlyList<Guid> Unresolved { get; init; } = [];
}
