using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Strength;
using Design.Core.Analysis;
using Design.Core.Commands;

namespace Design.Core.Queries;

// ADR-0814 item 4 (row B5.6, TASK-1639). The immediate form and the long form copy the same things and do the same work, so they give the same words.
public sealed class CheckCatchQueryHandler : IQueryHandler, ISplitQueryHandler, ICalculationHandler
{
    public string QueryName => "CheckCatch";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["strengthCheckId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["verdict"] = new("string"),
        ["lines"] = new("array"),
        ["unverified"] = new("array"),
        ["notCounted"] = new("array"),
    };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckCatchQuery { QueryId = input.QueryId, StrengthCheckId = (Guid)input.Parameters["strengthCheckId"]! };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct) => SplitQuery.Whole(this, query, document, backend, ct);

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var (_, work, error) = Prepare((CheckCatchQuery)query, document, backend, ct);
        return error is not null ? SplitQuery.Done(QueryHandlerResult.Failure(error)) : token => QueryHandlerResult.Success(work!(token));
    }

    CalculationStart ICalculationHandler.Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var check = (CheckCatchQuery)query;
        var (reading, work, error) = Prepare(check, document, backend, ct);
        return error is not null
            ? new(null, error)
            : new(new(reading!.Key(), $"strength-{check.StrengthCheckId:N}", (_, token) => CatchAnswer.Kept(work!(token))), null);
    }

    private static (CatchReading? Reading, Func<CancellationToken, CatchCheckInfo>? Work, ErrorDetail? Error) Prepare(
        CheckCatchQuery query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        if (StrengthCheckResults.Find(document, query.StrengthCheckId) is not { Kind: StrengthCheckRecord.Catch } check)
            return (null, null, new(DiagnosticCodes.StrengthNotFound, $"No question about a catch with id '{query.StrengthCheckId}' exists in the document."));
        var (lid, box) = (StrengthCheckResults.BodyOf(document, check.BodyId), check.OtherBodyId is { } other ? StrengthCheckResults.BodyOf(document, other) : null);
        var reading = CatchReading.Of(document, check, lid, box);
        if (lid is null || box is null)
            return (reading, token => CatchAnswer.Of(reading, null, token), null);

        var solids = new List<Design.Kernel.KernelSolid>();
        foreach (var body in new[] { lid, box })
        {
            var (solid, error) = MeasureTarget.SolidOf(document, body.Handle.Id);
            if (solid is null)
                return (null, null, error);
            if (solid.Polygons.Count > CheckInterferenceQueryHandler.PieceLimit)
                return (null, null, new(DiagnosticCodes.CheckWorkLimit,
                    $"The body '{body.Handle.Id}' has {solid.Polygons.Count} pieces, above the limit of {CheckInterferenceQueryHandler.PieceLimit}. Give a body with fewer facets."));
            solids.Add(solid);
        }

        // With a process on one part, the made gap decides, and not the drawn one.
        var (lidMade, boxMade) = (MadePart.Of(document, lid, null), MadePart.Of(document, box, null));
        var gaps = lidMade.ProcessId is null && boxMade.ProcessId is null
            ? new CheckFitsQueryHandler().Begin(new CheckFitsQuery { QueryId = query.QueryId }, document, backend, ct)
            : new CheckMakingQueryHandler().Begin(new CheckMakingQuery { QueryId = query.QueryId, BodyIds = $"{lid.Handle.Id},{box.Handle.Id}" }, document, backend, ct);
        var parts = new CatchParts(solids[0], solids[1], lidMade, boxMade, gaps);
        return (reading, token => CatchAnswer.Of(reading, parts, token), null);
    }
}
