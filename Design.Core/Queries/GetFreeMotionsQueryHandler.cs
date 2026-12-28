using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Persistence;

namespace Design.Core.Queries;

// ADR-0231 item 6 (phase P11c2, TASK-0543). The query reads the joints and the placements of the Document, so it needs no
// capability of the backend, gives no error and writes nothing to the log.
public sealed class GetFreeMotionsQueryHandler : IQueryHandler
{
    public string QueryName => "GetFreeMotions";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodies"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new GetFreeMotionsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(QueryHandlerResult.Success(Of(document)));

    // Item 6: the walk goes from the body up through the joints that hold it (JointTree.HolderOf), so a loose joint and a joint
    // whose parent is not live end the path, as they place nothing. The walk stops at a body that it has seen.
    // ADR-0237 item 4 (phase P11d2, TASK-0550): at a body with several parent joints, the walk adds the motions that its parent
    // joints leave together (Several) and stops, because a motion above such a body does not move it as one rigid part.
    public static FreeMotionsInfo Of(IDocumentView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        // ADR-0279 item 5 (TASK-0619): a view of a read of the session, or a Document.
        var document = SectionView.Live(view);
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        var order = JointTree.LogOrder(document);
        var passes = new Dictionary<Guid, (List<JointRecord> Parents, ParentPass.Placed? Pass)>();
        (List<JointRecord> Parents, ParentPass.Placed? Pass) PassOf(Guid body)
        {
            if (!passes.TryGetValue(body, out var pass))
            {
                var parents = ParentPass.Parents(document.Joints, order, live, body);
                passes[body] = pass = (parents, ParentPass.Place(parents, id => Placements.Of(live[id])));
            }

            return pass;
        }

        var bodies = new List<BodyMotions>();
        foreach (var body in LogOrder.Bodies(document))
        {
            var motions = new List<FreeMotion>();
            var seen = new HashSet<Guid>();
            for (var at = body.Handle.Id; seen.Add(at) && JointTree.HolderOf(document, at) is { } joint; at = joint.ParentBodyId)
            {
                var (parents, pass) = PassOf(at);
                if (parents.Count > 1)
                {
                    motions.AddRange(Several(live, live[at], parents, pass!));
                    break;
                }

                var parent = live[joint.ParentBodyId];
                motions.AddRange(Motions(joint, Placements.Compose(Placements.Of(parent), JointTree.Placement(joint.Parent.Frame))));
            }

            var own = PassOf(body.Handle.Id);
            var state = own.Parents.Count == 0 ? BodyMotions.Free : motions.Count > 0 ? BodyMotions.PartlyFixed : BodyMotions.Fixed;
            bodies.Add(new BodyMotions(body.Handle.Id, motions, state, [.. (own.Pass?.Roles ?? []).Select(role => State(live, own.Pass!, role))]));
        }

        return new FreeMotionsInfo(bodies);
    }

    // ADR-0240 item 5 (phase R38b1, TASK-0553): the state of one parent joint. A planar joint that fails gives how far its face is
    // from its test, with the body at the place of the pass.
    private static ConstraintState State(IReadOnlyDictionary<Guid, BodyRecord> live, ParentPass.Placed pass, (JointRecord Joint, string Role) role)
    {
        if (!JointKinds.Of(role.Joint.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: false) || role.Role != ParentPass.Fails)
            return new ConstraintState(role.Joint.Id, role.Role);
        var (gap, cos, sin) = PlanarForms.Miss(pass.Placement, ParentPass.Face(role.Joint, Placements.Of(live[role.Joint.ParentBodyId])));
        return new ConstraintState(role.Joint.Id, role.Role) { Miss = new ConstraintMiss(gap, cos, sin) };
    }

