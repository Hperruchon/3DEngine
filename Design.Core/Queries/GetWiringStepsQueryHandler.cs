using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Wiring;

namespace Design.Core.Queries;

// ADR-0413 (row S5.16, TASK-0832): the query reads the records only, so it gives no error.
public sealed class GetWiringStepsQueryHandler : IQueryHandler
{
    public string QueryName => "GetWiringSteps";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["verdict"] = new("string"),
        ["key"] = new("string"),
        ["steps"] = new("array"),
        ["firstPower"] = new("array"),
        ["sources"] = new("array"),
    };

    public Query Create(QueryInput input) => new GetWiringStepsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct) => Task.FromResult(QueryHandlerResult.Success(WiringSteps.Of(document)));
}
