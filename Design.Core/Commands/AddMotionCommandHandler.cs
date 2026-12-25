using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0808 item 1 (row S3.3, TASK-1627): the command that adds a motion.
public sealed class AddMotionCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddMotion";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = MotionResults.Fields;

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["motionId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddMotionCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["name"] = add.MotionName,
            ["orders"] = add.Orders,
            ["heldBodyIds"] = add.HeldBodyIds,
            ["weightX"] = add.WeightX,
            ["weightY"] = add.WeightY,
            ["weightZ"] = add.WeightZ,
            ["acceptedDelay"] = add.AcceptedDelay,
            ["allowedGap"] = add.AllowedGap,
            ["allowedTurn"] = add.AllowedTurn,
        };
    }

    public Command Create(CommandInput input) => new AddMotionCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        MotionName = (string)input.Parameters["name"]!,
        Orders = (string)input.Parameters["orders"]!,
        HeldBodyIds = (string)input.Parameters["heldBodyIds"]!,
        WeightX = (double)input.Parameters["weightX"]!,
        WeightY = (double)input.Parameters["weightY"]!,
        WeightZ = (double)input.Parameters["weightZ"]!,
        AcceptedDelay = input.Parameters.GetValueOrDefault("acceptedDelay") as double?,
        AllowedGap = input.Parameters.GetValueOrDefault("allowedGap") as double?,
        AllowedTurn = input.Parameters.GetValueOrDefault("allowedTurn") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((AddMotionCommand)command, document));

    private static CommandHandlerResult Result(AddMotionCommand add, Document document)
    {
        // The motion takes the identifier of its command, as a data sheet does.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return MotionResults.Invalid($"The log holds a command with the id '{add.CommandId}', and a motion takes the id of its command.");
        var (motion, refusal) = MotionResults.Motion(document, add.CommandId, add.MotionName, add.Orders, add.HeldBodyIds, (add.WeightX, add.WeightY, add.WeightZ), add.AcceptedDelay, add.AllowedGap, add.AllowedTurn);
        return refusal ?? MechanicsResults.Success("motionId", RecordChange.Created(motion!));
    }
}
