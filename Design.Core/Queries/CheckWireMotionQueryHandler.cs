using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Wiring;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0414 (row S6.3, TASK-0833). The bodies are read from the Document in the section, and their search runs outside it.
public sealed class CheckWireMotionQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "CheckWireMotion";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["wirePathId"] = new("guid", Required: true),
        ["firstPoint"] = new("integer", Unit: UnitKinds.Count),
        ["freeLength"] = new("number", Unit: UnitKinds.Length),
    };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["verdict"] = new("string"),
        ["sections"] = new("array"),
        ["life"] = new("string"),
    };

    public Query Create(QueryInput input) => new CheckWireMotionQuery
    {
        QueryId = input.QueryId,
        WirePathId = (Guid)input.Parameters["wirePathId"]!,
        FirstPoint = input.Parameters.GetValueOrDefault("firstPoint") as long?,
        FreeLength = input.Parameters.GetValueOrDefault("freeLength") as double?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct) => SplitQuery.Whole(this, query, document, backend, ct);

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var asked = (CheckWireMotionQuery)query;
        if (WirePathResults.Paths(document).FirstOrDefault(path => path.Id == asked.WirePathId) is not { } path)
            return SplitQuery.Done(QueryHandlerResult.Failure(WirePathResults.NotFound(asked.WirePathId).Error!));
        if (asked.FreeLength is { } length && !(length > 0 && length <= WiringResults.LongestMillimetres))
            return Invalid($"The free length of a wire is a number above 0 and at most {WiringResults.LongestMillimetres}, in millimetres.");
        var sections = WireSection.Moving(document, path, asked.FirstPoint);
        if (asked.FirstPoint is not null && sections.Count == 0)
            return Invalid("No joint moves the wire after this clamp.");
        if (asked.FreeLength is not null && sections.Count != 1)
            return Invalid("A free length is for one section of the wire. Give the point of its first clamp.");

        WireMotion motion = new(document, backend, path, sections, asked.FreeLength);
        return token =>
        {
            var answers = motion.Judge(token);
            return QueryHandlerResult.Success(new WireMotionInfo(Verdicts.Token(Verdicts.Worst([.. answers.Select(answer => Verdicts.Of(answer.Verdict))])), answers, "unknown"));
        };
    }

    private static Func<CancellationToken, QueryHandlerResult> Invalid(string message) => SplitQuery.Done(QueryHandlerResult.Failure(WirePathResults.Invalid(message).Error!));
}
