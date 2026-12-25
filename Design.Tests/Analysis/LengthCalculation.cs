using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Persistence;
using Design.Values;

namespace Design.Tests.Analysis;

// The small calculation of the tests of ADR-0605: the length of each live body along X. No program has it.
internal sealed class LengthCalculation : IQueryHandler, ICalculationHandler
{
    internal sealed record LengthQuery : Query
    {
        public override string Name => "TestLength";
        public override int SchemaVersion => 1;
    }

    public const string KeptAs = "test-length";

    // What the work does before its answer: a test waits or throws here.
    public Action<CalculationProgress, CancellationToken> During { get; set; } = (_, _) => { };

    public int Method { get; set; } = 1;

    public bool Keeps { get; init; } = true;

    public string QueryName => "TestLength";
    public int SchemaVersion => 1;
    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();
    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>();

    public Query Create(QueryInput input) => new LengthQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct) => throw new NotSupportedException();

    public CalculationStart Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var geometry = backend.TryGet<IGeometryQuery>()!;
        var lengths = document.Bodies.Select(body => Placements.Box(backend, geometry, body)).Select(box => box.MaxX - box.MinX).ToList();
        if (lengths.Count == 0)
            return new CalculationStart(null, new ErrorDetail("E-GEOM-BODY-NOT-FOUND", "The design has no body."));

        var inputs = new CalculationInputs(QueryName, Method);
        inputs.Add(lengths.Count);
        lengths.ForEach(length => inputs.Add(length));
        return new CalculationStart(new CalculationPlan(inputs, Keeps ? KeptAs : null, (progress, stop) =>
        {
            During(progress, stop);
            return Answer(lengths);
        }), null);
    }

    public static CalculationAnswer Answer(IEnumerable<double> lengths)
        => new([.. lengths.Select((length, index) => new ResultLine($"body {index}", Verdict.Good, null, [new ResultNumber("length", length, "mm")]))])
        {
            NotCounted = ["wear"],
            SelfChecks = [new SelfCheck("sum", true)],
            PointsPerSecond = 120,
            Curves = [new ResultCurve("length", "mm", [.. lengths])],
        };
}
