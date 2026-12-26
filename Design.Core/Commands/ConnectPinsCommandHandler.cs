using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0813 item 4 (row S5.6, TASK-1635).
public sealed class ConnectPinsCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "ConnectPins";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["componentA"] = new("guid", Required: true),
        ["pinA"] = new("string", Required: true),
        ["componentB"] = new("guid", Required: true),
        ["pinB"] = new("string", Required: true),
        ["carrier"] = new("string"),
        ["wireSheetId"] = new("guid"),
        ["lengthMillimetres"] = new("string"),
        ["connectionName"] = new("string"),
        ["color"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = WiringResults.ConnectionOutputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var wiring = (ConnectPinsCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["componentA"] = wiring.ComponentA,
            ["pinA"] = wiring.PinA,
            ["componentB"] = wiring.ComponentB,
            ["pinB"] = wiring.PinB,
            ["carrier"] = wiring.Carrier,
            ["wireSheetId"] = wiring.WireSheetId,
            ["lengthMillimetres"] = wiring.LengthMillimetres,
            ["connectionName"] = wiring.ConnectionName,
            ["color"] = wiring.Color,
        };
    }

    public Command Create(CommandInput input) => new ConnectPinsCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ComponentA = (Guid)input.Parameters["componentA"]!,
        PinA = (string)input.Parameters["pinA"]!,
        ComponentB = (Guid)input.Parameters["componentB"]!,
        PinB = (string)input.Parameters["pinB"]!,
        Carrier = input.Parameters.GetValueOrDefault("carrier") as string,
        WireSheetId = input.Parameters.GetValueOrDefault("wireSheetId") as Guid?,
        LengthMillimetres = input.Parameters.GetValueOrDefault("lengthMillimetres") as string,
        ConnectionName = input.Parameters.GetValueOrDefault("connectionName") as string,
        Color = input.Parameters.GetValueOrDefault("color") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(WiringResults.Connect((ConnectPinsCommand)command, document));
}
