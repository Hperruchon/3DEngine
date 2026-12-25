using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0302 (row B4.3, TASK-0663): the thinnest and the thickest flat wall of a live body. WallRangeInfo of Design.Contracts is the answer.
public sealed record GetWallRangeQuery : Query
{
    public override string Name => "GetWallRange";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
}
