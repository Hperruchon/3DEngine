using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0610 item 2 (row B7.1, TASK-1216): gives the process of a body, and the direction that is down when the body is made, in the frame of its
// shape. The command gives the two fields: an absent one is removed.
public sealed record SetBodyProcessCommand : Command
{
    public override string Name => "SetBodyProcess";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public Guid? ProcessId { get; init; }
    public double? DownX { get; init; }
    public double? DownY { get; init; }
    public double? DownZ { get; init; }
}
