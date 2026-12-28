using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0201 (phase K13, TASK-0500): the envelope beyond a reference face. A solid of the owned kernel is a polyhedron, so the
// largest distance of a body beyond a plane is at one of its vertices. A vertex that a pivot turns is at the distance
// A + B c + C s for the turn (c, s) from the lower limit, so its largest distance over the travel is at an end of the travel or
// at the turn of the direction (B, C), when the travel holds it. A vertex that a slider moves is at a distance that is linear in
// the distance of the slider, so its largest distance is at an end. Each step uses + - * / and sqrt only, and the order of a turn
// is in exact numbers, so each platform gives the same answer, and the query writes nothing to the log.
public sealed class CheckEnvelopeQueryHandler : IQueryHandler
{
    public string QueryName => "CheckEnvelope";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["featureId"] = new("guid", Required: true),
            ["element"] = new("string", Required: true),
            ["itemId"] = new("guid"),
            ["jointId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["extent"] = new("number", Unit: UnitKinds.Length),
            ["bodyId"] = new("guid"),
            ["value"] = new("object"),
            ["normal"] = new("object"),
            ["jointId"] = new("guid"),
            ["taken"] = new("integer", Unit: UnitKinds.Count),
            ["excluded"] = new("array"),
            ["waitingJoints"] = new("array"),
            ["transmissions"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckEnvelopeQuery
    {
        QueryId = input.QueryId,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        FeatureId = (Guid)input.Parameters["featureId"]!,
        Element = (string)input.Parameters["element"]!,
        ItemId = input.Parameters.GetValueOrDefault("itemId") as Guid?,
        JointId = input.Parameters.GetValueOrDefault("jointId") as Guid?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        var envelope = (CheckEnvelopeQuery)query;

        // Item 1: the reference is a plane face of a live body, with its centre and its outward unit normal.
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == envelope.BodyId) is null)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No live body with id '{envelope.BodyId}' exists in the Document.");
        var (referenceSolid, referenceError) = MeasureTarget.SolidOf(document, envelope.BodyId);
        if (referenceSolid is null)
            return Failure(referenceError!);
        var name = new DatumReference(envelope.FeatureId, envelope.Element, envelope.ItemId);
        if (GetConnectorsQueryHandler.Faces(document, envelope.BodyId, referenceSolid).FirstOrDefault(face => face.Reference == name) is not { } reference)
            return Failure(DiagnosticCodes.CheckEnvelopeInvalid, $"The body '{envelope.BodyId}' has no face '{envelope.FeatureId}/{envelope.Element}' (ADR-0201 item 1).");
        if (reference.Kind != ConnectorKind.Plane || reference.Point is not { } centre || reference.Direction is not { } normal)
            return Failure(DiagnosticCodes.CheckEnvelopeInvalid, $"The face '{envelope.FeatureId}/{envelope.Element}' is not a plane, and the reference of an envelope is a plane face (ADR-0201 item 1).");
        double Beyond((double X, double Y, double Z) p) => ((p.X - centre.X) * normal.X) + ((p.Y - centre.Y) * normal.Y) + ((p.Z - centre.Z) * normal.Z);

        // Item 2: the bodies that the joint moves, the child and each body under it through tight joints.
        JointRecord? joint = null;
        var moving = new List<(BodyRecord Body, KernelSolid Shape)>();
        Func<JointValue, Dictionary<Guid, BodyPlacement>>? at = null;
        if (envelope.JointId is { } jointId)
        {
            if (document.Joints.FirstOrDefault(item => item.Id == jointId) is not { } found)
                return Failure(DiagnosticCodes.JointNotFound, $"No joint with id '{jointId}' exists in the document.");
            if (found.State == JointRecord.Waiting)
                return Failure(DiagnosticCodes.CheckEnvelopeInvalid, $"The joint '{jointId}' waits, so it moves nothing (ADR-0807 item 6).");
            // ADR-0231 item 5 (phase P11c2, TASK-0543): a planar joint has no travel.
            if (JointKinds.Of(found.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: true, turningSlide: true))
                return Failure(DiagnosticCodes.JointKindUnsupported, $"The joint '{jointId}' is {found.Kind}, and CheckEnvelope moves a pivot or a slider only (ADR-0231 item 5).");
            // ADR-0237 item 6 (phase P11d2, TASK-0550): the envelope moves the tree under the joint, so a body with several parents is refused.
            if (JointTree.SeveralParentsBelow(document, found.ChildBodyId) is { } several)
                return Failure(DiagnosticCodes.JointParentsUnsupported, $"The joint '{jointId}' moves the body '{several}' has several parent joints, and CheckEnvelope moves a body with one parent joint only (ADR-0237 item 6).");
            if (!JointKinds.Of(found.Kind, @fixed: false, pivot: true, slider: true, planar: false, ball: false, turningSlide: false) || found.Limits is null)
                return Failure(DiagnosticCodes.CheckEnvelopeInvalid, $"The joint '{jointId}' is not a pivot or a slider with limits, and an envelope over a travel moves a joint from its lower to its upper limit (ADR-0201 item 2).");
            var parent = document.Bodies.FirstOrDefault(body => body.Handle.Id == found.ParentBodyId);
            var child = document.Bodies.FirstOrDefault(body => body.Handle.Id == found.ChildBodyId);
            if (parent is null || child is null)
                return Failure(DiagnosticCodes.GeomBodyNotFound, $"The parent or the child of the joint '{jointId}' is not a live body, so the joint places nothing.");
            foreach (var body in new[] { child }.Concat(JointTree.Subtree(document, document.Joints, child.Handle.Id, BodyPlacement.Identity).Select(item => item.Body)))
            {
                if (body.Handle.Id == envelope.BodyId)
                    return Failure(DiagnosticCodes.CheckEnvelopeInvalid, $"The body '{envelope.BodyId}' of the reference face moves with the joint '{jointId}', so the face has no one place (ADR-0201 item 2).");
                // Finding E265 of the codebase review of 2026-11-29 (TASK-0502): an excluded body is not taken (item 4), so it needs
                // no solid; a mesh body or a body with a fault gets the code of the measure queries, as a body that does not move.
                if (body.RoleOrPrint == BodyRecord.Excluded)
                    continue;
                if (!body.HasExactSolid() || body.OwnFault() is not null)
                    return Failure(MeasureTarget.SolidOf(document, body.Handle.Id).Error!);
                var (shape, reason) = KernelProjection.OfRecord(document, body, local: true);
                if (shape is null)
                    return Failure(new ErrorDetail(DiagnosticCodes.GeomFacesFailed, reason!));
                moving.Add((body, shape));
            }

            joint = found;
            var parentPlacement = Placements.Of(parent);
            at = value =>
            {
                var placement = JointTree.Child(parentPlacement, found with { Value = value });
                var placed = new Dictionary<Guid, BodyPlacement> { [child.Handle.Id] = placement };
                foreach (var (body, below) in JointTree.Subtree(document, document.Joints, child.Handle.Id, placement))
                    placed[body.Handle.Id] = below;
                return placed;
            };
        }

        // Items 3 and 4: the taken bodies are each live body with the role print or context; the reference face is on its plane,
        // so the extent is at least 0.
        var best = (Extent: 0.0, Body: envelope.BodyId, Value: (JointValue?)null);
        void Take(double extent, Guid body, JointValue? value)
        {
            if (extent > best.Extent)
                best = (extent, body, value);
        }

        var movingIds = moving.Select(item => item.Body.Handle.Id).ToHashSet();
        var excluded = new List<Guid>();
        var taken = 0;
        foreach (var body in LogOrder.Bodies(document))
        {
            if (body.RoleOrPrint == BodyRecord.Excluded)
            {
                excluded.Add(body.Handle.Id);
                continue;
            }

            taken++;
            if (movingIds.Contains(body.Handle.Id))
                continue;
            var (solid, error) = MeasureTarget.SolidOf(document, body.Handle.Id);
            if (solid is null)
                return Failure(error!);
            foreach (var vertex in Corners(solid))
                Take(Beyond(vertex.ToDoubles()), body.Handle.Id, null);
        }

        var turning = moving;
        if (joint is { Limits: { } limits } && at is not null && turning.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            if (JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: true, planar: false, ball: false, turningSlide: false))
            {
                // Item 2: a slider moves each vertex along a line, so the ends of the travel give its largest distance.
                foreach (var end in new[] { limits.Lower, limits.Upper })
                {
                    var placed = at(end);
                    foreach (var (body, shape) in turning)
                        foreach (var vertex in Corners(shape))
                            Take(Beyond(Place(placed[body.Handle.Id], vertex.ToDoubles())), body.Handle.Id, end);
                }
            }
            else
            {
                Pivot(limits, turning, at, Beyond, Take);
            }
        }

