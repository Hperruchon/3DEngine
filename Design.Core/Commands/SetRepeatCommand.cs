using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0606 item 11 (row B6.3, TASK-1219): the new values of a row of ribs in effect. RepeatId is the identifier of the RepeatShape, which is also
// the handle of its body. The other fields have the meaning of the fields of RepeatShape, and they are the whole new row: an absent field has its
// value of RepeatShape, and not the value before the change. The face of the row stays, so the command does not name it.
public sealed record SetRepeatCommand : Command
{
    public override string Name => "SetRepeat";
    public override int SchemaVersion => 1;

    public required Guid RepeatId { get; init; }
    public required string Shape { get; init; }
    public string? Section { get; init; }
    public required double Width { get; init; }
    public required double Height { get; init; }
    public required double DirectionX { get; init; }
    public required double DirectionY { get; init; }
    public required double DirectionZ { get; init; }
    public string? Mode { get; init; }
    public double? Pitch { get; init; }
    public long? Count { get; init; }
    public required double Margin { get; init; }
    public double? MarginLow { get; init; }
    public double? MarginHigh { get; init; }
    public double? Clearance { get; init; }
    public double? Pitch2 { get; init; }
    public long? Count2 { get; init; }
    public string? Skip { get; init; }
}
