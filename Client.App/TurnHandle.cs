using System.Numerics;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Client.Core.Gizmo;
using Client.Core.Models;
using Client.Core.Picking;

namespace Client.App;

// ADR-0199 (phase R23, TASK-0497): the turn handle of a pivot in the window. Each function is pure: the joints, a camera, the size
// of the window in points and the placement of the parent in. The window is presentation (ADR-0007): it computes the angle of a
// drag and of the pad with an angle and a sine, and the command SetJointValue records the cosine and the sine only (CLAUDE.md,
// determinism rule 2).
internal static class TurnHandle
{
    // Item 3: the radius of the circle of the handle on the screen, at the depth of the pivot, in points.
    public const double RadiusPoints = 80;

    // Item 3: the radius of the knob, and a press within KnobHitPoints of the knob or within LineHitPoints of the circle takes the
    // handle.
    public const float KnobPoints = 8f;
    public const double KnobHitPoints = 14;
    public const double LineHitPoints = 8;

    // Item 3: the circle is drawn as straight parts of 5 degrees.
    public const int CircleParts = 72;

    // Item 4: a limit is within this many degrees of a value that a drag gives, so the drag gives the numbers of the limit itself.
    public const double LimitDegrees = 1e-9;

    // Item 3: the frame of the turn in the Document: the pivot, the axes U and V of the plane of the turn, and the normal, which is
    // the axis of the turn. A value (c, s) puts the knob in the direction c U + s V from the pivot.
    public sealed record Axis(
        (double X, double Y, double Z) Pivot,
        (double X, double Y, double Z) U,
        (double X, double Y, double Z) V,
        (double X, double Y, double Z) Normal)
    {
        // Row S11.3: the radius of the ring on the screen, and the connector of a ball, whose ring is at the end of its axis.
        public double Points { get; init; } = RadiusPoints;
        public Axis? Ball { get; init; }
    }

    // Item 3: the parent connector of the joint with the placement of the parent body, as JointTree.Child places the child.
    public static Axis Of(JointRecord joint, BodyPlacement parent)
    {
        ArgumentNullException.ThrowIfNull(joint);
        var frame = joint.Parent.Frame;
        (double X, double Y, double Z) Direction(Design.Contracts.Sketch.DatumAxis a) => Placements.Direction(parent, a.X, a.Y, a.Z);
        return new Axis(Placements.Apply(parent, frame.Origin.X, frame.Origin.Y, frame.Origin.Z), Direction(frame.U), Direction(frame.V), Direction(frame.Normal));
    }

    // Item 1: the joint that holds the body: its tight parent joint, when the parent of that joint is live, as JointTree.HolderOf
    // gives it. The engine refuses a PlaceBody of such a child, and a Translate or a Rotate consumes the child and leaves the joint,
    // so the window gives no move to a body that a joint holds.
    public static JointRecord? HolderOf(IReadOnlyList<JointRecord> joints, IReadOnlyList<LiveBody> live, Guid body)
    {
        ArgumentNullException.ThrowIfNull(joints);
        ArgumentNullException.ThrowIfNull(live);
        return joints.FirstOrDefault(joint => joint.ChildBodyId == body && joint.State != JointRecord.Waiting) is { State: JointRecord.Tight } held && live.Any(other => other.Id == held.ParentBodyId)
            ? held
            : null;
    }

    // Item 5: the bodies that turn with the child of the joint: the child, and each body under it through a tight joint, in the
    // order of the log of the joints, as JointTree.Subtree gives them. A loose joint places nothing, so its child stays.
    public static IReadOnlyList<Guid> Subtree(IReadOnlyList<JointRecord> joints, Guid child)
    {
        ArgumentNullException.ThrowIfNull(joints);
        var bodies = new List<Guid> { child };
        for (var i = 0; i < bodies.Count; i++)
        {
            foreach (var joint in joints.Where(joint => joint.ParentBodyId == bodies[i] && joint.State == JointRecord.Tight))
            {
                if (!bodies.Contains(joint.ChildBodyId))
                    bodies.Add(joint.ChildBodyId);
            }
        }

        return bodies;
    }

