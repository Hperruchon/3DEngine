using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Wiring;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0834 items 5 to 7 (row S5.14, TASK-1670).
public sealed class CheckWirePathQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "CheckWirePath";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["wirePathId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["verdict"] = new("string"), ["findings"] = new("array"), ["freeDistance"] = new("number", Unit: UnitKinds.Length), ["nearestBodyId"] = new("guid"), ["inputs"] = new("array"),
    };

    public Query Create(QueryInput input) => new CheckWirePathQuery { QueryId = input.QueryId, WirePathId = (Guid)input.Parameters["wirePathId"]! };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct) => SplitQuery.Whole(this, query, document, backend, ct);

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var id = ((CheckWirePathQuery)query).WirePathId;
        if (WirePathResults.Paths(document).FirstOrDefault(path => path.Id == id) is not { } path)
            return SplitQuery.Done(QueryHandlerResult.Failure(WirePathResults.NotFound(id).Error!));
        var parts = ElectricNets.Of(document).Parts;
        HashSet<ElectricInput> inputs = [];
        WireClearance clearance = new(document, backend, path, parts, inputs);
        inputs.UnionWith(CheckPlugAccessQueryHandler.RoughShapes(document, parts, []));
        return token =>
        {
            var (findings, free, nearest) = clearance.Judge(token);
            // A number that a person supposed is not enough for "good".
            var word = findings.Count > 0 ? Verdicts.Worst([.. findings.Select(finding => Verdicts.Of(finding.Verdict))]) : inputs.Count > 0 ? Verdict.Depends : Verdict.Good;
            return QueryHandlerResult.Success(new WirePathCheckInfo(Verdicts.Token(word), findings, free, nearest, [.. inputs]));
        };
    }
}
