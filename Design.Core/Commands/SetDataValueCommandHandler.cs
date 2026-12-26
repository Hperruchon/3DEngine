using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Data;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0604 item 3 (row B2.1, TASK-1205): the command that gives a value in place of a value of the text.
public sealed class SetDataValueCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetDataValue";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["sheetId"] = new("guid", Required: true),
            ["key"] = new("string", Required: true),
            ["value"] = new("string"),
            ["low"] = new("string"),
            ["high"] = new("string"),
            ["text"] = new("string"),
            ["unit"] = new("string", Required: true),
            ["condition"] = new("string"),
            ["state"] = new("string", Required: true),
            ["source"] = new("string", Required: true),
            ["date"] = new("string"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => DataSheetResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (SetDataValueCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["sheetId"] = typed.SheetId,
            ["key"] = typed.Key,
            ["value"] = typed.Value,
            ["low"] = typed.Low,
            ["high"] = typed.High,
            ["text"] = typed.Text,
            ["unit"] = typed.Unit,
            ["condition"] = typed.Condition,
            ["state"] = typed.State,
            ["source"] = typed.Source,
            ["date"] = typed.Date,
        };
    }

    public Command Create(CommandInput input) => new SetDataValueCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SheetId = (Guid)input.Parameters["sheetId"]!,
        Key = (string)input.Parameters["key"]!,
        Value = input.Parameters.GetValueOrDefault("value") as string,
        Low = input.Parameters.GetValueOrDefault("low") as string,
        High = input.Parameters.GetValueOrDefault("high") as string,
        Text = input.Parameters.GetValueOrDefault("text") as string,
        Unit = (string)input.Parameters["unit"]!,
        Condition = input.Parameters.GetValueOrDefault("condition") as string,
        State = (string)input.Parameters["state"]!,
        Source = (string)input.Parameters["source"]!,
        Date = input.Parameters.GetValueOrDefault("date") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetDataValueCommand)command, document));

    // Each event of a change carries the typed values, so their number has a limit.
    private const int MostChanges = 100;

    private static CommandHandlerResult Result(SetDataValueCommand set, Document document)
    {
        if (DataSheetResults.Find(document, set.SheetId) is not { } sheet)
            return DataSheetResults.NotFound(set.SheetId);
        var value = new DataValue(set.Key, DataValues.Known(set.Value), DataValues.Known(set.Low), DataValues.Known(set.High), DataValues.Known(set.Text),
            set.Unit, DataValues.Known(set.Condition), set.State, set.Source, DataValues.Known(set.Date));
        var content = DataSheetText.Read(sheet.Text).Sheet!;
        if ((DataValues.Fault(DataKeys.ListOf(sheet.Family, content.Kind), value) ?? ComponentParts.PinMapFault(value.Key, content.Parts)) is { } fault)
            return DataSheetResults.Failure(DiagnosticCodes.DataValueInvalid, $"The key '{value.Key}': {fault} (ADR-0604 item 4).");
        if (sheet.Changes.Contains(value))
            return DataSheetResults.Failure(DiagnosticCodes.DataValueInvalid, $"The data sheet '{sheet.Id}' already has this value of '{value.Key}', so the command changes nothing.");
        List<DataValue> changes = [.. sheet.Changes.Where(other => !DataValues.SamePlace(other, value)), value];
        return changes.Count > MostChanges
            ? DataSheetResults.Failure(DiagnosticCodes.DataValueInvalid, $"The data sheet '{sheet.Id}' has {MostChanges} typed values, and this is the limit.")
            : DataSheetResults.Success(RecordChange.Changed(sheet with { Changes = changes }));
    }
}
