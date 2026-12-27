using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

/// <summary>Section 8 of forme-libre: the box or the cylinder becomes a free form with a start grid. FreeFormEdit holds the checks (ADR-0879).</summary>
public sealed class FreeBaseCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "FreeBase";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["featureId"] = new("guid", Required: true),
        ["cellsX"] = new("integer", Required: true, Unit: UnitKinds.Count),
        ["cellsY"] = new("integer", Required: true, Unit: UnitKinds.Count),
        ["cellsZ"] = new("integer", Required: true, Unit: UnitKinds.Count),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>
    {
        ["featureId"] = new("guid"),
    };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (FreeBaseCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["featureId"] = typed.FeatureId,
            ["cellsX"] = typed.CellsX,
            ["cellsY"] = typed.CellsY,
            ["cellsZ"] = typed.CellsZ,
        };
    }

    public Command Create(CommandInput input) => new FreeBaseCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        FeatureId = (Guid)input.Parameters["featureId"]!,
        CellsX = (long)input.Parameters["cellsX"]!,
        CellsY = (long)input.Parameters["cellsY"]!,
        CellsZ = (long)input.Parameters["cellsZ"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(FreeFormEdit.Apply(command, document, backend, ((FreeBaseCommand)command).FeatureId, ct));
}
