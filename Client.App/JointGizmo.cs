using System.Numerics;
using Design.Contracts.Joints;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Client.Core.Gizmo;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;

namespace Client.App;

// ADR-0240 items 1 to 4 (phase R38b1, TASK-0553, the answer of the owner of 2026-12-14): the gizmo of a body that a joint holds. The
// translate gizmo shows on the selected body in the frame of its free motions: an arrow that a free move of the joint takes has its
// colour, and each other arrow is grey and takes no press. A square shows when its two arrows are free. A drag sends one
// SetJointValue at its end. Each function of JointGizmo is pure; the window is presentation (ADR-0007).
internal static class JointGizmo
{
    // Item 4: a drag moves the value of the joint in steps of a tenth of the unit of the Document.
    public const int Decimals = 1;

    // Item 1: the gizmo of a joint: the joint that holds the body, the frame of its parent connector in the Document, the origin and
    // the axes of the gizmo, and the handles that a free move of the joint takes.
    public sealed record Shown(JointRecord Joint, TurnHandle.Axis Connector, (double X, double Y, double Z) Origin, GizmoFrame Frame, IReadOnlySet<GizmoHandle> Free);

    // Item 1: the gizmo of the joint that holds the body, from the free motions of the body (GetFreeMotions). Only the moves of that
    // joint count, because SetJointValue of that joint moves the body. With no free move the axes are the axes U, V and the normal of
    // the parent connector, each locked. With one move, the first arrow goes along it, and the second arrow goes along the part of the
    // normal across it (U when the move is along the normal). With two moves, the first two arrows go along them and the square
    // between them is free. The third arrow completes the frame.
    public static Shown Of(JointRecord joint, TurnHandle.Axis connector, IReadOnlyList<FreeMotion> motions)
    {
        ArgumentNullException.ThrowIfNull(joint);
        ArgumentNullException.ThrowIfNull(connector);
        ArgumentNullException.ThrowIfNull(motions);
        var own = motions.Where(motion => motion.JointId == joint.Id).ToList();
        var moves = own.Where(motion => motion.Motion == FreeMotion.Move).Select(motion => Unit((motion.Axis.X, motion.Axis.Y, motion.Axis.Z))).Take(2).ToList();
        var origin = own.Count > 0 ? (own[0].Point.X, own[0].Point.Y, own[0].Point.Z) : connector.Pivot;
        var normal = Unit(connector.Normal);
        switch (moves.Count)
        {
            case 0:
                return new Shown(joint, connector, origin, new GizmoFrame(Unit(connector.U), Unit(connector.V), normal), new HashSet<GizmoHandle>());
            case 1:
            {
                var a = moves[0];
                var reference = Math.Abs(Dot(a, normal)) > 0.5 ? Unit(connector.U) : normal;
                var b = Unit(Across(a, reference));
                return new Shown(joint, connector, origin, new GizmoFrame(a, b, Cross(a, b)), new HashSet<GizmoHandle> { GizmoHandle.X });
            }

            default:
            {
                var a = moves[0];
                var b = Unit(Across(a, moves[1]));
                return new Shown(joint, connector, origin, new GizmoFrame(a, b, Cross(a, b)), new HashSet<GizmoHandle> { GizmoHandle.X, GizmoHandle.Y, GizmoHandle.XY });
            }
        }
    }

    // Item 1 and finding V246 (TASK-0553): the gizmo of the body, or null when no joint holds it (TurnHandle.HolderOf).
    public static Shown? ForBody(Guid body, IReadOnlyList<JointRecord> joints, IReadOnlyList<LiveBody> live, Func<Guid, BodyPlacement> placementOf, IReadOnlyList<FreeMotion> motions)
    {
        ArgumentNullException.ThrowIfNull(placementOf);
        return TurnHandle.HolderOf(joints, live, body) is { } joint ? Of(joint, TurnHandle.Of(joint, placementOf(joint.ParentBodyId)), motions) : null;
    }

