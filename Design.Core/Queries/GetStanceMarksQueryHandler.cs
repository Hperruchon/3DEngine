using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Kernel;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0846 (row S7.13, TASK-1688).
public sealed class GetStanceMarksQueryHandler : IQueryHandler
{
    // A place that is higher over the floor has no mark, in m.
    private const double Near = 1e-2;

    public string QueryName => "GetStanceMarks";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["bodies"] = new("array"),
        ["places"] = new("array"),
        ["outline"] = new("array"),
        ["centre"] = new("object"),
        ["isInside"] = new("boolean"),
        ["lowestHeight"] = new("number", Unit: UnitKinds.Length),
        ["rounds"] = new("array"),
    };

    public Query Create(QueryInput input) => new GetStanceMarksQuery { QueryId = input.QueryId, BodyId = (Guid)input.Parameters["bodyId"]! };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var id = ((GetStanceMarksQuery)query).BodyId;
        if (MotionResults.BodyOf(document, id) is not { } root)
            return Task.FromResult(QueryHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.GeomBodyNotFound, $"No live body with id '{id}' exists in the Document.")));

        var reading = StanceReader.Begin(document, backend, root, ct);
        var floor = FloorResults.Of(document);
        var up = floor is null ? new Vector3D(0, 0, 1) : new Vector3D(floor.NormalX, floor.NormalY, floor.NormalZ).Unit();
        var plane = new Vector3D(0, 0, (floor?.Height ?? 0) * 1e-3);
        double Gap(Vector3D place) => up.Dot(place - plane);
        var (places, rounds, touching, lowest) = (new List<StancePlace>(), new List<StanceRound>(), new List<Vector3D>(), double.PositiveInfinity);
        foreach (var body in reading.Bodies)
        {
            var record = document.Bodies.First(one => one.Handle.Id == body.Id);
            Vector3D[] points = body.Shape is { } shape ? [.. Lowest(shape, body).SelectMany(point => LowestOf(point.Point, up))] : [.. body.Corners];
            if (points.Length == 0)
                continue;
            var least = points.Min(Gap);
            lowest = Math.Min(lowest, least);
            if (floor is null || least > Near)
                continue;
            var touches = least <= StandPlaces.Touch;
            Vector3D[] down = [.. points.Where(point => Gap(point) <= Math.Max(least, 0) + StandPlaces.Touch)];
            places.AddRange(down.Select(point => new StancePlace(body.Id, Mark(point), touches)));
            if (touches)
                touching.AddRange(down);
            if (record.Fault is null && backend.TryGet<IGeometryQuery>() is { } sizes)
                rounds.Add(RoundOf(body.Id, sizes.GetBoundingBox(new BodyHandle(record.GeometryKey))));
        }

        // The feet of the body, or its lowest places when it is over the floor: the feet on a floor that is higher by the gap.
        IEnumerable<StandPoint> Lowest(SolidShape shape, StanceBody body)
        {
            StandPlaces On(double height) => new([new(shape, 0, string.Empty, body.Turn, body.Position, 0, null, ValueState.Supposed)], [], new(null, plane + up * height, up));
            var places = On(0);
            return (places.Lowest > StandPlaces.Touch ? On(places.Lowest) : places).Points.Where(point => point.IsFoot);
        }

        Vector3D[] outline = [.. Around(touching, up)];
        var centre = floor is null ? null : CentreOf(reading.Machine.Machine(ct));
        var under = centre is { } mass ? mass - new Vector3D(0, 0, Gap(mass) / up.Z) : default;
        var isInside = centre is not null && outline.Length > 0
            && outline.Select((from, i) => up.Dot((outline[(i + 1) % outline.Length] - from).Cross(under - from))).All(side => side >= 0);
        return Task.FromResult(QueryHandlerResult.Success(new StanceMarksInfo([.. reading.Bodies.Select(body => body.Id)], places, [.. outline.Select(Mark)], centre is null ? null : Mark(under), isInside,
            double.IsFinite(lowest) ? Math.Round((plane.Z + lowest / up.Z) * 1e3, 6) : null, rounds)));
    }

    private static MarkPoint Mark(Vector3D place) => new(Math.Round(place.X * 1e3, 6), Math.Round(place.Y * 1e3, 6), Math.Round(place.Z * 1e3, 6));

    private static Vector3D? CentreOf(Machine machine)
    {
        BodyMass?[] masses = [.. machine.Parts.Select(part => part.Value ?? part.High ?? part.Low)];
        var whole = masses.Sum(mass => mass?.Mass ?? 0);
        return masses.Contains(null) || !(whole > 0) ? null : masses.Aggregate(default(Vector3D), (sum, mass) => sum + mass!.Value.Centre * (mass.Value.Mass / whole));
    }

    // The places around the outside, counterclockwise from above, or none when they are on one line.
    private static IEnumerable<Vector3D> Around(List<Vector3D> places, Vector3D up)
    {
        var x = new Vector3D(up.Z, 0, -up.X).Unit();
        var y = up.Cross(x);
        var flat = places.GroupBy(place => (Rational.FromDouble(x.Dot(place)), Rational.FromDouble(y.Dot(place)))).ToDictionary(group => group.Key, group => group.First());
        var hull = PrismPassage.Hull([.. flat.Keys]);
        return hull.Count < 3 ? [] : hull.Select(corner => flat[corner]);
    }

    // A corner, or the lowest place of a ball or of the circle of a wheel. A circle that lies flat has four places.
    private static IEnumerable<Vector3D> LowestOf(GroundPoint round, Vector3D up)
    {
        if (round.Radius == 0)
            return [round.Centre];
        if (round.Axis is not { } axis)
            return [round.Centre - up * round.Radius];
        var way = up - axis * axis.Dot(up);
        if (way.Length() > 1e-9)
            return [round.Centre - way.Unit() * round.Radius];
        var one = axis.Cross(Math.Abs(axis.X) < 0.5 ? new(1, 0, 0) : new(0, 1, 0)).Unit();
        return new[] { one, axis.Cross(one), one * -1, axis.Cross(one) * -1 }.Select(at => round.Centre + at * round.Radius);
    }

    // The axis of a wheel goes along the side whose two other sides are the nearest to each other.
    private static StanceRound RoundOf(Guid body, Aabb box)
    {
        double[] sides = [box.MaxX - box.MinX, box.MaxY - box.MinY, box.MaxZ - box.MinZ];
        var axis = Enumerable.Range(0, 3).MinBy(i => Math.Abs(sides[(i + 1) % 3] - sides[(i + 2) % 3]));
        return new(body, new((box.MinX + box.MaxX) / 2, (box.MinY + box.MaxY) / 2, (box.MinZ + box.MaxZ) / 2), new(axis == 0 ? 1 : 0, axis == 1 ? 1 : 0, axis == 2 ? 1 : 0),
            Math.Max(sides[(axis + 1) % 3], sides[(axis + 2) % 3]) / 2, sides[axis]);
    }
}
