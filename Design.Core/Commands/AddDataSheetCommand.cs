using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0604 item 3 (row B2.1, TASK-1205): copies one data sheet into the project. Sheet is its JSON text, which the project keeps with no change.
public sealed record AddDataSheetCommand : Command
{
    public override string Name => "AddDataSheet";
    public override int SchemaVersion => 1;

    public required string Sheet { get; init; }
}
