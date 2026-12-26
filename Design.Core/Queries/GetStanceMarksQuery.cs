using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0846 (row S7.13, TASK-1688): where the machine of one body touches the floor, for a drawing. It gives no word: CheckStance gives it.
public sealed record GetStanceMarksQuery : Query
{
    public override string Name => "GetStanceMarks";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
}

// Everything is in mm. Bodies are those of the machine. Outline goes around the places that touch, and it is empty when they are on one line. Centre is the point of the floor below the mass centre
// with the typical masses, or null when a mass is not known. LowestHeight is the height of a floor that touches the machine with the present slope, or null with no shape.
public sealed record StanceMarksInfo(
    IReadOnlyList<Guid> Bodies, IReadOnlyList<StancePlace> Places, IReadOnlyList<MarkPoint> Outline, MarkPoint? Centre, bool IsInside, double? LowestHeight, IReadOnlyList<StanceRound> Rounds);

public readonly record struct MarkPoint(double X, double Y, double Z);

// A place that does not touch is the lowest one of its body, not more than 10 mm over the floor.
public sealed record StancePlace(Guid BodyId, MarkPoint At, bool Touches);

// The numbers of a ball or a wheel as large as the box of a body near the floor, in the frame of its shape, for SetContactShape. A person says if the body is round.
public sealed record StanceRound(Guid BodyId, MarkPoint Centre, MarkPoint Axis, double Radius, double Width);
