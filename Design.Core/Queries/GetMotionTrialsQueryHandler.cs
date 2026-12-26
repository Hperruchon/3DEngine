using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;

namespace Design.Core.Queries;

// ADR-0854 item 3 (row S6.1, TASK-1700): the query reads the records only, so it gives no error.
public sealed class GetMotionTrialsQueryHandler : IQueryHandler
{
    public string QueryName => "GetMotionTrials";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["trials"] = new("array") };

    public Query Create(QueryInput input) => new GetMotionTrialsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(QueryHandlerResult.Success(new MotionTrialsInfo(
            [.. GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<MotionTrialRecord>().ToDictionary(trial => trial.Id)).DistinctBy(trial => trial.Id)])));
}
