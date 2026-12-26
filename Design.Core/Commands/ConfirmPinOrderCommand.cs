using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0813 item 2 (row S5.6, TASK-1635): keeps the look of a person at the order of the pins of one plug, or of one cable.
public sealed record ConfirmPinOrderCommand : Command
{
    public override string Name => "ConfirmPinOrder";
    public override int SchemaVersion => 1;

    public required Guid OwnerId { get; init; }
    public string? ConnectorId { get; init; }
    public required string Method { get; init; }
    public required string Date { get; init; }
    public string? Note { get; init; }
}
