using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Contracts.Sketch;
using Design.Kernel;

namespace Design.Core.Commands;

// ADR-0193 items 3 to 7 (phase P11a, TASK-0479): the kinematic tree of the joints of a part. Each function uses + - * / and
// sqrt only, in a fixed order, so each platform gives the same bits (CLAUDE.md, determinism rules 1 to 4). The engine has no
// solver: the place of each child comes from the place of its parent and its joint.
internal static class JointTree
{
    // Item 3: the turn of a half turn about the axis U of a connector, so that the normal of the child connector is opposite to
    // the normal of the parent connector, as two faces that meet (the answer Q2 A).
    internal static readonly BodyPlacement Flip = new(0, 1, 0, 0, 0, 0, 0);

    // ADR-0235 item 4 (phase P18, TASK-0547): the place of each joint in the order of the log. A joint of AddJoint has the place of
    // its command (ADR-0193 item 1). A joint of AddGroup has the place of the command of its group, then its place in the joints
    // of the group, because one command makes each joint of a group. A joint with no place goes last (Last).
    public static Dictionary<Guid, (int Entry, int Index)> LogOrder(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var groups = document.Groups.ToDictionary(group => group.Id);
        var order = new Dictionary<Guid, (int Entry, int Index)>();
        for (var i = 0; i < document.Log.Count; i++)
        {
            var id = document.Log[i].Command.CommandId;
            order.TryAdd(id, (i, 0));
            if (groups.TryGetValue(id, out var group))
            {
                for (var k = 0; k < group.Joints.Count; k++)
                    order.TryAdd(group.Joints[k], (i, k + 1));
            }
        }

        return order;
    }

    public static readonly (int Entry, int Index) Last = (int.MaxValue, 0);

    // Item 6: the joint whose child is the body, or null. A body has at most one parent joint.
    // ADR-0807 item 5 (row S3.2, TASK-1626): a waiting joint is no parent joint.
    public static JointRecord? ParentOf(IEnumerable<JointRecord> joints, Guid body)
        => joints.FirstOrDefault(joint => joint.ChildBodyId == body && joint.State != JointRecord.Waiting);

