using Engine.Contracts;
using Engine.Contracts.Sketch;

namespace Engine.Core.Queries;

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
public sealed record BodyMotions(Guid BodyId, IReadOnlyList<FreeMotion> Motions);

// The result of GetFreeMotions: each live body in the order of the log.
public sealed record FreeMotionsInfo(IReadOnlyList<BodyMotions> Bodies);
