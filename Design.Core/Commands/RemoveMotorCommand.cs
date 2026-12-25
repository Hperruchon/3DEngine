using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0807 item 1 (row S3.2, TASK-1626): removes the motor of a joint.
public sealed record RemoveMotorCommand : Command
{
    public override string Name => "RemoveMotor";
    public override int SchemaVersion => 1;

    public required Guid MotorId { get; init; }
}
