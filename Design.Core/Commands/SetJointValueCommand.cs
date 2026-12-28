using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0193 items 4 and 6 (phase P11a, TASK-0479): sets the value of a joint and places its child and each body under it. A
// pivot takes Cos and Sin, and a slider takes Distance. The value is absolute, as the placement of PlaceBody is.
// ADR-0231 item 4 (phase P11c2, TASK-0543): a planar joint takes each part that changes: Cos and Sin, U, V and Distance.
public sealed record SetJointValueCommand : Command
{
    public override string Name => "SetJointValue";
    public override int SchemaVersion => 1;

    public required Guid JointId { get; init; }
    public double? Cos { get; init; }
    public double? Sin { get; init; }
    public double? Distance { get; init; }
    public double? U { get; init; }
    public double? V { get; init; }

    // ADR-0893 (row S11.2, TASK-1762): the whole turn of a ball, the four numbers of a quaternion, all or none.
    public double? Qw { get; init; }
    public double? Qx { get; init; }
    public double? Qy { get; init; }
    public double? Qz { get; init; }
}
