using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0812 item 1 (row S5.5, TASK-1634): gives a component another name.
public sealed record RenameComponentCommand : Command
{
    public override string Name => "RenameComponent";
    public override int SchemaVersion => 1;

    public required Guid ComponentId { get; init; }
    public required string ComponentName { get; init; }
}
