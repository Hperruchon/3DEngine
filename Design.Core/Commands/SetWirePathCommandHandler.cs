using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0834 item 2 (row S5.13, TASK-1669).
public sealed class SetWirePathCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetWirePath";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["connectionIds"] = new("string", Required: true),
        ["points"] = new("string", Required: true),
        ["bendRadius"] = new("string"),
        ["slack"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = WirePathResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var wiring = (SetWirePathCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["connectionIds"] = wiring.ConnectionIds,
            ["points"] = wiring.Points,
            ["bendRadius"] = wiring.BendRadius,
            ["slack"] = wiring.Slack,
        };
    }

    public Command Create(CommandInput input) => new SetWirePathCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ConnectionIds = (string)input.Parameters["connectionIds"]!,
        Points = (string)input.Parameters["points"]!,
        BendRadius = input.Parameters.GetValueOrDefault("bendRadius") as string,
        Slack = input.Parameters.GetValueOrDefault("slack") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(WirePathResults.Set((SetWirePathCommand)command, document));
}
