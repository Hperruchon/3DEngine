using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Core.ShapeSteps;

namespace Design.Core.Queries;

/// <summary>ADR-0879: the query reads the log only. A form whose skin has a fault gives the fault and no cage.</summary>
public sealed class GetCageQueryHandler : IQueryHandler
{
    public string QueryName => "GetCage";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["featureId"] = new("guid", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["points"] = new("array"),
        ["faces"] = new("array"),
        ["edges"] = new("array"),
        ["level"] = new("integer", Unit: UnitKinds.Count),
        ["error"] = new("number", Unit: UnitKinds.Length),
    };

    public Query Create(QueryInput input) => new GetCageQuery { QueryId = input.QueryId, FeatureId = (Guid)input.Parameters["featureId"]! };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var target = ((GetCageQuery)query).FeatureId;
        if (FeatureList.Of(document).Creator(target) is not FreedBase free)
            return Task.FromResult(QueryHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.FeatureNotFound, $"No free form in effect has the id '{target}'.")));
        if (free.Skin(ct) is not { Skin: { } skin })
            return Task.FromResult(QueryHandlerResult.Failure(free.Skin(ct).Fault!));
        var grid = free.Form.Grid(free.Base).Grid!;
        var creases = free.Form.AllCreases(grid);
        return Task.FromResult(QueryHandlerResult.Success(new CageInfo(
            [.. free.Form.Points(grid).Select((point, number) => new CagePoint(number, point.X, point.Y, point.Z))],
            grid.Faces,
            [.. grid.Edges.Select(edge => new CageEdge(edge.From, edge.To, creases.GetValueOrDefault(edge)))],
            skin.Level,
            skin.Error)));
    }
}
