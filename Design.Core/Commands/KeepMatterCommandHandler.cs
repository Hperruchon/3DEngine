using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

/// <summary>Section 8 of forme-libre: the matter that stays around a cut or a hole of a free form. FreeFormEdit holds the checks (ADR-0879).</summary>
public sealed class KeepMatterCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "KeepMatter";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["featureId"] = new("guid", Required: true),
        ["stepId"] = new("guid", Required: true),
        ["thickness"] = new("number", Required: true, Unit: UnitKinds.Length, AtLeast: 0),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>
    {
        ["featureId"] = new("guid"),
    };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (KeepMatterCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["featureId"] = typed.FeatureId,
            ["stepId"] = typed.StepId,
            ["thickness"] = typed.Thickness,
        };
    }

    public Command Create(CommandInput input) => new KeepMatterCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        FeatureId = (Guid)input.Parameters["featureId"]!,
        StepId = (Guid)input.Parameters["stepId"]!,
        Thickness = (double)input.Parameters["thickness"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(FreeFormEdit.Apply(command, document, backend, ((KeepMatterCommand)command).FeatureId, ct));
}
