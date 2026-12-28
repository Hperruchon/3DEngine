using System.Numerics;
using Client.Core.Models;
using Client.Core.Gizmo;
using Client.Core.Picking;
using Design.Contracts.Joints;
using Design.Core.Commands;

namespace Client.App;

// Row S11.3 (TASK-1769, docs/design/sheets/step-couleur-liaisons.md 3.3 and 3.4): the turn of a ball for the window, as the lean of its axis,
// the direction of the lean and its own turn, and the drag of a point of the part. The drag, the ring and the pad are those of TurnHandle; this
// class gives them the numbers of a ball. The window is presentation: SetJointValue records the four numbers of the turn, never an angle.
internal static class BallTurn
{
    // The own turn has a small ring at the end of the axis of the ball, so it is not the ring of a pivot at the centre. In points.
    public const double AxisPoints = 90;
    public const double RingPoints = 34;

    // The three numbers that the person reads, in degrees: the lean in [0, 180], its direction in [0, 360) and the own turn in (-180, 180].
    public readonly record struct Parts(double Lean, double Toward, double Own);

    public static bool Is(string kind) => JointKinds.Of(kind, @fixed: false, pivot: false, slider: false, planar: false, ball: true, turningSlide: false);

    private static (double W, double X, double Y, double Z) Unit(JointTurn? turn)
    {
        if (turn is not { } q)
            return (1, 0, 0, 0);
        var length = Math.Sqrt((q.W * q.W) + (q.X * q.X) + (q.Y * q.Y) + (q.Z * q.Z));
        return (q.W / length, q.X / length, q.Y / length, q.Z / length);
    }

    // At no lean the direction has no value, and at a lean of 180° the own turn has none: the part is then 0.
    public static Parts Of(JointValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var (w, x, y, z) = Unit(value.Turn);
        var (across, along) = (Math.Sqrt((x * x) + (y * y)), Math.Sqrt((w * w) + (z * z)));
        var own = along < 1e-12 ? 0 : 2 * Math.Atan2(z, w) * 180 / Math.PI;
        own = own > 180 ? own - 360 : own <= -180 ? own + 360 : own;
        var toward = across < 1e-12 ? 0 : (Math.Atan2(-x, y) + (along < 1e-12 ? 0 : Math.Atan2(z, w))) * 180 / Math.PI;
        toward %= 360;
        return new Parts(2 * Math.Atan2(across, along) * 180 / Math.PI, toward < 0 ? toward + 360 : toward, own);
    }

    // The formula of the sheet, section 3.3: the own turn first, then the lean towards the direction. Null for a number that is not finite.
    public static JointValue? From(Parts parts)
    {
        if (!double.IsFinite(parts.Lean) || !double.IsFinite(parts.Toward) || !double.IsFinite(parts.Own))
            return null;
        var (t, p, s) = (parts.Lean * Math.PI / 360, parts.Toward * Math.PI / 180, parts.Own * Math.PI / 360);
        return JointValue.None with
        {
            Turn = new JointTurn(Math.Cos(t) * Math.Cos(s), 0.0 - (Math.Sin(t) * Math.Sin(p - s)), 0.0 + (Math.Sin(t) * Math.Cos(p - s)), Math.Cos(t) * Math.Sin(s)),
        };
    }

    // The value in the limits: the lean stops at its largest and keeps its direction, so the part slides along the limit.
    public static JointValue Limited(Parts parts, JointLimits? limits)
    {
        var lean = limits?.TiltCos is { } cos ? Math.Min(parts.Lean, Math.Acos(cos) * 180 / Math.PI) : parts.Lean;
        var own = OwnLimits(limits) is { } range ? TurnHandle.Degrees(TurnHandle.Limited(parts.Own, range)) : parts.Own;
        return From(new Parts(lean, parts.Toward, own))!;
    }

    // The limits of a turn, or null when only the other motion of the joint has a limit.
    public static JointLimits? OwnLimits(JointLimits? limits) => limits is null or { Free: JointLimits.FreeTurn } ? null : limits;

