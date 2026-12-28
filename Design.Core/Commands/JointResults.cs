using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;

namespace Design.Core.Commands;

// ADR-0209 item 2 (phase K26, TASK-0515): the mode and the nine numbers x1 to z3 of one side of a joint on a mesh body, as the
// command gives them. "frame": an origin, a normal and a point for U. "rim": three points on the rim of a hole.
internal sealed record MeshPoints(string? Mode, IReadOnlyList<double?> Numbers)
{
    public const string Frame = "frame";
    public const string Rim = "rim";
}

// ADR-0193 items 2, 4, 5 and 8 (phase P11a, TASK-0479): the shared checks and results of the commands of a joint.
internal static class JointResults
{
    // ADR-0893 (row S11.2, TASK-1762): the four numbers of the turn of a ball, as a command gives them.
    public readonly record struct TurnParts(double? W, double? X, double? Y, double? Z)
    {
        public bool Any => W is not null || X is not null || Y is not null || Z is not null;
    }

    public static CommandHandlerResult Failure(string code, string message)
        => CommandHandlerResult.Failure(new ErrorDetail(code, message));

    public static Task<CommandHandlerResult> Refused(string code, string message) => Task.FromResult(Failure(code, message));

    public static JointRecord? Find(Document document, Guid id)
        => document.Joints.FirstOrDefault(joint => joint.Id == id);

    public static CommandHandlerResult NotFound(Guid id)
        => Failure(DiagnosticCodes.JointNotFound, $"No joint with id '{id}' exists in the document.");

    public static CommandHandlerResult Invalid(string message) => Failure(DiagnosticCodes.JointInvalid, message);

    // Item 2 (the answer Q1 A): the connector of one side of a joint. A side names a face with featureId, element and an
    // optional itemId, as GetConnectors names it, or a datum with datumId, and not both. A face is a plane or the side of a
    // cylinder; a datum is in effect, has no fault, and is on a feature whose chain of consumers ends at the body (the rule of
    // GetConnectors). The frame goes into the frame of the body with the placement of the body now. A part of a sphere is a
    // connector only when `sphere` is true, for a ball (ADR-0893 item 5).
    public static (JointConnector? Connector, CommandHandlerResult? Refusal) Connector(
        Document document, BodyRecord body, string side, Guid? featureId, string? element, Guid? itemId, Guid? datumId, MeshPoints mesh, bool sphere)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        if (mesh.Mode is not null || mesh.Numbers.Any(number => number is not null))
            return MeshConnector(body, side, featureId is not null || element is not null || itemId is not null || datumId is not null, mesh);

        var placement = Placements.Of(body);
        if (datumId is { } id)
        {
            if (featureId is not null || element is not null || itemId is not null)
                return (null, Bad($"The {side} connector names a datum and a face; it names one of them (ADR-0193 item 2)."));
            if (document.Datums.FirstOrDefault(datum => datum.Id == id) is not { } datum)
                return (null, Bad($"The {side} connector names the datum '{id}', which is not a datum in effect."));
            if (KernelProjection.End(FeatureGraph.Of(document), datum.Reference.FeatureId).End != body.Handle.Id)
                return (null, Bad($"The datum '{id}' of the {side} connector is not on the body '{body.Handle.Id}'."));
            if (datum.Fault is { } fault)
                return (null, Bad($"The datum '{id}' of the {side} connector has the fault {fault.Code}, so its frame is not where the design is."));
            return (new JointConnector(null, id, JointTree.InBody(placement, datum.Frame)), null);
        }

