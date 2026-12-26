using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0314 item 1 (row B4.4, TASK-0690): the whole new state of a HollowBody: its wall, its open faces and the part of the body that stays, with
// the names and the words of HollowBody. The step keeps its place in the history. An inside size is not here: it is a size of the first body.
public sealed record SetHollowCommand : Command
{
    public override string Name => "SetHollow";
    public override int SchemaVersion => 1;

    public required Guid HollowId { get; init; }
    public required double Thickness { get; init; }
    public required string OpenFaces { get; init; }
    public required string Keep { get; init; }
}
