using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0812 item 4 (row S5.5, TASK-1634): gives a component its body, or takes it away when bodyId is absent.
public sealed record SetComponentBodyCommand : Command
{
    public override string Name => "SetComponentBody";
    public override int SchemaVersion => 1;

    public required Guid ComponentId { get; init; }
    public Guid? BodyId { get; init; }
}
