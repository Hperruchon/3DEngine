using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0193 items 1 to 6 (phase P11a, TASK-0479): the command that adds a joint. The order of the checks: the identifier, the
// kind, the two bodies, the tree, the two connectors, the value, the limits. The handler changes no solid of the backend, so it
// needs no capability.
public sealed class AddJointCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddJoint";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["kind"] = new("string", Required: true),
            ["parentBodyId"] = new("guid", Required: true),
            ["parentFeatureId"] = new("guid"),
            ["parentElement"] = new("string"),
            ["parentItemId"] = new("guid"),
            ["parentDatumId"] = new("guid"),
            ["parentMesh"] = new("string"),
            ["parentX1"] = new("number", Unit: UnitKinds.Length),
            ["parentY1"] = new("number", Unit: UnitKinds.Length),
            ["parentZ1"] = new("number", Unit: UnitKinds.Length),
            ["parentX2"] = new("number", Unit: UnitKinds.Length),
            ["parentY2"] = new("number", Unit: UnitKinds.Length),
            ["parentZ2"] = new("number", Unit: UnitKinds.Length),
            ["parentX3"] = new("number", Unit: UnitKinds.Length),
            ["parentY3"] = new("number", Unit: UnitKinds.Length),
            ["parentZ3"] = new("number", Unit: UnitKinds.Length),
            ["childBodyId"] = new("guid", Required: true),
            ["childFeatureId"] = new("guid"),
            ["childElement"] = new("string"),
            ["childItemId"] = new("guid"),
            ["childDatumId"] = new("guid"),
            ["childMesh"] = new("string"),
            ["childX1"] = new("number", Unit: UnitKinds.Length),
            ["childY1"] = new("number", Unit: UnitKinds.Length),
            ["childZ1"] = new("number", Unit: UnitKinds.Length),
            ["childX2"] = new("number", Unit: UnitKinds.Length),
            ["childY2"] = new("number", Unit: UnitKinds.Length),
            ["childZ2"] = new("number", Unit: UnitKinds.Length),
            ["childX3"] = new("number", Unit: UnitKinds.Length),
            ["childY3"] = new("number", Unit: UnitKinds.Length),
            ["childZ3"] = new("number", Unit: UnitKinds.Length),
            ["cos"] = new("number", Unit: UnitKinds.Cosine),
            ["sin"] = new("number", Unit: UnitKinds.Sine),
            ["distance"] = new("number", Unit: UnitKinds.Length),
            ["lowerCos"] = new("number", Unit: UnitKinds.Cosine),
            ["lowerSin"] = new("number", Unit: UnitKinds.Sine),
            ["upperCos"] = new("number", Unit: UnitKinds.Cosine),
            ["upperSin"] = new("number", Unit: UnitKinds.Sine),
            ["lowerDistance"] = new("number", Unit: UnitKinds.Length),
            ["upperDistance"] = new("number", Unit: UnitKinds.Length),
            // ADR-0228 item 1 (phase P11c1, TASK-0540): a joint at the current place of the child.
            ["asPlaced"] = new("boolean", Required: false),
            // ADR-0231 item 1 (phase P11c2, TASK-0543): "opposite" or "same", for a planar joint.
            ["alignment"] = new("string", Required: false),
            ["state"] = new("string", Required: false),
            // ADR-0893 (row S11.2, TASK-1762): the whole turn of a ball, all four or none.
            ["qw"] = new("number", Unit: UnitKinds.Quaternion),
            ["qx"] = new("number", Unit: UnitKinds.Quaternion),
            ["qy"] = new("number", Unit: UnitKinds.Quaternion),
            ["qz"] = new("number", Unit: UnitKinds.Quaternion),
            ["tiltCos"] = new("number", Unit: UnitKinds.Cosine),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["jointId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddJointCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["kind"] = add.Kind,
            ["parentBodyId"] = add.ParentBodyId,
            ["parentFeatureId"] = add.ParentFeatureId,
            ["parentElement"] = add.ParentElement,
            ["parentItemId"] = add.ParentItemId,
            ["parentDatumId"] = add.ParentDatumId,
            ["parentMesh"] = add.ParentMesh,
            ["parentX1"] = add.ParentX1,
            ["parentY1"] = add.ParentY1,
            ["parentZ1"] = add.ParentZ1,
            ["parentX2"] = add.ParentX2,
            ["parentY2"] = add.ParentY2,
            ["parentZ2"] = add.ParentZ2,
            ["parentX3"] = add.ParentX3,
            ["parentY3"] = add.ParentY3,
            ["parentZ3"] = add.ParentZ3,
            ["childBodyId"] = add.ChildBodyId,
            ["childFeatureId"] = add.ChildFeatureId,
            ["childElement"] = add.ChildElement,
            ["childItemId"] = add.ChildItemId,
            ["childDatumId"] = add.ChildDatumId,
            ["childMesh"] = add.ChildMesh,
            ["childX1"] = add.ChildX1,
            ["childY1"] = add.ChildY1,
            ["childZ1"] = add.ChildZ1,
            ["childX2"] = add.ChildX2,
            ["childY2"] = add.ChildY2,
            ["childZ2"] = add.ChildZ2,
            ["childX3"] = add.ChildX3,
            ["childY3"] = add.ChildY3,
            ["childZ3"] = add.ChildZ3,
            ["cos"] = add.Cos,
            ["sin"] = add.Sin,
            ["distance"] = add.Distance,
            ["lowerCos"] = add.LowerCos,
            ["lowerSin"] = add.LowerSin,
            ["upperCos"] = add.UpperCos,
            ["upperSin"] = add.UpperSin,
            ["lowerDistance"] = add.LowerDistance,
            ["upperDistance"] = add.UpperDistance,
            // ADR-0228 item 1: only when true, so an entry with no option keeps the bytes of an entry of before P11c1.
            ["asPlaced"] = add.AsPlaced ? true : null,
            // ADR-0231 item 1: a null alignment is not written, so an earlier entry keeps its bytes.
            ["alignment"] = add.Alignment,
            // ADR-0807 item 5: a null state is not written, so an earlier entry keeps its bytes.
            ["state"] = add.State,
            // ADR-0893: a null number is not written, so an earlier entry keeps its bytes.
            ["qw"] = add.Qw,
            ["qx"] = add.Qx,
            ["qy"] = add.Qy,
            ["qz"] = add.Qz,
            ["tiltCos"] = add.TiltCos,
        };
    }

    public Command Create(CommandInput input) => new AddJointCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        Kind = (string)input.Parameters["kind"]!,
        ParentBodyId = (Guid)input.Parameters["parentBodyId"]!,
        ParentFeatureId = input.Parameters.GetValueOrDefault("parentFeatureId") as Guid?,
        ParentElement = input.Parameters.GetValueOrDefault("parentElement") as string,
        ParentItemId = input.Parameters.GetValueOrDefault("parentItemId") as Guid?,
        ParentDatumId = input.Parameters.GetValueOrDefault("parentDatumId") as Guid?,
        ParentMesh = input.Parameters.GetValueOrDefault("parentMesh") as string,
        ParentX1 = input.Parameters.GetValueOrDefault("parentX1") as double?,
        ParentY1 = input.Parameters.GetValueOrDefault("parentY1") as double?,
        ParentZ1 = input.Parameters.GetValueOrDefault("parentZ1") as double?,
        ParentX2 = input.Parameters.GetValueOrDefault("parentX2") as double?,
        ParentY2 = input.Parameters.GetValueOrDefault("parentY2") as double?,
        ParentZ2 = input.Parameters.GetValueOrDefault("parentZ2") as double?,
        ParentX3 = input.Parameters.GetValueOrDefault("parentX3") as double?,
        ParentY3 = input.Parameters.GetValueOrDefault("parentY3") as double?,
        ParentZ3 = input.Parameters.GetValueOrDefault("parentZ3") as double?,
        ChildBodyId = (Guid)input.Parameters["childBodyId"]!,
        ChildFeatureId = input.Parameters.GetValueOrDefault("childFeatureId") as Guid?,
        ChildElement = input.Parameters.GetValueOrDefault("childElement") as string,
        ChildItemId = input.Parameters.GetValueOrDefault("childItemId") as Guid?,
        ChildDatumId = input.Parameters.GetValueOrDefault("childDatumId") as Guid?,
        ChildMesh = input.Parameters.GetValueOrDefault("childMesh") as string,
        ChildX1 = input.Parameters.GetValueOrDefault("childX1") as double?,
        ChildY1 = input.Parameters.GetValueOrDefault("childY1") as double?,
        ChildZ1 = input.Parameters.GetValueOrDefault("childZ1") as double?,
        ChildX2 = input.Parameters.GetValueOrDefault("childX2") as double?,
        ChildY2 = input.Parameters.GetValueOrDefault("childY2") as double?,
        ChildZ2 = input.Parameters.GetValueOrDefault("childZ2") as double?,
        ChildX3 = input.Parameters.GetValueOrDefault("childX3") as double?,
        ChildY3 = input.Parameters.GetValueOrDefault("childY3") as double?,
        ChildZ3 = input.Parameters.GetValueOrDefault("childZ3") as double?,
        Cos = input.Parameters.GetValueOrDefault("cos") as double?,
        Sin = input.Parameters.GetValueOrDefault("sin") as double?,
        Distance = input.Parameters.GetValueOrDefault("distance") as double?,
        LowerCos = input.Parameters.GetValueOrDefault("lowerCos") as double?,
        LowerSin = input.Parameters.GetValueOrDefault("lowerSin") as double?,
        UpperCos = input.Parameters.GetValueOrDefault("upperCos") as double?,
        UpperSin = input.Parameters.GetValueOrDefault("upperSin") as double?,
        LowerDistance = input.Parameters.GetValueOrDefault("lowerDistance") as double?,
        UpperDistance = input.Parameters.GetValueOrDefault("upperDistance") as double?,
        AsPlaced = input.Parameters.GetValueOrDefault("asPlaced") is true,
        Alignment = input.Parameters.GetValueOrDefault("alignment") as string,
        State = input.Parameters.GetValueOrDefault("state") as string,
        Qw = input.Parameters.GetValueOrDefault("qw") as double?,
        Qx = input.Parameters.GetValueOrDefault("qx") as double?,
        Qy = input.Parameters.GetValueOrDefault("qy") as double?,
        Qz = input.Parameters.GetValueOrDefault("qz") as double?,
        TiltCos = input.Parameters.GetValueOrDefault("tiltCos") as double?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var add = (AddJointCommand)command;

        // Item 1: a joint takes the identifier of its command, so a command that the log holds is refused, as for a sheet.
        // ADR-0236 item 3 (phase P0.220, TASK-0549, finding E272 of the codebase review of 2026-12-13): a joint of a group has an
        // identifier that the log does not hold, so the joints of the Document are checked too.
        if (Features.FeatureList.Of(document).Holds(add.CommandId) || document.Joints.Any(joint => joint.Id == add.CommandId))
            return JointResults.Refused(DiagnosticCodes.JointIdInUse, $"The log holds a command with the id '{add.CommandId}', and a joint takes the id of its command.");

        if (!JointRecord.Kinds.Contains(add.Kind))
            return Task.FromResult(JointResults.Invalid($"The kind '{add.Kind}' is not a kind of a joint: fixed, pivot, slider, planar, ball or turning-slide (ADR-0193 item 1, ADR-0231 item 1, ADR-0893)."));
        // ADR-0231 item 1 and ADR-0893: the alignment of a planar joint or of a ball.
        if (add.Alignment is { } alignment && (!JointRecord.Alignments.Contains(alignment) || !JointKinds.Of(add.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: true, turningSlide: false)))
            return Task.FromResult(JointResults.Invalid($"The alignment '{alignment}' is not taken: a planar joint and a ball take \"opposite\" or \"same\", and another kind takes none (ADR-0231 item 1, ADR-0893)."));

        if (add.State is { } state && !JointRecord.States.Contains(state))
            return Task.FromResult(JointResults.UnknownState(state));

        var parent = document.Bodies.FirstOrDefault(body => body.Handle.Id == add.ParentBodyId);
        if (parent is null)
            return JointResults.Refused(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{add.ParentBodyId}' exists in the Document.");
        var child = document.Bodies.FirstOrDefault(body => body.Handle.Id == add.ChildBodyId);
        if (child is null)
            return JointResults.Refused(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{add.ChildBodyId}' exists in the Document.");
        if (parent.Handle.Id == child.Handle.Id)
            return Task.FromResult(JointResults.Invalid("A joint connects two bodies, and the parent and the child are the same body (ADR-0193 item 1)."));

        // Item 6: one parent joint for each body, and no loop. Each joint of the Document counts, also a joint of a body that a
        // later command consumed, because an Undo can make that body live again.
        // ADR-0237 item 1 (phase P11d2, TASK-0550, the answer Q1 B of 2026-12-13): a body takes several parent joints. The first, in the
        // order of the log, has any kind, and each later one is planar.
        if (add.State != JointRecord.Waiting && JointResults.TreeFault(document.Joints, add.Kind, parent.Handle.Id, child.Handle.Id) is { } fault)
            return Task.FromResult(fault);

        var sphere = JointKinds.Of(add.Kind, @fixed: false, pivot: false, slider: false, planar: false, ball: true, turningSlide: false);
        var (parentConnector, parentRefusal) = JointResults.Connector(document, parent, "parent", add.ParentFeatureId, add.ParentElement, add.ParentItemId, add.ParentDatumId,
            new MeshPoints(add.ParentMesh, [add.ParentX1, add.ParentY1, add.ParentZ1, add.ParentX2, add.ParentY2, add.ParentZ2, add.ParentX3, add.ParentY3, add.ParentZ3]), sphere);
        if (parentRefusal is not null)
            return Task.FromResult(parentRefusal);
        if (add.AsPlaced)
            return AsPlaced(document, add, parent, child, parentConnector!);
        var (childConnector, childRefusal) = JointResults.Connector(document, child, "child", add.ChildFeatureId, add.ChildElement, add.ChildItemId, add.ChildDatumId,
            new MeshPoints(add.ChildMesh, [add.ChildX1, add.ChildY1, add.ChildZ1, add.ChildX2, add.ChildY2, add.ChildZ2, add.ChildX3, add.ChildY3, add.ChildZ3]), sphere);
        if (childRefusal is not null)
            return Task.FromResult(childRefusal);
        if (JointKinds.Of(add.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: false))
            return Planar(document, add, parent, child, parentConnector!, childConnector!);

        var (value, valueRefusal) = JointResults.Value(add.Kind, "value", add.Cos, add.Sin, add.Distance, TurnOf(add));
        if (valueRefusal is not null)
            return Task.FromResult(valueRefusal);
        var (limits, limitsRefusal) = JointResults.Limits(add.Kind, add.LowerCos, add.LowerSin, add.UpperCos, add.UpperSin, add.LowerDistance, add.UpperDistance, add.TiltCos);
        if (limitsRefusal is not null)
            return Task.FromResult(limitsRefusal);
        if (JointResults.OutsideLimits(add.Kind, value!, limits) is { } outside)
            return Task.FromResult(outside);

        var joint = new JointRecord(add.CommandId, add.Kind, parent.Handle.Id, parentConnector!, child.Handle.Id, childConnector!, value!, limits, StateOf(add), AlignmentOf(add));
        var outputs = new Outputs(new Dictionary<string, object?> { ["jointId"] = joint.Id });
        return Task.FromResult(CommandHandlerResult.Success(
            outputs,
            changedBodies: JointResults.Moved(document, [.. document.Joints, joint], joint),
            createdJoints: [joint]));
    }

    private static string StateOf(AddJointCommand add) => add.State ?? JointRecord.Tight;

    private static JointResults.TurnParts TurnOf(AddJointCommand add) => new(add.Qw, add.Qx, add.Qy, add.Qz);

    // ADR-0893: the axis z of the neck of a ball goes out of the ball, and the axis z of its cup goes out of the mouth: the same way.
    private static string AlignmentOf(AddJointCommand add) => add.Alignment ?? JointKinds.Of(
        add.Kind, @fixed: JointRecord.Opposite, pivot: JointRecord.Opposite, slider: JointRecord.Opposite, planar: JointRecord.Opposite, ball: JointRecord.Same, turningSlide: JointRecord.Opposite);

    // ADR-0228 items 1 and 2 (the answers Q1 A and Q2 A of 2026-12-10): a joint at the current place of the child. The child side
    // names nothing and the command gives no value: the value is the zero of the kind, and the limits hold it. The child
    // connector is the frame child⁻¹ · parent · frame(parent connector) · motion · flip, with no face and no datum, so the
    // placement that the joint gives is the placement of the child now, and the step moves no body. ADR-0232 item 1 (phase R38a,
    // TASK-0544): the record says that it is a joint as placed.
    private static Task<CommandHandlerResult> AsPlaced(Document document, AddJointCommand add, BodyRecord parent, BodyRecord child, JointConnector parentConnector)
    {
        if (add.ChildFeatureId is not null || add.ChildElement is not null || add.ChildItemId is not null || add.ChildDatumId is not null || add.ChildMesh is not null
            || new[] { add.ChildX1, add.ChildY1, add.ChildZ1, add.ChildX2, add.ChildY2, add.ChildZ2, add.ChildX3, add.ChildY3, add.ChildZ3 }.Any(number => number is not null))
            return JointResults.Refused(DiagnosticCodes.JointConnectorInvalid, "A joint as placed names no child connector: the engine computes it from the placements now (ADR-0228 item 1).");
        if (add.Cos is not null || add.Sin is not null || add.Distance is not null || TurnOf(add).Any)
            return Task.FromResult(JointResults.Invalid("A joint as placed takes no value: its value is the zero of its kind (ADR-0228 item 2)."));

        var value = JointValue.None;
        var (limits, limitsRefusal) = JointResults.Limits(add.Kind, add.LowerCos, add.LowerSin, add.UpperCos, add.UpperSin, add.LowerDistance, add.UpperDistance, add.TiltCos);
        if (limitsRefusal is not null)
            return Task.FromResult(limitsRefusal);
        if (JointResults.OutsideLimits(add.Kind, value, limits) is { } outside)
            return Task.FromResult(outside);

        var alignment = AlignmentOf(add);
        var frame = JointTree.AsPlaced(Placements.Of(parent), parentConnector.Frame, add.Kind, value, Placements.Of(child), alignment);
        var joint = new JointRecord(add.CommandId, add.Kind, parent.Handle.Id, parentConnector, child.Handle.Id, new JointConnector(null, null, frame), value, limits, StateOf(add), alignment, AsPlaced: true);
        var outputs = new Outputs(new Dictionary<string, object?> { ["jointId"] = joint.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, createdJoints: [joint]));
    }

    // ADR-0231 item 3 (the answer Q2 A of 2026-12-10): a planar joint with a child connector. The turn about the normal and the two
    // distances along the face come from the place of the child now (JointTree.PlanarValue); the tilt and the offset along the
    // normal come from the joint, so the child moves onto the face of the parent at the offset, and keeps its place along it. The
    // command gives no turn and no limits; Distance is the offset, 0 by default.
    private static Task<CommandHandlerResult> Planar(Document document, AddJointCommand add, BodyRecord parent, BodyRecord child, JointConnector parentConnector, JointConnector childConnector)
    {
        if (TurnOf(add).Any)
            return Task.FromResult(JointResults.OnlyBallTurns(add.Kind));
        if (add.Cos is not null || add.Sin is not null)
            return Task.FromResult(JointResults.Invalid("A planar joint takes its turn from the place of the child, and AddJoint takes no cos and no sin for it (ADR-0231 item 3)."));
        if (add.Distance is { } given && !double.IsFinite(given))
            return Task.FromResult(JointResults.Invalid("The offset of a planar joint along the normal is a finite distance (ADR-0231 item 3)."));
        var (_, limitsRefusal) = JointResults.Limits(add.Kind, add.LowerCos, add.LowerSin, add.UpperCos, add.UpperSin, add.LowerDistance, add.UpperDistance, add.TiltCos);
        if (limitsRefusal is not null)
            return Task.FromResult(limitsRefusal);

        var alignment = AlignmentOf(add);
        if (JointTree.PlanarValue(Placements.Of(parent), parentConnector.Frame, Placements.Of(child), childConnector.Frame, alignment, add.Distance ?? 0) is not { } value)
            return JointResults.Refused(DiagnosticCodes.JointConnectorInvalid, $"The face of the child has no turn about the normal of the face of the parent: it looks the other way of the alignment \"{alignment}\" (ADR-0231 item 3).");

        var joint = new JointRecord(add.CommandId, add.Kind, parent.Handle.Id, parentConnector, child.Handle.Id, childConnector, value, null, StateOf(add), alignment);
        var outputs = new Outputs(new Dictionary<string, object?> { ["jointId"] = joint.Id });
        return Task.FromResult(CommandHandlerResult.Success(
            outputs,
            changedBodies: JointResults.Moved(document, [.. document.Joints, joint], joint),
            createdJoints: [joint]));
    }
}