        if (featureId is not { } feature || element is not { } name)
            return (null, Bad(!body.HasExactSolid()
                ? $"The {side} connector names no face and no datum, and the body '{body.Handle.Id}' is a mesh body: its connector is a mode and nine numbers (ADR-0209 item 2)."
                : $"The {side} connector names no face and no datum: a face needs its featureId and its element (ADR-0193 item 2)."));
        var (solid, error) = MeasureTarget.SolidOf(document, body.Handle.Id);
        if (solid is null)
            return (null, Bad($"The {side} connector is on the body '{body.Handle.Id}', which has no faces to read: {error!.Message}"));
        var reference = new DatumReference(feature, name, itemId);
        if (GetConnectorsQueryHandler.Faces(document, body.Handle.Id, solid).FirstOrDefault(face => face.Reference == reference) is not { } found)
            return (null, Bad($"The body '{body.Handle.Id}' of the {side} connector has no face '{feature}/{name}{(itemId is { } item ? "/" + item : "")}'."));
        if (found.Point is not { } point || found.Direction is not { } direction)
            return (null, Bad($"The face '{feature}/{name}' of the {side} connector is curved and is not the side of a cylinder or a part of a sphere, so it gives no frame (ADR-0193 item 2)."));
        if (found.Kind == ConnectorKind.Sphere && !sphere)
            return (null, Bad($"The face '{feature}/{name}' of the {side} connector is a part of a sphere, which is a connector of a joint of the kind 'ball' only (ADR-0893 item 5)."));
        if (found.Kind == ConnectorKind.Plane && KernelProjection.OfRecord(document, body, local: true).Solid is { } shape)
        {
            // The centre and the normal of a plane come from the shape of the body, with no placement, so the frame has the same
            // bits at each placement of the body. The curve of the side of a cylinder is in the frame of the Document only.
            var tag = new Design.Kernel.FaceTag(feature, name, itemId);
            var pieces = shape.Polygons.Where(polygon => polygon.Tag == tag).ToList();
            var (x, y, z) = GetConnectorsQueryHandler.Centre(pieces).ToDoubles();
            return (new JointConnector(reference, null, JointTree.FaceFrame(new DatumPoint(x, y, z), GetConnectorsQueryHandler.Unit(pieces[0].Plane.Normal))), null);
        }