    // Item 4: the angle of a value in degrees, in (-180, 180]. Presentation only.
    public static double Degrees(JointValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Math.Atan2(value.Sin, value.Cos) * 180 / Math.PI;
    }

    // Item 4: the text of the value: the angle in degrees with at most two decimals, and the sign of degrees.
    public static string Text(JointValue value)
        => $"{Math.Round(Degrees(value), 2, MidpointRounding.AwayFromZero).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}°";

    // Item 4: the value of an angle in degrees. A whole number of quarter turns gives the exact numbers 1, 0 and -1, so 90 gives
    // (0, 1) and not (6.1e-17, 1); each other angle gives the cosine and the sine of the angle. Null for an angle that is not finite.
    public static JointValue? FromDegrees(double degrees)
    {
        if (!double.IsFinite(degrees))
            return null;
        var reduced = degrees % 360;
        if (reduced % 90 == 0)
        {
            return (((int)(reduced / 90) + 4) % 4) switch
            {
                0 => new JointValue(1, 0, 0),
                1 => new JointValue(0, 1, 0),
                2 => new JointValue(-1, 0, 0),
                _ => new JointValue(0, -1, 0),
            };
        }

        var radians = reduced * Math.PI / 180;
        return new JointValue(Math.Cos(radians), Math.Sin(radians), 0);
    }

    // An angle in degrees in [0, 360).
    private static double Positive(double degrees)
    {
        var reduced = degrees % 360;
        return reduced < 0 ? reduced + 360 : reduced;
    }

    // Item 4: the part of the turn from the lower limit to the angle, counterclockwise, in degrees in [0, 360).
    private static double FromLower(double degrees, JointLimits limits) => Positive(degrees - Degrees(limits.Lower));

    // Item 4: the value of a drag at an angle in degrees, in the limits. An angle outside the limits gives the nearer limit, with
    // the numbers of the limit itself, so the exact check of the engine (JointTree.InLimits) takes it; an angle within LimitDegrees
    // of a limit gives that limit too.
    public static JointValue Limited(double degrees, JointLimits? limits)
    {
        if (limits is null)
            return FromDegrees(degrees) ?? new JointValue(1, 0, 0);
        var span = FromLower(Degrees(limits.Upper), limits);
        var at = FromLower(degrees, limits);
        if (at <= LimitDegrees || 360 - at <= LimitDegrees)
            return limits.Lower;
        if (Math.Abs(at - span) <= LimitDegrees)
            return limits.Upper;
        if (at < span)
            return FromDegrees(degrees) ?? limits.Lower;
        return at - span <= 360 - at ? limits.Upper : limits.Lower;
    }

    // Item 4: the direction of a point of the window on the plane of the turn, as its parts along U and V, or null when the ray is
    // parallel to the plane, meets it behind the eye, or meets it at the pivot.
    public static (double A, double B)? Direction(Camera camera, double width, double height, Axis axis, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(axis);
        if (Picker.OnPlane(Picker.RayThrough(camera, x, y, width, height), axis.Pivot, axis.U, axis.V) is not { } point)
            return null;
        var length = (point.X * point.X) + (point.Y * point.Y);
        return length > 0 && double.IsFinite(length) ? (point.X, point.Y) : null;
    }

    // Item 4: the value of a drag: the start value turned by the turn from the direction of the press to the direction now, to a
    // whole degree, in the limits. The product of the two directions as complex numbers gives the turn, with no angle.
    public static JointValue Dragged(JointValue start, (double A, double B) from, (double A, double B) to, JointLimits? limits)
    {
        ArgumentNullException.ThrowIfNull(start);
        var (dc, ds) = ((to.A * from.A) + (to.B * from.B), (to.B * from.A) - (to.A * from.B));

        // Finding V243 of the codebase review of 2026-11-29 (TASK-0502): a turn of the drag that rounds to no whole degree keeps
        // the start value, so a drag back to its start sends nothing also for a value that is not a whole degree (item 4).
        if (Math.Round(Math.Atan2(ds, dc) * 180 / Math.PI, MidpointRounding.AwayFromZero) == 0)
            return start;
        var (c, s) = ((start.Cos * dc) - (start.Sin * ds), (start.Cos * ds) + (start.Sin * dc));
        return Limited(Math.Round(Math.Atan2(s, c) * 180 / Math.PI, MidpointRounding.AwayFromZero), limits);
    }

