using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0881 item 4 (row B11.6, TASK-1743). Gives each piece of the fixing the size, and its screw the length. Without a length the screw keeps its own.
public sealed record SetFasteningCommand : Command
{
    public override string Name => "SetFastening";
    public override int SchemaVersion => 1;
    public required Guid FasteningId { get; init; }
    public required string Size { get; init; }
    public double? Length { get; init; }
}
