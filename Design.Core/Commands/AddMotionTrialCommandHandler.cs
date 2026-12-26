using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0854 item 3 (row S6.1, TASK-1700): the command that keeps a trial of a motion.
public sealed class AddMotionTrialCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddMotionTrial";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["name"] = new("string", Required: true),
        ["motionId"] = new("guid", Required: true),
        ["resultKey"] = new("string", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["trialId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddMotionTrialCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["name"] = add.TrialName,
            ["motionId"] = add.MotionId,
            ["resultKey"] = add.ResultKey,
        };
    }

    public Command Create(CommandInput input) => new AddMotionTrialCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        TrialName = (string)input.Parameters["name"]!,
        MotionId = (Guid)input.Parameters["motionId"]!,
        ResultKey = (string)input.Parameters["resultKey"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((AddMotionTrialCommand)command, document));

    private static CommandHandlerResult Result(AddMotionTrialCommand add, Document document)
    {
        // The trial takes the identifier of its command, as a motion does.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return Invalid($"The log holds a command with the id '{add.CommandId}', and a trial takes the id of its command.");
        if (BodyNames.Refusal(add.TrialName) is { } reason)
            return Invalid(reason);
        if (document.FindRecord(typeof(MotionRecord), add.MotionId) is null)
            return MotionResults.NotFound(add.MotionId);
        if (string.IsNullOrWhiteSpace(add.ResultKey))
            return Invalid("The key of the result is empty. Calculate the motion first, then keep its result.");
        var trials = ((IDocumentView)document).Records<MotionTrialRecord>();
        if (trials.Any(trial => trial.MotionId == add.MotionId && trial.ResultKey == add.ResultKey))
            return Invalid("The project already keeps this result as a trial of this motion.");
        return MechanicsResults.Success("trialId", RecordChange.Created(new MotionTrialRecord(add.CommandId, add.TrialName, add.MotionId, add.ResultKey)));
    }

    private static CommandHandlerResult Invalid(string message)
        => MechanicsResults.Failure(DiagnosticCodes.MotionInvalid, message + " (ADR-0854 item 3)");
}
