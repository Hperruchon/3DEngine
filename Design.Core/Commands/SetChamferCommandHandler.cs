using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0609 item 1 (row B3.5, TASK-1214): the command of the change of a chamfer. EdgeCutChange applies it.
public sealed class SetChamferCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetChamfer";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["chamferId"] = new("guid", Required: true),
            ["edges"] = new("string", Required: true),
            ["size"] = new("number", Required: true, Unit: UnitKinds.Length, AtLeast: CutSection.LeastSize),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["chamferId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetChamferCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["chamferId"] = typed.ChamferId,
            ["edges"] = typed.Edges,
            ["size"] = typed.Size,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new SetChamferCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ChamferId = (Guid)input.Parameters["chamferId"]!,
        Edges = (string)input.Parameters["edges"]!,
        Size = (double)input.Parameters["size"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var set = (SetChamferCommand)command;
        return EdgeCutChange.Apply(set, set.ChamferId, set.Edges, set.Size, size => new FlatSection(size), "ChamferEdges", "chamferId", document, backend);
    }
}
