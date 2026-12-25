using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Features;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0609 items 3 and 4 (row B3.5, TASK-1214): take one step out of the body that it changes. The step class says if the step can leave
// (ShapeStep.Removable), so a new kind of step needs no line here.
public sealed class RemoveFeatureCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveFeature";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["featureId"] = new("guid", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["featureId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(StringComparer.Ordinal) { ["featureId"] = ((RemoveFeatureCommand)command).FeatureId };

    // Per ADR-0016.
    public Command Create(CommandInput input) => new RemoveFeatureCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        FeatureId = (Guid)input.Parameters["featureId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var id = ((RemoveFeatureCommand)command).FeatureId;
        var list = FeatureList.Of(document);

        // A step that is out already is not found below: it is not in effect.
        if (list.Step(id) is { Skips: null, Removable: false } step)
            return Refused($"The {step.Command.Name} '{id}' cannot leave the history alone. {(step.Operands.Count == 0
                ? "It makes the body: remove the body with RemoveBody."
                : "RemoveFeature takes out a step that changes the form of one body in its place.")}");
        if (Reader(document, list, id) is { } reader)
            return Refused($"{reader} names a face of the feature '{id}'. Change it or remove it first.");
        return Task.FromResult(PrimitiveSize.Apply(command, document, backend, id, "step that changes a body", "featureId", PrimitiveSize.Feature));
    }

    // ADR-0609 item 4: the first step or record in effect that names a face of the feature. Without the feature it would point at nothing. A datum
    // and a reference of a sketch name a face of a first step only (DatumResolver), and a first step does not leave.
    private static string? Reader(Document document, FeatureList list, Guid id)
    {
        // A named body that only moved since the feature reads the feature too (ADR-0616 item 3: the hollow of a lid).
        if (list.Steps.FirstOrDefault(command => list.Step(command.CommandId)?.Names.Any(name => Unmoved(name) == id) == true) is { } step)
            return $"The {step.Name} '{step.CommandId}'";
        return FaceReaders.Record(document, face => face.FeatureId == id);

        Guid Unmoved(Guid name)
        {
            while (name != id && list.Step(name) is { Move: not null } move)
                name = move.Operands[0];
            return name;
        }
    }

    private static Task<CommandHandlerResult> Refused(string message)
        => Task.FromResult(PrimitiveSize.Failure(DiagnosticCodes.FeatureNotRemovable, message));
}
