using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0808 item 1 (row S3.3, TASK-1627): removes a motion.
public sealed record RemoveMotionCommand : Command
{
    public override string Name => "RemoveMotion";
    public override int SchemaVersion => 1;

    public required Guid MotionId { get; init; }
}