        return (new JointConnector(reference, null, JointTree.InBody(placement, JointTree.FaceFrame(point, direction))), null);
    }

    // ADR-0209 items 1 to 4 (phase K26, TASK-0515): the connector of a mesh body, from a mode and nine numbers in the frame of the
    // body, which is the frame of the STL file. ADR-0228 item 3 (phase P11c1, TASK-0540, J2): the modes take each body, native or
    // mesh; the numbers are in the frame of the body. The record holds no face and no datum, and the frame has the same bits at each
    // placement of the body. No face is fitted to the triangles, so the numbers need not be on the mesh (anti-objective 9).
    private static (JointConnector? Connector, CommandHandlerResult? Refusal) MeshConnector(BodyRecord body, string side, bool named, MeshPoints mesh)
    {
        if (named)
            return (null, Bad($"The {side} connector names a face or a datum and a mesh frame; it names one of them (ADR-0209 item 2)."));
        if (mesh.Mode is not (MeshPoints.Frame or MeshPoints.Rim))
            return (null, Bad($"The mode '{mesh.Mode}' of the {side} connector is not a mode of a mesh frame: frame or rim (ADR-0209 item 2)."));
        if (mesh.Numbers.Count != 9 || mesh.Numbers.Any(number => number is not { } value || !double.IsFinite(value)))
            return (null, Bad($"The {side} connector in the mode '{mesh.Mode}' takes nine finite numbers, x1 to z3 (ADR-0209 item 2)."));

        var n = mesh.Numbers.Select(number => number!.Value).ToArray();
        var (p1, p2, p3) = ((n[0], n[1], n[2]), (n[3], n[4], n[5]), (n[6], n[7], n[8]));
        var frame = mesh.Mode == MeshPoints.Frame ? JointTree.MeshFrame(p1, p2, p3) : JointTree.RimFrame(p1, p2, p3);
        return frame is null
            ? (null, Bad(mesh.Mode == MeshPoints.Frame
                ? $"The numbers of the {side} connector give no frame: the normal is zero, or the point for U is on the line of the normal or nearly on it, with a sine of at most 1e-6 (ADR-0209 item 3)."
                : $"The three points of the {side} connector give no circle: two points are the same, the points are on one line or nearly on it, with a sine of at most 1e-6, or the result is not finite (ADR-0209 item 3)."))
            : (new JointConnector(null, null, frame), null);
    }

    private static CommandHandlerResult Bad(string message) => Failure(DiagnosticCodes.JointConnectorInvalid, message);

    // Item 4: the value of a joint of the kind, from the numbers of a command. A fixed joint takes no number; a pivot takes a
    // cosine and a sine of a length greater than zero that give a turn; a slider takes a finite distance.
    // ADR-0893: a ball takes the four numbers of its turn or none; a turning slide takes the turn, the distance or both, and a part that is
    // not given is zero.
    public static (JointValue? Value, CommandHandlerResult? Refusal) Value(string kind, string what, double? cos, double? sin, double? distance, TurnParts turn = default)
    {
        if (turn.Any && !JointKinds.Of(kind, @fixed: false, pivot: false, slider: false, planar: false, ball: true, turningSlide: false))
            return (null, OnlyBallTurns(kind));
        switch (kind)
        {
            case JointRecord.Ball:
                if (cos is not null || sin is not null || distance is not null)
                    return (null, Invalid($"A ball takes qw, qx, qy and qz for its {what}, and no cosine, no sine and no distance (ADR-0893)."));
                if (!turn.Any)
                    return (JointValue.None, null);
                if (turn is not { W: { } w, X: { } x, Y: { } y, Z: { } z })
                    return (null, Invalid("The numbers qw, qx, qy and qz of a ball come all four together (ADR-0893)."));
                if (!double.IsFinite((w * w) + (x * x) + (y * y) + (z * z)) || Placements.Turn(new BodyPlacement(w, x, y, z, 0, 0, 0)) is null)
                    return (null, Invalid("The numbers qw, qx, qy and qz of a ball are finite and not all zero, and give a turn (ADR-0893)."));
                return (JointValue.None with { Turn = new JointTurn(w, x, y, z) }, null);
            case JointRecord.TurningSlide:
                return cos is null && sin is null && distance is null ? (JointValue.None, null) : TurningSlideParts(JointValue.None, cos, sin, distance);
            case JointRecord.Fixed:
                return cos is null && sin is null && distance is null
                    ? (JointValue.None, null)
                    : (null, Invalid($"A fixed joint takes no {what} (ADR-0193 item 4)."));
            case JointRecord.Pivot:
                if (distance is not null)
                    return (null, Invalid($"A pivot takes a cosine and a sine for its {what}, and no distance (ADR-0193 item 4)."));
                if (cos is not { } c || sin is not { } s)
                    return (null, Invalid($"A pivot takes a cosine and a sine for its {what} (ADR-0193 item 4)."));
                if (!GivesTurn(c, s))
                    return (null, Invalid($"The cosine and the sine of the {what} of a pivot are finite and not both zero, and give a turn (ADR-0193 item 4)."));
                return (new JointValue(c, s, 0), null);
            case JointRecord.Planar:
                // ADR-0231 item 4 (phase P11c2, TASK-0543): a planar joint takes its value from the place of its child or from
                // its parts (PlanarParts), and no limits.
                return (null, Invalid($"A planar joint takes no {what} of this form: AddJoint takes its value from the place of the child, and SetJointValue takes cos and sin, u, v and distance (ADR-0231 item 4)."));
            case JointRecord.Slider:
                if (cos is not null || sin is not null)
                    return (null, Invalid($"A slider takes a distance for its {what}, and no cosine and no sine (ADR-0193 item 4)."));
                if (distance is not { } d || !double.IsFinite(d))
                    return (null, Invalid($"A slider takes a finite distance for its {what} (ADR-0193 item 4)."));
                return (new JointValue(1, 0, d), null);
            default:
                throw JointKinds.Unknown(kind);
        }
    }

    public static CommandHandlerResult OnlyBallTurns(string kind)
        => Invalid($"A joint of the kind {kind} takes no qw, qx, qy and qz: only a ball takes them (ADR-0893).");

    private static bool GivesTurn(double cos, double sin)
        => double.IsFinite((cos * cos) + (sin * sin)) && Placements.Turn(JointTree.Turn(cos, sin)) is not null;

    // ADR-0893: the new value of a turning slide from the parts of a command, as PlanarParts: a part that is not given stays.
    public static (JointValue? Value, CommandHandlerResult? Refusal) TurningSlideParts(JointValue current, double? cos, double? sin, double? distance)
    {
        ArgumentNullException.ThrowIfNull(current);
        if (cos is null && sin is null && distance is null)
            return (null, Invalid("A turning slide takes one part of its value at least: cos and sin, or distance (ADR-0893)."));
        if ((cos is null) != (sin is null))
            return (null, Invalid("The cosine and the sine of a turning slide come together (ADR-0893)."));
        if (distance is { } d && !double.IsFinite(d))
            return (null, Invalid("The distance of a turning slide is finite (ADR-0893)."));
        if (cos is { } c && sin is { } s && !GivesTurn(c, s))
            return (null, Invalid("The cosine and the sine of a turning slide are finite and not both zero, and give a turn (ADR-0893)."));
        return (new JointValue(cos ?? current.Cos, sin ?? current.Sin, distance ?? current.Distance), null);
    }

    // ADR-0231 item 4: the new value of a planar joint from the parts of SetJointValue. Each part that the command gives replaces
    // its part of the current value, and each other part stays, so a drag along the face gives U and V only. The cosine and the
    // sine come together and give a turn; each number is finite; the command gives one part at least.
    public static (JointValue? Value, CommandHandlerResult? Refusal) PlanarParts(JointValue current, double? cos, double? sin, double? distance, double? u, double? v)
    {
        ArgumentNullException.ThrowIfNull(current);
        if (cos is null && sin is null && distance is null && u is null && v is null)
            return (null, Invalid("A planar joint takes one part of its value at least: cos and sin, u, v or distance (ADR-0231 item 4)."));
        if ((cos is null) != (sin is null))
            return (null, Invalid("The cosine and the sine of a planar joint come together (ADR-0231 item 4)."));
        if (new[] { cos, sin, distance, u, v }.Any(part => part is { } number && !double.IsFinite(number)))
            return (null, Invalid("Each part of the value of a planar joint is finite (ADR-0231 item 4)."));
        if (cos is { } c && sin is { } s && !GivesTurn(c, s))
            return (null, Invalid("The cosine and the sine of a planar joint are not both zero, and give a turn (ADR-0231 item 4)."));
        return (new JointValue(cos ?? current.Cos, sin ?? current.Sin, distance ?? current.Distance) { U = u ?? current.U, V = v ?? current.V }, null);
    }

    // Item 5: the limits of a joint of the kind, or null. The four numbers of the limits of a pivot, or the two distances of a
    // slider, come all together or not at all; a fixed joint has no limits; the lower distance of a slider is not above the upper.
    public static (JointLimits? Limits, CommandHandlerResult? Refusal) Limits(
        string kind, double? lowerCos, double? lowerSin, double? upperCos, double? upperSin, double? lowerDistance, double? upperDistance, double? tiltCos)
    {
        var none = JointKinds.Of(kind, @fixed: "A fixed joint has no limits (ADR-0193 item 5).", pivot: null, slider: null, planar: "A planar joint has no limits (ADR-0231 item 4).",
            ball: null, turningSlide: null);
        double?[] turns = [lowerCos, lowerSin, upperCos, upperSin];
        double?[] distances = [lowerDistance, upperDistance];
        if (turns.All(part => part is null) && distances.All(part => part is null) && tiltCos is null)
            return (null, null);
        if (none is not null)
            return (null, Invalid(none));
        var isBall = JointKinds.Of(kind, @fixed: false, pivot: false, slider: false, planar: false, ball: true, turningSlide: false);
        if (tiltCos is not null && !isBall)
            return (null, Invalid($"A joint of the kind {kind} takes no tiltCos: only a ball has a limit of its lean (ADR-0893)."));
        if (JointKinds.Of(kind, @fixed: false, pivot: false, slider: false, planar: false, ball: true, turningSlide: true))
            return TwoLimits(isBall, turns, distances, tiltCos);
        var isPivot = JointKinds.Of(kind, @fixed: false, pivot: true, slider: false, planar: false, ball: false, turningSlide: false);
        if (isPivot && (distances.Any(part => part is not null) || turns.Any(part => part is null)))
            return (null, Invalid("The limits of a pivot are lowerCos, lowerSin, upperCos and upperSin, all four, and no distance (ADR-0193 item 5)."));
        if (!isPivot && (turns.Any(part => part is not null) || distances.Any(part => part is null)))
            return (null, Invalid("The limits of a slider are lowerDistance and upperDistance, both, and no cosine and no sine (ADR-0193 item 5)."));

        var (lower, refusal) = Value(kind, "lower limit", lowerCos, lowerSin, lowerDistance);
        if (refusal is not null)
            return (null, refusal);
        var (upper, second) = Value(kind, "upper limit", upperCos, upperSin, upperDistance);
        if (second is not null)
            return (null, second);
        if (!isPivot && lower!.Distance > upper!.Distance)
            return (null, Invalid($"The lower distance {lower.Distance} of a slider is above its upper distance {upper.Distance} (ADR-0193 item 5)."));
        return (new JointLimits(lower!, upper!), null);
    }

    // ADR-0893: the limits of a ball (its lean, and its own turn) or of a turning slide (its turn, and its travel). A turning slide takes one
    // or the two. A ball has its own turn limited only with a lean limit, because the own turn has no value at a lean of 180°.
    private static (JointLimits? Limits, CommandHandlerResult? Refusal) TwoLimits(bool isBall, double?[] turns, double?[] distances, double? tiltCos)
    {
        var (hasTurn, hasTravel) = (turns.Any(part => part is not null), distances.Any(part => part is not null));
        if (isBall && hasTravel)
            return (null, Invalid("The limits of a ball are tiltCos, or tiltCos with lowerCos, lowerSin, upperCos and upperSin, and no distance (ADR-0893)."));
        if ((hasTurn && turns.Any(part => part is null)) || (hasTravel && distances.Any(part => part is null)))
            return (null, Invalid("The limits lowerCos, lowerSin, upperCos and upperSin come all four together, and lowerDistance and upperDistance come together (ADR-0893)."));
        if (hasTurn && !(GivesTurn(turns[0]!.Value, turns[1]!.Value) && GivesTurn(turns[2]!.Value, turns[3]!.Value)))
            return (null, Invalid("The cosine and the sine of a limit are finite and not both zero, and give a turn (ADR-0893)."));
        if (hasTravel && !(double.IsFinite(distances[0]!.Value) && double.IsFinite(distances[1]!.Value) && distances[0] <= distances[1]))
            return (null, Invalid("The two distances of the limits of a turning slide are finite, and the lower one is not above the upper one (ADR-0893)."));
        if (tiltCos is { } tilt && !(tilt >= -1 && tilt < 1))
            return (null, Invalid("The number tiltCos of a ball is from -1 to below 1 (ADR-0893)."));
        if (isBall && !(tiltCos > (hasTurn ? -1 : double.NegativeInfinity)))
            return (null, Invalid("A ball with a limit of its own turn has also a limit of its lean: tiltCos above -1 (ADR-0893)."));
        return (new JointLimits(new JointValue(turns[0] ?? 1, turns[1] ?? 0, distances[0] ?? 0), new JointValue(turns[2] ?? 1, turns[3] ?? 0, distances[1] ?? 0))
        {
            TiltCos = tiltCos,
            Free = !hasTurn ? JointLimits.FreeTurn : !isBall && !hasTravel ? JointLimits.FreeTravel : null,
        }, null);
    }

    // Item 5: a value outside the limits of its joint.
    public static CommandHandlerResult? OutsideLimits(string kind, JointValue value, JointLimits? limits)
        => JointTree.InLimits(kind, value, limits)
            ? null
            : Failure(DiagnosticCodes.JointLimit, kind switch
            {
                JointRecord.Pivot => $"The turn ({value.Cos}, {value.Sin}) is outside the limits of the pivot, counterclockwise from ({limits!.Lower.Cos}, {limits.Lower.Sin}) to ({limits.Upper.Cos}, {limits.Upper.Sin}) (ADR-0193 item 5).",
                JointRecord.Slider => $"The distance {value.Distance} is outside the limits of the slider, from {limits!.Lower.Distance} to {limits.Upper.Distance} (ADR-0193 item 5).",
                JointRecord.TurningSlide => $"The turn ({value.Cos}, {value.Sin}) or the distance {value.Distance} is outside the limits of the turning slide: "
                    + (limits!.Free == JointLimits.FreeTurn ? "each turn" : $"the turn counterclockwise from ({limits.Lower.Cos}, {limits.Lower.Sin}) to ({limits.Upper.Cos}, {limits.Upper.Sin})")
                    + (limits.Free == JointLimits.FreeTravel ? ", each distance (ADR-0893)." : $", the distance from {limits.Lower.Distance} to {limits.Upper.Distance} (ADR-0893)."),
                JointRecord.Ball => $"The turn ({value.Turn?.W ?? 1}, {value.Turn?.X ?? 0}, {value.Turn?.Y ?? 0}, {value.Turn?.Z ?? 0}) is outside the limits of the ball: the cosine of its lean is {limits!.TiltCos} or more"
                    + (limits.Free == JointLimits.FreeTurn ? " (ADR-0893)." : $", and its own turn goes counterclockwise from ({limits.Lower.Cos}, {limits.Lower.Sin}) to ({limits.Upper.Cos}, {limits.Upper.Sin}) (ADR-0893)."),
                _ => throw JointKinds.Unknown(kind),
            });

    public static CommandHandlerResult UnknownState(string state)
        => Invalid($"The state '{state}' is not a state of a joint: {string.Join(", ", JointRecord.States)} (ADR-0194 item 1, ADR-0807 item 5).");

    // ADR-0193 item 6 and ADR-0237 item 1: a body takes one parent joint and then planar ones, and the joints close no loop. AddJoint and a
    // joint that stops waiting (ADR-0807 item 5) read this. A waiting joint is in no tree, so it passes both.
    public static CommandHandlerResult? TreeFault(IReadOnlyCollection<JointRecord> joints, string kind, Guid parent, Guid child)
    {
        if (!JointKinds.Of(kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: false) && JointTree.ParentOf(joints, child) is { } held)
            return Failure(DiagnosticCodes.JointParentInUse, $"The body '{child}' is the child of the joint '{held.Id}', and a later parent joint of a body must be planar (ADR-0237 item 1). The state \"waiting\" keeps the joint (ADR-0807 item 5).");
        return JointTree.IsAncestor(joints, child, parent)
            ? Failure(DiagnosticCodes.JointLoop, $"The body '{child}' is above the body '{parent}' in the tree of the joints, so the joint closes a loop (ADR-0193 item 6). The state \"waiting\" keeps the joint (ADR-0807 item 5).")
            : null;
    }

    // ADR-0237 item 1 and ADR-0807 item 5 (row S3.2, TASK-1626): a joint that comes back keeps its place in the log. A parent joint of the
    // child that is later in the log must be planar, or the bodies would obey the joint that comes back and not that one.
    public static CommandHandlerResult? LaterParentFault(Document document, JointRecord joint)
    {
        var order = JointTree.LogOrder(document);
        var place = order.GetValueOrDefault(joint.Id, JointTree.Last);
        return document.Joints.FirstOrDefault(other => other.ChildBodyId == joint.ChildBodyId && other.State != JointRecord.Waiting && !JointKinds.Of(other.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: false, turningSlide: false)
                && order.GetValueOrDefault(other.Id, JointTree.Last).CompareTo(place) > 0) is { } later
            ? Failure(DiagnosticCodes.JointParentInUse, $"The body '{joint.ChildBodyId}' is the child of the later joint '{later.Id}', and a later parent joint of a body must be planar (ADR-0237 item 1). The joint stays waiting (ADR-0807 item 5).")
            : null;
    }

    // Items 3 and 6: the new records of the child of the joint and of each body under it, when the parent and the child are
    // live. The joints are the joints of the Document with the change of the command.
    // ADR-0237 item 2 (phase P11d2, TASK-0550): the child takes its place from each of its parent joints (ParentPass), so a change
    // of one parent joint of a body with several parents places the body from all of them. PlaceByConnectors gives a joint that
    // the list does not hold, so the joint goes into the list.
    public static List<BodyRecord> Moved(Document document, IReadOnlyCollection<JointRecord> joints, JointRecord joint)
    {
        if (!joints.Any(other => other.Id == joint.Id))
            joints = [.. joints, joint];
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        // ADR-0194 item 2 (phase P11b, TASK-0489): a loose joint places nothing, so its child stays where it is, also when other
        // parent joints hold it. The next move of a parent places it from those joints.
        if (joint.State != JointRecord.Tight || !live.ContainsKey(joint.ParentBodyId) || !live.TryGetValue(joint.ChildBodyId, out var child)
            || ParentPass.Place(ParentPass.Parents(joints, JointTree.LogOrder(document), live, child.Handle.Id), body => Placements.Of(live[body])) is not { } pass)
            return [];
        var at = pass.Placement;
        var placed = child with { Placement = Placements.Stored(at) };
        var changed = placed == child ? new List<BodyRecord>() : [placed];
        changed.AddRange(JointTree.Below(document, joints, child.Handle.Id, at));
        return changed;
    }
}
