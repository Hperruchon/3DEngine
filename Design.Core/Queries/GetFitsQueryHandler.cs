using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;

namespace Design.Core.Queries;

// ADR-0298 item 4 (row B1.1, TASK-0659). The query reads the records only, so it gives no error and writes nothing to the log.
public sealed class GetFitsQueryHandler : IQueryHandler
{
    public string QueryName => "GetFits";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["fits"] = new("array") };

    public Query Create(QueryInput input) => new GetFitsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var fits = GetSheetsQueryHandler.InLogOrder(document, FitResults.All(document).ToDictionary(fit => fit.Id))
            .Select(fit => new FitEntry(fit, fit.Minimum is null ? FitResults.ClassOf(fit.Function) : null))
            .ToList();
        return Task.FromResult(QueryHandlerResult.Success(new FitsInfo(fits)));
    }
}
