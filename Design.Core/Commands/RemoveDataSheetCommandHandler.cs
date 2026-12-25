using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Making;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0604 item 3 (row B2.1, TASK-1205): the removal of a data sheet.
public sealed class RemoveDataSheetCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveDataSheet";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["sheetId"] = new("guid", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => DataSheetResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (RemoveDataSheetCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["sheetId"] = typed.SheetId,
        };
    }

    public Command Create(CommandInput input) => new RemoveDataSheetCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SheetId = (Guid)input.Parameters["sheetId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((RemoveDataSheetCommand)command, document));

    private static CommandHandlerResult Result(RemoveDataSheetCommand remove, Document document)
    {
        if (DataSheetResults.Find(document, remove.SheetId) is null)
            return DataSheetResults.NotFound(remove.SheetId);
        if (MechanicsResults.UserOf(document, remove.SheetId) is { } part)
            return DataSheetResults.Failure(DiagnosticCodes.DataInUse, $"The {part.Kind} '{part.Id}' has the data sheet '{remove.SheetId}'.");
        return ((IDocumentView)document).Records<MakingRecord>().FirstOrDefault(making => making.MaterialId == remove.SheetId || making.ProcessId == remove.SheetId) is { } user
            ? DataSheetResults.Failure(DiagnosticCodes.DataInUse, $"The body with the origin '{user.BodyId}' has the data sheet '{remove.SheetId}' as its {(user.MaterialId == remove.SheetId ? DataSheetRecord.Material : DataSheetRecord.Process)}.")
            : DataSheetResults.Success(RecordChange.Removed<DataSheetRecord>(remove.SheetId));
    }
}