    // Row B2.8 (TASK-0673, ADR-0309 item 5): the value of a drag that comes to the first contact of the travel is that contact. A drag that
    // starts at the contact or after it keeps its value: the travel names the first contact only.
    public static JointValue Stopped(JointValue start, JointValue value, JointValue? contact, JointLimits? limits)
    {
        if (contact is null || limits is null)
            return value;
        var stop = FromLower(Degrees(contact), limits);
        return FromLower(Degrees(start), limits) < stop - LimitDegrees && FromLower(Degrees(value), limits) >= stop ? contact : value;
    }

    // Item 5: the turn of the drawing from the value of the joint to the value of the drag, about the normal: a unit quaternion
    // (w, x, y, z) of doubles. The half angle comes from the formula of JointTree.Turn, with no angle.
    public static (double W, double X, double Y, double Z) Turn(Axis axis, JointValue from, JointValue to)
    {
        ArgumentNullException.ThrowIfNull(axis);
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        var (c, s) = ((to.Cos * from.Cos) + (to.Sin * from.Sin), (to.Sin * from.Cos) - (to.Cos * from.Sin));
        var r = Math.Sqrt((c * c) + (s * s));
        var (w, k) = c >= 0 ? (r + c, s) : (s, r - c);
        var n = axis.Normal;
        var length = Math.Sqrt((w * w) + (k * k * ((n.X * n.X) + (n.Y * n.Y) + (n.Z * n.Z))));
        return length > 0 ? (w / length, k * n.X / length, k * n.Y / length, k * n.Z / length) : (1, 0, 0, 0);
    }

    // Row S11.3: the picture of the ring for each kind. A ball shows its own turn, at the end of its axis at this value, and the circle of
    // its largest lean.
    public static Picture? Layout(Camera camera, double width, double height, JointRecord joint, Axis axis, JointValue value, TravelInfo? travel)
    {
        ArgumentNullException.ThrowIfNull(joint);
        ArgumentNullException.ThrowIfNull(axis);
        ArgumentNullException.ThrowIfNull(value);
        var limits = BallTurn.OwnLimits(joint.Limits);
        if (axis.Ball is not { } ball)
            return Layout(camera, width, height, axis, value, limits, travel);
        return BallTurn.Ring(camera, width, height, ball, value) is { } ring && Layout(camera, width, height, ring, BallTurn.Own(value), limits, null) is { } picture
            ? picture with { Centre = Pixel(camera, width, height, ball.Pivot), Cone = BallTurn.Cone(camera, width, height, ball, joint.Limits), AtLimit = BallTurn.AtLimit(value, joint.Limits) is not null }
            : null;
    }

    // Row S11.3: the values of a ball or of a turning slide in one line, and the limit that the value touches.
    public const string NoteBreak = "  ·  ";

