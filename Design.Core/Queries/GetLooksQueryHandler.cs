using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;

namespace Design.Core.Queries;

// ADR-0874 item 4 (row B18.1, TASK-1734): the query reads the records only, so it gives no error.
public sealed class GetLooksQueryHandler : IQueryHandler
{
    public string QueryName => "GetLooks";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["looks"] = new("array") };

    public Query Create(QueryInput input) => new GetLooksQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(QueryHandlerResult.Success(new LooksInfo([.. document.Bodies.Select(body =>
        {
            var (colour, texture, from) = LookResults.Shown(document, body);
            return new LookEntry(body.Handle.Id, colour, texture, from, MakingResults.SourceOf(document, body)?.Handle.Id);
        })])));
}
