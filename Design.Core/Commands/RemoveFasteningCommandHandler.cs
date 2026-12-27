using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0881 item 5 (row B11.6, TASK-1743).
public sealed class RemoveFasteningCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveFastening";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["fasteningId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["fasteningId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(StringComparer.Ordinal) { ["fasteningId"] = ((RemoveFasteningCommand)command).FasteningId };

    public Command Create(CommandInput input) => new RemoveFasteningCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        FasteningId = (Guid)input.Parameters["fasteningId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var id = ((RemoveFasteningCommand)command).FasteningId;
        return Task.FromResult(document.FindRecord(typeof(FasteningRecord), id) is null
            ? FasteningResults.NotFound(id)
            : MechanicsResults.Success("fasteningId", RecordChange.Removed<FasteningRecord>(id)));
    }
}
