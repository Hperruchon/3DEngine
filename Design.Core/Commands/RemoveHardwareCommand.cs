using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0876 item 2 (row B11.4, TASK-1737): removes a piece of hardware. Its data sheet stays.
public sealed record RemoveHardwareCommand : Command
{
    public override string Name => "RemoveHardware";
    public override int SchemaVersion => 1;

    public required Guid HardwareId { get; init; }
}
