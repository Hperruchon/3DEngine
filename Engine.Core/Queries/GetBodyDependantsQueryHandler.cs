using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core.Commands;
using Engine.Core.Features;

namespace Engine.Core.Queries;

// ADR-0246 item 3 (phase P25, TASK-0559). The query reads the Document only, so it needs no capability of the backend and writes
// nothing to the log.
public sealed class GetBodyDependantsQueryHandler : IQueryHandler
{
    public string QueryName => "GetBodyDependants";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["dependants"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new GetBodyDependantsQuery
    {
        QueryId = input.QueryId,
        BodyId = input.Parameters.GetValueOrDefault("bodyId") as Guid?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var typed = (GetBodyDependantsQuery)query;
        if (typed.BodyId is not { } body)
            return Task.FromResult(QueryHandlerResult.Success(new BodyDependantsInfo([.. Removed(document).SelectMany(id => Dependants.Of(document, id))])));

        // A live body, or a body that a RemoveBody in effect removed. Another body gives the code of a body that is not found.
        var list = FeatureList.Of(document);
        if (!document.Bodies.Any(live => live.Handle.Id == body) && list.Consumer(body) is not RemoveBodyCommand)
            return Task.FromResult(QueryHandlerResult.Failure(new ErrorDetail(
                DiagnosticCodes.GeomBodyNotFound,
                $"No live body and no body that a RemoveBody in effect removed has the id '{body}' (ADR-0246 item 3).")));
        return Task.FromResult(QueryHandlerResult.Success(new BodyDependantsInfo(Dependants.Of(document, body))));
    }

    // The bodies that a RemoveBody in effect removed, in the order of the steps.
    public static IReadOnlyList<Guid> Removed(Document document)
        => [.. FeatureList.Of(document).Steps.OfType<RemoveBodyCommand>().Select(remove => remove.BodyId)];
}
