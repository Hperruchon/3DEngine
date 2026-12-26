using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0807 item 1 (row S3.2, TASK-1626): the command that gives the motor of a joint.
public sealed class AddMotorCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddMotor";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = MechanicsResults.MotorFields;

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["motorId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddMotorCommand)command;
        var encoded = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["jointId"] = add.JointId,
            ["sheetId"] = add.SheetId,
            ["reverse"] = add.Reverse,
        };
        if (add.ComponentId is { } component)
            encoded["componentId"] = component;
        return encoded;
    }

    public Command Create(CommandInput input) => new AddMotorCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        JointId = (Guid)input.Parameters["jointId"]!,
        SheetId = (Guid)input.Parameters["sheetId"]!,
        Reverse = input.Parameters.GetValueOrDefault("reverse") is true,
        ComponentId = input.Parameters.GetValueOrDefault("componentId") as Guid?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((AddMotorCommand)command, document));

    private static CommandHandlerResult Result(AddMotorCommand add, Document document)
    {
        // The motor takes the identifier of its command, as a data sheet does.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return MechanicsResults.Failure(DiagnosticCodes.MotorInvalid, $"The log holds a command with the id '{add.CommandId}', and a motor takes the id of its command.");
        var (motor, refusal) = MechanicsResults.Motor(document, add.CommandId, add.JointId, add.SheetId, add.Reverse, add.ComponentId);
        return refusal ?? MechanicsResults.Success("motorId", RecordChange.Created(motor!));
    }
}
