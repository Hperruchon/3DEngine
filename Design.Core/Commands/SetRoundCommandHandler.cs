using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;
using Design.Core.ShapeSteps;

namespace Design.Core.Commands;

// ADR-0609 item 1 (row B3.5, TASK-1214): the command of the change of a round. EdgeCutChange applies it.
public sealed class SetRoundCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetRound";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["roundId"] = new("guid", Required: true),
            ["edges"] = new("string", Required: true),
            ["radius"] = new("number", Required: true, Unit: UnitKinds.Length, AtLeast: CutSection.LeastSize),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["roundId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetRoundCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["roundId"] = typed.RoundId,
            ["edges"] = typed.Edges,
            ["radius"] = typed.Radius,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new SetRoundCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        RoundId = (Guid)input.Parameters["roundId"]!,
        Edges = (string)input.Parameters["edges"]!,
        Radius = (double)input.Parameters["radius"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var set = (SetRoundCommand)command;
        return EdgeCutChange.Apply(set, set.RoundId, set.Edges, set.Radius, radius => new RoundSection(radius), "RoundEdges", "roundId", document, backend);
    }
}
