using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0812 item 1 (row S5.5, TASK-1634): the command that puts an electric part in the project. The part takes the id of the command.
public sealed class AddComponentCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddComponent";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["name"] = new("string", Required: true),
        ["sheetId"] = new("guid", Required: true),
        ["bodyId"] = new("guid"),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = ComponentResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddComponentCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["name"] = add.ComponentName,
            ["sheetId"] = add.SheetId,
            ["bodyId"] = add.BodyId,
        };
    }

    public Command Create(CommandInput input) => new AddComponentCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ComponentName = (string)input.Parameters["name"]!,
        SheetId = (Guid)input.Parameters["sheetId"]!,
        BodyId = input.Parameters.GetValueOrDefault("bodyId") as Guid?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((AddComponentCommand)command, document));

    private static CommandHandlerResult Result(AddComponentCommand add, Document document)
    {
        // The component takes the identifier of its command, as a data sheet does.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return MechanicsResults.Failure(DiagnosticCodes.ComponentIdInUse, $"The log holds a command with the id '{add.CommandId}', and a component takes the id of its command.");
        if ((ComponentResults.NameFault(add.ComponentName) ?? ComponentResults.SheetFault(document, add.SheetId)) is { } fault)
            return fault;
        var (origin, refusal) = ComponentResults.Body(document, add.BodyId);
        return refusal ?? MechanicsResults.Success("componentId", RecordChange.Created(new ComponentRecord(add.CommandId, add.ComponentName, add.SheetId, origin, [])));
    }
}
