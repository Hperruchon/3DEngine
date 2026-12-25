using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0302 (row B4.3, TASK-0663): the query GetWallRange. FlatWalls holds the search. The part in the serial section reads the solid and the
// round faces of the design (ADR-0276).
public sealed class GetWallRangeQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "GetWallRange";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
            ["thinnest"] = new("object"),
            ["thickest"] = new("object"),
            ["complete"] = new("boolean"),
        };

    public Query Create(QueryInput input) => new GetWallRangeQuery { QueryId = input.QueryId, BodyId = (Guid)input.Parameters["bodyId"]! };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => SplitQuery.Whole(this, query, document, backend, ct);

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        // Item 5: a mesh body is refused here, because its triangles do not say which faces are round.
        var id = ((GetWallRangeQuery)query).BodyId;
        var (solid, error) = MeasureTarget.SolidOf(document, id);
        if (solid is not null && solid.Polygons.Count > CheckInterferenceQueryHandler.PieceLimit)
            error = new ErrorDetail(DiagnosticCodes.CheckWorkLimit,
                $"The body '{id}' has {solid.Polygons.Count} pieces, above the limit of {CheckInterferenceQueryHandler.PieceLimit} (ADR-0302 item 4). Give a body with fewer facets.");
        if (error is not null)
            return SplitQuery.Done(QueryHandlerResult.Failure(error));

        var curves = KernelProjection.Curves(document, id);
        return token => Rest(id, solid!, curves.Keys.ToHashSet(), token);
    }

    // ADR-0276 item 4: the part after the section. It reads no Document and no backend.
    private static QueryHandlerResult Rest(Guid id, KernelSolid solid, HashSet<FaceTag> round, CancellationToken ct)
        => QueryHandlerResult.Success(FlatWalls.Range(id, solid, round, FlatWalls.WorkLimit, ct));
}
