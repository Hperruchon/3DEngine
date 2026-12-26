using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0815 (row S3.6, TASK-1640): if the motors of a motion do what its orders say, and if a body passes through another one on the way. The answer is a CalculationAnswer.
// Volts chooses the row of the sheet of each motor; without it, a sheet with one voltage gives that one. IntendedPairs has the form of CheckPoses.
public sealed record CheckMotionQuery : Query
{
    public override string Name => "CheckMotion";
    public override int SchemaVersion => 1;

    public required Guid MotionId { get; init; }
    public double? Volts { get; init; }
    public string? IntendedPairs { get; init; }
}
