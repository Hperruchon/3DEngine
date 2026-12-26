using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0834 item 2 (row S5.13, TASK-1669): draws the path of some wires, or replaces it. ConnectionIds: the ids of wires and of cables, with a comma between two ids.
// Points: "bodyId:x:y:z:clamp" with "|" between two points, in the frame of the body, in millimetres. Clamp is "true" or "false".
public sealed record SetWirePathCommand : Command
{
    public override string Name => "SetWirePath";
    public override int SchemaVersion => 1;

    public required string ConnectionIds { get; init; }
    public required string Points { get; init; }
    public string? BendRadius { get; init; }
    public string? Slack { get; init; }
}
