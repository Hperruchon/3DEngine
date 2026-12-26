using Design.Contracts;

namespace Design.Core.Commands;

// ADR-0606 item 1 (row B6.2, TASK-1209): one shape repeated in a row on a flat face of one body, as one step of the log. The face is
// (FeatureId, Element, ItemId), as GetFaces names it. Shape is "rib", and Section is "rectangle", also when it is absent. The row goes along the
// direction, in the frame of the body. Mode is "spacing", also when it is absent, "count" or "fixed". Pitch is the wish from the start of one copy
// to the start of the next one. Margin is the free length at the two ends of the row, and MarginLow and MarginHigh the free length at the two ends
// of each copy: absent is 0. Clearance is the free length beside an opening: absent is the width. The command consumes the body and makes a new
// body, as a Hole does. The record holds what the person typed, and no calculated place.
public sealed record RepeatShapeCommand : Command
{
    public override string Name => "RepeatShape";
    public override int SchemaVersion => 1;

    // ADR-0316: a groove goes into the face and keeps a floor, and a hole goes through the wall behind the face.
    public const string Rib = "rib";
    public const string Groove = "groove";
    public const string Hole = "hole";
    public const string Rectangle = "rectangle";
    public const string Spacing = "spacing";
    public const string FixedCount = "count";
    public const string Fixed = "fixed";

    public required Guid BodyId { get; init; }
    public required Guid FeatureId { get; init; }
    public required string Element { get; init; }
    public Guid? ItemId { get; init; }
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
