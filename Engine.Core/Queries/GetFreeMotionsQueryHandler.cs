using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Joints;
using Engine.Contracts.Schema;
using Engine.Contracts.Sketch;
using Engine.Core.Commands;
using Engine.Core.Persistence;

namespace Engine.Core.Queries;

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
    public static FreeMotionsInfo Of(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var bodies = new List<BodyMotions>();
        foreach (var body in LogOrder.Bodies(document))
        {
            var motions = new List<FreeMotion>();
            var seen = new HashSet<Guid>();
            for (var at = body.Handle.Id; seen.Add(at) && JointTree.HolderOf(document, at) is { } joint; at = joint.ParentBodyId)
            {
                var parent = document.Bodies.First(live => live.Handle.Id == joint.ParentBodyId);
                motions.AddRange(Motions(joint, Placements.Compose(Placements.Of(parent), JointTree.Placement(joint.Parent.Frame))));
            }

            bodies.Add(new BodyMotions(body.Handle.Id, motions));
        }

        return new FreeMotionsInfo(bodies);
    }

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
            JointRecord.Pivot => [new FreeMotion(joint.Id, FreeMotion.Turn, Point(0, 0, 0), Axis(0, 0, 1))],
            JointRecord.Slider => [new FreeMotion(joint.Id, FreeMotion.Move, Point(0, 0, value.Distance), Axis(0, 0, 1))],
            JointRecord.Planar =>
            [
                new FreeMotion(joint.Id, FreeMotion.Move, Point(value.U, value.V, value.Distance), Axis(1, 0, 0)),
                new FreeMotion(joint.Id, FreeMotion.Move, Point(value.U, value.V, value.Distance), Axis(0, 1, 0)),
                new FreeMotion(joint.Id, FreeMotion.Turn, Point(value.U, value.V, value.Distance), Axis(0, 0, 1)),
            ],
            _ => [],
        };
    }
}
