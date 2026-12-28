using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0193 items 1 to 6 (phase P11a, TASK-0479): adds a joint of the kind between a parent body and a child body, and places
// the child and each body under it. Each side names a face (FeatureId, Element and an optional ItemId) or a datum (DatumId).
// A pivot takes Cos and Sin, a slider takes Distance, and a fixed joint takes no value. The limits are optional. The joint
// takes the identifier of the command. The log holds the numbers of the command and no angle (CLAUDE.md, determinism rule 2).
// ADR-0209 item 2 (phase K26, TASK-0515): a side on a mesh body names no face and no datum, and gives Mesh, "frame" or "rim", and
// the nine numbers X1 to Z3 in the frame of the body.
// ADR-0228 items 1 and 2 (phase P11c1, TASK-0540): with AsPlaced, the child side names nothing and the command gives no value;
// the engine computes the child connector from the placements now, so nothing moves. The modes of a mesh frame take each body.
// ADR-0231 items 1 and 3 (phase P11c2, TASK-0543): the kind "planar" takes its turn and its two distances along the face from the
// place of the child now, and Distance is its offset along the normal, 0 when the command gives none. Alignment is "opposite"
// (the default) or "same", for a planar joint only.
public sealed record AddJointCommand : Command
{
    public override string Name => "AddJoint";
    public override int SchemaVersion => 1;

    public required string Kind { get; init; }
    public required Guid ParentBodyId { get; init; }
    public Guid? ParentFeatureId { get; init; }
    public string? ParentElement { get; init; }
    public Guid? ParentItemId { get; init; }
    public Guid? ParentDatumId { get; init; }
    public string? ParentMesh { get; init; }
    public double? ParentX1 { get; init; }
    public double? ParentY1 { get; init; }
    public double? ParentZ1 { get; init; }
    public double? ParentX2 { get; init; }
    public double? ParentY2 { get; init; }
    public double? ParentZ2 { get; init; }
    public double? ParentX3 { get; init; }
    public double? ParentY3 { get; init; }
    public double? ParentZ3 { get; init; }
    public required Guid ChildBodyId { get; init; }
    public Guid? ChildFeatureId { get; init; }
    public string? ChildElement { get; init; }
    public Guid? ChildItemId { get; init; }
    public Guid? ChildDatumId { get; init; }
    public string? ChildMesh { get; init; }
    public double? ChildX1 { get; init; }
    public double? ChildY1 { get; init; }
    public double? ChildZ1 { get; init; }
    public double? ChildX2 { get; init; }
    public double? ChildY2 { get; init; }
    public double? ChildZ2 { get; init; }
    public double? ChildX3 { get; init; }
    public double? ChildY3 { get; init; }
    public double? ChildZ3 { get; init; }
    public double? Cos { get; init; }
    public double? Sin { get; init; }
    public double? Distance { get; init; }
    public double? LowerCos { get; init; }
    public double? LowerSin { get; init; }
    public double? UpperCos { get; init; }
    public double? UpperSin { get; init; }
    public double? LowerDistance { get; init; }
    public double? UpperDistance { get; init; }
    public bool AsPlaced { get; init; }
    public string? Alignment { get; init; }

    // ADR-0807 item 5 (row S3.2, TASK-1626): the state of the new joint, "tight" when the command gives none.
    public string? State { get; init; }

    // ADR-0893 (row S11.2, TASK-1762): the whole turn of a ball, the four numbers of a quaternion, all or none.
    public double? Qw { get; init; }
    public double? Qx { get; init; }
    public double? Qy { get; init; }
    public double? Qz { get; init; }

    // ADR-0893 (row S11.2, TASK-1762): the cosine of the largest lean of a ball.
    public double? TiltCos { get; init; }
}
