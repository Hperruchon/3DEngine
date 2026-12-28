using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0249 item 1 (phase K31, TASK-0564, the answer Q1 A of 2026-12-17): sets the limits of a pivot or of a slider, and keeps the
// joint, its identifier and its value. A pivot takes LowerCos, LowerSin, UpperCos and UpperSin; a slider takes LowerDistance and
// UpperDistance, as AddJoint takes them. None removes the limits. The log holds the numbers and no angle
// (CLAUDE.md, determinism rule 2).
public sealed record SetJointLimitsCommand : Command
{
    public override string Name => "SetJointLimits";
    public override int SchemaVersion => 1;

    public required Guid JointId { get; init; }
    public double? LowerCos { get; init; }
    public double? LowerSin { get; init; }
    public double? UpperCos { get; init; }
    public double? UpperSin { get; init; }
    public double? LowerDistance { get; init; }
    public double? UpperDistance { get; init; }

    // ADR-0893 (row S11.2, TASK-1762): the cosine of the largest lean of a ball.
    public double? TiltCos { get; init; }
    public bool None { get; init; }
}