    public static string ValueNote(JointRecord joint, JointValue value, string unit)
    {
        ArgumentNullException.ThrowIfNull(joint);
        ArgumentNullException.ThrowIfNull(value);
        static string Shown(double number) => WindowTexts.Number((Math.Round(number, 2, MidpointRounding.AwayFromZero) + 0.0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
        var (limits, turns) = (joint.Limits, BallTurn.OwnLimits(joint.Limits));
        var parts = new List<string>();
        string? touched = null;
        if (BallTurn.Is(joint.Kind))
        {
            var (lean, toward, own) = BallTurn.Of(value);
            parts.AddRange([WindowTexts.Say("joint.leans", Shown(lean)), WindowTexts.Say("joint.towards", Shown(toward)), WindowTexts.Say("joint.own", Shown(own))]);
            touched = BallTurn.AtLimit(value, limits) is { } most ? $"{Shown(most)}°" : Touched(own);
        }
        else
        {
            parts.AddRange([WindowTexts.Say("joint.turns", Shown(Degrees(value))), WindowTexts.Say("joint.slides", Shown(value.Distance), unit)]);
            touched = Touched(Degrees(value));
            if (touched is null && limits is { Free: not JointLimits.FreeTravel } && (value.Distance == limits.Lower.Distance || value.Distance == limits.Upper.Distance))
                touched = $"{Shown(value.Distance)} {unit}";
        }

        if (touched is not null)
            parts.Add(WindowTexts.Say("joint.at-limit", touched));
        return string.Join(NoteBreak, parts);

        string? Touched(double degrees) => turns is not null && new[] { turns.Lower, turns.Upper }.Any(end => Math.Abs(Math.IEEERemainder(Degrees(end) - degrees, 360)) < 1e-6) ? $"{Shown(degrees)}°" : null;
    }

    // Row S11.3: the value of a drag of the ring for each kind. A turning slide keeps its distance, and a ball keeps its lean.
    public static JointValue Dragged(JointRecord joint, (double A, double B) from, (double A, double B) to)
    {
        ArgumentNullException.ThrowIfNull(joint);
        var limits = BallTurn.OwnLimits(joint.Limits);
        if (!BallTurn.Is(joint.Kind))
            return Dragged(joint.Value, from, to, limits) with { Distance = joint.Value.Distance, U = joint.Value.U, V = joint.Value.V };
        var own = BallTurn.Own(joint.Value);
        var turned = Dragged(own, from, to, limits);
        return turned == own ? joint.Value : BallTurn.WithOwn(joint.Value, turned);
    }

    // Item 5: a point turned by a unit quaternion of doubles.
    public static (double X, double Y, double Z) Rotate((double W, double X, double Y, double Z) q, (double X, double Y, double Z) p)
    {
        // t = 2 (q.v × p); p' = p + w t + q.v × t.
        var (tx, ty, tz) = (2 * ((q.Y * p.Z) - (q.Z * p.Y)), 2 * ((q.Z * p.X) - (q.X * p.Z)), 2 * ((q.X * p.Y) - (q.Y * p.X)));
        return (p.X + (q.W * tx) + ((q.Y * tz) - (q.Z * ty)), p.Y + (q.W * ty) + ((q.Z * tx) - (q.X * tz)), p.Z + (q.W * tz) + ((q.X * ty) - (q.Y * tx)));
    }

    // Item 5: the transform of the entity of a body whose drawing turns by the quaternion about the pivot. The renderer draws a
    // point p of the narrowed mesh at origin + position + R p (SceneWalker), so a turn about the pivot P needs the position
    // P + R (origin - P) - origin.
    public static Transform Preview((double X, double Y, double Z) origin, (double X, double Y, double Z) pivot, (double W, double X, double Y, double Z) q)
    {
        var (x, y, z) = Rotate(q, (origin.X - pivot.X, origin.Y - pivot.Y, origin.Z - pivot.Z));
        var position = new Vector3((float)(pivot.X + x - origin.X), (float)(pivot.Y + y - origin.Y), (float)(pivot.Z + z - origin.Z));
        return new Transform(position, new Quaternion((float)q.X, (float)q.Y, (float)q.Z, (float)q.W), Vector3.One);
    }

    // Item 6: what the window knows of the travel of the joint.
    public enum Travel
    {
        // The joint has no limits, so the engine has no travel: CheckTravel refuses it.
        None,

        // The read of CheckTravel has not ended.
        Reading,

        // No contact from limit to limit.
        Free,

        // A first contact.
        Contact,

        // A joint that waits is not in the check (ADR-0807 item 6).
        NotVerified,

        // The engine refused the travel, for example with E-CHECK-WORK-LIMIT.
        Refused,
    }

    // Items 3 and 6: the handle on the screen, in points of the window: the pivot, the circle of the whole turn, the arc of the
    // limits, the part of that arc that is free and the part after the first contact, the knob at the value, the mark of the
    // contact, and true when the value is after the contact.
    public sealed record Picture(
        Vector2 Pivot,
        IReadOnlyList<Vector2> Circle,
        IReadOnlyList<Vector2> Range,
        IReadOnlyList<Vector2> Free,
        IReadOnlyList<Vector2> Blocked,
        Vector2 Knob,
        Vector2? Contact,
        bool KnobBlocked)
    {
        // Row S11.3: the centre of a ball, the circle of its largest lean, and true when the lean is at that limit.
        public Vector2? Centre { get; init; }
        public IReadOnlyList<Vector2> Cone { get; init; } = [];
        public bool AtLimit { get; init; }
    }

    // Items 3 and 6: the picture of the handle, or null when the pivot is not in front of the camera. The arc of the limits goes
    // counterclockwise from the lower limit to the upper limit, as JointTree.InLimits reads them. The free part is that arc up to the
    // first contact, or the whole arc for a free travel; with no answer of the travel there is no free part and no part after a
    // contact.
    public static Picture? Layout(Camera camera, double width, double height, Axis axis, JointValue value, JointLimits? limits, TravelInfo? travel)
    {
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(axis);
        ArgumentNullException.ThrowIfNull(value);
        if (!(width > 0 && height > 0) || TranslateGizmo.WorldLength(camera, width, height, axis.Pivot) is not { } axisLength
            || Pixel(camera, width, height, axis.Pivot) is not { } pivot)
            return null;
        var radius = axisLength * axis.Points / TranslateGizmo.AxisPoints;
        Vector2? At(double degrees)
        {
            var t = degrees * Math.PI / 180;
            var (c, s) = (Math.Cos(t) * radius, Math.Sin(t) * radius);
            return Pixel(camera, width, height, (axis.Pivot.X + (c * axis.U.X) + (s * axis.V.X), axis.Pivot.Y + (c * axis.U.Y) + (s * axis.V.Y), axis.Pivot.Z + (c * axis.U.Z) + (s * axis.V.Z)));
        }

        List<Vector2> Arc(double from, double span)
        {
            var parts = Math.Max(1, (int)Math.Ceiling(span / (360.0 / CircleParts)));
            var points = new List<Vector2>(parts + 1);
            for (var i = 0; i <= parts; i++)
            {
                if (At(from + (span * i / parts)) is { } point)
                    points.Add(point);
            }

            return points;
        }

        if (At(Degrees(value)) is not { } knob)
            return null;
        var circle = Arc(0, 360);
        if (limits is null)
            return new Picture(pivot, circle, [], [], [], knob, null, false);

        var lower = Degrees(limits.Lower);
        var span = FromLower(Degrees(limits.Upper), limits);
        var range = Arc(lower, span);
        if (travel is { Free: false, Contact: { } contact })
        {
            // Finding V244 of the codebase review of 2026-11-29 (TASK-0502): a contact within LimitDegrees below the lower limit is
            // the lower limit, as Limited takes it, so the rounding of a contact there gives no free arc.
            var fromLower = FromLower(Degrees(contact), limits);
            var reach = 360 - fromLower <= LimitDegrees ? 0 : Math.Min(fromLower, span);
            var blocked = FromLower(Degrees(value), limits) is var at && at > reach + LimitDegrees && at <= span + LimitDegrees;

            // ADR-0619 item 7: with a limit that was reached, only the part up to that value is free for sure.
            var free = travel.VerifiedTo is { } end ? Math.Min(FromLower(Degrees(end), limits), reach) : reach;
            return new Picture(pivot, circle, range, Arc(lower, free), Arc(lower + reach, span - reach), knob, At(lower + reach), blocked);
        }

        return new Picture(pivot, circle, range, travel is { Free: true } ? range : [], [], knob, null, false);
    }

    // Item 3: true when a point of the window is within KnobHitPoints of the knob or within LineHitPoints of the circle.
    public static bool Hit(Picture picture, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(picture);
        var point = new Vector2((float)x, (float)y);
        if (Vector2.Distance(point, picture.Knob) <= KnobHitPoints)
            return true;
        // Row S11.3: the circle of a ball crosses its part, and a press there holds the part. Only the knob turns it on itself.
        if (picture.Centre is not null)
            return false;
        for (var i = 0; i + 1 < picture.Circle.Count; i++)
        {
            if (Distance(point, picture.Circle[i], picture.Circle[i + 1]) <= LineHitPoints)
                return true;
        }

        return false;
    }

    private static double Distance(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var t = ab.LengthSquared() > 0 ? Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0f, 1f) : 0f;
        return Vector2.Distance(p, a + (ab * t));
    }

    private static Vector2? Pixel(Camera camera, double width, double height, (double X, double Y, double Z) point)
        => SketchOverlay.Segment(camera, width, height, point, point)?.A;

    // Item 6: the state of the travel from the last answer of CheckTravel and the state of the read: a refusal with its code, a free
    // travel, a first contact, or a read that has not ended.
    public static (TravelInfo? Info, Travel State, string? Refusal) StateOf(QueryResult<TravelInfo>? answer, bool pending) => answer switch
    {
        { Error: { } error } => (null, Travel.Refused, error.Code),
        { Result: { Free: true } free } => (free, Travel.Free, null),
        // ADR-0807 item 6: the check left a waiting joint or a transmission out, so no contact is no proof.
        { Result: { Free: null } open } => (open, Travel.NotVerified, null),
        { Result: { } contact } => (contact, Travel.Contact, null),
        _ => (null, pending ? Travel.Reading : Travel.None, null),
    };

    // Item 6: the note of the travel under the handle, or null.
    public static string? Note(Travel state, TravelInfo? travel, string? refusal, IReadOnlyList<LiveBody> live)
    {
        ArgumentNullException.ThrowIfNull(live);
        string Name(Guid? id) => live.FirstOrDefault(body => body.Id == id) is { } body ? body.Name ?? body.Kind : WindowTexts.Say("body.unnamed");
        return state switch
        {
            Travel.Reading => WindowTexts.Say("travel.reading"),
            Travel.Free => WindowTexts.Say("travel.free"),
            // ADR-0859 item 1: two parts pass over each other, as a catch that the check does not know can do.
            Travel.NotVerified when travel is { Shallow: [var touch, ..], WaitingJoints: null, Transmissions: null } => WindowTexts.Say("travel.shallow", Name(touch.MovingBodyId), Name(touch.FixedBodyId)),
            // ADR-0619 item 7: a limit of the calculation stopped the travel, and no part was left out.
            Travel.NotVerified when travel is { VerifiedTo: { } end, WaitingJoints: null, Transmissions: null } => WindowTexts.Say("travel.verified-to", WindowTexts.Number(Text(travel.Lower)), WindowTexts.Number(Text(end))),
            Travel.NotVerified => WindowTexts.Say("travel.not-verified"),
            Travel.Contact when travel is { Contact: { } contact } => WindowTexts.Say("travel.contact", Name(travel.MovingBodyId), Name(travel.FixedBodyId), WindowTexts.Number(Text(contact))),
            Travel.Refused => WindowTexts.Say("travel.refused", refusal),
            _ => null,
        };
    }
}

// ADR-0199 item 4 (phase R23, TASK-0497): the drag of the turn handle, as GizmoActions holds the drag of the translate gizmo. It
// holds the state of the client between the start and the end of a drag: the joint, the frame of the turn, the direction of the
// press and the value now. The drawing of the bodies that turn follows the value, and the end sends one SetJointValue. A cancel and
// a value equal to the value of the joint send nothing.
internal sealed class TurnActions(DocumentSession session)
{
    private JointRecord? _joint;
    private TurnHandle.Axis? _axis;
    private (double A, double B) _from;

