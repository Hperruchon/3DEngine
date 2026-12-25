namespace Design.Contracts.Mechanics;

// ADR-0807 item 2 (row S3.2, TASK-1626): a spring on a pivot or on a slider. SheetId is a data sheet of the family "spring" in the project. It holds the
// stiffness. FreePlace is the value of the joint where the spring gives no effort, as the person typed it: degrees with the full turns for a pivot, and mm
// for a slider. An angle of 400 degrees is not 40 degrees here, so a cosine and a sine cannot hold it.
public sealed record SpringRecord(Guid Id, Guid SheetId, Guid JointId, string FreePlace) : IDesignRecord;
