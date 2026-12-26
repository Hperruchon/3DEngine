using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0827 (row B7.9, TASK-1660): the errors of a process from the parts that a person made and measured. Slots and Tongues are the measured lengths in mm, with
// a comma between two of them. Size is the drawn length of all of them. With no measure the answer has the piece to make.
public sealed record GetMeasuredErrorsQuery : Query
{
    public override string Name => "GetMeasuredErrors";
    public override int SchemaVersion => 1;

    public required Guid ProcessId { get; init; }
    public string? Slots { get; init; }
    public string? Tongues { get; init; }
    public double? Size { get; init; }
    public double? Calliper { get; init; }
}

// Steps write the limits in the data sheet of the process. Piece draws the measuring piece. The query applies none of them.
public sealed record MeasuredErrorsInfo(IReadOnlyList<MeasuredSide> Sides, IReadOnlyList<CommandStep> Steps, IReadOnlyList<CommandStep> Piece);

// Feature is "inside" for the slots and "outside" for the tongues. More is how many parts to make for the next answer. The numbers are null until there are five
// measures: the mean error, the spread, its factor, and the two limits of the error, in mm.
public sealed record MeasuredSide(string Feature, int Count, int More, double? Mean, double? Spread, double? Factor, double? Low, double? High);
