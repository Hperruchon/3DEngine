using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0807 item 1 (row S3.2, TASK-1626): gives the motor of a joint. The motor takes the id of the command.
public sealed record AddMotorCommand : Command
{
    public override string Name => "AddMotor";
    public override int SchemaVersion => 1;

    public required Guid JointId { get; init; }
    public required Guid SheetId { get; init; }
    public bool Reverse { get; init; }

    // ADR-0812 item 3 (row S5.5, TASK-1634): the electric part that is this motor.
    public Guid? ComponentId { get; init; }
}