    // Item 3: the frame of the ring of a turn of the joint: a pivot always has it; a planar joint has it when the free motions of the
    // body hold a turn of the joint. Row S11.3: a turning slide has it too; the ring of a ball needs the camera (BallTurn.Ring).
    public static TurnHandle.Axis? Ring(JointRecord joint, TurnHandle.Axis connector, IReadOnlyList<FreeMotion> motions)
    {
        ArgumentNullException.ThrowIfNull(joint);
        ArgumentNullException.ThrowIfNull(motions);
        return JointKinds.Of(joint.Kind, @fixed: null, pivot: connector, slider: null,
            planar: motions.Any(motion => motion.JointId == joint.Id && motion.Motion == FreeMotion.Turn) ? TurnAxis(joint, connector) : null, ball: null, turningSlide: TurnAxis(joint, connector));
    }

    // Items 1 and 4: the place of the handles of the gizmo; during a drag the origin moves with the drawing.
    public static GizmoLayout? Layout(Camera camera, double width, double height, Shown shown, JointValue? dragged)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var origin = shown.Origin;
        if (dragged is { } value)
        {
            var shift = Shift(shown, value);
            origin = (origin.X + shift.X, origin.Y + shift.Y, origin.Z + shift.Z);
        }

        return TranslateGizmo.Layout(camera, width, height, origin, shown.Frame);
    }

    // Items 2 and 3: the handle under a point: a free handle of the gizmo first, then the ring of a turn; a locked handle takes none.
    public static GizmoHandle? Hit(GizmoLayout layout, IReadOnlySet<GizmoHandle> free, TurnHandle.Picture? ring, double x, double y)
        => TranslateGizmo.Hit(layout, x, y, free) ?? (ring is not null && TurnHandle.Hit(ring, x, y) ? GizmoHandle.Turn : null);

    // ADR-0241 item 2 (phase R38b2, TASK-0554): the handle that a press on the body takes: the free square with two free moves, the
    // free arrow with one, and null with none.
    public static GizmoHandle? BodyHandle(Shown shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return shown.Free.Contains(GizmoHandle.XY) ? GizmoHandle.XY : shown.Free.Contains(GizmoHandle.X) ? GizmoHandle.X : null;
    }

    // ADR-0241 items 1 and 2: the handle under a press: a free handle of the gizmo, then the ring of a turn, then the body itself
    // when the press is on it (onBody) and the joint has a free move or is a pivot. Each other press takes no handle, so it orbits.
    public static GizmoHandle? Press(GizmoLayout layout, Shown shown, TurnHandle.Picture? ring, double x, double y, Func<double, double, bool> onBody)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(onBody);
        if (Hit(layout, shown.Free, ring, x, y) is { } handle)
            return handle;
        return (BodyHandle(shown) is not null || (JointKinds.Of(shown.Joint.Kind, @fixed: false, pivot: true, slider: false, planar: false, ball: true, turningSlide: true) && ring is not null)) && onBody(x, y) ? GizmoHandle.Body : null;
    }

    // ADR-0241 item 1: the point of the body under a pixel, or null when the nearest body that the ray hits is another body or none.
    public static (double X, double Y, double Z)? PointOn(Camera camera, double width, double height, IEnumerable<PickBody> bodies, Guid body, double x, double y)
    {
        var ray = Picker.RayThrough(camera, x, y, width, height);
        if (Picker.Nearest(ray, bodies) is not { } hit || hit.Id != body)
            return null;
        return (ray.Origin.X + (hit.Distance * ray.Direction.X), ray.Origin.Y + (hit.Distance * ray.Direction.Y), ray.Origin.Z + (hit.Distance * ray.Direction.Z));
    }

    // Item 3: the frame of the turn of a joint: the parent connector for a pivot; for a planar joint the same axes through the point
    // that its value gives, about which its child turns (JointTree.Child). A turning slide is the same with a distance only.
    public static TurnHandle.Axis TurnAxis(JointRecord joint, TurnHandle.Axis connector)
    {
        ArgumentNullException.ThrowIfNull(joint);
        ArgumentNullException.ThrowIfNull(connector);
        if (!JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: true))
            return connector;
        var (u, v, d) = (joint.Value.U, joint.Value.V, joint.Value.Distance);
        var p = connector.Pivot;
        var (a, b, n) = (connector.U, connector.V, connector.Normal);
        return connector with { Pivot = (p.X + (u * a.X) + (v * b.X) + (d * n.X), p.Y + (u * a.Y) + (v * b.Y) + (d * n.Y), p.Z + (u * a.Z) + (v * b.Z) + (d * n.Z)) };
    }

    // Row S11.3: the ring of a turning slide moved along its axis, for a drag of the arrow.
    public static TurnHandle.Axis Along(TurnHandle.Axis axis, double distance)
    {
        ArgumentNullException.ThrowIfNull(axis);
        var (p, n) = (axis.Pivot, axis.Normal);
        return axis with { Pivot = (p.X + (distance * n.X), p.Y + (distance * n.Y), p.Z + (distance * n.Z)) };
    }

    // Item 4: the value after a drag by the offset in the Document. A slider takes the part along the normal of its parent connector,
    // and a planar joint the parts along U and V; each part is a whole step of Decimals, so a drag back to its start gives the start
    // value. A distance of a slider outside its limits gives the nearer limit, with the numbers of the limit itself.
    public static JointValue Moved(Shown shown, (double X, double Y, double Z) offset)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var start = shown.Joint.Value;
        var c = shown.Connector;
        double Step(double part) => Math.Round(part, Decimals, MidpointRounding.AwayFromZero);
        switch (shown.Joint.Kind)
        {
            case JointRecord.Slider or JointRecord.TurningSlide:
                var distance = start.Distance + Step(Dot(offset, Unit(c.Normal)));
                if (shown.Joint.Limits is { Free: not JointLimits.FreeTravel } limits)
                    distance = distance < limits.Lower.Distance ? limits.Lower.Distance : distance > limits.Upper.Distance ? limits.Upper.Distance : distance;
                return start with { Distance = distance };
            case JointRecord.Planar:
                return start with { U = start.U + Step(Dot(offset, Unit(c.U))), V = start.V + Step(Dot(offset, Unit(c.V))) };
            case JointRecord.Fixed or JointRecord.Pivot or JointRecord.Ball:
                return start;
            default:
                throw JointKinds.Unknown(shown.Joint.Kind);
        }
    }

    // Item 4: the move of the drawing from the value of the joint to the value of the drag.
    public static Vector3 Shift(Shown shown, JointValue value)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(value);
        var start = shown.Joint.Value;
        var c = shown.Connector;
        var (n, u, v) = (Unit(c.Normal), Unit(c.U), Unit(c.V));
        var (dn, du, dv) = JointKinds.Of(shown.Joint.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: false) ? (0.0, value.U - start.U, value.V - start.V) : (value.Distance - start.Distance, 0.0, 0.0);
        return new Vector3((float)((dn * n.X) + (du * u.X) + (dv * v.X)), (float)((dn * n.Y) + (du * u.Y) + (dv * v.Y)), (float)((dn * n.Z) + (du * u.Z) + (dv * v.Z)));
    }

    // Item 4: the text of the value of a move in the unit of the Document: the distance of a slider, as "12.5 mm", and the two
    // distances of a planar joint, as "U 12.5 mm, V -3 mm".
    public static string Text(JointRecord joint, JointValue value, string unit)
    {
        ArgumentNullException.ThrowIfNull(joint);
        ArgumentNullException.ThrowIfNull(value);
        string Number(double x) => Math.Round(x, Decimals + 1, MidpointRounding.AwayFromZero).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        return JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: false) ? $"U {Number(value.U)} {unit}, V {Number(value.V)} {unit}" : $"{Number(value.Distance)} {unit}";
    }

    private static (double X, double Y, double Z) Unit((double X, double Y, double Z) a)
    {
        var length = Math.Sqrt(Dot(a, a));
        return (a.X / length, a.Y / length, a.Z / length);
    }

    // The part of b across the unit vector a.
    private static (double X, double Y, double Z) Across((double X, double Y, double Z) a, (double X, double Y, double Z) b)
    {
        var d = Dot(a, b);
        return (b.X - (a.X * d), b.Y - (a.Y * d), b.Z - (a.Z * d));
    }

    private static double Dot((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));
}

