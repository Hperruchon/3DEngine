using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;

namespace Design.Core.Commands;

// ADR-0604 item 3 (row B2.1, TASK-1205): the shared parts of the commands of a data sheet.
internal static class DataSheetResults
{
    public static IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["sheetId"] = new("guid") };

    public static IReadOnlyCollection<DataSheetRecord> All(IDocumentView document) => document.Records<DataSheetRecord>();

    public static DataSheetRecord? Find(Document document, Guid id) => (DataSheetRecord?)document.FindRecord(typeof(DataSheetRecord), id);

    public static CommandHandlerResult Success(RecordChange change)
        => CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["sheetId"] = change.Id }), changes: [change]);

    public static CommandHandlerResult Failure(string code, string message) => CommandHandlerResult.Failure(new ErrorDetail(code, message));

    public static CommandHandlerResult NotFound(Guid id) => Failure(DiagnosticCodes.DataNotFound, $"The project has no data sheet with the id '{id}'.");
}
