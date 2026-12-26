using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0812 item 1 (row S5.5, TASK-1634): the command that removes a component. Its body and its motor stay.
public sealed class RemoveComponentCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveComponent";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["componentId"] = new("guid", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = ComponentResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var remove = (RemoveComponentCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["componentId"] = remove.ComponentId,
        };
    }

    public Command Create(CommandInput input) => new RemoveComponentCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ComponentId = (Guid)input.Parameters["componentId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((RemoveComponentCommand)command, document));

    private static CommandHandlerResult Result(RemoveComponentCommand remove, Document document)
    {
        return ComponentResults.Find(document, remove.ComponentId) is null
            ? ComponentResults.NotFound(remove.ComponentId)
            : MechanicsResults.Success("componentId", RecordChange.Removed<ComponentRecord>(remove.ComponentId));
    }
}
