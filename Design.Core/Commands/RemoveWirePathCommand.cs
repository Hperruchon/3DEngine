using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0834 item 2 (row S5.13, TASK-1669): the wires stay, and their typed length counts again.
public sealed record RemoveWirePathCommand : Command
{
    public override string Name => "RemoveWirePath";
    public override int SchemaVersion => 1;

    public required Guid WirePathId { get; init; }
}
