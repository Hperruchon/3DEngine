using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0881 item 3 (row B11.6, TASK-1743). Keeps pieces and holes that the project has as one fixing. The fixing takes the id of the command.
public sealed record AddFasteningCommand : Command
{
    public override string Name => "AddFastening";
    public override int SchemaVersion => 1;
    public required string Hold { get; init; }
    public required Guid HeadBodyId { get; init; }
    public required Guid HoldBodyId { get; init; }

    // The ids of the pieces and of the holes, with a comma between them.
    public required string HardwareIds { get; init; }
    public required string CutIds { get; init; }
}
