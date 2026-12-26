using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0812 item 1 (row S5.5, TASK-1634): puts an electric part in the project. The part takes the id of the command.
public sealed record AddComponentCommand : Command
{
    public override string Name => "AddComponent";
    public override int SchemaVersion => 1;

    public required string ComponentName { get; init; }
    public required Guid SheetId { get; init; }
    public Guid? BodyId { get; init; }
}
