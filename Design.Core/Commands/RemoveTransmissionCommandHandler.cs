using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0807 item 3 (row S3.2, TASK-1626): the command that removes a transmission between two joints.
public sealed class RemoveTransmissionCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveTransmission";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = 
        new Dictionary<string, FieldSchema> { ["transmissionId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["transmissionId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var remove = (RemoveTransmissionCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["transmissionId"] = remove.TransmissionId,
        };
    }

    public Command Create(CommandInput input) => new RemoveTransmissionCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        TransmissionId = (Guid)input.Parameters["transmissionId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((RemoveTransmissionCommand)command, document));

    private static CommandHandlerResult Result(RemoveTransmissionCommand remove, Document document)
    {
        return document.FindRecord(typeof(TransmissionRecord), remove.TransmissionId) is null
            ? MechanicsResults.NoTransmission(remove.TransmissionId)
            : MechanicsResults.Success("transmissionId", RecordChange.Removed<TransmissionRecord>(remove.TransmissionId));
    }
}
