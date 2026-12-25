using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0298 item 2 (row B1.1, TASK-0659): the removal of the function of a gap.
public sealed class RemoveFitCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveFit";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema> { ["fitId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => FitResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(StringComparer.Ordinal) { ["fitId"] = ((RemoveFitCommand)command).FitId };

    public Command Create(CommandInput input) => new RemoveFitCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        FitId = (Guid)input.Parameters["fitId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var id = ((RemoveFitCommand)command).FitId;
        return Task.FromResult(document.FindRecord(typeof(FitRecord), id) is null
            ? FitResults.NotFound(id)
            : FitResults.Success(RecordChange.Removed<FitRecord>(id)));
    }
}
