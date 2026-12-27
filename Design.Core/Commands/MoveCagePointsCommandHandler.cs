using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

/// <summary>Section 8 of forme-libre: the points of the cage move together, in mm. FreeFormEdit holds the checks (ADR-0879).</summary>
public sealed class MoveCagePointsCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "MoveCagePoints";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["featureId"] = new("guid", Required: true),
        ["points"] = new("string", Required: true),
        ["dx"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["dy"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["dz"] = new("number", Required: true, Unit: UnitKinds.Length),
        ["mirror"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>
    {
        ["featureId"] = new("guid"),
    };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (MoveCagePointsCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["featureId"] = typed.FeatureId,
            ["points"] = typed.Points,
            ["dx"] = typed.Dx,
            ["dy"] = typed.Dy,
            ["dz"] = typed.Dz,
            ["mirror"] = typed.Mirror,
        };
    }

    public Command Create(CommandInput input) => new MoveCagePointsCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        FeatureId = (Guid)input.Parameters["featureId"]!,
        Points = (string)input.Parameters["points"]!,
        Dx = (double)input.Parameters["dx"]!,
        Dy = (double)input.Parameters["dy"]!,
        Dz = (double)input.Parameters["dz"]!,
        Mirror = input.Parameters.GetValueOrDefault("mirror") as string ?? "",
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(FreeFormEdit.Apply(command, document, backend, ((MoveCagePointsCommand)command).FeatureId, ct));
}
