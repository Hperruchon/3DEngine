using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0812 item 3 (row S5.5, TASK-1634): gives a component another data sheet. The motor of the component takes the same sheet in the same step.
public sealed record SetComponentSheetCommand : Command
{
    public override string Name => "SetComponentSheet";
    public override int SchemaVersion => 1;

    public required Guid ComponentId { get; init; }
    public required Guid SheetId { get; init; }
}
