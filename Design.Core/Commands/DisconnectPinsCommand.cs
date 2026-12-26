using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0813 item 6 (row S5.6, TASK-1635): removes one wire, or each wire of one cable with the look at its pins.
public sealed record DisconnectPinsCommand : Command
{
    public override string Name => "DisconnectPins";
    public override int SchemaVersion => 1;

    public required Guid ConnectionId { get; init; }
}
