namespace Design.Contracts.Mechanics;

// ADR-0807 item 3 (row S3.2, TASK-1626): the driver joint gives the place of the driven joint, or a motor gives it when the two are one joint. SheetId is a
// data sheet of the family "transmission" in the project. It holds the losses and the play.
//
// A driven pivot has RatioTop and RatioBottom: the driver makes one turn and the driven joint makes RatioTop / RatioBottom turns. A driven slider has Lead,
// the mm that it moves for each turn of the driver. The sign of RatioTop or of Lead is the sense. RatioBottom is above 0. Each number is a decimal text.
public sealed record TransmissionRecord(
    Guid Id, Guid SheetId, Guid DriverJointId, Guid DrivenJointId, string? RatioTop, string? RatioBottom, string? Lead) : IDesignRecord;
