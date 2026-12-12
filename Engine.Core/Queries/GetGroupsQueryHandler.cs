using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core.Commands;

namespace Engine.Core.Queries;

// ADR-0235 item 8 (phase P18, TASK-0547). The query reads the records of the groups in the Document, so it needs no capability of
// the backend, gives no error and writes nothing to the log.
public sealed class GetGroupsQueryHandler : IQueryHandler
{
    public string QueryName => "GetGroups";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["groups"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new GetGroupsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var groups = GetSheetsQueryHandler.InLogOrder(document, document.Groups.ToDictionary(group => group.Id))
            .Select(group => new GroupEntry(group.Id, group.Name, group.Rigid, group.Members,
                [.. group.Members.Select(member => GroupResults.Find(document, member) is null ? GroupResults.Body(document, member)?.Handle.Id : null)],
                group.Joints))
            .ToList();
        return Task.FromResult(QueryHandlerResult.Success(new GroupsInfo(groups)));
    }
}
