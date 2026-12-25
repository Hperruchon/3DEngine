using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0604 item 3 (row B2.1, TASK-1205): gives a value of a data sheet that a person typed or measured. The text of the sheet stays. Each number is a decimal text.
public sealed record SetDataValueCommand : Command
{
    public override string Name => "SetDataValue";
    public override int SchemaVersion => 1;

    public required Guid SheetId { get; init; }
    public required string Key { get; init; }
    public string? Value { get; init; }
    public string? Low { get; init; }
    public string? High { get; init; }
    public string? Text { get; init; }
    public required string Unit { get; init; }
    public string? Condition { get; init; }
    public required string State { get; init; }
    public required string Source { get; init; }
    public string? Date { get; init; }
}