    // Row S11.3: the point of the part of a ball under the press, or null for a drag of a ring.
    private BallTurn.Grab? _grab;

    // The value of the drag in progress, or null.
    public JointValue? Value { get; private set; }

    // The first contact at which a drag stops, or null for a drag that no contact stops (ADR-0309 item 5). The host sets it.
    public JointValue? Contact { get; set; }

    // The joint of the drag in progress, or null.
    public Guid? Joint => _joint?.Id;

    // The frame of the turn of the drag in progress, or null.
    public TurnHandle.Axis? Axis => _axis;

    // Applies one intent of a drag, and returns true when the intent belongs to the turn handle. The start needs the joint and the
    // frame that the handle shows; the motions, the end and the cancel need a drag in progress, else they go to the gizmo.
    // preview gets the joint, the frame and the value of the drag, or null at the end; send sends the command and gives its
    // rejection or null.
    public bool Apply(
        Client.Core.Input.Intent intent, Camera camera, double width, double height, (JointRecord Joint, TurnHandle.Axis Axis)? shown,
        Action<JointRecord, TurnHandle.Axis, JointValue?> preview, Func<Guid, JointValue, string?> send, out string? rejection,
        Func<double, double, (double X, double Y, double Z)?>? pointOn = null)
    {
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(send);
        rejection = null;
        switch (intent)
        {
            // Row S11.3: a press on the part of a ball holds that point.
            case Client.Core.Input.GizmoStartIntent { Handle: Client.Core.Input.GizmoHandle.Body } press when shown is { Axis.Ball: { } ball } held:
                Reset(preview);
                if (pointOn?.Invoke(press.X, press.Y) is { } point && BallTurn.GrabOf(camera, width, height, ball.Pivot, point, press.X, press.Y) is { } grab)
                    (_joint, _axis, _grab, Value) = (held.Joint, held.Axis, grab, held.Joint.Value);
                return true;

            // ADR-0240 item 3 (phase R38b1, TASK-0553): a press on the ring only; the joint gizmo takes its other handles. ADR-0241 item 2
            // (phase R38b2, TASK-0554): and a press on the body of a pivot, which turns it as the ring does.
            case Client.Core.Input.GizmoStartIntent start when shown is { } handle
                && (start.Handle == Client.Core.Input.GizmoHandle.Turn
                    || (start.Handle == Client.Core.Input.GizmoHandle.Body && JointKinds.Of(handle.Joint.Kind, @fixed: false, pivot: true, slider: false, planar: false, ball: false, turningSlide: false))):
                Reset(preview);
                if (TurnHandle.Direction(camera, width, height, handle.Axis, start.X, start.Y) is { } from)
                    (_joint, _axis, _from, Value) = (handle.Joint, handle.Axis, from, handle.Joint.Value);
                return true;

            case Client.Core.Input.GizmoMoveIntent motion when _joint is not null:
                Follow(camera, width, height, motion.X, motion.Y, preview);
                return true;

            case Client.Core.Input.GizmoEndIntent end when _joint is { } joint:
                Follow(camera, width, height, end.X, end.Y, preview);
                var value = Value;
                Reset(preview);
                // An agent or an undo can change the joint during the drag; the end then sends nothing, as a cancel. Finding V241 of
                // the codebase review of 2026-11-29 (TASK-0502): the record now is compared with the record at the start of the drag,
                // not only the value of the drag with the value now, so the drag does not write over the value of an agent.
                if (value is { } chosen && shown is { } now && now.Joint == joint && chosen != joint.Value)
                    rejection = send(joint.Id, chosen);
                return true;

            case Client.Core.Input.GizmoCancelIntent when _joint is not null:
                Reset(preview);
                return true;

            default:
                return false;
        }
    }

