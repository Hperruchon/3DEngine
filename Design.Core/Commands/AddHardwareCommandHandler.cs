using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0876 item 2 (row B11.4, TASK-1737): the command that adds a piece of hardware.
public sealed class AddHardwareCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddHardware";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = HardwareResults.Fields;

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["hardwareId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => HardwareResults.Encode(((AddHardwareCommand)command).Hardware);

    public Command Create(CommandInput input) => new AddHardwareCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        Hardware = HardwareResults.Read(input.CommandId, input.Parameters),
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((AddHardwareCommand)command, document));

    private static CommandHandlerResult Result(AddHardwareCommand add, Document document)
    {
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return MechanicsResults.Failure(DiagnosticCodes.HardwareIdInUse, $"The log holds a command with the id '{add.CommandId}', and a piece of hardware takes the id of its command.");
        var (hardware, refusal) = HardwareResults.Checked(document, add.Hardware with { Id = add.CommandId });
        return refusal ?? MechanicsResults.Success("hardwareId", RecordChange.Created(hardware!));
    }
}
