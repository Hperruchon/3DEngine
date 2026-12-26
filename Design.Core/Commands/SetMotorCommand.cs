using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0807 item 1 (row S3.2, TASK-1626): replaces each field of the motor of a joint, in the form of AddMotor. A field that is absent goes away.
public sealed record SetMotorCommand : Command
{
    public override string Name => "SetMotor";
    public override int SchemaVersion => 1;

    public required Guid MotorId { get; init; }
    public required Guid JointId { get; init; }
    public required Guid SheetId { get; init; }
    public bool Reverse { get; init; }

    // ADR-0812 item 3 (row S5.5, TASK-1634): the electric part that is this motor. When it is absent, the motor keeps its part while the project has it.
    public Guid? ComponentId { get; init; }
}
