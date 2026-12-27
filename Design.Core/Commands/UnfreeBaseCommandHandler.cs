using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

/// <summary>Section 8 of forme-libre: the base is exact again. FreeFormEdit holds the checks (ADR-0879).</summary>
public sealed class UnfreeBaseCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "UnfreeBase";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["featureId"] = new("guid", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>
    {
        ["featureId"] = new("guid"),
    };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (UnfreeBaseCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["featureId"] = typed.FeatureId,
        };
    }

    public Command Create(CommandInput input) => new UnfreeBaseCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        FeatureId = (Guid)input.Parameters["featureId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(FreeFormEdit.Apply(command, document, backend, ((UnfreeBaseCommand)command).FeatureId, ct));
}
