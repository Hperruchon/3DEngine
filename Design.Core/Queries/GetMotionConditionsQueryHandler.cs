using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Mechanics;

namespace Design.Core.Queries;

// ADR-0854 item 1 (row S6.1, TASK-1700): the query reads the records only, so it gives no error.
public sealed class GetMotionConditionsQueryHandler : IQueryHandler
{
    public string QueryName => "GetMotionConditions";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["conditions"] = new("object") };

    public Query Create(QueryInput input) => new GetMotionConditionsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(QueryHandlerResult.Success(new MotionConditionsInfo(MotionConditions.Of(document))));
}
