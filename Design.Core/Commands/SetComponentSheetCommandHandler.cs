using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0812 item 3 (row S5.5, TASK-1634): the command that gives a component another data sheet. The motor of the component takes the same sheet in the same step.
public sealed class SetComponentSheetCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetComponentSheet";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["componentId"] = new("guid", Required: true),
        ["sheetId"] = new("guid", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = ComponentResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetComponentSheetCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["componentId"] = set.ComponentId,
            ["sheetId"] = set.SheetId,
        };
    }

    public Command Create(CommandInput input) => new SetComponentSheetCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ComponentId = (Guid)input.Parameters["componentId"]!,
        SheetId = (Guid)input.Parameters["sheetId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetComponentSheetCommand)command, document));

    private static CommandHandlerResult Result(SetComponentSheetCommand set, Document document)
    {
        if (ComponentResults.Find(document, set.ComponentId) is not { } before)
            return ComponentResults.NotFound(set.ComponentId);
        var motor = ComponentResults.MotorOf(document, before.Id);
        if ((ComponentResults.SheetFault(document, set.SheetId) ?? (motor is null ? null : MechanicsResults.MotorSheetFault(document, set.SheetId))) is { } fault)
            return fault;
        if (before.SheetId == set.SheetId)
            return ComponentResults.NothingChanges(before.Id);

        // The two records never have two sheets, so a number of the motor has one place.
        List<RecordChange> changes = [RecordChange.Changed(before with { SheetId = set.SheetId })];
        if (motor is not null)
            changes.Add(RecordChange.Changed(motor with { SheetId = set.SheetId }));
        return CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["componentId"] = before.Id }), changes: changes);
    }
}
