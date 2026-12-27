using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

/// <summary>Section 8 of forme-libre: the crease of edges of the cage. FreeFormEdit holds the checks (ADR-0879).</summary>
public sealed class SetCageCreaseCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetCageCrease";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["featureId"] = new("guid", Required: true),
        ["edges"] = new("string", Required: true),
        ["crease"] = new("integer", Required: true, Unit: UnitKinds.Count),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>
    {
        ["featureId"] = new("guid"),
    };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetCageCreaseCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["featureId"] = typed.FeatureId,
            ["edges"] = typed.Edges,
            ["crease"] = typed.Crease,
        };
    }

    public Command Create(CommandInput input) => new SetCageCreaseCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        FeatureId = (Guid)input.Parameters["featureId"]!,
        Edges = (string)input.Parameters["edges"]!,
        Crease = (long)input.Parameters["crease"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(FreeFormEdit.Apply(command, document, backend, ((SetCageCreaseCommand)command).FeatureId, ct));
}
