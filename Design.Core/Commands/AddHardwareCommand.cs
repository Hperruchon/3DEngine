using Design.Contracts;
using Design.Contracts.Fasteners;

namespace Design.Core.Commands;

// ADR-0876 item 2 (row B11.4, TASK-1737): adds a piece of hardware. The piece takes the identifier of the command, whatever Hardware.Id says.
// Hardware.BodyId names a live body.
public sealed record AddHardwareCommand : Command
{
    public override string Name => "AddHardware";
    public override int SchemaVersion => 1;

    public required HardwareRecord Hardware { get; init; }
}
