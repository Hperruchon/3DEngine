using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0315 item 1 (row B5.12, TASK-0693): the new thickness and the new height of a tongue in effect. The groove follows.
public sealed record SetTongueCommand : Command
{
    public override string Name => "SetTongue";
    public override int SchemaVersion => 1;

    public required Guid TongueId { get; init; }
    public required double Thickness { get; init; }
    public required double Height { get; init; }
}
