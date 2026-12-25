using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0245 item 1 (phase P12, TASK-0558): the new size of a box in effect. The command records the identifier of the
// CreateBox, which is also the handle of its body, and the three sizes, and no solid: the rebuild makes the box again with
// the size in effect and each step of its chain after it (item 3).
public sealed record SetBoxSizeCommand : Command
{
    public override string Name => "SetBoxSize";
    public override int SchemaVersion => 1;

    public required Guid BoxId { get; init; }
    public required double SizeX { get; init; }
    public required double SizeY { get; init; }
    public required double SizeZ { get; init; }
}
