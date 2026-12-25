using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0245 item 1 (phase P12, TASK-0558): the new size of a cylinder in effect. The command records the identifier of the
// CreateCylinder, which is also the handle of its body, the radius and the height, as CreateCylinder records them. The
// window shows the diameter and sends half of it (item 7).
public sealed record SetCylinderSizeCommand : Command
{
    public override string Name => "SetCylinderSize";
    public override int SchemaVersion => 1;

    public required Guid CylinderId { get; init; }
    public required double Radius { get; init; }
    public required double Height { get; init; }
}
