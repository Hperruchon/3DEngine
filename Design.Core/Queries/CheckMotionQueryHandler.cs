using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Mechanics;

namespace Design.Core.Queries;

// ADR-0815 (row S3.6, TASK-1640; ADR-0605): the calculation of one motion. The section of the session reads the machine and copies the shapes for each place. The work after it reads
// no Document, and it stops when its caller stops it.
public sealed class CheckMotionQueryHandler : IQueryHandler, ICalculationHandler
{
    // Another number makes each kept result out of date.
    private const int Method = 10;

    public string QueryName => "CheckMotion";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["motionId"] = new("guid", Required: true),
        ["volts"] = new("number", Unit: UnitKinds.Voltage),
        ["intendedPairs"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["verdict"] = new("string"),
        ["lines"] = new("array"),
        ["notCounted"] = new("array"),
        ["selfChecks"] = new("array"),
    };

    public Query Create(QueryInput input) => new CheckMotionQuery
    {
        QueryId = input.QueryId,
        MotionId = (Guid)input.Parameters["motionId"]!,
        Volts = input.Parameters.GetValueOrDefault("volts") as double?,
        IntendedPairs = input.Parameters.GetValueOrDefault("intendedPairs") as string,
    };

    // The short form gives the same answer, and it holds the session until its end.
    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Begin(query, document, backend, ct) is var start && start.Plan is { } plan
            ? QueryHandlerResult.Success(plan.Work((_, _) => ct.ThrowIfCancellationRequested(), ct))
            : QueryHandlerResult.Failure(start.Refusal!));

    public CalculationStart Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var check = (CheckMotionQuery)query;
        if (((IDocumentView)document).Records<MotionRecord>().FirstOrDefault(motion => motion.Id == check.MotionId) is not { } motion)
            return new(null, MotionResults.NotFound(check.MotionId).Error);

        var reading = MachineReader.Begin(document, backend, motion, ct);
        var orders = MotionOrders.Of(motion.Orders, reading.Joints, reading.Sensors);
        var contact = MotionContact.Begin(document, backend, reading, orders, check.IntendedPairs, ct);
        var ground = MotionGround.Begin(document, backend, reading, check.IntendedPairs, ct);
        var wiring = MotionWiring.Begin(document);
        var plan = MotionInputs.Plan(QueryName, Method, reading, (machine, tell, stop) => MotionCheck.Answer(machine, reading.Motion, orders, check, contact, ground, wiring, tell, stop));

        // MachineReading has no shape and no volts, and the word needs them.
        plan.Inputs.Add(check.Volts);
        plan.Inputs.Add(check.IntendedPairs ?? string.Empty);
        plan.Inputs.Add(document.Bodies.Count);
        foreach (var body in document.Bodies)
        {
            var place = Placements.Of(body);
            plan.Inputs.Add(body.Handle.Id.ToString());
            plan.Inputs.Add(body.GeometryKey.ToString());
            plan.Inputs.Add(body.RoleOrPrint);
            foreach (var number in new[] { place.Dx, place.Dy, place.Dz, place.Qw, place.Qx, place.Qy, place.Qz })
                plan.Inputs.Add(number);
        }

        ground?.AddTo(plan.Inputs);
        plan.Inputs.Add(wiring?.Key ?? string.Empty);
        foreach (var (motor, part) in wiring?.PartOf.OrderBy(one => one.Key) ?? Enumerable.Empty<KeyValuePair<Guid, Guid>>())
            plan.Inputs.Add($"{motor} {part}");
        return new(plan, null);
    }
}