        return Task.FromResult(QueryHandlerResult.Success(new EnvelopeInfo(best.Extent, best.Body, best.Value, normal, envelope.JointId, taken, excluded)
        {
            WaitingJoints = JointTree.WaitingAt(document, movingIds, asOnePiece: true) is { Count: > 0 } waiting ? waiting : null,
            Transmissions = envelope.JointId is { } set && JointTree.TransmissionsLeftOut(document, new HashSet<Guid> { set }) is { Count: > 0 } transmissions ? transmissions : null,
        }));
    }

    // Item 2: the largest distance of each vertex that a pivot turns. The vertex at the turn (c, s) from the lower limit is at the
    // distance A + B c + C s; the placements at 0, 90 and 180 degrees from the lower limit give A, B and C, so no sign of the turn
    // is assumed. The largest value on the travel is at the lower limit, at the upper limit, or A + sqrt(B² + C²) at the turn of
    // the direction (B, C) when the travel holds that turn. The travel holds a turn when its angle from the lower limit, from 0 to
    // 360 degrees, is not above the angle of the upper limit, which the order of the rational numbers of the doubles decides.
    private static void Pivot(
        JointLimits limits,
        List<(BodyRecord Body, KernelSolid Shape)> turning,
        Func<JointValue, Dictionary<Guid, BodyPlacement>> at,
        Func<(double X, double Y, double Z), double> beyond,
        Action<double, Guid, JointValue?> take)
    {
        var lower = Unit(limits.Lower.Cos, limits.Lower.Sin);
        var upper = Unit(limits.Upper.Cos, limits.Upper.Sin);
        var rest = Unit(Divide(upper, lower));
        var (lc, ls) = (Rational.FromDouble(limits.Lower.Cos), Rational.FromDouble(limits.Lower.Sin));
        var (uc, us) = (Rational.FromDouble(limits.Upper.Cos), Rational.FromDouble(limits.Upper.Sin));
        var exactRest = ((uc * lc) + (us * ls), (us * lc) - (uc * ls));

        var zero = at(Value(lower));
        var quarter = at(Value(Multiply(lower, (0, 1))));
        var half = at(Value(Multiply(lower, (-1, 0))));
        foreach (var (body, shape) in turning)
        {
            var id = body.Handle.Id;
            foreach (var vertex in Corners(shape))
            {
                var local = vertex.ToDoubles();
                var d0 = beyond(Place(zero[id], local));
                var d90 = beyond(Place(quarter[id], local));
                var d180 = beyond(Place(half[id], local));
                var a = (d0 + d180) / 2;
                var b = (d0 - d180) / 2;
                var c = d90 - a;
                take(d0, id, Value(lower));
                take(a + (b * rest.C) + (c * rest.S), id, Value(upper));
                if (b == 0 && c == 0)
                    continue;
                if (NotAfter((Rational.FromDouble(b), Rational.FromDouble(c)), exactRest))
                {
                    var length = Math.Sqrt((b * b) + (c * c));
                    take(a + length, id, Value(Unit(Multiply(lower, (b / length, c / length)))));
                }
            }
        }
    }

    private static (double X, double Y, double Z) Place(BodyPlacement placement, (double X, double Y, double Z) p)
        => Placements.Apply(placement, p.X, p.Y, p.Z);

    private static IEnumerable<Vector3R> Corners(KernelSolid solid) => solid.Polygons.SelectMany(polygon => polygon.Vertices).Distinct();

    // True when the angle of a counterclockwise from the axis x, from 0 to 360 degrees, is not above the angle of b, as
    // JointTree.InLimits orders two turns: each direction is in the half [0°, 180°) or [180°, 360°), and in one half the sign of
    // the cross product a × b orders the two.
    private static bool NotAfter((Rational C, Rational S) a, (Rational C, Rational S) b)
    {
        static int Half((Rational C, Rational S) p) => p.S.Sign > 0 || (p.S.Sign == 0 && p.C.Sign > 0) ? 0 : 1;
        var (ha, hb) = (Half(a), Half(b));
        return ha != hb ? ha < hb : ((a.C * b.S) - (a.S * b.C)).Sign >= 0;
    }

    private static (double C, double S) Unit(double c, double s)
    {
        var r = Math.Sqrt((c * c) + (s * s));
        return (c / r, s / r);
    }

    private static (double C, double S) Unit((double C, double S) turn) => Unit(turn.C, turn.S);

    private static JointValue Value((double C, double S) turn) => new(turn.C, turn.S, 0);

    private static (double C, double S) Multiply((double C, double S) a, (double C, double S) b)
        => ((a.C * b.C) - (a.S * b.S), (a.C * b.S) + (a.S * b.C));

    // The turn a after the turn b is taken back: a times the conjugate of b.
    private static (double C, double S) Divide((double C, double S) a, (double C, double S) b)
        => ((a.C * b.C) + (a.S * b.S), (a.S * b.C) - (a.C * b.S));

    private static Task<QueryHandlerResult> Failure(string code, string message) => Failure(new ErrorDetail(code, message));

    private static Task<QueryHandlerResult> Failure(ErrorDetail error) => Task.FromResult(QueryHandlerResult.Failure(error));
}
