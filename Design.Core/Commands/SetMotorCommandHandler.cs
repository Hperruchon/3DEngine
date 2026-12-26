using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0807 item 1 (row S3.2, TASK-1626): the command that replaces each field of the motor of a joint.
public sealed class SetMotorCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetMotor";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = 
        new Dictionary<string, FieldSchema>(MechanicsResults.MotorFields) { ["motorId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["motorId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetMotorCommand)command;
        var encoded = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["motorId"] = set.MotorId,
            ["jointId"] = set.JointId,
            ["sheetId"] = set.SheetId,
            ["reverse"] = set.Reverse,
        };
        if (set.ComponentId is { } component)
            encoded["componentId"] = component;
        return encoded;
    }

    public Command Create(CommandInput input) => new SetMotorCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        MotorId = (Guid)input.Parameters["motorId"]!,
        JointId = (Guid)input.Parameters["jointId"]!,
        SheetId = (Guid)input.Parameters["sheetId"]!,
        Reverse = input.Parameters.GetValueOrDefault("reverse") is true,
        ComponentId = input.Parameters.GetValueOrDefault("componentId") as Guid?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetMotorCommand)command, document));

    private static CommandHandlerResult Result(SetMotorCommand set, Document document)
    {
        if (document.FindRecord(typeof(MotorRecord), set.MotorId) is not MotorRecord before)
            return MechanicsResults.NoMotor(set.MotorId);
        // ADR-0812 item 3: the link goes away only with the part, so a command that does not name the part cannot make two sheets of one motor.
        var component = set.ComponentId ?? (before.ComponentId is { } part && ComponentResults.Find(document, part) is not null ? part : null);
        var (motor, refusal) = MechanicsResults.Motor(document, set.MotorId, set.JointId, set.SheetId, set.Reverse, component);
        if (refusal is not null)
            return refusal;
        return motor == before
            ? MechanicsResults.Failure(DiagnosticCodes.MotorInvalid, $"The motor '{set.MotorId}' already has these values, so the command changes nothing (ADR-0807 item 1).")
            : MechanicsResults.Success("motorId", RecordChange.Changed(motor!));
    }
}
