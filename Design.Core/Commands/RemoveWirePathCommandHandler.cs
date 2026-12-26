using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0834 item 2 (row S5.13, TASK-1669).
public sealed class RemoveWirePathCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveWirePath";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["wirePathId"] = new("guid", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = WirePathResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var wiring = (RemoveWirePathCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["wirePathId"] = wiring.WirePathId,
        };
    }

    public Command Create(CommandInput input) => new RemoveWirePathCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        WirePathId = (Guid)input.Parameters["wirePathId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(WirePathResults.Remove((RemoveWirePathCommand)command, document));
}
