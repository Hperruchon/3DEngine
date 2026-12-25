using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;

namespace Design.Core.Queries;

// ADR-0193 item 7 (phase P11a, TASK-0479). The query reads the records of the joints in the Document, so it needs no capability
// of the backend, gives no error and writes nothing to the log.
public sealed class GetJointsQueryHandler : IQueryHandler
{
    public string QueryName => "GetJoints";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["joints"] = new("array"),
            ["unresolved"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new GetJointsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        // ADR-0235 item 4 (phase P18, TASK-0547): the order of the log, in which a joint of a group has the place of its group.
        var order = Commands.JointTree.LogOrder(document);
        var joints = document.Joints.Where(joint => order.ContainsKey(joint.Id)).OrderBy(joint => order[joint.Id]).ToList();
        // ADR-0259 item 1 (phase P0.223, TASK-0575): a joint whose parent or child is not live is unresolved.
        var live = document.Bodies.Select(body => body.Handle.Id).ToHashSet();
        var unresolved = joints.Where(joint => !live.Contains(joint.ParentBodyId) || !live.Contains(joint.ChildBodyId)).Select(joint => joint.Id).ToList();
        return Task.FromResult(QueryHandlerResult.Success(new JointsInfo(joints) { Unresolved = unresolved }));
    }
}
