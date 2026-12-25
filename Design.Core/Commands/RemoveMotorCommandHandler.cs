using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0807 item 1 (row S3.2, TASK-1626): the command that removes the motor of a joint.
public sealed class RemoveMotorCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveMotor";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = 
        new Dictionary<string, FieldSchema> { ["motorId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["motorId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var remove = (RemoveMotorCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["motorId"] = remove.MotorId,
        };
    }

    public Command Create(CommandInput input) => new RemoveMotorCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        MotorId = (Guid)input.Parameters["motorId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((RemoveMotorCommand)command, document));

    private static CommandHandlerResult Result(RemoveMotorCommand remove, Document document)
    {
        return document.FindRecord(typeof(MotorRecord), remove.MotorId) is null
            ? MechanicsResults.NoMotor(remove.MotorId)
            : MechanicsResults.Success("motorId", RecordChange.Removed<MotorRecord>(remove.MotorId));
    }
}
