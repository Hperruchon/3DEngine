using Design.Contracts;

namespace Design.Core.Commands;

/// <summary>ADR-0854 item 3: this command removes a kept trial of a motion.</summary>
public sealed record RemoveMotionTrialCommand : Command
{
    public override string Name => "RemoveMotionTrial";
    public override int SchemaVersion => 1;
    public required Guid TrialId { get; init; }
}
