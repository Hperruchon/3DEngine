using System.Numerics;
using Engine.Contracts;
using Engine.Core.Commands;
using Engine.Core.Queries;
using ThreeDEngine.Core.Gizmo;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Desktop.Ui;

namespace ThreeDEngine.Desktop;

// ADR-0266 (phase R29, TASK-0582): the drag of a face as a change of the value that owns the face. The selected face of a box (each
// of its six faces), of a cylinder (its two flat faces) or the end face of an extrude has a handle: an arrow along the normal of the
// face. A drag of the arrow moves the outline of the face along the normal and shows the new value; the end sends the change. The
// functions are pure, and the drag holds the state of the client between the start and the end, as GizmoActions does.
internal sealed class FaceDrag
{
    // Item 2: the length of the arrow on the screen, in points, and the radius of its knob. A press within KnobHitPoints of the
    // knob, or within LineHitPoints of the arrow, takes the handle.
    public const double ArrowPoints = 70;
    public const float KnobPoints = 7f;
    public const double KnobHitPoints = 14;
    public const double LineHitPoints = 8;

    // Item 2: the largest cosine of the angle between the normal and the line of sight that gives an arrow.
    public const double FacingLimit = 0.95;

    // Item 1: the value that owns a face. Kind is "box", "cylinder" or "extrude". Feature is the command whose value changes, Body the
    // live body that the face is on, Field the name of the value ("sizeX", "sizeY", "sizeZ", "height" or "distance"), Value the
    // value now, Values each value of the box or the cylinder, and Point and Normal the face in the Document. Centred is true for
    // a box and a cylinder, whose shape is about its centre.
    public sealed record Target(
        Guid Body, Guid Feature, string Kind, string Field, double Value, IReadOnlyDictionary<string, double> Values,
        (double X, double Y, double Z) Point, (double X, double Y, double Z) Normal)
    {
        public bool Centred => Kind != Extrude;
    }

    public const string Box = "box";
    public const string Cylinder = "cylinder";
    public const string Extrude = "extrude";

    // Item 1: the target of a face, or null. A box takes each face "+x" to "-z"; a cylinder its faces "+z" and "-z", its only
    // faces of that list (the side is curved); an extrude its face "end", when the extrude is the selected body. size gives the kind and the values in effect of
    // a box or a cylinder (GetFeatures), and distance the distance in effect of the selected extrude.
    public static Target? Of(Guid body, FaceEntry face, Func<Guid, (string Kind, IReadOnlyDictionary<string, double> Values)?> size, string? bodyKind, double? distance)
    {
        ArgumentNullException.ThrowIfNull(face);
        ArgumentNullException.ThrowIfNull(size);
        if (face.Normal is not { } n)
            return null;
        var (point, normal) = ((face.Point.X, face.Point.Y, face.Point.Z), (n.X, n.Y, n.Z));
        var element = face.Reference.Element;
        var feature = face.Reference.FeatureId;
        if (element == "end" && feature == body && bodyKind == "Extrude" && distance is { } d)
            return new Target(body, feature, Extrude, "distance", d, new Dictionary<string, double> { ["distance"] = d }, point, normal);
        if (element is not ("+x" or "-x" or "+y" or "-y" or "+z" or "-z") || size(feature) is not { } found)
            return null;
        var (kind, field) = found.Kind switch
        {
            "CreateBox" => (Box, "size" + char.ToUpperInvariant(element[1])),
            "CreateCylinder" => (Cylinder, "height"),
            _ => (null, null),
        };
        return kind is null || !found.Values.TryGetValue(field!, out var value)
            ? null
            : new Target(body, feature, kind, field!, value, found.Values, point, normal);
    }

