using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Core.Wiring;

namespace Design.Core.Queries;

// ADR-0834 item 4 (row S5.13, TASK-1669): the query reads the records and the places of the bodies only, so it gives no error.
public sealed class GetWirePathsQueryHandler : IQueryHandler
{
    public string QueryName => "GetWirePaths";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["paths"] = new("array") };

    public Query Create(QueryInput input) => new GetWirePathsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(QueryHandlerResult.Success(new WirePathsInfo([.. WirePathResults.Paths(document).Select(path => Info(document, path))])));

    private static WirePathInfo Info(Document document, WirePathRecord path)
    {
        var plan = WirePlan.Of(document, path);
        return new(path.Id, path.ConnectionIds,
            [.. path.Points.Zip(plan.Points, (point, place) => new WirePointPlace(point.BodyId, place?.X, place?.Y, place?.Z, point.Clamp, place is null))],
            [.. (plan.Line?.Bends ?? []).Select(bend => new WireBendInfo(bend.Point, bend.Turn * 180 / Math.PI, bend.Start, bend.Arc))],
            plan.Radius, plan.RadiusFrom, plan.Slack, plan.Line?.Length, plan.LengthToCut, plan.State, plan.PointIndex);
    }
}
