using System.Numerics;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Queries;
using Client.Core.Models;

namespace Client.App;

// ADR-0232 item 4 (phase R38a, TASK-0544): what the host reads off the frame thread for the marks, one time for each version of
// the bodies and of the joints: the outline of the parent face of each joint whose parent connector is a face, in the space of
// the Document, and the free motions of each body (the query GetFreeMotions).
internal sealed record ConstraintScene(IReadOnlyDictionary<Guid, IReadOnlyList<FaceSegment>> ParentFaces, FreeMotionsInfo? Motions)
{
    public static readonly ConstraintScene Empty = new(new Dictionary<Guid, IReadOnlyList<FaceSegment>>(), null);
}

// ADR-0232 items 4 and 5 (the answer Q3 A of 2026-12-11): the marks of the constraints in the view, in pixels of the window. Each
// joint that holds its child gets a symbol of its kind at the connector of the child: a square for a fixed joint, a circle for a
// pivot, a double arrow along the normal for a slider and a flat square in the plane of the face for a planar joint; the symbol
// of a joint as placed is hollow. The parent connector gets a thin outline of its face, or three short axes for a frame. A
// selected body gets an arrow for each of its free motions. A body that no joint holds gets no mark. The marks are presentation
// (ADR-0007): they read the joints, the placements and the scene, and send nothing.
internal static class ConstraintMarks
{
    public enum Symbol
    {
        Square,
        Circle,
        DoubleArrow,
        Flat,
    }

    // A symbol at a pixel. Along and Across are unit directions on the screen: the normal for a slider, U and V for a planar
    // joint, and x and y of the screen for the other kinds.
    public sealed record Mark(Guid Joint, Symbol Symbol, bool Hollow, Vector2 At, Vector2 Along, Vector2 Across);

    // An arrow of a free motion: a straight line with a head at each end for a move, and three quarters of a circle about the
    // axis with a head at its end for a turn.
    public sealed record Arrow(Guid Joint, bool Turn, IReadOnlyList<Vector2> Path);

    public sealed record Picture(IReadOnlyList<Mark> Marks, IReadOnlyList<(Vector2 A, Vector2 B)> Outlines, IReadOnlyList<(Vector2 A, Vector2 B)> Axes, IReadOnlyList<Arrow> Arrows)
    {
        public static readonly Picture None = new([], [], [], []);
    }

    // The length of an axis of a frame connector, of half a move arrow and of the radius of a turn arrow, in pixels.
    public const float AxisLength = 18f;
    public const float MoveHalf = 28f;
    public const float TurnRadius = 16f;

    public static Symbol SymbolOf(string kind) => kind switch
    {
        JointRecord.Fixed => Symbol.Square,
        JointRecord.Pivot => Symbol.Circle,
        JointRecord.Slider => Symbol.DoubleArrow,
        JointRecord.Planar => Symbol.Flat,
        _ => throw new ArgumentException($"The kind '{kind}' has no mark.", nameof(kind)),
    };