    // A ray parallel to the plane keeps the last value, as the gizmo keeps its last offset (ADR-0038 item 8).
    private void Follow(Camera camera, double width, double height, double x, double y, Action<JointRecord, TurnHandle.Axis, JointValue?> preview)
    {
        if (_joint is not { } joint || _axis is not { } axis || Value is null)
            return;
        if (_grab is { } grab && axis.Ball is { } ball)
            Value = BallTurn.Under(camera, width, height, ball.Pivot, grab, x, y) is { } under
                ? BallTurn.Dragged(ball, joint.Value, grab.Direction, under, joint.Limits) ?? Value
                : Value;
        else if (TurnHandle.Direction(camera, width, height, axis, x, y) is { } to)
            Value = TurnHandle.Stopped(joint.Value, TurnHandle.Dragged(joint, _from, to), Contact, joint.Limits);
        preview(joint, axis, Value);
    }

    private void Reset(Action<JointRecord, TurnHandle.Axis, JointValue?> preview)
    {
        if (_joint is { } joint && _axis is { } axis)
            preview(joint, axis, null);
        (_joint, _axis, _grab, Value) = (null, null, null, null);
    }

    // Row S11.3: the limits of the pads of a ball and of a turning slide. A pair with no number has no limit, and the limits of the other
    // motion stay, because SetJointLimits replaces them all. The sentence of a refusal, or null.
    public string? SendLimits(Ui.JointShown shown, double? lean, double? from, double? to, bool travel)
    {
        ArgumentNullException.ThrowIfNull(shown);
        if (from is null != to is null)
            return WindowTexts.Say("joint.limit-both");
        if (from > to || (!travel && to - from >= 360))
            return WindowTexts.Say("joint.limit-order");
        if (lean is < 0 or > 180)
            return WindowTexts.Say("joint.limit-lean");
        var (now, turns) = (shown.Limits, BallTurn.OwnLimits(shown.Limits));
        var (lower, upper) = travel
            ? (turns?.Lower, turns?.Upper)
            : (from is { } a ? TurnHandle.FromDegrees(a) : null, to is { } b ? TurnHandle.FromDegrees(b) : null);
        var slides = now is { Free: not JointLimits.FreeTravel, TiltCos: null } && !BallTurn.Is(shown.Kind) ? now : null;
        return Rejection(session.Apply(new SetJointLimitsCommand
        {
            JointId = shown.JointId,
            LowerCos = lower?.Cos, LowerSin = lower?.Sin, UpperCos = upper?.Cos, UpperSin = upper?.Sin,
            LowerDistance = travel ? from : slides?.Lower.Distance,
            UpperDistance = travel ? to : slides?.Upper.Distance,
            TiltCos = lean is { } most ? TurnHandle.FromDegrees(most)!.Cos : null,
        }).GetAwaiter().GetResult());
    }

