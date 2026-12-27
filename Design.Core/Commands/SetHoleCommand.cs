using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0881 item 2 (row B11.6, TASK-1743). Gives the Hole HoleId another diameter and depth. A hole with no depth goes through the body.
public sealed record SetHoleCommand : Command
{
    public override string Name => "SetHole";
    public override int SchemaVersion => 1;
    public required Guid HoleId { get; init; }
    public required double Diameter { get; init; }
    public double? Depth { get; init; }
}
