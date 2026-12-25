using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0604 item 3 (row B2.1, TASK-1205): removes a data sheet that no record of the project uses.
public sealed record RemoveDataSheetCommand : Command
{
    public override string Name => "RemoveDataSheet";
    public override int SchemaVersion => 1;

    public required Guid SheetId { get; init; }
}
