using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0881 item 5 (row B11.6, TASK-1743). Takes the record of the fixing away. Its pieces and its holes stay until their own commands.
public sealed record RemoveFasteningCommand : Command
{
    public override string Name => "RemoveFastening";
    public override int SchemaVersion => 1;
    public required Guid FasteningId { get; init; }
}
