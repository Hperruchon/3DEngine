using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0810 item 1 (row S7.5, TASK-1632): gives the floor of the project. A second one takes the place of the first one. Height is in mm.
public sealed record SetFloorCommand : Command
{
    public override string Name => "SetFloor";
    public override int SchemaVersion => 1;

    public required double Height { get; init; }
    public required double NormalX { get; init; }
    public required double NormalY { get; init; }
    public required double NormalZ { get; init; }
    public required string Surface { get; init; }
}
