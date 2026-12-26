using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0813 item 5 (row S5.6, TASK-1635).
public sealed class ConnectPlugsCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "ConnectPlugs";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["componentA"] = new("guid", Required: true),
        ["connectorA"] = new("string", Required: true),
        ["componentB"] = new("guid", Required: true),
        ["connectorB"] = new("string", Required: true),
        ["cableSheetId"] = new("guid", Required: true),
        ["lengthMillimetres"] = new("string"),
        ["connectionName"] = new("string"),
        ["pinMap"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = WiringResults.CableOutputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var wiring = (ConnectPlugsCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["componentA"] = wiring.ComponentA,
            ["connectorA"] = wiring.ConnectorA,
            ["componentB"] = wiring.ComponentB,
            ["connectorB"] = wiring.ConnectorB,
            ["cableSheetId"] = wiring.CableSheetId,
            ["lengthMillimetres"] = wiring.LengthMillimetres,
            ["connectionName"] = wiring.ConnectionName,
            ["pinMap"] = wiring.PinMap,
        };
    }

    public Command Create(CommandInput input) => new ConnectPlugsCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ComponentA = (Guid)input.Parameters["componentA"]!,
        ConnectorA = (string)input.Parameters["connectorA"]!,
        ComponentB = (Guid)input.Parameters["componentB"]!,
        ConnectorB = (string)input.Parameters["connectorB"]!,
        CableSheetId = (Guid)input.Parameters["cableSheetId"]!,
        LengthMillimetres = input.Parameters.GetValueOrDefault("lengthMillimetres") as string,
        ConnectionName = input.Parameters.GetValueOrDefault("connectionName") as string,
        PinMap = input.Parameters.GetValueOrDefault("pinMap") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(CableWires.Connect((ConnectPlugsCommand)command, document));
}
