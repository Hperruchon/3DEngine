using Design.Contracts.Making;
using Design.Contracts.Sketch;

namespace Design.Contracts.Mechanics;

// ADR-0810 item 2 (row S7.5, TASK-1632): the shape and the surface with which a body touches the floor, when its own faces do not say it.
// BodyId is the origin of the body (BodyRecord.Origin), so the record stays after a cut or a move.
// The numbers are in mm, in the frame of the shape of the body, so a place or a value of a joint does not change them. A ball has a centre and a radius. A wheel has the middle
// of its axle, the direction of its axle, a radius and a width. "faces" has none of them.
// Geometry is the geometry key of the shape for which the numbers were given. With another key, the numbers are of another shape. It is null for "faces".
// Surface is the name of the surface, or null for the one of the material. "unknown" says that nobody knows it.
public sealed record ContactShapeRecord(
    Guid BodyId,
    string Kind,
    DatumPoint? Centre,
    BodyDirection? Axis,
    double? Radius,
    double? Width,
    string? Surface,
    Guid? Geometry) : IDesignRecord
{
    public const string Faces = "faces";
    public const string Ball = "ball";
    public const string Wheel = "wheel";

    // A body has one record at most, so the body is its name.
    Guid IDesignRecord.Id => BodyId;
}
