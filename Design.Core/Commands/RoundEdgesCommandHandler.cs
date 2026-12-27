using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0304 (row B3.2, TASK-0666): the command of a round. EdgeCutHandler applies it.
public sealed class RoundEdgesCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RoundEdges";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["edges"] = new("string", Required: true),
            ["radius"] = new("number", Required: true, Unit: UnitKinds.Length, AtLeast: CutSection.LeastSize),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (RoundEdgesCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["edges"] = typed.Edges,
            ["radius"] = typed.Radius,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new RoundEdgesCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        Edges = (string)input.Parameters["edges"]!,
        Radius = (double)input.Parameters["radius"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var round = (RoundEdgesCommand)command;
        return EdgeCutHandler.Handle(round, round.BodyId, round.Edges, round.Radius, radius => new RoundSection(radius), "round", document, backend);
    }
}
