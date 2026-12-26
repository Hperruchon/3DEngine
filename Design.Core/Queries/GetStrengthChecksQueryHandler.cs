using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Strength;
using Design.Core.Commands;

namespace Design.Core.Queries;

// ADR-0814 item 3 (row B5.6, TASK-1639): the query reads the records only, so it gives no error.
public sealed class GetStrengthChecksQueryHandler : IQueryHandler
{
    public string QueryName => "GetStrengthChecks";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["checks"] = new("array") };

    public Query Create(QueryInput input) => new GetStrengthChecksQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var checks = GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<StrengthCheckRecord>().ToDictionary(check => check.Id)).DistinctBy(check => check.Id);
        Guid? Live(Guid? origin) => origin is { } id ? StrengthCheckResults.BodyOf(document, id)?.Handle.Id : null;
        return Task.FromResult(QueryHandlerResult.Success(new StrengthChecksInfo(
            [.. checks.Select(check => new StrengthCheckInfo(check, Live(check.BodyId), Live(check.OtherBodyId)))])));
    }
}
