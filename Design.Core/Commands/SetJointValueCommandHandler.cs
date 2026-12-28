using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0193 items 4 to 6 (phase P11a, TASK-0479): the command that sets the value of a joint. A fixed joint has no value, so it
// refuses each value. The order of the checks: the joint, the value, the limits.
public sealed class SetJointValueCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetJointValue";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["jointId"] = new("guid", Required: true),
            ["cos"] = new("number", Unit: UnitKinds.Cosine),
            ["sin"] = new("number", Unit: UnitKinds.Sine),
            ["distance"] = new("number", Unit: UnitKinds.Length),
            // ADR-0231 item 4 (phase P11c2, TASK-0543): the two distances of a planar joint along its face.
            ["u"] = new("number", Unit: UnitKinds.Length),
            ["v"] = new("number", Unit: UnitKinds.Length),
            // ADR-0893 (row S11.2, TASK-1762): the whole turn of a ball, all four or none.
            ["qw"] = new("number", Unit: UnitKinds.Quaternion),
            ["qx"] = new("number", Unit: UnitKinds.Quaternion),
            ["qy"] = new("number", Unit: UnitKinds.Quaternion),
            ["qz"] = new("number", Unit: UnitKinds.Quaternion),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["jointId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetJointValueCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["jointId"] = set.JointId,
            ["cos"] = set.Cos,
            ["sin"] = set.Sin,
            ["distance"] = set.Distance,
            ["u"] = set.U,
            ["v"] = set.V,
            ["qw"] = set.Qw,
            ["qx"] = set.Qx,
            ["qy"] = set.Qy,
            ["qz"] = set.Qz,
        };
    }

    public Command Create(CommandInput input) => new SetJointValueCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        JointId = (Guid)input.Parameters["jointId"]!,
        Cos = input.Parameters.GetValueOrDefault("cos") as double?,
        Sin = input.Parameters.GetValueOrDefault("sin") as double?,
        Distance = input.Parameters.GetValueOrDefault("distance") as double?,
        U = input.Parameters.GetValueOrDefault("u") as double?,
        V = input.Parameters.GetValueOrDefault("v") as double?,
        Qw = input.Parameters.GetValueOrDefault("qw") as double?,
        Qx = input.Parameters.GetValueOrDefault("qx") as double?,
        Qy = input.Parameters.GetValueOrDefault("qy") as double?,
        Qz = input.Parameters.GetValueOrDefault("qz") as double?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var set = (SetJointValueCommand)command;
        if (JointResults.Find(document, set.JointId) is not { } joint)
            return Task.FromResult(JointResults.NotFound(set.JointId));
        // ADR-0237 item 5 (phase P11d2, TASK-0550, the answer Q2 A of 2026-12-13): the closed forms read the values of the first parent
        // joint of a body only, so a later parent joint takes no value. The parent joints are the joints that the pass takes: tight,
        // with a live parent (ParentPass.Parents).
        var parents = ParentPass.Parents(document.Joints, JointTree.LogOrder(document), document.Bodies.ToDictionary(body => body.Handle.Id), joint.ChildBodyId);
        if (parents.Count > 1 && parents.Skip(1).Any(other => other.Id == joint.Id) && parents[0] is var first)
            return Task.FromResult(JointResults.Refused(DiagnosticCodes.JointLaterParent, $"The joint '{joint.Id}' is a later parent joint of the body '{joint.ChildBodyId}', whose first parent joint is '{first.Id}'. Only the first parent joint takes a value (ADR-0237 item 5).").Result);
        if (JointKinds.Of(joint.Kind, @fixed: true, pivot: false, slider: false, planar: false, ball: false, turningSlide: false))
            return Task.FromResult(JointResults.Invalid($"The joint '{joint.Id}' is fixed, and a fixed joint has no value (ADR-0193 item 4)."));

        // ADR-0893: a turning slide takes the parts of its value as a planar joint does; a ball takes its four numbers.
        var turn = new JointResults.TurnParts(set.Qw, set.Qx, set.Qy, set.Qz);
        var (isPlanar, isTurningSlide, isBall) = JointKinds.Of(joint.Kind, @fixed: (false, false, false), pivot: (false, false, false), slider: (false, false, false),
            planar: (true, false, false), ball: (false, false, true), turningSlide: (false, true, false));
        if (turn.Any && !isBall)
            return Task.FromResult(JointResults.OnlyBallTurns(joint.Kind));
        if (isBall && !turn.Any)
            return Task.FromResult(JointResults.Invalid("A ball takes qw, qx, qy and qz for its value (ADR-0893)."));
        if (!isPlanar && (set.U is not null || set.V is not null))
            return Task.FromResult(JointResults.Invalid($"The joint '{joint.Id}' is a {joint.Kind}, and only a planar joint takes u and v (ADR-0231 item 4)."));
        var (value, refusal) = isPlanar
            ? JointResults.PlanarParts(joint.Value, set.Cos, set.Sin, set.Distance, set.U, set.V)
            : isTurningSlide
                ? JointResults.TurningSlideParts(joint.Value, set.Cos, set.Sin, set.Distance)
                : JointResults.Value(joint.Kind, "value", set.Cos, set.Sin, set.Distance, turn);
        if (refusal is not null)
            return Task.FromResult(refusal);
        if (JointResults.OutsideLimits(joint.Kind, value!, joint.Limits) is { } outside)
            return Task.FromResult(outside);

        var changed = joint with { Value = value! };
        var outputs = new Outputs(new Dictionary<string, object?> { ["jointId"] = joint.Id });
        return Task.FromResult(CommandHandlerResult.Success(
            outputs,
            changedBodies: JointResults.Moved(document, [.. document.Joints.Select(other => other.Id == joint.Id ? changed : other)], changed),
            changedJoints: [changed]));
    }
}