    // The largest lean that is reached, in degrees, or null.
    public static double? AtLimit(JointValue value, JointLimits? limits)
        => limits?.TiltCos is { } cos && Math.Acos(cos) * 180 / Math.PI is var most && Of(value).Lean >= most - 1e-6 ? most : null;

    // The own turn as the value of a ring, and a value of that ring back in the turn of the ball.
    public static JointValue Own(JointValue value) => TurnHandle.FromDegrees(Of(value).Own)!;

    public static JointValue WithOwn(JointValue value, JointValue own) => From(Of(value) with { Own = TurnHandle.Degrees(own) })!;

    // The frame of the ring of the own turn: the axes of the connector with the lean of the ball, at the end of its axis.
    public static TurnHandle.Axis? Ring(Camera camera, double width, double height, TurnHandle.Axis connector, JointValue value)
    {
        ArgumentNullException.ThrowIfNull(connector);
        if (TranslateGizmo.WorldLength(camera, width, height, connector.Pivot) is not { } length)
            return null;
        var lean = InDocument(connector, Unit(From(Of(value) with { Own = 0 })!.Turn));
        var (u, v, n) = (TurnHandle.Rotate(lean, connector.U), TurnHandle.Rotate(lean, connector.V), TurnHandle.Rotate(lean, connector.Normal));
        var reach = length * AxisPoints / TranslateGizmo.AxisPoints;
        var c = connector.Pivot;
        return new TurnHandle.Axis((c.X + (reach * n.X), c.Y + (reach * n.Y), c.Z + (reach * n.Z)), u, v, n) { Points = RingPoints, Ball = connector };
    }

    // The circle that the end of the axis makes at the largest lean, on the screen, or an empty list with no limit.
    public static IReadOnlyList<Vector2> Cone(Camera camera, double width, double height, TurnHandle.Axis connector, JointLimits? limits)
    {
        ArgumentNullException.ThrowIfNull(connector);
        if (limits?.TiltCos is not { } cos || TranslateGizmo.WorldLength(camera, width, height, connector.Pivot) is not { } length)
            return [];
        var reach = length * AxisPoints / TranslateGizmo.AxisPoints;
        var sin = Math.Sqrt(1 - (cos * cos));
        var (c, u, v, n) = (connector.Pivot, connector.U, connector.V, connector.Normal);
        var points = new List<Vector2>();
        for (var i = 0; i <= TurnHandle.CircleParts; i++)
        {
            var at = 2 * Math.PI * i / TurnHandle.CircleParts;
            var (a, b, d) = (reach * sin * Math.Cos(at), reach * sin * Math.Sin(at), reach * cos);
            var p = (c.X + (a * u.X) + (b * v.X) + (d * n.X), c.Y + (a * u.Y) + (b * v.Y) + (d * n.Y), c.Z + (a * u.Z) + (b * v.Z) + (d * n.Z));
            if (SketchOverlay.Segment(camera, width, height, p, p)?.A is { } pixel)
                points.Add(pixel);
        }

        return points;
    }

    // A point of the part under the pointer: its direction from the centre, its distance, and true when it is on the side of the eye.
    public readonly record struct Grab((double X, double Y, double Z) Direction, double Radius, bool Near);

    public static Grab? GrabOf(Camera camera, double width, double height, (double X, double Y, double Z) centre, (double X, double Y, double Z) point, double x, double y)
    {
        var from = (X: point.X - centre.X, Y: point.Y - centre.Y, Z: point.Z - centre.Z);
        var radius = Math.Sqrt(Dot(from, from));
        if (!(radius > 1e-6))
            return null;
        var ray = Picker.RayThrough(camera, x, y, width, height);
        return new Grab((from.X / radius, from.Y / radius, from.Z / radius), radius, Dot(from, (ray.Direction.X, ray.Direction.Y, ray.Direction.Z)) <= 0);
    }

