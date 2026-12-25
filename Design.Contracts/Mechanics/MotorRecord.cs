namespace Design.Contracts.Mechanics;

// ADR-0807 item 1 (row S3.2, TASK-1626): the motor of a joint. JointId is a pivot or a slider. SheetId is a data sheet of the family "component" in the
// project. It holds each number of the motor, for mechanics and for electricity. Reverse is true when the motor is on the other side, so that its positive
// sense lowers the value of the joint.
public sealed record MotorRecord(Guid Id, Guid JointId, Guid SheetId, bool Reverse) : IDesignRecord;
