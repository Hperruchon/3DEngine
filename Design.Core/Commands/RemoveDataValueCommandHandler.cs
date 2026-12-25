using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Data;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0604 item 3 (row B2.1, TASK-1205): the removal of a value that a person gave.
public sealed class RemoveDataValueCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveDataValue";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["sheetId"] = new("guid", Required: true),
            ["key"] = new("string", Required: true),
            ["condition"] = new("string"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => DataSheetResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (RemoveDataValueCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["sheetId"] = typed.SheetId,
            ["key"] = typed.Key,
            ["condition"] = typed.Condition,
        };
    }

    public Command Create(CommandInput input) => new RemoveDataValueCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SheetId = (Guid)input.Parameters["sheetId"]!,
        Key = (string)input.Parameters["key"]!,
        Condition = input.Parameters.GetValueOrDefault("condition") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((RemoveDataValueCommand)command, document));

    private static CommandHandlerResult Result(RemoveDataValueCommand remove, Document document)
    {
        if (DataSheetResults.Find(document, remove.SheetId) is not { } sheet)
            return DataSheetResults.NotFound(remove.SheetId);
        var condition = DataValues.Known(remove.Condition);
        var left = sheet.Changes.Where(value => value.Key != remove.Key || value.Condition != condition).ToList();
        return left.Count == sheet.Changes.Count
            ? DataSheetResults.Failure(DiagnosticCodes.DataNotFound,
                $"The data sheet '{sheet.Id}' has no typed value of '{remove.Key}' {(condition is null ? "with no condition" : $"with the condition '{condition}'")}.")
            : DataSheetResults.Success(RecordChange.Changed(sheet with { Changes = left }));
    }
}
