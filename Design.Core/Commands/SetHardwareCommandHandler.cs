using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0876 item 2 (row B11.4, TASK-1737): the command that changes a piece of hardware.
public sealed class SetHardwareCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetHardware";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>(HardwareResults.Fields) { ["hardwareId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["hardwareId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(HardwareResults.Encode(((SetHardwareCommand)command).Hardware), StringComparer.Ordinal) { ["hardwareId"] = ((SetHardwareCommand)command).Hardware.Id };

    public Command Create(CommandInput input) => new SetHardwareCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        Hardware = HardwareResults.Read((Guid)input.Parameters["hardwareId"]!, input.Parameters),
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetHardwareCommand)command, document));

    private static CommandHandlerResult Result(SetHardwareCommand set, Document document)
    {
        if (document.FindRecord(typeof(HardwareRecord), set.Hardware.Id) is not HardwareRecord before)
            return HardwareResults.NotFound(set.Hardware.Id);
        var (hardware, refusal) = HardwareResults.Checked(document, set.Hardware);
        if (refusal is not null)
            return refusal;
        if (FasteningResults.Owner(document, before.Id) is { } fastening && FasteningResults.Fault(document, fastening, [hardware!]) is { } fault)
            return FasteningResults.Invalid($"The piece is in the fixing '{fastening.Id}'. {fault}");
        return hardware == before
            ? HardwareResults.Invalid($"The hardware '{before.Id}' already has these values, so the command changes nothing (ADR-0876 item 2).")
            : MechanicsResults.Success("hardwareId", RecordChange.Changed(hardware!));
    }
}
