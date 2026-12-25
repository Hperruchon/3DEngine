using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.ShapeSteps;

namespace Design.Core.Fasteners;

// ADR-0255 item 4 (row P19, TASK-0571, Q3 A of 2026-12-18): the place of a screw in the frame of the Document, from the two faces of
// its body now. The origin is the point where the axis of the hole meets the plane of the seat, and the normal is the direction
// of the shank: into the body, against the outward normal of the seat. The tip is at Length along the normal. For ISO 10642 the
// seat is the face that the top of the head is flush with; for the other heads it is the face under the head. The computation
// uses only +, -, *, / and the square root of the unit vectors (CLAUDE.md, determinism rules).
public static class ScrewPlace
{
    // Item 4: the largest 1 - |cos| of the angle between the axis and the normal of the seat, as for the frame of a joint.
    public const double RightAngle = 1e-6;

    public sealed record Place(DatumFrame Frame, double HoleDiameter);

    // The place, or null and the reason. Body is the live body of the screw.
    public static (Place? Place, string? Fault) Of(Document document, BodyRecord body, DatumReference hole, DatumReference seat)
    {
        var (solid, error) = MeasureTarget.SolidOf(document, body.Handle.Id);
        if (solid is null)
            return (null, $"The body '{body.Handle.Id}' has no faces to read: {error!.Message}");
        var faces = GetConnectorsQueryHandler.Faces(document, body.Handle.Id, solid);
        if (faces.All(face => face.Reference != hole))
            return (null, $"The body '{body.Handle.Id}' has no face '{Name(hole)}' for the hole.");

        // The axis of the hole is the curve of the design of its face (KernelProjection.Curves), which a Hole, an extrude of a
        // circle and a cylinder give through the cuts and the moves of the body. GetConnectors gives such an axis only for a body
        // of one creator and its moves (MeasureCurve.Whole), so a hole in a body would have none.
        // ADR-0304 item 7: the cylinder of a round turns outward, so no screw goes along it.
        var tag = new Design.Kernel.FaceTag(hole.FeatureId, hole.Element, hole.ItemId);
        if (tag.Element == RoundSection.Name)
            return (null, $"The face '{Name(hole)}' is the round of an edge, and not the wall of a hole.");
        if (!KernelProjection.Curves(document, body.Handle.Id).TryGetValue(tag, out var curve) || curve.Kind != Drawing.SideCurveKind.Cylinder)
            return (null, $"The face '{Name(hole)}' of the hole is not the side of a cylinder of the design (ADR-0255 item 4).");
        var (px, py, pz) = curve.Base.ToDoubles();
        var p = new DatumPoint(px, py, pz);
        var d = GetConnectorsQueryHandler.Unit(curve.Axis);
        var r = curve.Radius.ToDouble();
        if (faces.FirstOrDefault(face => face.Reference == seat) is not { } s)
            return (null, $"The body '{body.Handle.Id}' has no face '{Name(seat)}' for the seat.");
        if (s.Kind != ConnectorKind.Plane || s.Point is not { } q || s.Direction is not { } n)
            return (null, $"The face '{Name(seat)}' of the seat is not a plane (ADR-0255 item 4).");

        return Meet(p, d, q, n) is { } frame
            ? (new Place(frame, 2 * r), null)
            : (null, $"The plane of the seat '{Name(seat)}' is not at a right angle to the axis of the hole '{Name(hole)}' (ADR-0255 item 4).");
    }

    // Item 4: the frame of a screw on the axis through p along the unit d, on the plane through q with the outward unit normal n,
    // or null when the plane is not at a right angle to the axis.
    internal static DatumFrame? Meet(DatumPoint p, DatumAxis d, DatumPoint q, DatumAxis n)
    {
        var cos = (d.X * n.X) + (d.Y * n.Y) + (d.Z * n.Z);
        if (1 - Math.Abs(cos) > RightAngle)
            return null;

        var t = (((q.X - p.X) * n.X) + ((q.Y - p.Y) * n.Y) + ((q.Z - p.Z) * n.Z)) / cos;
        var origin = new DatumPoint(p.X + (t * d.X), p.Y + (t * d.Y), p.Z + (t * d.Z));
        return JointTree.FaceFrame(origin, new DatumAxis(-n.X, -n.Y, -n.Z));
    }

    private static string Name(DatumReference face) => $"{face.FeatureId}/{face.Element}{(face.ItemId is { } item ? "/" + item : "")}";
}
