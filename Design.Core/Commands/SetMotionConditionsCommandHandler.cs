using Design.Contracts;
using Design.Core.Mechanics;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0854 item 1 (row S6.1, TASK-1700): the command that gives the conditions of the motions.
public sealed class SetMotionConditionsCommandHandler : ICommandHandler, ICommandEncoder
{
    // The strongest weight that the tool accepts: ten times the one of the Earth. A larger number is a wrong unit.
    private const double MostGravity = 100;

    private const double MostFriction = 10;

    public string CommandName => "SetMotionConditions";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["gravity"] = new("number", Required: true, Unit: UnitKinds.Acceleration),
        ["frictionLow"] = new("number", Required: true, Unit: UnitKinds.Ratio),
        ["frictionHigh"] = new("number", Required: true, Unit: UnitKinds.Ratio),
        ["acceptedDelay"] = new("number", Unit: UnitKinds.Time),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetMotionConditionsCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["gravity"] = set.Gravity,
            ["frictionLow"] = set.FrictionLow,
            ["frictionHigh"] = set.FrictionHigh,
            ["acceptedDelay"] = set.AcceptedDelay,
        };
    }

    public Command Create(CommandInput input) => new SetMotionConditionsCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        Gravity = (double)input.Parameters["gravity"]!,
        FrictionLow = (double)input.Parameters["frictionLow"]!,
        FrictionHigh = (double)input.Parameters["frictionHigh"]!,
        AcceptedDelay = input.Parameters.GetValueOrDefault("acceptedDelay") as double?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetMotionConditionsCommand)command, document));

    private static CommandHandlerResult Result(SetMotionConditionsCommand set, Document document)
    {
        if (!(set.Gravity > 0 && set.Gravity <= MostGravity))
            return Invalid($"The gravity is {set.Gravity} m/s2. Use a number above 0 and at most {MostGravity}. On the Earth it is 9.81.");
        // The sheets give the range of the friction. A condition can only make that range wider, so it never hides a weak contact.
        if (!(set.FrictionLow > 0 && set.FrictionLow <= 1))
            return Invalid($"The factor of the lowest friction is {set.FrictionLow}. Use a number above 0 and at most 1.");
        if (!(set.FrictionHigh >= 1 && set.FrictionHigh <= MostFriction))
            return Invalid($"The factor of the highest friction is {set.FrictionHigh}. Use a number from 1 to {MostFriction}.");
        if (set.AcceptedDelay is { } delay && !(double.IsFinite(delay) && delay >= 0))
            return Invalid($"The accepted delay is {delay} s. Use 0 or more, or give no delay.");

        var before = MotionConditions.Of(document);
        var after = new MotionConditionsRecord(set.Gravity, set.FrictionLow, set.FrictionHigh, set.AcceptedDelay);
        return before == after
            ? Invalid("The project already has these conditions, so the command changes nothing.")
            : CommandHandlerResult.Success(Contracts.Outputs.Empty, changes: [before is null ? RecordChange.Created(after) : RecordChange.Changed(after)]);
    }

    private static CommandHandlerResult Invalid(string message)
        => MechanicsResults.Failure(DiagnosticCodes.MotionConditionsInvalid, message + " (ADR-0854 item 1)");
}
