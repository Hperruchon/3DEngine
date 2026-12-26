using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0854 item 3 (row S6.1, TASK-1700): the command that removes a kept trial.
public sealed class RemoveMotionTrialCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveMotionTrial";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema> { ["trialId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["trialId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
        => new Dictionary<string, object?>(StringComparer.Ordinal) { ["trialId"] = ((RemoveMotionTrialCommand)command).TrialId };

    public Command Create(CommandInput input) => new RemoveMotionTrialCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        TrialId = (Guid)input.Parameters["trialId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var id = ((RemoveMotionTrialCommand)command).TrialId;
        return Task.FromResult(document.FindRecord(typeof(MotionTrialRecord), id) is null
            ? MechanicsResults.Failure(DiagnosticCodes.MotionTrialNotFound, $"The project holds no trial {id} (ADR-0854 item 3).")
            : MechanicsResults.Success("trialId", RecordChange.Removed<MotionTrialRecord>(id)));
    }
}
