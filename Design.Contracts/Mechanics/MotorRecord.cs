namespace Design.Contracts.Mechanics;

// ADR-0807 item 1 (row S3.2, TASK-1626): the motor of a joint. JointId is a pivot or a slider. SheetId is a data sheet of the family "component" in the
// project. It holds each number of the motor, for mechanics and for electricity. Reverse is true when the motor is on the other side, so that its positive
// sense lowers the value of the joint. ADR-0812 item 3 (row S5.5, TASK-1634): ComponentId is the electric part that is this motor, or null. The part has the same
// sheet. The identifier stays when the part leaves, so that the motor says it.
public sealed record MotorRecord(Guid Id, Guid JointId, Guid SheetId, bool Reverse, Guid? ComponentId = null) : IDesignRecord;
