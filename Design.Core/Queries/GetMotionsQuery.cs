using Design.Contracts;
using Design.Contracts.Mechanics;

namespace Design.Core.Queries;

// ADR-0808 item 4 (row S3.3, TASK-1627): the motions of the project, with their orders.
public sealed record GetMotionsQuery : Query
{
    public override string Name => "GetMotions";
    public override int SchemaVersion => 1;
}

// One motion. Missing names each joint of an order and each held body that is no longer in the project, as joint:<id> and body:<id>. A motion with
// a missing thing cannot be judged.
public sealed record MotionEntry(MotionRecord Motion, IReadOnlyList<string> Missing);

// Each motion in the order of the log of its AddMotion.
public sealed record MotionsInfo(IReadOnlyList<MotionEntry> Motions);
