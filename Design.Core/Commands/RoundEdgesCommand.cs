using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0304 item 1 (row B3.2, TASK-0666): a round on straight square edges of one body, as one step of the log. Edges is the text of ChamferEdges:
// a name for each edge, and "|" between two edges. The round is a quarter of a circle of the radius that touches the two faces of the edge. The
// command consumes the body and makes a new body, as a Hole does. The record holds the inputs only.
public sealed record RoundEdgesCommand : Command
{
    public override string Name => "RoundEdges";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public required string Edges { get; init; }
    public required double Radius { get; init; }
}
