using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0812 item 1 (row S5.5, TASK-1634): removes a component. Its body and its motor stay.
public sealed record RemoveComponentCommand : Command
{
    public override string Name => "RemoveComponent";
    public override int SchemaVersion => 1;

    public required Guid ComponentId { get; init; }
}
