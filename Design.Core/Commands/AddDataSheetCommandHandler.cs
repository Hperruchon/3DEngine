using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Data;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0604 item 3 (row B2.1, TASK-1205): the command that copies a data sheet into the project.
public sealed class AddDataSheetCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddDataSheet";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["sheet"] = new("string", Required: true),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => DataSheetResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (AddDataSheetCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["sheet"] = typed.Sheet,
        };
    }

    public Command Create(CommandInput input) => new AddDataSheetCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        Sheet = (string)input.Parameters["sheet"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((AddDataSheetCommand)command, document));

    private static CommandHandlerResult Result(AddDataSheetCommand add, Document document)
    {
        // A data sheet takes the identifier of its command, as a function of a gap does.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return DataSheetResults.Failure(DiagnosticCodes.DataIdInUse, $"The log holds a command with the id '{add.CommandId}', and a data sheet takes the id of its command.");
        var (sheet, code, fault) = DataSheetText.Read(add.Sheet);
        if (sheet is null)
            return DataSheetResults.Failure(code!, fault!);

        foreach (var other in DataSheetResults.All(document))
        {
            if (other.Hash == sheet.Hash)
                return DataSheetResults.Failure(DiagnosticCodes.DataSheetInvalid, $"The project already holds this data sheet, with the id '{other.Id}' (ADR-0604 item 3).");
            if ((other.Family, other.Key, other.Version) == (sheet.Family, sheet.Key, sheet.Version))
                return DataSheetResults.Failure(DiagnosticCodes.DataSheetInvalid,
                    $"The data sheet '{other.Id}' has the same key and the version {other.Version} with another text. A correction has a new version (ADR-0604 item 3).");
        }

        return DataSheetResults.Success(RecordChange.Created(
            new DataSheetRecord(add.CommandId, sheet.Family, sheet.Key, sheet.Version, sheet.Name, sheet.Hash, add.Sheet, [])));
    }
}