    // ADR-0237 item 4: the motions of a body with several parent joints. With a first parent that is not planar, the later parents
    // are checks, and the body has the motions of its first parent. With a planar first parent, the closed forms give the count of
    // the free turns and of the free moves (PlanarForms.Result). A move goes along the parent face of the first joint with two free
    // moves, and across the normals of two placing faces with one. A turn goes about the normal of the first parent face. Each
    // motion goes through the point of the first child face.
    private static IEnumerable<FreeMotion> Several(IReadOnlyDictionary<Guid, BodyRecord> live, BodyRecord body, List<JointRecord> parents, ParentPass.Placed pass)
    {
        var first = parents[0];
        if (!pass.Forms)
            return Motions(first, Placements.Compose(Placements.Of(live[first.ParentBodyId]), JointTree.Placement(first.Parent.Frame)));
        var frame = first.Child.Frame;
        var (px, py, pz) = Placements.Apply(Placements.Of(body), frame.Origin.X, frame.Origin.Y, frame.Origin.Z);
        var point = new DatumPoint(px, py, pz);
        var normals = pass.Roles
            .Where(role => role.Role != ParentPass.Fails)
            .Select(role => Unit(Placements.Direction(Placements.Of(body), role.Joint.Child.Frame.Normal.X, role.Joint.Child.Frame.Normal.Y, role.Joint.Child.Frame.Normal.Z)))
            .ToList();
        var n0 = normals[0];
        var motions = new List<FreeMotion>();
        if (pass.FreeMoves == 2)
        {
            var u = Unit(Across(n0, Placements.Direction(Placements.Of(body), frame.U.X, frame.U.Y, frame.U.Z)));
            var v = Cross(n0, u);
            motions.Add(new FreeMotion(first.Id, FreeMotion.Move, point, new DatumAxis(u.X, u.Y, u.Z)));
            motions.Add(new FreeMotion(first.Id, FreeMotion.Move, point, new DatumAxis(v.X, v.Y, v.Z)));
        }
        // The normal of the second placing face is the one least parallel to the first, so the cross product has its largest length.
        else if (pass.FreeMoves == 1 && normals.Skip(1).Select(n => Cross(n0, n)).MaxBy(c => Dot(c, c)) is var w && Dot(w, w) > 0)
        {
            var axis = Unit(w);
            motions.Add(new FreeMotion(first.Id, FreeMotion.Move, point, new DatumAxis(axis.X, axis.Y, axis.Z)));
        }

        if (pass.FreeTurns == 1)
            motions.Add(new FreeMotion(first.Id, FreeMotion.Turn, point, new DatumAxis(n0.X, n0.Y, n0.Z)));
        return motions;
    }

    private static (double X, double Y, double Z) Unit((double X, double Y, double Z) v)
    {
        var length = Math.Sqrt(Dot(v, v));
        return (v.X / length, v.Y / length, v.Z / length);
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

    // Item 6: the motions of one joint whose parent connector has the placement frame in the Document. A pivot turns about the
    // normal through the origin of the connector; a slider moves along the normal; a planar joint moves along U and along V and
    // turns about the normal through the point that its value gives. A fixed joint gives none.
    private static IEnumerable<FreeMotion> Motions(JointRecord joint, BodyPlacement frame)
    {
        DatumAxis Axis(double x, double y, double z)
        {
            var (dx, dy, dz) = Placements.Direction(frame, x, y, z);
            var length = Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
            return new DatumAxis(dx / length, dy / length, dz / length);
        }

        DatumPoint Point(double x, double y, double z)
        {
            var (px, py, pz) = Placements.Apply(frame, x, y, z);
            return new DatumPoint(px, py, pz);
        }

        var value = joint.Value;
        return joint.Kind switch
        {
            JointRecord.Fixed => [],
            JointRecord.Pivot => [new FreeMotion(joint.Id, FreeMotion.Turn, Point(0, 0, 0), Axis(0, 0, 1))],
            JointRecord.Slider => [new FreeMotion(joint.Id, FreeMotion.Move, Point(0, 0, value.Distance), Axis(0, 0, 1))],
            JointRecord.Planar =>
            [
                new FreeMotion(joint.Id, FreeMotion.Move, Point(value.U, value.V, value.Distance), Axis(1, 0, 0)),
                new FreeMotion(joint.Id, FreeMotion.Move, Point(value.U, value.V, value.Distance), Axis(0, 1, 0)),
                new FreeMotion(joint.Id, FreeMotion.Turn, Point(value.U, value.V, value.Distance), Axis(0, 0, 1)),
            ],
            // ADR-0893: the turn and the slide have one axis. The three axes of a ball are those of the frame of the parent.
            JointRecord.TurningSlide =>
            [
                new FreeMotion(joint.Id, FreeMotion.Turn, Point(0, 0, value.Distance), Axis(0, 0, 1)),
                new FreeMotion(joint.Id, FreeMotion.Move, Point(0, 0, value.Distance), Axis(0, 0, 1)),
            ],
            JointRecord.Ball =>
            [
                new FreeMotion(joint.Id, FreeMotion.Turn, Point(0, 0, 0), Axis(1, 0, 0)),
                new FreeMotion(joint.Id, FreeMotion.Turn, Point(0, 0, 0), Axis(0, 1, 0)),
                new FreeMotion(joint.Id, FreeMotion.Turn, Point(0, 0, 0), Axis(0, 0, 1)),
            ],
            _ => throw JointKinds.Unknown(joint.Kind),
        };
    }
}
