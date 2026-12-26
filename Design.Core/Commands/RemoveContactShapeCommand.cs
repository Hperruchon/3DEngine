using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0810 item 2 (row S7.5, TASK-1632): removes the contact shape of a body. The body then touches the floor with its own faces, and a copy with the shape of its source.
public sealed record RemoveContactShapeCommand : Command
{
    public override string Name => "RemoveContactShape";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
}
