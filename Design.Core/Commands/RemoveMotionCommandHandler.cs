using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0808 item 1 (row S3.3, TASK-1627): the command that removes a motion.
public sealed class RemoveMotionCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "RemoveMotion";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = 
        new Dictionary<string, FieldSchema> { ["motionId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["motionId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var remove = (RemoveMotionCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["motionId"] = remove.MotionId,
        };
    }

    public Command Create(CommandInput input) => new RemoveMotionCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        MotionId = (Guid)input.Parameters["motionId"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((RemoveMotionCommand)command, document));

    private static CommandHandlerResult Result(RemoveMotionCommand remove, Document document)
    {
        return document.FindRecord(typeof(MotionRecord), remove.MotionId) is null
            ? MotionResults.NotFound(remove.MotionId)
            // A trial without its motion says nothing, so it goes in the same step (ADR-0854).
            : CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["motionId"] = remove.MotionId }), changes:
                [RecordChange.Removed<MotionRecord>(remove.MotionId),
                 .. ((IDocumentView)document).Records<MotionTrialRecord>().Where(trial => trial.MotionId == remove.MotionId).Select(trial => RecordChange.Removed<MotionTrialRecord>(trial.Id))]);
    }
}
