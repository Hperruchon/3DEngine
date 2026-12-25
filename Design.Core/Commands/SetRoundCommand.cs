using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0609 item 1 (row B3.5, TASK-1214): the new edges and the new radius of a round in effect. RoundId is the identifier of the RoundEdges, which is
// also the handle of its body. Edges is the whole new list, as RoundEdges records it: an edge that is not in the list has its square form again.
public sealed record SetRoundCommand : Command
{
    public override string Name => "SetRound";
    public override int SchemaVersion => 1;

    public required Guid RoundId { get; init; }
    public required string Edges { get; init; }
    public required double Radius { get; init; }
}