    // Item 2: the arrow on the screen: the foot at the point of the face, the tip ArrowPoints away along the normal as the camera
    // shows it, or null when the normal is within about 18 degrees of the line of sight (a drag along it is not exact), or the foot
    // is not in front of the eye.
    public static (Vector2 Foot, Vector2 Tip, double PointsPerUnit)? Arrow(Target target, Camera camera, double width, double height, double shift = 0)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(camera);
        var (p, n) = (target.Point, target.Normal);
        var forward = camera.Axes().Forward;
        if (Math.Abs((n.X * forward.X) + (n.Y * forward.Y) + (n.Z * forward.Z)) > FacingLimit)
            return null;
        var foot = (p.X + (n.X * shift), p.Y + (n.Y * shift), p.Z + (n.Z * shift));
        if (SketchOverlay.Segment(camera, width, height, foot, (foot.Item1 + n.X, foot.Item2 + n.Y, foot.Item3 + n.Z)) is not { } unit)
            return null;
        var along = unit.B - unit.A;
        var perUnit = along.Length();
        if (!(perUnit > 1e-3) || !float.IsFinite(perUnit))
            return null;
        return (unit.A, unit.A + (along / perUnit * (float)ArrowPoints), perUnit);
    }

    // Item 2: true when the point is on the knob or on the line of the arrow.
    public static bool Hit((Vector2 Foot, Vector2 Tip, double PointsPerUnit) arrow, double x, double y)
    {
        var p = new Vector2((float)x, (float)y);
        if (Vector2.Distance(p, arrow.Tip) <= KnobHitPoints)
            return true;
        var line = arrow.Tip - arrow.Foot;
        var t = Math.Clamp(Vector2.Dot(p - arrow.Foot, line) / line.LengthSquared(), 0f, 1f);
        return Vector2.Distance(p, arrow.Foot + (line * t)) <= LineHitPoints;
    }

    // Item 2: the shift of the face along its normal for a move of the pointer from the press: the part of the move along the arrow
    // on the screen, in units of the Document.
    public static double Shift((Vector2 Foot, Vector2 Tip, double PointsPerUnit) arrow, (double X, double Y) from, (double X, double Y) to)
    {
        var direction = Vector2.Normalize(arrow.Tip - arrow.Foot);
        var moved = new Vector2((float)(to.X - from.X), (float)(to.Y - from.Y));
        return Vector2.Dot(moved, direction) / arrow.PointsPerUnit;
    }

    // Item 3: the new value for a shift, or null when it is not above zero.
    public static double? Next(Target target, double shift)
    {
        ArgumentNullException.ThrowIfNull(target);
        var next = target.Value + shift;
        return next > 0 && double.IsFinite(next) ? next : null;
    }

    // Item 3: the commands of the end of a drag. The value changes by the shift. A box and a cylinder are about their centre, so the
    // body moves by half of the shift along the normal and the opposite face stays, when keep is true: the body is the primitive or
    // a chain of moves of it, and no tight joint holds it. Else the size changes about the centre and nothing moves, because a move
    // of a boolean would move its other operands too, and the joint places a held body. An extrude grows from its sketch, so its
    // start face stays with no move.
    public static IReadOnlyList<Command> Commands(Target target, double next, BodyPlacement placement, bool keep, Guid group)
    {
        ArgumentNullException.ThrowIfNull(target);
        Command change = target.Kind switch
        {
            Extrude => new SetExtrudeDistanceCommand { ExtrudeId = target.Feature, Distance = next },
            Cylinder => new SetCylinderSizeCommand { CylinderId = target.Feature, Radius = target.Values["radius"], Height = next },
            _ => new SetBoxSizeCommand
            {
                BoxId = target.Feature,
                SizeX = target.Field == "sizeX" ? next : target.Values["sizeX"],
                SizeY = target.Field == "sizeY" ? next : target.Values["sizeY"],
                SizeZ = target.Field == "sizeZ" ? next : target.Values["sizeZ"],
            },
        };
        if (!target.Centred || !keep)
            return [change];

        var half = (next - target.Value) / 2;
        var n = target.Normal;
        return
        [
            change with { GroupId = group },
            new PlaceBodyCommand
            {
                BodyId = target.Body, GroupId = group,
                Qw = placement.Qw, Qx = placement.Qx, Qy = placement.Qy, Qz = placement.Qz,
                Dx = placement.Dx + (n.X * half), Dy = placement.Dy + (n.Y * half), Dz = placement.Dz + (n.Z * half),
            },
        ];
    }

    // Item 2: the text of the drag, as "sizeX = 52 mm".
    public static string Text(Target target, double value, string unit)
    {
        ArgumentNullException.ThrowIfNull(target);
        return $"{target.Field} = {SketchText.Number(value)} {unit}";
    }

    private Target? _target;
    private (Vector2 Foot, Vector2 Tip, double PointsPerUnit) _arrow;
    private (double X, double Y) _from;

    // The target under the drag, or null.
    public Target? Active => _target;

    // The shift of the drag in progress, in units of the Document.
    public double Offset { get; private set; }

    // Applies one intent of the drag, and returns true when the intent was one: a start on the handle of the face, and each later
    // intent of a drag that it started. The end sends the commands through send, which returns the rejection or null; a shift that
    // gives no value above zero, a shift of zero and a cancel send nothing.
    public bool Apply(Intent intent, Target? shown, Camera camera, double width, double height, Func<Target, double, string?> send, out string? rejection)
    {
        rejection = null;
        switch (intent)
        {
            case GizmoStartIntent start when start.Handle == GizmoHandle.Face:
                Offset = 0;
                _target = null;
                if (shown is not null && Arrow(shown, camera, width, height) is { } arrow)
                    (_target, _arrow, _from) = (shown, arrow, (start.X, start.Y));
                return true;
            case GizmoMoveIntent motion when _target is not null:
                Offset = Shift(_arrow, _from, (motion.X, motion.Y));
                return true;
            case GizmoEndIntent end when _target is { } target:
                Offset = Shift(_arrow, _from, (end.X, end.Y));
                var next = Next(target, Offset);
                var shift = Offset;
                (_target, Offset) = (null, 0);
                if (shift != 0 && next is { } value)
                    rejection = send(target, value);
                else if (next is null)
                    rejection = $"The {target.Field} must stay above zero.";
                return true;
            case GizmoCancelIntent when _target is not null:
                (_target, Offset) = (null, 0);
                return true;
            default:
                return false;
        }
    }
}
