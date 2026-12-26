using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0315 item 1 (row B5.12, TASK-0693): a tongue on the edges of a wall or of an opening, as one step of the log. Edges is a text as in ChamferEdges.
// The tongue stands on the rim that the edges share: Thickness goes into the wall from the edge, and Height goes out of the rim. The command consumes
// the body and makes a new body.
public sealed record AddTongueCommand : Command
{
    public override string Name => "AddTongue";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public required string Edges { get; init; }
    public required double Thickness { get; init; }
    public required double Height { get; init; }
}