// Row S11.3 (TASK-1769, step-couleur-liaisons.md 3.4): a press on the part of a turning slide can slide it or turn it. The first pixels of
// the drag decide, and the drag then stays with the arrow or with the ring. Each other intent passes at once.
internal sealed class SlideOrTurn
{
    public const double DecidePoints = 8;

    private GizmoStartIntent? _waits;

    public IEnumerable<Intent> Of(IEnumerable<Intent> intents, Camera camera, double width, double height, JointGizmo.Shown? shown)
    {
        ArgumentNullException.ThrowIfNull(intents);
        foreach (var intent in intents)
        {
            if (intent is GizmoStartIntent { Handle: GizmoHandle.Body } start && shown is { Joint.Kind: var kind }
                && JointKinds.Of(kind, @fixed: false, pivot: false, slider: false, planar: false, ball: false, turningSlide: true))
            {
                _waits = start;
                continue;
            }

            if (_waits is { } waits)
            {
                if (intent is GizmoMoveIntent move)
                {
                    var (dx, dy) = (move.X - waits.X, move.Y - waits.Y);
                    if (Math.Sqrt((dx * dx) + (dy * dy)) < DecidePoints)
                        continue;
                    _waits = null;
                    yield return Slides(camera, width, height, shown, dx, dy) ? waits : waits with { Handle = GizmoHandle.Turn };
                }
                else if (intent is GizmoEndIntent or GizmoCancelIntent)
                {
                    _waits = null;
                    continue;
                }
            }

            yield return intent;
        }
    }

