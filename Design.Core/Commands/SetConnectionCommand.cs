using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0813 item 6 (row S5.6, TASK-1635): replaces the data of one wire, or of each wire of one cable. An absent value is a value that nobody knows.
public sealed record SetConnectionCommand : Command
{
    public override string Name => "SetConnection";
    public override int SchemaVersion => 1;

    public required Guid ConnectionId { get; init; }
    public required string Carrier { get; init; }
    public Guid? WireSheetId { get; init; }
    public string? LengthMillimetres { get; init; }
    public string? ConnectionName { get; init; }
    public string? Color { get; init; }
}
