using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;

namespace Design.Core.Queries;

// ADR-0881 item 6 (row B11.6, TASK-1743). The query gives no error and writes nothing to the log.
public sealed class GetFasteningsQueryHandler : IQueryHandler
{
    private static readonly IReadOnlyList<string> NotJudged = ["same-axis", "thread-engagement", "free-length", "offset", "washer-side", "strength"];

    public string QueryName => "GetFastenings";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["fastenings"] = new("array") };

    public Query Create(QueryInput input) => new GetFasteningsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(QueryHandlerResult.Success(new FasteningsInfo([.. GetSheetsQueryHandler
            .InLogOrder(document, ((IDocumentView)document).Records<FasteningRecord>().ToDictionary(one => one.Id))
            .Select(one => new FasteningEntry(one, FasteningResults.Fault(document, one), NotJudged))])));
}
