using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Wiring;

namespace Design.Core.Queries;

// ADR-0813 item 9 (row S5.6, TASK-1635): a wrong circuit is an answer of the check and not an error. The query writes nothing to the log.
public sealed class CheckElectricQueryHandler : IQueryHandler
{
    public string QueryName => "CheckElectric";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["word"] = new("string"),
        ["lines"] = new("array"),
        ["ambientCelsius"] = new("string"),
        ["ambientIsDefault"] = new("boolean"),
        ["key"] = new("string"),
    };

    public Query Create(QueryInput input) => new CheckElectricQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(QueryHandlerResult.Success(ElectricCheck.Of(document)));
}
