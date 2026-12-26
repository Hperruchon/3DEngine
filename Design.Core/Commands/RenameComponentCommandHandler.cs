using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0812 item 1 (row S5.5, TASK-1634): the command that gives a component another name.
public sealed class RenameComponentCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RenameComponent";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["componentId"] = new("guid", Required: true),
        ["name"] = new("string", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = ComponentResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var rename = (RenameComponentCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["componentId"] = rename.ComponentId,
            ["name"] = rename.ComponentName,
        };
    }

    public Command Create(CommandInput input) => new RenameComponentCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ComponentId = (Guid)input.Parameters["componentId"]!,
        ComponentName = (string)input.Parameters["name"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((RenameComponentCommand)command, document));

    private static CommandHandlerResult Result(RenameComponentCommand rename, Document document)
    {
        if (ComponentResults.Find(document, rename.ComponentId) is not { } before)
            return ComponentResults.NotFound(rename.ComponentId);
        return ComponentResults.NameFault(rename.ComponentName)
            ?? (before.Name == rename.ComponentName ? ComponentResults.NothingChanges(before.Id) : ComponentResults.Changed(before with { Name = rename.ComponentName }));
    }
}