    // True when the drag goes more along the axis on the screen than across it. An axis that points at the eye gives a turn.
    private static bool Slides(Camera camera, double width, double height, JointGizmo.Shown? shown, double dx, double dy)
    {
        if (shown is not { } gizmo || TranslateGizmo.WorldLength(camera, width, height, gizmo.Origin) is not { } length)
            return false;
        var (o, n) = (gizmo.Origin, gizmo.Connector.Normal);
        if (SketchOverlay.Segment(camera, width, height, o, (o.X + (length * n.X), o.Y + (length * n.Y), o.Z + (length * n.Z))) is not { } line)
            return false;
        var axis = line.B - line.A;
        return axis.Length() > DecidePoints && Math.Abs((dx * axis.X) + (dy * axis.Y)) >= Math.Abs((dx * axis.Y) - (dy * axis.X));
    }
}

// ADR-0240 item 4 (phase R38b1, TASK-0553): the drag of the joint gizmo, as GizmoActions holds the drag of the translate gizmo. It
// holds the gizmo at the start, the handle, the point of the press and the value now. The drawing of the child and of each body
// under it follows the value, and the end sends one SetJointValue. A cancel, a drag that ends at the start value, and a drag whose
// joint an agent or an undo changed send nothing.
internal sealed class JointMoveActions(DocumentSession session)
{
    private JointGizmo.Shown? _shown;
    private (double X, double Y) _from;

    // ADR-0241 item 2: the point of the projection: the origin of the gizmo, or the point of the body under a press on the body.
    private (double X, double Y, double Z) _anchor;

    // The handle under the drag, or null.
    public GizmoHandle? Active { get; private set; }

    // The value of the drag in progress, or null.
    public JointValue? Value { get; private set; }

    // The joint of the drag in progress, or null.
    public Guid? Joint => _shown?.Joint.Id;

