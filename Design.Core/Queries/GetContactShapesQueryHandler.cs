using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;

namespace Design.Core.Queries;

// ADR-0810 item 5 (row S7.5, TASK-1632): the query reads the records only, so it gives no error.
public sealed class GetContactShapesQueryHandler : IQueryHandler
{
    public string QueryName => "GetContactShapes";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["shapes"] = new("array") };

    public Query Create(QueryInput input) => new GetContactShapesQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var shapes = new List<ContactShapeEntry>();
        foreach (var body in document.Bodies)
            if (ContactShapeResults.Of(document, body) is ({ } shape, var ofSource, var isCurrent))
                shapes.Add(new(body.Handle.Id, shape, ofSource, isCurrent));
        return Task.FromResult(QueryHandlerResult.Success(new ContactShapesInfo(shapes)));
    }
}
