using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Mechanics;

namespace Design.Core.Queries;

// ADR-0818 (row S7.12, TASK-1648). As for CheckMotion, the section of the session reads the machine and its shapes, and the work after it reads no Document.
public sealed class CheckStanceQueryHandler : IQueryHandler, ICalculationHandler
{
    // Another number makes each kept result out of date.
    private const int Method = 1;

    public string QueryName => "CheckStance";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["verdict"] = new("string"),
        ["lines"] = new("array"),
        ["notCounted"] = new("array"),
        ["selfChecks"] = new("array"),
    };

    public Query Create(QueryInput input) => new CheckStanceQuery { QueryId = input.QueryId, BodyId = (Guid)input.Parameters["bodyId"]! };

    // The short form gives the same answer, and it holds the session until its end.
    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Begin(query, document, backend, ct) is var start && start.Plan is { } plan
            ? QueryHandlerResult.Success(plan.Work((_, _) => ct.ThrowIfCancellationRequested(), ct))
            : QueryHandlerResult.Failure(start.Refusal!));

    public CalculationStart Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var id = ((CheckStanceQuery)query).BodyId;
        if (MotionResults.BodyOf(document, id) is not { } body)
            return new(null, new ErrorDetail(DiagnosticCodes.GeomBodyNotFound, $"No live body with id '{id}' exists in the Document."));

        var reading = StanceReader.Begin(document, backend, body, ct);
        var plan = MotionInputs.Plan(QueryName, Method, reading.Machine, (machine, _, stop) => StanceCheck.Answer(machine, reading, stop));

        // The key of a motion has no shape and no place of a body, and the word needs them.
        plan.Inputs.Add(document.Bodies.Count);
        foreach (var one in document.Bodies)
        {
            var place = Placements.Of(one);
            plan.Inputs.Add(one.Handle.Id.ToString());
            plan.Inputs.Add(one.GeometryKey.ToString());
            plan.Inputs.Add(one.RoleOrPrint);
            foreach (var number in new[] { place.Dx, place.Dy, place.Dz, place.Qw, place.Qx, place.Qy, place.Qz })
                plan.Inputs.Add(number);
        }
        return new(plan with { KeepAs = $"stance-{body.Handle.Id:N}" }, null);
    }
}
