using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0609 item 1 (row B3.5, TASK-1214): the new edges and the new size of a chamfer in effect. ChamferId is the identifier of the ChamferEdges, which is
// also the handle of its body. Edges is the whole new list, as ChamferEdges records it: an edge that is not in the list has its square form again.
public sealed record SetChamferCommand : Command
{
    public override string Name => "SetChamfer";
    public override int SchemaVersion => 1;

    public required Guid ChamferId { get; init; }
    public required string Edges { get; init; }
    public required double Size { get; init; }
}
