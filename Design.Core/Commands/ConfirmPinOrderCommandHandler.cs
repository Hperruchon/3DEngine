using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0813 item 2 (row S5.6, TASK-1635).
public sealed class ConfirmPinOrderCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "ConfirmPinOrder";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["ownerId"] = new("guid", Required: true),
        ["connectorId"] = new("string"),
        ["method"] = new("string", Required: true),
        ["date"] = new("string", Required: true),
        ["note"] = new("string"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = WiringResults.PinOrderOutputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var wiring = (ConfirmPinOrderCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["ownerId"] = wiring.OwnerId,
            ["connectorId"] = wiring.ConnectorId,
            ["method"] = wiring.Method,
            ["date"] = wiring.Date,
            ["note"] = wiring.Note,
        };
    }

    public Command Create(CommandInput input) => new ConfirmPinOrderCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        OwnerId = (Guid)input.Parameters["ownerId"]!,
        ConnectorId = input.Parameters.GetValueOrDefault("connectorId") as string,
        Method = (string)input.Parameters["method"]!,
        Date = (string)input.Parameters["date"]!,
        Note = input.Parameters.GetValueOrDefault("note") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(PinOrders.Confirm((ConfirmPinOrderCommand)command, document));
}
