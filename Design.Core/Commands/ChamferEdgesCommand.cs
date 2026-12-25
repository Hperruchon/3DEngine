using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0301 item 1 (row B3.1, TASK-0662): a flat chamfer on straight square edges of one body, as one step of the log. Edges is one text with a
// name for each edge and "|" between two edges. The name of an edge is the names of its two faces with a comma between them:
// "face:<featureId>:<element>,face:<featureId>:<element>:<itemId>", as GetFaces gives them. The cut meets each of the two faces at the
// distance Size from the edge. The command consumes the body and makes a new body, as a Hole does. The record holds the inputs only.
public sealed record ChamferEdgesCommand : Command
{
    public override string Name => "ChamferEdges";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public required string Edges { get; init; }
    public required double Size { get; init; }
}
