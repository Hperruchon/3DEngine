using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0810 item 2 (row S7.5, TASK-1632): gives the shape and the surface with which a body touches the floor. The command gives each field: an absent one is removed.
// The numbers are in mm, in the frame of the shape of the body.
public sealed record SetContactShapeCommand : Command
{
    public override string Name => "SetContactShape";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public required string Kind { get; init; }
    public double? CentreX { get; init; }
    public double? CentreY { get; init; }
    public double? CentreZ { get; init; }
    public double? AxisX { get; init; }
    public double? AxisY { get; init; }
    public double? AxisZ { get; init; }
    public double? Radius { get; init; }
    public double? Width { get; init; }
    public string? Surface { get; init; }
}
