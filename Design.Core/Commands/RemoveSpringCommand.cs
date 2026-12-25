using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0807 item 2 (row S3.2, TASK-1626): removes a spring on a joint.
public sealed record RemoveSpringCommand : Command
{
    public override string Name => "RemoveSpring";
    public override int SchemaVersion => 1;

    public required Guid SpringId { get; init; }
}
