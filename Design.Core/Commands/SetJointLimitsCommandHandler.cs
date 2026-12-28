using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0249 items 1 to 3 (phase K31, TASK-0564): the command that sets the limits of a joint. The order of the checks: the joint,
// the kind, the fields, the change, the value. The joint keeps its identifier, its connectors, its state and its value, so no
// body moves, and the step changes the record of the joint only.
public sealed class SetJointLimitsCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetJointLimits";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["jointId"] = new("guid", Required: true),
            ["lowerCos"] = new("number", Unit: UnitKinds.Cosine),
            ["lowerSin"] = new("number", Unit: UnitKinds.Sine),
            ["upperCos"] = new("number", Unit: UnitKinds.Cosine),
            ["upperSin"] = new("number", Unit: UnitKinds.Sine),
            ["lowerDistance"] = new("number", Unit: UnitKinds.Length),
            ["upperDistance"] = new("number", Unit: UnitKinds.Length),
            // ADR-0893 (row S11.2, TASK-1762): the cosine of the largest lean of a ball.
            ["tiltCos"] = new("number", Unit: UnitKinds.Cosine),
            ["none"] = new("boolean", Required: false),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["jointId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetJointLimitsCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["jointId"] = set.JointId,
            ["lowerCos"] = set.LowerCos,
            ["lowerSin"] = set.LowerSin,
            ["upperCos"] = set.UpperCos,
            ["upperSin"] = set.UpperSin,
            ["lowerDistance"] = set.LowerDistance,
            ["upperDistance"] = set.UpperDistance,
            ["tiltCos"] = set.TiltCos,
            // As asPlaced of AddJoint: false is not written.
            ["none"] = set.None ? true : null,
        };
    }

    public Command Create(CommandInput input) => new SetJointLimitsCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        JointId = (Guid)input.Parameters["jointId"]!,
        LowerCos = input.Parameters.GetValueOrDefault("lowerCos") as double?,
        LowerSin = input.Parameters.GetValueOrDefault("lowerSin") as double?,
        UpperCos = input.Parameters.GetValueOrDefault("upperCos") as double?,
        UpperSin = input.Parameters.GetValueOrDefault("upperSin") as double?,
        LowerDistance = input.Parameters.GetValueOrDefault("lowerDistance") as double?,
        UpperDistance = input.Parameters.GetValueOrDefault("upperDistance") as double?,
        TiltCos = input.Parameters.GetValueOrDefault("tiltCos") as double?,
        None = input.Parameters.GetValueOrDefault("none") is true,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var set = (SetJointLimitsCommand)command;
        if (JointResults.Find(document, set.JointId) is not { } joint)
            return Task.FromResult(JointResults.NotFound(set.JointId));

        // Item 2 (Q3 A): a pivot or a slider only. A fixed joint and a planar joint have no limits, so the command has nothing to
        // set.
        if (!JointKinds.Of(joint.Kind, @fixed: false, pivot: true, slider: true, planar: false, ball: true, turningSlide: true))
            return Task.FromResult(JointResults.Invalid($"The joint '{joint.Id}' is a {joint.Kind} joint, and only a pivot, a slider, a turning slide or a ball has limits (ADR-0249 item 2, ADR-0893)."));

        // Item 1 (Q1 A): none removes the limits, and a command with no limits and no none is refused, so a field that a client
        // forgot does not remove the limits.
        var given = new[] { set.LowerCos, set.LowerSin, set.UpperCos, set.UpperSin, set.LowerDistance, set.UpperDistance, set.TiltCos }.Any(part => part is not null);
        if (set.None && given)
            return Task.FromResult(JointResults.Invalid("The command gives none and limits. Give none to remove the limits, or the limits, and not both (ADR-0249 item 1)."));
        if (!set.None && !given)
            return Task.FromResult(JointResults.Invalid("The command gives no limits. Give the limits, or none: true to remove them (ADR-0249 item 1)."));

        JointLimits? limits = null;
        if (!set.None)
        {
            var (read, refusal) = JointResults.Limits(joint.Kind, set.LowerCos, set.LowerSin, set.UpperCos, set.UpperSin, set.LowerDistance, set.UpperDistance, set.TiltCos);
            if (refusal is not null)
                return Task.FromResult(refusal);
            limits = read;
        }

        // Item 2 (Q3 A): limits equal to the limits of the joint change nothing, as SetJointState refuses the state that the joint
        // has. The records compare the numbers, so (2, 0) and (1, 0) are two limits of a pivot.
        if (Equals(limits, joint.Limits))
            return Task.FromResult(JointResults.Invalid(limits is null
                ? $"The joint '{joint.Id}' has no limits, so the command changes nothing (ADR-0249 item 2)."
                : $"The joint '{joint.Id}' has these limits already, so the command changes nothing (ADR-0249 item 2)."));

        // Item 3 (Q2 A): the value of the joint stays, so a value outside the new limits is refused and nothing moves. The value
        // of a loose joint counts, because SetJointState "tight" places the child at it again.
        if (JointResults.OutsideLimits(joint.Kind, joint.Value, limits) is { } outside)
            return Task.FromResult(outside);

        var changed = joint with { Limits = limits };
        var outputs = new Outputs(new Dictionary<string, object?> { ["jointId"] = joint.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, changedJoints: [changed]));
    }
}
