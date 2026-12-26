using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0813 item 6 (row S5.6, TASK-1635).
public sealed class DisconnectPinsCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "DisconnectPins";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["connectionId"] = new("guid", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = WiringResults.RemovedOutputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var wiring = (DisconnectPinsCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["connectionId"] = wiring.ConnectionId,
        };
    }

    public Command Create(CommandInput input) => new DisconnectPinsCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ConnectionId = (Guid)input.Parameters["connectionId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(WiringResults.Disconnect((DisconnectPinsCommand)command, document));
}
