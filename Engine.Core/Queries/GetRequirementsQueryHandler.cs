using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;

namespace Engine.Core.Queries;

// ADR-0226 item 7 (phase P13a, TASK-0538). The query reads the records of the requirements in the Document, so it needs no
// capability of the backend, gives no error and writes nothing to the log.
public sealed class GetRequirementsQueryHandler : IQueryHandler
{
    public string QueryName => "GetRequirements";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["requirements"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new GetRequirementsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var requirements = GetSheetsQueryHandler.InLogOrder(document, document.Requirements.ToDictionary(requirement => requirement.Id)).ToList();
        return Task.FromResult(QueryHandlerResult.Success(new RequirementsInfo(requirements)));
    }
}
