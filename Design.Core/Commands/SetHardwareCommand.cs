using Design.Contracts;
using Design.Contracts.Fasteners;

namespace Design.Core.Commands;

// ADR-0876 item 2 (row B11.4, TASK-1737): gives all the values of the piece Hardware.Id again. Hardware.BodyId names a live body.
public sealed record SetHardwareCommand : Command
{
    public override string Name => "SetHardware";
    public override int SchemaVersion => 1;

    public required HardwareRecord Hardware { get; init; }
}
