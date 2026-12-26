using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0810 item 1 (row S7.5, TASK-1632): the command that removes the floor of the project.
public sealed class RemoveFloorCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveFloor";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        return new Dictionary<string, object?>(StringComparer.Ordinal);
    }

    public Command Create(CommandInput input) => new RemoveFloorCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result(document));

    private static CommandHandlerResult Result(Document document)
        => FloorResults.Of(document) is null
            ? MechanicsResults.Failure(DiagnosticCodes.FloorNotFound, "The project has no floor (ADR-0810 item 1).")
            : CommandHandlerResult.Success(Contracts.Outputs.Empty, changes: [RecordChange.Removed<FloorRecord>(FloorRecord.Only)]);
}
