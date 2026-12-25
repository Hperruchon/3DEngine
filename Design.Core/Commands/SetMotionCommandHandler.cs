using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0808 item 1 (row S3.3, TASK-1627): the command that replaces each field of a motion.
public sealed class SetMotionCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetMotion";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = 
        new Dictionary<string, FieldSchema>(MotionResults.Fields) { ["motionId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["motionId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetMotionCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["motionId"] = set.MotionId,
            ["name"] = set.MotionName,
            ["orders"] = set.Orders,
            ["heldBodyIds"] = set.HeldBodyIds,
            ["weightX"] = set.WeightX,
            ["weightY"] = set.WeightY,
            ["weightZ"] = set.WeightZ,
            ["acceptedDelay"] = set.AcceptedDelay,
            ["allowedGap"] = set.AllowedGap,
            ["allowedTurn"] = set.AllowedTurn,
        };
    }

    public Command Create(CommandInput input) => new SetMotionCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        MotionId = (Guid)input.Parameters["motionId"]!,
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
        => Task.FromResult(Result((SetMotionCommand)command, document));

    private static CommandHandlerResult Result(SetMotionCommand set, Document document)
    {
        if (document.FindRecord(typeof(MotionRecord), set.MotionId) is not MotionRecord before)
            return MotionResults.NotFound(set.MotionId);
        var (motion, refusal) = MotionResults.Motion(document, set.MotionId, set.MotionName, set.Orders, set.HeldBodyIds, (set.WeightX, set.WeightY, set.WeightZ), set.AcceptedDelay, set.AllowedGap, set.AllowedTurn);
        if (refusal is not null)
            return refusal;
        // Two lists are equal here only when they are the same list, so the list of the held bodies has its own comparison.
        return motion! with { HeldBodyIds = before.HeldBodyIds } == before && motion.HeldBodyIds.SequenceEqual(before.HeldBodyIds)
            ? MotionResults.Invalid($"The motion '{set.MotionId}' already has these values, so the command changes nothing.")
            : MechanicsResults.Success("motionId", RecordChange.Changed(motion));
    }
}