    // Row S11.3: one SetJointValue with the distance of a turning slide; its angle stays.
    public string? SendDistance(Guid joint, double distance)
        => Rejection(session.Apply(new SetJointValueCommand { JointId = joint, Distance = distance }).GetAwaiter().GetResult());

    // Items 4 and 5: one SetJointValue with the cosine and the sine of the value; the rejection of the engine, or null. Row S11.3: a ball
    // takes the four numbers of its turn.
    public string? Send(Guid joint, JointValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Rejection(session.Apply(value.Turn is { } q
            ? new SetJointValueCommand { JointId = joint, Qw = q.W, Qx = q.X, Qy = q.Y, Qz = q.Z }
            : new SetJointValueCommand { JointId = joint, Cos = value.Cos, Sin = value.Sin }).GetAwaiter().GetResult());
    }

    private static string? Rejection(CommandResult result)
    {
        if (result.Status == CommandStatus.Applied)
            return null;
        Console.WriteLine($"[WARN] The command {result.CommandName} was not applied: {result.Error?.Code} {result.Error?.Message}");
        return ReasonTexts.Line(result.Error);
    }
}

// ADR-0199 item 6 (phase R23, TASK-0497): the read of CheckTravel of the joint of the handle, off the frame thread, one time for each
// version of the Document and each joint, as ViewLinesCache reads the lines. The frame does not wait, and keeps the last answer of
// the same joint until the new one comes; a new joint shows no answer of another joint.
internal sealed class TravelCache
{
    private string? _asked;
    private Guid? _joint;
    private Guid? _readingJoint;
    private Task<QueryResult<TravelInfo>?>? _reading;
    private QueryResult<TravelInfo>? _last;

    // The number of reads that started, for a test.
    public int Computed { get; private set; }

    // The last answer of the joint, or null, and true while a read has not ended. The answer holds the travel or the refusal.
    public (QueryResult<TravelInfo>? Answer, bool Pending) Read(long version, Guid joint, Func<Task<QueryResult<TravelInfo>?>> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        if (_joint != joint)
            (_joint, _last) = (joint, null);
        if (_reading is { IsCompleted: true } done)
        {
            // A failed read, for example of a session that closes, keeps the last answer; an answer of another joint goes.
            if (done.IsCompletedSuccessfully && done.Result is { } result && _readingJoint == _joint)
                _last = result;
            _ = done.Exception;
            _reading = null;
        }

        var key = $"{version}:{joint}";
        if (_asked != key && _reading is null)
        {
            (_asked, _readingJoint) = (key, joint);
            _reading = read();
            Computed++;
        }

        return (_last, _reading is not null);
    }
}
