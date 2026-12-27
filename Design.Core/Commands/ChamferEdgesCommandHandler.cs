using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0301 (row B3.1, TASK-0662): the command of a flat chamfer. EdgeCutHandler applies it.
public sealed class ChamferEdgesCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "ChamferEdges";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["edges"] = new("string", Required: true),
            ["size"] = new("number", Required: true, Unit: UnitKinds.Length, AtLeast: CutSection.LeastSize),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (ChamferEdgesCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["edges"] = typed.Edges,
            ["size"] = typed.Size,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new ChamferEdgesCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Edges = (string)input.Parameters["edges"]!,
        Size = (double)input.Parameters["size"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var chamfer = (ChamferEdgesCommand)command;
        return EdgeCutHandler.Handle(chamfer, chamfer.BodyId, chamfer.Edges, chamfer.Size, size => new FlatSection(size), "chamfer", document, backend);
    }
}
