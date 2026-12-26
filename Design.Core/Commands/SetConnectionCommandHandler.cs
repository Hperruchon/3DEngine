using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0813 item 6 (row S5.6, TASK-1635).
public sealed class SetConnectionCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetConnection";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["connectionId"] = new("guid", Required: true),
        ["carrier"] = new("string", Required: true),
        ["wireSheetId"] = new("guid"),
        ["lengthMillimetres"] = new("string"),
        ["connectionName"] = new("string"),
        ["color"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = WiringResults.ConnectionOutputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var wiring = (SetConnectionCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["connectionId"] = wiring.ConnectionId,
            ["carrier"] = wiring.Carrier,
            ["wireSheetId"] = wiring.WireSheetId,
            ["lengthMillimetres"] = wiring.LengthMillimetres,
            ["connectionName"] = wiring.ConnectionName,
            ["color"] = wiring.Color,
        };
    }

    public Command Create(CommandInput input) => new SetConnectionCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ConnectionId = (Guid)input.Parameters["connectionId"]!,
        Carrier = (string)input.Parameters["carrier"]!,
        WireSheetId = input.Parameters.GetValueOrDefault("wireSheetId") as Guid?,
        LengthMillimetres = input.Parameters.GetValueOrDefault("lengthMillimetres") as string,
        ConnectionName = input.Parameters.GetValueOrDefault("connectionName") as string,
        Color = input.Parameters.GetValueOrDefault("color") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(WiringResults.Set((SetConnectionCommand)command, document));
}