    // The direction from the centre of the point of the sphere under the pointer, on the side of the press. A pointer outside the sphere gives
    // the edge that is nearest to it.
    public static (double X, double Y, double Z)? Under(Camera camera, double width, double height, (double X, double Y, double Z) centre, Grab grab, double x, double y)
    {
        var ray = Picker.RayThrough(camera, x, y, width, height);
        var d = (X: (double)ray.Direction.X, Y: (double)ray.Direction.Y, Z: (double)ray.Direction.Z);
        var o = (X: ray.Origin.X - centre.X, Y: ray.Origin.Y - centre.Y, Z: ray.Origin.Z - centre.Z);
        var dd = Dot(d, d);
        var middle = -Dot(o, d) / dd;
        var foot = (X: o.X + (middle * d.X), Y: o.Y + (middle * d.Y), Z: o.Z + (middle * d.Z));
        var room = (grab.Radius * grab.Radius) - Dot(foot, foot);
        var half = room > 0 ? Math.Sqrt(room / dd) * (grab.Near ? -1 : 1) : 0;
        var p = (X: foot.X + (half * d.X), Y: foot.Y + (half * d.Y), Z: foot.Z + (half * d.Z));
        var length = Math.Sqrt(Dot(p, p));
        return length > 0 && double.IsFinite(length) ? (p.X / length, p.Y / length, p.Z / length) : null;
    }

    // The value of a drag: the shortest turn that brings the pressed direction to the direction now, after the value at the start, in whole
    // degrees and in the limits. A drag back to its start gives the start value. Two opposite directions name no shortest turn: null, and
    // the drag keeps its last value.
    public static JointValue? Dragged(TurnHandle.Axis connector, JointValue start, (double X, double Y, double Z) from, (double X, double Y, double Z) to, JointLimits? limits)
    {
        ArgumentNullException.ThrowIfNull(connector);
        ArgumentNullException.ThrowIfNull(start);
        var cross = (X: (from.Y * to.Z) - (from.Z * to.Y), Y: (from.Z * to.X) - (from.X * to.Z), Z: (from.X * to.Y) - (from.Y * to.X));
        var (w, sine) = (1 + Dot(from, to), Math.Sqrt(Dot(cross, cross)));
        if (w < 1e-9)
            return null;
        if (Math.Atan2(sine, w) * 360 / Math.PI < 0.5)
            return start;
        // The turn in the axes of the connector, before the turn of the start.
        var (x, y, z) = (Dot(cross, connector.U), Dot(cross, connector.V), Dot(cross, connector.Normal));
        var parts = Of(JointValue.None with { Turn = Product(new JointTurn(w, x, y, z), Unit(start.Turn)) });
        double Whole(double degrees) => Math.Round(degrees, MidpointRounding.AwayFromZero);
        return Limited(new Parts(Whole(parts.Lean), Whole(parts.Toward), Whole(parts.Own)), limits);
    }

    // The turn of the drawing in the document from a value to a value, about the centre of the ball.
    public static (double W, double X, double Y, double Z) Between(TurnHandle.Axis connector, JointValue from, JointValue to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        var (w, x, y, z) = Unit(from.Turn);
        var (a, b) = (Unit(to.Turn), (W: w, X: -x, Y: -y, Z: -z));
        return InDocument(connector, Unit(Product(new JointTurn(a.W, a.X, a.Y, a.Z), b)));
    }

    private static (double W, double X, double Y, double Z) InDocument(TurnHandle.Axis c, (double W, double X, double Y, double Z) q)
        => (q.W, (q.X * c.U.X) + (q.Y * c.V.X) + (q.Z * c.Normal.X), (q.X * c.U.Y) + (q.Y * c.V.Y) + (q.Z * c.Normal.Y), (q.X * c.U.Z) + (q.Y * c.V.Z) + (q.Z * c.Normal.Z));

    private static JointTurn Product(JointTurn a, (double W, double X, double Y, double Z) b) => new(
        (a.W * b.W) - (a.X * b.X) - (a.Y * b.Y) - (a.Z * b.Z),
        (a.W * b.X) + (a.X * b.W) + (a.Y * b.Z) - (a.Z * b.Y),
        (a.W * b.Y) - (a.X * b.Z) + (a.Y * b.W) + (a.Z * b.X),
        (a.W * b.Z) + (a.X * b.Y) - (a.Y * b.X) + (a.Z * b.W));

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
}
