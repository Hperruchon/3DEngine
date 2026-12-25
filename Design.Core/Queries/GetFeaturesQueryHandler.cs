using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.ShapeSteps;

namespace Design.Core.Queries;

// ADR-0054 items 2, 3 and 5. The query reads the feature list and the records of the Document, so it needs no capability
// of the backend and gives no error. The faults stay in the records of the Document (item 3); P8d2 decides their place.
public sealed class GetFeaturesQueryHandler : IQueryHandler
{
    public string QueryName => "GetFeatures";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["features"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new GetFeaturesQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(
        Query query,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct)
    {
        var list = FeatureList.Of(document);
        var features = list.Steps.Where(FeatureList.IsFeature).Select(command => Feature(document, list, command)).ToList();
        return Task.FromResult(QueryHandlerResult.Success(new FeaturesInfo(features)));
    }

    private static FeatureInfo Feature(Document document, FeatureList list, Command command)
    {
        var id = command.CommandId;
        switch (command)
        {
            case CreateDatumCommand create:
            {
                var fault = document.Datums.FirstOrDefault(datum => datum.Id == id)?.Fault;
                return Row([create.FeatureId], null, fault is null ? null : new FeatureFault(fault.Code, fault.Message));
            }

            case CreateSketchCommand create:
            {
                var record = document.Sketches.FirstOrDefault(sketch => sketch.Id == id);
                var references = record?.References ?? [];
                var fault = references.Select(reference => reference.Fault).FirstOrDefault(item => item is not null);
                Guid[] inputs = [create.DatumId, .. references.Select(reference => reference.Target.FeatureId).Distinct()];
                return Row(inputs, null, fault is null ? null : new FeatureFault(fault.Code, fault.Message));
            }

            case PlaceImageCommand place:
                return Row([place.DatumId], null, null);

            default:
            {
                Guid[] inputs = ShapeStepList.Of(command)?.Profile is { } extrude ? [extrude.SketchId] : [.. FeatureList.Operands(command)];
                if (list.Consumer(id) is { } consumer)
                    return Row(inputs, consumer.CommandId, null);
                var fault = document.Bodies.FirstOrDefault(body => body.Handle.Id == id)?.Fault;
                return Row(inputs, null, fault is null ? null : new FeatureFault(fault.Code, fault.Message));
            }
        }

        // ADR-0609 item 3: a step that a RemoveFeature took out is removed, live or consumed. A body with a fault failed first.
        // Item 3: a consumed body is consumed; a body with a fault failed; a datum or a sketch with a fault is unresolved.
        FeatureInfo Row(IReadOnlyList<Guid> inputs, Guid? consumedBy, FeatureFault? fault)
        {
            var step = list.Step(id);
            var state = fault is null && step?.Skips is not null ? Removed
                : consumedBy is not null ? Consumed
                : fault is null ? Correct
                : FeatureList.Creates(command) ? Failed
                : Unresolved;
            return new FeatureInfo(id, command.Name, inputs, consumedBy, state, fault) { Values = Values(list.Creator(id)), Edges = step?.EdgeText, Choices = step?.Choices };
        }
    }

    // ADR-0245 item 6 (phase P12, TASK-0558) and ADR-0609 item 2: the numbers in effect of a box, a cylinder, a chamfer, a round or a row, with the names of
    // the parameters of the command that changes it, in their order; null for each other feature.
    internal static IReadOnlyDictionary<string, double>? Values(Command? creator) => ShapeStepList.Of(creator)?.Sizes;

    public const string Correct = "correct";
    public const string Failed = "failed";
    public const string Consumed = "consumed";
    public const string Unresolved = "unresolved";
    public const string Removed = "removed";
}