    public static Picture Layout(Camera camera, double width, double height, IReadOnlyList<JointRecord> joints, IReadOnlyList<LiveBody> bodies,
        Func<Guid, BodyPlacement> placementOf, ConstraintScene? scene, Guid? selection,
        IReadOnlyDictionary<Guid, (SessionMotion.Quaterniond Turn, Vector3 Shift)>? poses = null)
    {
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(joints);
        ArgumentNullException.ThrowIfNull(bodies);
        ArgumentNullException.ThrowIfNull(placementOf);
        // Playback gives a change in document space. Apply it once to the stored placement
        // for local connectors, or directly to the cached world points of outlines and arrows.
        BodyPlacement? Preview(Guid id)
        {
            if (poses is null || !poses.TryGetValue(id, out var pose))
                return null;
            var (q, v) = pose;
            return new BodyPlacement(q.W, q.X, q.Y, q.Z, v.X, v.Y, v.Z);
        }

        BodyPlacement Shown(Guid id) => Preview(id) is { } change ? Placements.Compose(change, placementOf(id)) : placementOf(id);

        Vector2? Pixel((double X, double Y, double Z) p) => SketchOverlay.Segment(camera, width, height, p, p)?.A;

        // The unit direction on the screen of a direction of the Document at a point, or null when it points at the eye.
        Vector2? Screen((double X, double Y, double Z) p, (double X, double Y, double Z) d)
        {
            if (Pixel(p) is not { } a || Pixel((p.X + d.X, p.Y + d.Y, p.Z + d.Z)) is not { } b)
                return null;
            var v = b - a;
            return v.LengthSquared() > 1e-6f ? Vector2.Normalize(v) : null;
        }

        var marks = new List<Mark>();
        var outlines = new List<(Vector2 A, Vector2 B)>();
        var axes = new List<(Vector2 A, Vector2 B)>();
        foreach (var body in bodies.Where(body => body.Visible))
        {
            if (TurnHandle.HolderOf(joints, bodies, body.Id) is not { } joint)
                continue;
            var child = Shown(body.Id);
            var c = joint.Child.Frame;
            var origin = Placements.Apply(child, c.Origin.X, c.Origin.Y, c.Origin.Z);
            if (Pixel(origin) is { } at)
            {
                var symbol = SymbolOf(joint.Kind);
                var (along, across) = symbol switch
                {
                    Symbol.DoubleArrow => (Screen(origin, Direction(child, c.Normal)) ?? Vector2.UnitY, Vector2.UnitX),
                    Symbol.Flat => (Screen(origin, Direction(child, c.U)) ?? Vector2.UnitX, Screen(origin, Direction(child, c.V)) ?? Vector2.UnitY),
                    _ => (Vector2.UnitX, Vector2.UnitY),
                };
                marks.Add(new Mark(joint.Id, symbol, joint.AsPlaced, at, along, across));
            }

            if (joint.Parent.Face is not null)
            {
                if (scene?.ParentFaces.TryGetValue(joint.Id, out var outline) == true)
                    outlines.AddRange(FaceOverlay.Of(outline, camera, width, height, preview: Preview(joint.ParentBodyId)));
                continue;
            }

            // A frame connector, of a datum or of numbers: three short axes at its origin.
            var parent = Shown(joint.ParentBodyId);
            var p = joint.Parent.Frame;
            var start = Placements.Apply(parent, p.Origin.X, p.Origin.Y, p.Origin.Z);
            if (Pixel(start) is not { } from)
                continue;
            foreach (var axis in new[] { p.U, p.V, p.Normal })
            {
                if (Screen(start, Direction(parent, axis)) is { } direction)
                    axes.Add((from, from + (direction * AxisLength)));
            }
        }

        var arrows = new List<Arrow>();
        if (selection is { } selected && bodies.Any(body => body.Id == selected && body.Visible)
            && scene?.Motions?.Bodies.FirstOrDefault(body => body.BodyId == selected) is { } motions)
        {
            foreach (var motion in motions.Motions)
            {
                var point = (motion.Point.X, motion.Point.Y, motion.Point.Z);
                var axis = (motion.Axis.X, motion.Axis.Y, motion.Axis.Z);
                // A selected foot also lists the free motions of its ancestors.
                if (poses is not null && joints.FirstOrDefault(link => link.Id == motion.JointId) is { } owner
                    && Preview(owner.ChildBodyId) is { } change)
                {
                    point = Placements.Apply(change, point.X, point.Y, point.Z);
                    axis = Direction(change, motion.Axis);
                }
                if (Pixel(point) is not { } centre)
                    continue;
                if (motion.Motion == FreeMotion.Move)
                {
                    if (Screen(point, axis) is { } direction)
                        arrows.Add(new Arrow(motion.JointId, false, [centre - (direction * MoveHalf), centre + (direction * MoveHalf)]));
                }
                else if (Turn(camera, width, height, point, axis) is { } path)
                    arrows.Add(new Arrow(motion.JointId, true, path));
            }
        }

        return new Picture(marks, outlines, axes, arrows);
    }

