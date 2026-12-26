using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0812 item 4 (row S5.5, TASK-1634): the command that gives a component its body, or takes it away when bodyId is absent.
public sealed class SetComponentBodyCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetComponentBody";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["componentId"] = new("guid", Required: true),
        ["bodyId"] = new("guid"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = ComponentResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetComponentBodyCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["componentId"] = set.ComponentId,
            ["bodyId"] = set.BodyId,
        };
    }

    public Command Create(CommandInput input) => new SetComponentBodyCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ComponentId = (Guid)input.Parameters["componentId"]!,
        BodyId = input.Parameters.GetValueOrDefault("bodyId") as Guid?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetComponentBodyCommand)command, document));

    private static CommandHandlerResult Result(SetComponentBodyCommand set, Document document)
    {
        if (ComponentResults.Find(document, set.ComponentId) is not { } before)
            return ComponentResults.NotFound(set.ComponentId);
        var (origin, refusal) = ComponentResults.Body(document, set.BodyId);
        return refusal ?? (before.BodyId == origin ? ComponentResults.NothingChanges(before.Id) : ComponentResults.Changed(before with { BodyId = origin }));
    }
}
