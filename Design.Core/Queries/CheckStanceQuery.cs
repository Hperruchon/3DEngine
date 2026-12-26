using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0818 (row S7.12, TASK-1648): does the body, with all that is joined to it, stand on the floor of the project? Nothing holds it, and it is at its present place.
public sealed record CheckStanceQuery : Query
{
    public override string Name => "CheckStance";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
}