    // Three quarters of a circle about the axis through the point, whose radius is about TurnRadius pixels, in 19 points.
    private static List<Vector2>? Turn(Camera camera, double width, double height, (double X, double Y, double Z) p, (double X, double Y, double Z) axis)
    {
        var helper = Math.Abs(axis.X) < 0.9 ? (1.0, 0.0, 0.0) : (0.0, 1.0, 0.0);
        var e1 = Unit(Cross(axis, helper));
        var e2 = Cross(axis, e1);
        Vector2? Pixel((double X, double Y, double Z) q) => SketchOverlay.Segment(camera, width, height, q, q)?.A;
        if (Pixel(p) is not { } centre || Pixel((p.X + e1.X, p.Y + e1.Y, p.Z + e1.Z)) is not { } a || Pixel((p.X + e2.X, p.Y + e2.Y, p.Z + e2.Z)) is not { } b)
            return null;
        var perUnit = Math.Max((a - centre).Length(), (b - centre).Length());
        if (!(perUnit > 1e-3f))
            return null;
        var radius = TurnRadius / perUnit;
        var path = new List<Vector2>();
        for (var i = 0; i <= 18; i++)
        {
            // Presentation only (ADR-0007): the angle of a point of the arrow on the screen.
            var angle = Math.PI * 1.5 * i / 18;
            var (cos, sin) = (Math.Cos(angle) * radius, Math.Sin(angle) * radius);
            if (Pixel((p.X + (cos * e1.X) + (sin * e2.X), p.Y + (cos * e1.Y) + (sin * e2.Y), p.Z + (cos * e1.Z) + (sin * e2.Z))) is { } q)
                path.Add(q);
        }

        return path.Count >= 2 ? path : null;
    }

    private static (double X, double Y, double Z) Direction(BodyPlacement placement, DatumAxis axis) => Placements.Direction(placement, axis.X, axis.Y, axis.Z);

    private static (double X, double Y, double Z) Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => ((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    private static (double X, double Y, double Z) Unit((double X, double Y, double Z) a)
    {
        var length = Math.Sqrt((a.X * a.X) + (a.Y * a.Y) + (a.Z * a.Z));
        return (a.X / length, a.Y / length, a.Z / length);
    }

    // Item 4: the scene of the marks: the free motions of each body, and the outline of each parent face of a joint, one GetFaces
    // for each parent body.
    public static async Task<ConstraintScene> Read(DocumentSession session, IReadOnlyList<JointRecord> joints)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(joints);
        var motions = (await session.Query<FreeMotionsInfo>(new GetFreeMotionsQuery()).ConfigureAwait(false)).Result;
        var faces = new Dictionary<Guid, IReadOnlyList<FaceSegment>>();
        foreach (var group in joints.Where(joint => joint.Parent.Face is not null).GroupBy(joint => joint.ParentBodyId))
        {
            if ((await session.Query<FacesInfo>(new GetFacesQuery { BodyId = group.Key }).ConfigureAwait(false)).Result is not { } info)
                continue;
            foreach (var joint in group)
            {
                if (info.Faces.FirstOrDefault(face => face.Reference == joint.Parent.Face) is { } face)
                    faces[joint.Id] = face.Outline;
            }
        }

        return new ConstraintScene(faces, motions);
    }
}

// ADR-0232 item 4: the last scene of the marks, read one time for each key of the bodies and of the joints, as TravelCache reads a
// travel. A read that throws, for example of a session that closes, keeps the last scene.
internal sealed class ConstraintSceneCache
{
    private string? _asked;
    private Task<ConstraintScene>? _reading;
    private ConstraintScene? _last;

    // The number of reads that started, for a test.
    public int Computed { get; private set; }

    public ConstraintScene? Read(string key, Func<Task<ConstraintScene>> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        if (_reading is { IsCompleted: true } done)
        {
            if (done.IsCompletedSuccessfully)
                _last = done.Result;
            _ = done.Exception;
            _reading = null;
        }

        if (_asked != key && _reading is null)
        {
            _asked = key;
            _reading = read();
            Computed++;
        }

        return _last;
    }
}
