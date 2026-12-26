using Design.Contracts;

namespace Design.Core.Commands;

/// <summary>ADR-0854 item 3: this command keeps a trial of a motion. The numbers stay in the kept result with the key.</summary>
public sealed record AddMotionTrialCommand : Command
{
    public override string Name => "AddMotionTrial";
    public override int SchemaVersion => 1;
    public required string TrialName { get; init; }
    public required Guid MotionId { get; init; }
    public required string ResultKey { get; init; }
}