    // ADR-0807 item 6 (row S3.2, TASK-1626): the waiting joints that a motion can break, in the order of the log. A check of a motion leaves
    // them out, so it does not know where the bodies behind them are. When the bodies move as one piece, a joint between two of them stays right.
    public static IReadOnlyList<Guid> WaitingAt(Document document, IReadOnlySet<Guid> moving, bool asOnePiece)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(moving);
        var live = document.Bodies.Select(body => body.Handle.Id).ToHashSet();
        var order = LogOrder(document);
        return [.. document.Joints
            .Where(joint => joint.State == JointRecord.Waiting && live.Contains(joint.ParentBodyId) && live.Contains(joint.ChildBodyId)
                && (asOnePiece ? moving.Contains(joint.ParentBodyId) != moving.Contains(joint.ChildBodyId) : moving.Contains(joint.ParentBodyId) || moving.Contains(joint.ChildBodyId)))
            .OrderBy(joint => order.GetValueOrDefault(joint.Id, Last))
            .Select(joint => joint.Id)];
    }

    // ADR-0807 item 6 (row S3.2, TASK-1626): the transmissions that a motion leaves out, in the order of the log. The check gives a value to the
    // joints of set only. A transmission links the values of its two joints in both directions, so each joint that a chain of
    // transmissions reaches from set would move too. A transmission between two joints of set asks for nothing more.
    public static IReadOnlyList<Guid> TransmissionsLeftOut(Document document, IReadOnlySet<Guid> set)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(set);
        var links = ((IDocumentView)document).Records<TransmissionRecord>().Where(link => link.DriverJointId != link.DrivenJointId).ToList();
        if (links.Count == 0)
            return [];
        var reached = set.ToHashSet();
        while (links.Count(link => (reached.Contains(link.DriverJointId) && reached.Add(link.DrivenJointId)) || (reached.Contains(link.DrivenJointId) && reached.Add(link.DriverJointId))) > 0)
        {
        }

        var order = LogOrder(document);
        return [.. links
            .Where(link => reached.Contains(link.DriverJointId) && !(set.Contains(link.DriverJointId) && set.Contains(link.DrivenJointId)))
            .OrderBy(link => order.GetValueOrDefault(link.Id, Last))
            .Select(link => link.Id)];
    }

    // ADR-0194 item 2 (phase P11b, TASK-0489): the tight joint whose child is the body, or null. A tight joint gives the placement
    // of its child, so a PlaceBody and a PlaceByConnectors of that child are refused.
    public static JointRecord? TightParentOf(IEnumerable<JointRecord> joints, Guid body)
        => ParentOf(joints, body) is { State: JointRecord.Tight } joint ? joint : null;

    // Finding E254 of the second codebase review of 2026-11-28 (TASK-0488, the answer Q1 A): the tight joint that holds the body: a
    // tight parent joint whose parent is live. A joint whose parent a command consumed places nothing, so it does not hold its
    // child, and a PlaceBody of the child applies; the joint still counts for the one parent and for a loop.
    // ADR-0237 item 2 (phase P11d2, TASK-0550): a body with several parent joints is held by the first tight joint, in the order of
    // the log, whose parent is live.
    public static JointRecord? HolderOf(Document document, Guid body)
    {
        ArgumentNullException.ThrowIfNull(document);
        var parents = document.Joints.Where(joint => joint.ChildBodyId == body && joint.State == JointRecord.Tight && document.Bodies.Any(live => live.Handle.Id == joint.ParentBodyId)).ToList();
        if (parents.Count < 2)
            return parents.FirstOrDefault();
        var order = LogOrder(document);
        return parents.OrderBy(joint => order.GetValueOrDefault(joint.Id, Last)).First();
    }

    // ADR-0237 item 6 (phase P11d2, TASK-0550): the first body of the list that several parent joints place (tight, with a live
    // parent), or null. A consumer that takes one parent joint for each body refuses such a body.
    public static Guid? SeveralParents(Document document, IEnumerable<Guid> bodies)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(bodies);
        var live = document.Bodies.Select(body => body.Handle.Id).ToHashSet();
        return bodies.Cast<Guid?>().FirstOrDefault(body => document.Joints.Count(joint => joint.ChildBodyId == body && joint.State == JointRecord.Tight && live.Contains(joint.ParentBodyId)) > 1);
    }

    // ADR-0237 item 6: the same test for the child of a joint and each body that the joint moves with it.
    public static Guid? SeveralParentsBelow(Document document, Guid child)
        => SeveralParents(document, [child, .. Subtree(document, document.Joints, child, BodyPlacement.Identity).Select(item => item.Body.Handle.Id)]);

    // Item 6: true when the body ancestor is above the body through the parent joints, or is the body. ADR-0237 item 2 (phase
    // P11d2, TASK-0550): the walk takes each parent joint of a body, so a loop through a later parent is found too. The walk
    // stops at a body that it has seen, so a tree with a fault of the engine does not stop the session.
    public static bool IsAncestor(IReadOnlyCollection<JointRecord> joints, Guid ancestor, Guid body)
    {
        ArgumentNullException.ThrowIfNull(joints);
        var seen = new HashSet<Guid> { body };
        var queue = new Queue<Guid>();
        queue.Enqueue(body);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == ancestor)
                return true;
            foreach (var joint in joints.Where(joint => joint.ChildBodyId == current && joint.State != JointRecord.Waiting))
            {
                if (seen.Add(joint.ParentBodyId))
                    queue.Enqueue(joint.ParentBodyId);
            }
        }

        return false;
    }

    // Item 3: the placement of the child of the joint when its parent has the placement parent:
    // parent · frame(parent connector) · joint(value) · flip · frame(child connector)⁻¹.
    public static BodyPlacement Child(BodyPlacement parent, JointRecord joint)
    {
        ArgumentNullException.ThrowIfNull(joint);
        var inner = Placements.Compose(Motion(joint.Kind, joint.Value), Placements.Compose(FlipOf(joint.Alignment), Placements.Inverse(Placement(joint.Child.Frame))));
        return Placements.Compose(parent, Placements.Compose(Placement(joint.Parent.Frame), inner));
    }

    // Item 3: the motion of the joint in the frame of the parent connector. A fixed joint moves nothing, a pivot turns about the
    // normal, and a slider moves along the normal. ADR-0231 item 2 (phase P11c2, TASK-0543): a planar joint moves by U along U, by V
    // along V and by Distance along the normal, and turns about the normal at that point. Each kind has its own branch, so no kind
    // falls into the motion of another.
    public static BodyPlacement Motion(string kind, JointValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return kind switch
        {
            JointRecord.Fixed => BodyPlacement.Identity,
            JointRecord.Pivot => Turn(value.Cos, value.Sin),
            JointRecord.Slider => new BodyPlacement(1, 0, 0, 0, 0, 0, value.Distance),
            JointRecord.Planar => Turn(value.Cos, value.Sin) with { Dx = value.U, Dy = value.V, Dz = value.Distance },
            // ADR-0893: the turn and the move of a turning slide are on one axis, so their order does not matter. A ball has no move.
            JointRecord.TurningSlide => Turn(value.Cos, value.Sin) with { Dz = value.Distance },
            JointRecord.Ball => value.Turn is { } q ? new BodyPlacement(q.W, q.X, q.Y, q.Z, 0, 0, 0) : BodyPlacement.Identity,
            _ => throw JointKinds.Unknown(kind),
        };
    }

    // ADR-0231 item 1: the flip of ADR-0193 item 3 for the alignment "opposite", and no flip for "same".
    public static BodyPlacement FlipOf(string alignment) => alignment == JointRecord.Same ? BodyPlacement.Identity : Flip;

    // ADR-0231 item 3 (the answer Q2 A of 2026-12-10): the value of a planar joint from the places now. The motion that keeps the
    // child where it is, frame(parent connector)⁻¹ · parent⁻¹ · child · frame(child connector) · flip⁻¹, gives the two distances
    // along the face (its offset in U and V) and the turn about the normal that is nearest to its turn: the cosine and the sine are
    // in the ratio (m00 + m11) : (m10 - m01) of its matrix. The tilt and the distance along the normal come from the joint, so the
    // child moves onto the face at the offset. Null when the face of the child looks the other way of the alignment: the normal of
    // the motion is opposite to the normal of the parent connector, by the test "parallel" of K33 (LengthTolerance.Parallel), so
    // the turn about the normal has no nearest value.
    public static JointValue? PlanarValue(BodyPlacement parent, DatumFrame parentFrame, BodyPlacement child, DatumFrame childFrame, string alignment, double offset)
    {
        var motion = Placements.Compose(
            Placements.Inverse(Placements.Compose(parent, Placement(parentFrame))),
            Placements.Compose(child, Placements.Compose(Placement(childFrame), Placements.Inverse(FlipOf(alignment)))));
        if (Exact.LengthTolerance.Parallel(Placements.Direction(motion, 0, 0, 1), (0, 0, 1)) == Exact.LengthTolerance.Direction.Opposite)
            return null;
        var (x, y) = (Placements.Direction(motion, 1, 0, 0), Placements.Direction(motion, 0, 1, 0));
        var (c, s) = (x.X + y.Y, x.Y - y.X);
        if (!((c * c) + (s * s) > 0) || !double.IsFinite((c * c) + (s * s)) || !double.IsFinite(motion.Dx) || !double.IsFinite(motion.Dy))
            return null;
        return new JointValue(c, s, offset) { U = motion.Dx, V = motion.Dy };
    }

    // Item 4 (the answer Q3 A): the quaternion of the turn about z whose cosine and sine are in the ratio c : s. With r the
    // length of (c, s), (r + c, 0, 0, s) and (s, 0, 0, r - c) are the quaternion of the half angle times a number, and
    // Rotation.FromQuaternion divides by the sum of the squares. The second form serves for c < 0, so no sum cancels.
    public static BodyPlacement Turn(double c, double s)
    {
        var r = Math.Sqrt((c * c) + (s * s));
        return c >= 0 ? new BodyPlacement(r + c, 0, 0, s, 0, 0, 0) : new BodyPlacement(s, 0, 0, r - c, 0, 0, 0);
    }

    // Item 3: the placement that takes the axes x, y and z to U, V and the normal of the frame, and the origin to its origin.
    // The quaternion comes from the matrix of the three columns, by the method of Shepperd with no root: each form is the
    // quaternion times four times one of its parts, and the largest part decides the form.
    public static BodyPlacement Placement(DatumFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var (m00, m10, m20) = (frame.U.X, frame.U.Y, frame.U.Z);
        var (m01, m11, m21) = (frame.V.X, frame.V.Y, frame.V.Z);
        var (m02, m12, m22) = (frame.Normal.X, frame.Normal.Y, frame.Normal.Z);
        var trace = m00 + m11 + m22;
        var (w, x, y, z) = trace > 0
            ? (1 + trace, m21 - m12, m02 - m20, m10 - m01)
            : m00 > m11 && m00 > m22
                ? (m21 - m12, 1 + m00 - m11 - m22, m01 + m10, m02 + m20)
                : m11 > m22
                    ? (m02 - m20, m01 + m10, 1 + m11 - m00 - m22, m12 + m21)
                    : (m10 - m01, m02 + m20, m12 + m21, 1 + m22 - m00 - m11);
        return new BodyPlacement(w, x, y, z, frame.Origin.X, frame.Origin.Y, frame.Origin.Z);
    }

    // Item 2: the frame of a face connector from its origin and its unit normal n. U is the axis of the Document with the
    // smallest part of n (x first, then y, then z), less its part along n, divided by its length; V = n × U.
    public static DatumFrame FaceFrame(DatumPoint origin, DatumAxis n)
    {
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentNullException.ThrowIfNull(n);
        var (ax, ay, az) = (Math.Abs(n.X), Math.Abs(n.Y), Math.Abs(n.Z));
        var (ex, ey, ez) = ax <= ay && ax <= az ? (1.0, 0.0, 0.0) : ay <= az ? (0.0, 1.0, 0.0) : (0.0, 0.0, 1.0);
        var along = (ex * n.X) + (ey * n.Y) + (ez * n.Z);
        var (ux, uy, uz) = (ex - (along * n.X), ey - (along * n.Y), ez - (along * n.Z));
        var length = Math.Sqrt((ux * ux) + (uy * uy) + (uz * uz));
        var u = new DatumAxis(ux / length, uy / length, uz / length);
        var v = new DatumAxis((n.Y * u.Z) - (n.Z * u.Y), (n.Z * u.X) - (n.X * u.Z), (n.X * u.Y) - (n.Y * u.X));
        return new DatumFrame(origin, u, v, n);
    }

    // ADR-0209 item 3 (phase K26, TASK-0515): two directions whose sine is at most 1e-6 count as one line, so a rounding remainder
    // of decimal numbers gives no frame. The square of the sine is compared, with no root.
    private const double Straight = 1e-12;

    // ADR-0209 item 3, the mode "frame": the origin o, the normal along n, and U along the point q less o, less its part along
    // the normal; each direction is divided by its length, and V = normal × U. Null when the normal is zero, when q - o is on
    // the line of the normal or nearly on it, or when a number is not finite.
    public static DatumFrame? MeshFrame((double X, double Y, double Z) o, (double X, double Y, double Z) n, (double X, double Y, double Z) q)
        => Unit(n) is { } normal && Unit((q.X - o.X, q.Y - o.Y, q.Z - o.Z)) is { } d ? Frame(o, normal, d) : null;

    // ADR-0209 item 3, the mode "rim": three points p1, p2 and p3 on the rim of a hole. With a = p2 - p1, b = p3 - p1 and
    // m = a × b, the centre of the circle is c = p1 + (|a|² (b × m) + |b|² (m × a)) / (2 m · m), the normal is m divided by its
    // length (the right-hand rule on the order of the points), and U goes from c to p1. Null when two points are the same, when
    // the points are on one line or nearly on it, or when a number is not finite.
    public static DatumFrame? RimFrame((double X, double Y, double Z) p1, (double X, double Y, double Z) p2, (double X, double Y, double Z) p3)
    {
        var a = (X: p2.X - p1.X, Y: p2.Y - p1.Y, Z: p2.Z - p1.Z);
        var b = (X: p3.X - p1.X, Y: p3.Y - p1.Y, Z: p3.Z - p1.Z);
        if (Unit(a) is not { } ua || Unit(b) is not { } ub)
            return null;
        var sine = Cross(ua, ub);
        if (!((sine.X * sine.X) + (sine.Y * sine.Y) + (sine.Z * sine.Z) > Straight))
            return null;
        var m = Cross(a, b);
        var mm = (m.X * m.X) + (m.Y * m.Y) + (m.Z * m.Z);
        var aa = (a.X * a.X) + (a.Y * a.Y) + (a.Z * a.Z);
        var bb = (b.X * b.X) + (b.Y * b.Y) + (b.Z * b.Z);
        var (bm, ma) = (Cross(b, m), Cross(m, a));
        var twice = 2 * mm;
        var c = (
            X: p1.X + (((aa * bm.X) + (bb * ma.X)) / twice),
            Y: p1.Y + (((aa * bm.Y) + (bb * ma.Y)) / twice),
            Z: p1.Z + (((aa * bm.Z) + (bb * ma.Z)) / twice));
        return Unit(m) is { } normal && Unit((p1.X - c.X, p1.Y - c.Y, p1.Z - c.Z)) is { } d ? Frame(c, normal, d) : null;
    }

    // The frame of a mesh connector from its origin, its unit normal n and a unit direction d: U is d less its part along n,
    // divided by its length, and V = n × U. Null when d is on the line of n or nearly on it, or when a number is not finite.
    private static DatumFrame? Frame((double X, double Y, double Z) origin, (double X, double Y, double Z) n, (double X, double Y, double Z) d)
    {
        var along = (d.X * n.X) + (d.Y * n.Y) + (d.Z * n.Z);
        var rest = (X: d.X - (along * n.X), Y: d.Y - (along * n.Y), Z: d.Z - (along * n.Z));
        if (!((rest.X * rest.X) + (rest.Y * rest.Y) + (rest.Z * rest.Z) > Straight) || Unit(rest) is not { } u)
            return null;
        var v = Cross(n, u);
        double[] all = [origin.X, origin.Y, origin.Z, v.X, v.Y, v.Z];
        return all.All(double.IsFinite)
            ? new DatumFrame(new DatumPoint(origin.X, origin.Y, origin.Z), new DatumAxis(u.X, u.Y, u.Z), new DatumAxis(v.X, v.Y, v.Z), new DatumAxis(n.X, n.Y, n.Z))
            : null;
    }

    // A direction divided by its length. The direction is first divided by its largest part, so its square neither overflows nor
    // loses its bits for a very large or a very small direction. Null for a zero direction or a part that is not finite.
    private static (double X, double Y, double Z)? Unit((double X, double Y, double Z) v)
    {
        var largest = Math.Max(Math.Abs(v.X), Math.Max(Math.Abs(v.Y), Math.Abs(v.Z)));
        if (!(largest > 0) || !double.IsFinite(largest))
            return null;
        var w = (X: v.X / largest, Y: v.Y / largest, Z: v.Z / largest);
        var length = Math.Sqrt((w.X * w.X) + (w.Y * w.Y) + (w.Z * w.Z));
        return (w.X / length, w.Y / length, w.Z / length);
    }

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    // Item 2: the frame of the Document in the frame of a body with the placement: the inverse placement applied to the origin
    // and to each axis.
    // ADR-0228 item 1 (phase P11c1, TASK-0540): the frame of the child connector that keeps the child at its placement child,
    // child⁻¹ · parent · frame(parent connector) · motion · flip, in the frame of the child. Child of this frame gives the
    // placement child again, up to the rounding.
    // ADR-0231 item 1: the flip of the alignment.
    public static DatumFrame AsPlaced(BodyPlacement parent, DatumFrame parentFrame, string kind, JointValue value, BodyPlacement child, string alignment = JointRecord.Opposite)
    {
        var at = Placements.Compose(Placement(parentFrame), Placements.Compose(Motion(kind, value), FlipOf(alignment)));
        return Through(Placements.Compose(Placements.Inverse(child), Placements.Compose(parent, at)), Axes);
    }

    // The frame of the axes x, y and z at the origin.
    private static readonly DatumFrame Axes = new(new DatumPoint(0, 0, 0), new DatumAxis(1, 0, 0), new DatumAxis(0, 1, 0), new DatumAxis(0, 0, 1));

    // ADR-0228 items 1 and 5: the frame through the placement: its origin and its axes, placed. InBody is the reverse.
    public static DatumFrame Through(BodyPlacement placement, DatumFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var (ox, oy, oz) = Placements.Apply(placement, frame.Origin.X, frame.Origin.Y, frame.Origin.Z);
        DatumAxis Axis(DatumAxis a)
        {
            var (x, y, z) = Placements.Direction(placement, a.X, a.Y, a.Z);
            return new DatumAxis(x, y, z);
        }

        return new DatumFrame(new DatumPoint(ox, oy, oz), Axis(frame.U), Axis(frame.V), Axis(frame.Normal));
    }

    public static DatumFrame InBody(BodyPlacement placement, DatumFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var back = Placements.Inverse(placement);
        var (ox, oy, oz) = Placements.Apply(back, frame.Origin.X, frame.Origin.Y, frame.Origin.Z);
        DatumAxis Axis(DatumAxis a)
        {
            var (x, y, z) = Placements.Direction(back, a.X, a.Y, a.Z);
            return new DatumAxis(x, y, z);
        }

        return new DatumFrame(new DatumPoint(ox, oy, oz), Axis(frame.U), Axis(frame.V), Axis(frame.Normal));
    }

    // Item 5: true when the value is in the limits of the joint, or the joint has no limits. The turn of a pivot goes
    // counterclockwise from the lower limit to the upper limit; a slider takes each distance from the lower to the upper limit.
    public static bool InLimits(string kind, JointValue value, JointLimits? limits)
    {
        ArgumentNullException.ThrowIfNull(value);
        // ADR-0231 item 4: a planar joint takes no limits, so its record has none. A fixed joint has none too.
        // ADR-0893: a turning slide has the turn of a pivot and the distance of a slider, and Free names the one with no limit.
        var (turns, travels, isBall) = JointKinds.Of(kind, @fixed: (false, false, false), pivot: (true, false, false), slider: (false, true, false),
            planar: (false, false, false), ball: (false, false, true), turningSlide: (true, true, false));
        if (limits is null)
            return true;
        if (isBall)
            return BallInLimits(value.Turn ?? new JointTurn(1, 0, 0, 0), limits);
        return (!turns || limits.Free == JointLimits.FreeTurn || TurnIn((Rational.FromDouble(value.Cos), Rational.FromDouble(value.Sin)), limits))
            && (!travels || limits.Free == JointLimits.FreeTravel || (value.Distance >= limits.Lower.Distance && value.Distance <= limits.Upper.Distance));
    }

    // ADR-0893: the margins of the limits of a ball. The four numbers of a turn are rounded, so a lean or an own turn that is exactly on
    // its limit is a little outside in exact fractions.
    private static readonly Rational LeanMargin = new(1, 1_000_000_000);
    private static readonly Rational OnLimit = LeanMargin * LeanMargin;

    // ADR-0893: the lean of the axis z of a ball, with cos = 1 − 2(x² + y²) / n, and its own turn about z, the pair (w² − z², 2wz). The own
    // turn has no value at a lean of 180°, so it is then not in its limits. Limits with no lean limit accept nothing.
    private static bool BallInLimits(JointTurn turn, JointLimits limits)
    {
        if (limits.TiltCos is not { } tilt)
            return false;
        var (w, x, y, z) = (Rational.FromDouble(turn.W), Rational.FromDouble(turn.X), Rational.FromDouble(turn.Y), Rational.FromDouble(turn.Z));
        var (lean, own) = ((x * x) + (y * y), (w * w) + (z * z));
        var n = lean + own;
        if (((n * (Rational.One - Rational.FromDouble(tilt) + LeanMargin)) - (lean + lean)).Sign < 0)
            return false;
        if (limits.Free == JointLimits.FreeTurn)
            return true;
        if (own.Sign == 0)
            return false;
        (Rational C, Rational S) v = ((w * w) - (z * z), (w * z) + (w * z));
        bool On(JointValue limit)
        {
            var (c, s) = (Rational.FromDouble(limit.Cos), Rational.FromDouble(limit.Sin));
            var cross = (v.C * s) - (v.S * c);
            return ((v.C * c) + (v.S * s)).Sign > 0 && ((cross * cross) - (OnLimit * own * own * ((c * c) + (s * s)))).Sign <= 0;
        }

        return On(limits.Lower) || On(limits.Upper) || TurnIn(v, limits);
    }

    private static bool TurnIn((Rational C, Rational S) turn, JointLimits limits)
    {
        // Finding E253 of the second codebase review of 2026-11-28 (TASK-0488): the turn back by the lower limit and the order of
        // the two turns are exact. Until TASK-0488 they were doubles, so a value on a limit with another length, as (3, 4) for the
        // limit (0.6, 0.8), rounded to a small negative sine and to a whole turn, and a large pair could reach infinity.
        var (lc, ls) = (Rational.FromDouble(limits.Lower.Cos), Rational.FromDouble(limits.Lower.Sin));
        (Rational C, Rational S) Back((Rational C, Rational S) p) => ((p.C * lc) + (p.S * ls), (p.S * lc) - (p.C * ls));
        return NotAfter(Back(turn), Back((Rational.FromDouble(limits.Upper.Cos), Rational.FromDouble(limits.Upper.Sin))));
    }

    // Item 5: true when the angle of a counterclockwise from the axis x, in [0°, 360°), is not above the angle of b. Each direction
    // is in the half [0°, 180°) or [180°, 360°); in one half, the sign of the cross product a × b orders the two.
    private static bool NotAfter((Rational C, Rational S) a, (Rational C, Rational S) b)
    {
        static int Half((Rational C, Rational S) p) => p.S.Sign > 0 || (p.S.Sign == 0 && p.C.Sign > 0) ? 0 : 1;
        var (ha, hb) = (Half(a), Half(b));
        return ha != hb ? ha < hb : ((a.C * b.S) - (a.S * b.C)).Sign >= 0;
    }

    // Item 6 (the answer Q4 A): the new records of the bodies under the body root when root has the placement at, with the
    // joints of the list. A joint whose child is not live gives no record. The walk takes the children of each body in the order
    // of the log of their joints, so the events of a step have one order on each platform.
    public static List<BodyRecord> Below(Document document, IReadOnlyCollection<JointRecord> joints, Guid root, BodyPlacement at)
        => [.. Subtree(document, joints, root, at)
            .Select(item => item.Body with { Placement = Placements.Stored(item.Placement) } is var record && record != item.Body ? record : null)
            .OfType<BodyRecord>()];

    // ADR-0195 item 2 (phase K12a, TASK-0490): each live body under the body root through tight joints, with the placement that
    // the tree gives it when root has the placement at, in the order of the walk of Below.
    // ADR-0237 item 2 (phase P11d2, TASK-0550): the joints make a directed graph with no loop. One pass places each body under the
    // root after each of its live parents under the root, from the place of each parent (ParentPass.Place); a parent that is not
    // under the root keeps its placement. A body takes its turn when its last parent under the root has its place, and the
    // children of a body come in the order of the log of their joints, so a tree keeps the order of the walk before P11d2.
    public static List<(BodyRecord Body, BodyPlacement Placement)> Subtree(Document document, IReadOnlyCollection<JointRecord> joints, Guid root, BodyPlacement at)
    {
        ArgumentNullException.ThrowIfNull(document);
        return Subtree(LogOrder(document), document.Bodies.ToDictionary(body => body.Handle.Id), joints, root, at);
    }

    // ADR-0276 item 4 (P0.248, TASK-0616; finding E275): the same walk on a copy of the order of the log and of the live bodies,
    // so that CheckTravel places its samples after the serial section of the session.
    public static List<(BodyRecord Body, BodyPlacement Placement)> Subtree(IReadOnlyDictionary<Guid, (int Entry, int Index)> order, IReadOnlyDictionary<Guid, BodyRecord> live, IReadOnlyCollection<JointRecord> joints, Guid root, BodyPlacement at)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(live);
        ArgumentNullException.ThrowIfNull(joints);
        // ADR-0194 item 2 (phase P11b, TASK-0489): a loose joint gives no placement, so its child and the bodies under it stay.
        var tight = joints
            .Where(joint => joint.State == JointRecord.Tight && (joint.ParentBodyId == root || live.ContainsKey(joint.ParentBodyId)) && live.ContainsKey(joint.ChildBodyId))
            .OrderBy(joint => order.GetValueOrDefault(joint.Id, Last))
            .ToList();

        var under = new HashSet<Guid>();
        var walk = new Queue<Guid>();
        walk.Enqueue(root);
        while (walk.Count > 0)
        {
            var parent = walk.Dequeue();
            foreach (var joint in tight.Where(joint => joint.ParentBodyId == parent))
            {
                if (joint.ChildBodyId != root && under.Add(joint.ChildBodyId))
                    walk.Enqueue(joint.ChildBodyId);
            }
        }

        var waiting = under.ToDictionary(body => body, body => tight.Count(joint => joint.ChildBodyId == body && (joint.ParentBodyId == root || under.Contains(joint.ParentBodyId))));
        var placed = new Dictionary<Guid, BodyPlacement> { [root] = at };
        BodyPlacement PlacementOf(Guid body) => placed.TryGetValue(body, out var placement) ? placement : Placements.Of(live[body]);

        var below = new List<(BodyRecord Body, BodyPlacement Placement)>();
        var queue = new Queue<Guid>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var parent = queue.Dequeue();
            foreach (var joint in tight.Where(joint => joint.ParentBodyId == parent))
            {
                var child = joint.ChildBodyId;
                if (!waiting.TryGetValue(child, out var count) || placed.ContainsKey(child))
                    continue;
                waiting[child] = --count;
                if (count > 0)
                    continue;
                // The parents of the child are its tight joints in the list, in the order of the log; the root counts as a parent
                // also when it is not live, as before P11d2.
                var next = ParentPass.Place([.. tight.Where(other => other.ChildBodyId == child)], PlacementOf)!.Placement;
                placed[child] = next;
                below.Add((live[child], next));
                queue.Enqueue(child);
            }
        }

        return below;
    }
}
