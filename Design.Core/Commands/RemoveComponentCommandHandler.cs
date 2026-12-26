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

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>
    {
        ["componentId"] = new("guid"),
        ["connectionIds"] = new("array"), // ADR-0813 item 7, TASK-1635
        ["wirePathIds"] = new("array"), // ADR-0834 item 2, TASK-1669
    };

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
        if (ComponentResults.Find(document, remove.ComponentId) is null)
            return ComponentResults.NotFound(remove.ComponentId);
        var (wires, paths, changes) = WiringResults.OfRemovedComponent(document, remove.ComponentId);
        return CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["componentId"] = remove.ComponentId, ["connectionIds"] = wires.Select(wire => wire.Id).ToList(), ["wirePathIds"] = paths }),
            changes: [.. changes, RecordChange.Removed<ComponentRecord>(remove.ComponentId)]);
    }
}