    // Applies one intent of a drag, and returns true when the intent belongs to the joint gizmo. A press on a handle of the gizmo of a
    // joint that is not the ring of a turn starts a drag; a locked handle takes no press, so its start does nothing. preview gets the
    // joint and the move of the drawing, or null at the end; send sends the command and gives its rejection or null. ADR-0241 item 2
    // (phase R38b2, TASK-0554): a press on the body takes the free square or the free arrow, with the point that pointOn gives under
    // the press, so that point follows the pointer.
    public bool Apply(
        Intent intent, Camera camera, double width, double height, JointGizmo.Shown? shown,
        Action<JointRecord, Vector3?> preview, Func<JointRecord, JointValue, string?> send, out string? rejection,
        Func<double, double, (double X, double Y, double Z)?>? pointOn = null)
    {
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(send);
        rejection = null;
        switch (intent)
        {
            case GizmoStartIntent start when shown is { } gizmo && start.Handle != GizmoHandle.Turn:
                Reset(preview);
                var handle = start.Handle == GizmoHandle.Body ? JointGizmo.BodyHandle(gizmo) : start.Handle;
                var anchor = start.Handle == GizmoHandle.Body ? pointOn?.Invoke(start.X, start.Y) ?? gizmo.Origin : gizmo.Origin;
                if (handle is { } taken && gizmo.Free.Contains(taken))
                    (_shown, _from, _anchor, Active, Value) = (gizmo, (start.X, start.Y), anchor, taken, gizmo.Joint.Value);
                return true;

            case GizmoMoveIntent motion when _shown is not null:
                Follow(camera, width, height, motion.X, motion.Y, preview);
                return true;

            case GizmoEndIntent end when _shown is { } started:
                Follow(camera, width, height, end.X, end.Y, preview);
                var value = Value;
                var joint = started.Joint;
                Reset(preview);
                if (value is { } chosen && shown is { } now && now.Joint == joint && chosen != joint.Value)
                    rejection = send(joint, chosen);
                return true;

            case GizmoCancelIntent when _shown is not null:
                Reset(preview);
                return true;

            default:
                return false;
        }
    }

    // A ray parallel to the axis or to the plane keeps the last value, as the gizmo keeps its last offset (ADR-0038 item 8).
    private void Follow(Camera camera, double width, double height, double x, double y, Action<JointRecord, Vector3?> preview)
    {
        if (_shown is not { } shown || Active is not { } handle || Value is null)
            return;
        if (TranslateGizmo.Offset(camera, width, height, _anchor, handle, _from, (x, y), shown.Frame) is { } offset
            && double.IsFinite(offset.X) && double.IsFinite(offset.Y) && double.IsFinite(offset.Z))
            Value = JointGizmo.Moved(shown, offset);
        preview(shown.Joint, JointGizmo.Shift(shown, Value));
    }

    private void Reset(Action<JointRecord, Vector3?> preview)
    {
        if (_shown is { } shown)
            preview(shown.Joint, null);
        (_shown, Active, Value) = (null, null, null);
    }

    // Item 4: one SetJointValue with the parts of a move: the distance of a slider, or U and V of a planar joint. The Document has one
    // unit, the millimetre (ADR-0015 item 7), so the number that the window shows is the number that the command records.
    public string? Send(JointRecord joint, JointValue value)
    {
        ArgumentNullException.ThrowIfNull(joint);
        ArgumentNullException.ThrowIfNull(value);
        var command = JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: false)
            ? new Design.Core.Commands.SetJointValueCommand { JointId = joint.Id, U = value.U, V = value.V }
            : new Design.Core.Commands.SetJointValueCommand { JointId = joint.Id, Distance = value.Distance };
        var result = session.Apply(command).GetAwaiter().GetResult();
        if (result.Status == CommandStatus.Applied)
            return null;
        Console.WriteLine($"[WARN] The command {result.CommandName} was not applied: {result.Error?.Code} {result.Error?.Message}");
        return ReasonTexts.Line(result.Error);
    }
}
