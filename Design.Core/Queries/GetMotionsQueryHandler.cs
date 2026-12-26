using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Data;

namespace Design.Core.Queries;

// ADR-0808 item 4 (row S3.3, TASK-1627): the query reads the records only, so it gives no error.
public sealed class GetMotionsQueryHandler : IQueryHandler
{
    public string QueryName => "GetMotions";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["motions"] = new("array") };

    public Query Create(QueryInput input) => new GetMotionsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var motions = GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<MotionRecord>().ToDictionary(motion => motion.Id))
            .DistinctBy(motion => motion.Id)
            .Select(motion => new MotionEntry(motion, Missing(document, motion)))
            .ToList();
        return Task.FromResult(QueryHandlerResult.Success(new MotionsInfo(motions)));
    }

    // A joint that lost one of its bodies places nothing, as `unresolved` of GetJoints says, so it is missing too.
    private static bool Gone(Document document, Guid id)
        => JointResults.Find(document, id) is not { } joint || MissesBody(document, joint.ParentBodyId) || MissesBody(document, joint.ChildBodyId);

    private static bool MissesBody(Document document, Guid id) => document.Bodies.All(body => body.Handle.Id != id);

    internal static List<string> Missing(Document document, MotionRecord motion) =>
    [
        .. OrderText.Joints(motion.Orders).Where(joint => Gone(document, joint)).Select(joint => "joint:" + joint),
        .. OrderText.Components(motion.Orders).Where(part => document.FindRecord(typeof(ComponentRecord), part) is null).Select(part => "component:" + part),
        .. motion.HeldBodyIds.Where(body => MotionResults.BodyOf(document, body) is null).Select(body => "body:" + body),
    ];
}
