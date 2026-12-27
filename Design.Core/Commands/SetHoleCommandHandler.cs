using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0881 item 2 (row B11.6, TASK-1743). The rebuild is the one of a size of a body (PrimitiveSize).
public sealed class SetHoleCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetHole";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["holeId"] = new("guid", Required: true),
        ["diameter"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["depth"] = new("number", Required: false, Unit: UnitKinds.Length),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["holeId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetHoleCommand)command;
        var parameters = new Dictionary<string, object?>(StringComparer.Ordinal) { ["holeId"] = set.HoleId, ["diameter"] = set.Diameter };
        if (set.Depth is { } depth)
            parameters["depth"] = depth;
        return parameters;
    }

    public Command Create(CommandInput input) => new SetHoleCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        HoleId = (Guid)input.Parameters["holeId"]!,
        Diameter = (double)input.Parameters["diameter"]!,
        Depth = input.Parameters.GetValueOrDefault("depth") as double?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetHoleCommand)command, document, backend));

    private static CommandHandlerResult Result(SetHoleCommand set, Document document, IGeometryBackend backend)
    {
        if (!PrimitiveSize.Valid(set.Diameter) || set.Depth is { } depth && !PrimitiveSize.Valid(depth))
            return MechanicsResults.Failure(DiagnosticCodes.GeomInvalidParam, "The diameter and the depth of a hole must be finite and above zero.");

        // A hole that starts to go through loses its bottom, and a seat of a head can be on it.
        if (set.Depth is null && ShapeSteps.ShapeStepList.Of(Features.FeatureList.Of(document).Creator(set.HoleId))?.Hole is { Depth: not null }
            && FaceReaders.Record(document, face => face.FeatureId == set.HoleId && face.Element == HoleTool.Bottom) is { } reader)
            return MechanicsResults.Failure(DiagnosticCodes.FeatureNotRemovable, $"{reader} names the bottom of the Hole '{set.HoleId}', and a hole with no depth has none. Change it or remove it first.");
        return FasteningResults.Warned(
            PrimitiveSize.Apply(set, document, backend, set.HoleId, "Hole", "holeId", PrimitiveSize.Feature), document, fixing => fixing.CutIds.Contains(set.HoleId));
    }
}
