using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0876 item 2 (row B11.4, TASK-1737): the command that removes a piece of hardware.
public sealed class RemoveHardwareCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveHardware";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = 
        new Dictionary<string, FieldSchema> { ["hardwareId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["hardwareId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var remove = (RemoveHardwareCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["hardwareId"] = remove.HardwareId,
        };
    }

    public Command Create(CommandInput input) => new RemoveHardwareCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        HardwareId = (Guid)input.Parameters["hardwareId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((RemoveHardwareCommand)command, document));

    private static CommandHandlerResult Result(RemoveHardwareCommand remove, Document document)
    {
        if (FasteningResults.Owner(document, remove.HardwareId) is { } fastening)
            return FasteningResults.Invalid($"The piece is in the fixing '{fastening.Id}'. Remove the fixing first (ADR-0881 item 5).");
        return document.FindRecord(typeof(HardwareRecord), remove.HardwareId) is null
            ? HardwareResults.NotFound(remove.HardwareId)
            : MechanicsResults.Success("hardwareId", RecordChange.Removed<HardwareRecord>(remove.HardwareId));
    }
}
