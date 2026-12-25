using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0604 item 3 (row B2.1, TASK-1205): removes a value that a person gave, so the value of the text is in effect again.
public sealed record RemoveDataValueCommand : Command
{
    public override string Name => "RemoveDataValue";
    public override int SchemaVersion => 1;

    public required Guid SheetId { get; init; }
    public required string Key { get; init; }
    public string? Condition { get; init; }
}
