using System.Text.Json.Serialization;
using Design.Contracts;
using Design.Contracts.Sketch;

namespace Design.Core.Queries;

// ADR-0231 item 6 (phase P11c2, TASK-0543, the answer Q4 A of 2026-12-10): the free motions of each body, so a client or an agent
// knows how a body can move before it sends a SetJointValue.
public sealed record GetFreeMotionsQuery : Query
{
    public override string Name => "GetFreeMotions";
    public override int SchemaVersion => 1;
}

// One free motion: the joint that gives it, "turn" or "move", a point of its axis and the unit direction of its axis, both in the
// Document now. A turn goes counterclockwise about the axis; a move goes along it.
public sealed record FreeMotion(Guid JointId, string Motion, DatumPoint Point, DatumAxis Axis)
{
    public const string Turn = "turn";
    public const string Move = "move";
}

// The free motions of one body: the motions of each joint on its path to its root, the nearest joint first. A body that no tight
// joint holds has none.
// ADR-0237 item 4 (phase P11d2, TASK-0550, the answer Q3 B of 2026-12-13): the state of the body, "free" with no parent joint,
// "partly fixed" with a free motion and "fixed" with none, and the state of each of its parent joints in the order of the log.
public sealed record BodyMotions(Guid BodyId, IReadOnlyList<FreeMotion> Motions, string State, IReadOnlyList<ConstraintState> Constraints)
{
    public const string Free = "free";
    public const string PartlyFixed = "partly fixed";
    public const string Fixed = "fixed";
}

// ADR-0237 item 4: one parent joint of a body and its state: "places", "holds" or "fails" (ParentPass). A loose joint and a joint
// whose parent is not live place nothing, so they have no state.
public sealed record ConstraintState(Guid JointId, string State)
{
    // ADR-0240 item 5 (phase R38b1, TASK-0553, the answer of the owner of 2026-12-14): for a planar constraint that fails, how far
    // its face is from its test; null for each other constraint.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ConstraintMiss? Miss { get; init; }
}

// ADR-0240 item 5: the distance in millimetres of the face of the child from its place along the normal of the parent face, and the
// cosine and the sine of the angle between the normal of the child face and its target. The engine gives no angle (CLAUDE.md,
// determinism rule 2); the window shows it in degrees.
public sealed record ConstraintMiss(double Gap, double Cos, double Sin);

// ADR-0237 item 4: the words of the state of a parent joint.
public static class ConstraintStates
{
    public const string Places = "places";
    public const string Holds = "holds";
    public const string Fails = "fails";
}

// The result of GetFreeMotions: each live body in the order of the log.
public sealed record FreeMotionsInfo(IReadOnlyList<BodyMotions> Bodies);
