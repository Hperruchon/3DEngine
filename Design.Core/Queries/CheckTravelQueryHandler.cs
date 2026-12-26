using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Exact;
using Design.Core.Features;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0195 (phase K12a, TASK-0490): the travel of a pivot. The query turns the child of the joint and each body under it through
// tight joints in memory, from the lower limit to the upper limit, and gives the first contact with a body that does not turn
//. Each step uses + - * / and sqrt only, so each platform gives the same answer, and the query
// writes nothing to the log.
public sealed class CheckTravelQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "CheckTravel";
    public int SchemaVersion => 1;

    // Item 3: the gap of a contact by default, in millimetres. Finding E273 of the codebase review of 2026-12-13: the value is the
    // global length value, so a change of it reaches this query.
    public const double DefaultTolerance = LengthTolerance.Length;

    // ADR-0239 item 2 (phase P11e, TASK-0552, the answer of the owner of 2026-12-14): the most distance in millimetres that a point
    // moves between two samples of a travel that moves a body of a joint pair.
    public const double JointStep = 1.0;

    // ADR-0616 item 7: the length in millimetres at which the halving of a joint overlap stops, so the place is right to 0.001 mm.
    private const double Fine = 0.0001;

    // ADR-0616 item 7: the length in millimetres after the start of an overlap at which the travel looks if the overlap grows.
    private const double Ahead = 0.05;

    // Item 5: the most samples of one travel. A travel that needs more is refused, so it cannot hold the session.
    internal const int SampleLimit = 4096;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["jointId"] = new("guid", Required: true),
            ["tolerance"] = new("number", Unit: UnitKinds.Length),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["jointId"] = new("guid"),
            ["free"] = new("boolean"),
            ["contact"] = new("object"),
            ["movingBodyId"] = new("guid"),
            ["fixedBodyId"] = new("guid"),
            ["gap"] = new("number", Unit: UnitKinds.Length),
            ["samples"] = new("integer", Unit: UnitKinds.Count),
            ["radius"] = new("number", Unit: UnitKinds.Length),
            ["tolerance"] = new("number", Unit: UnitKinds.Length),
            ["lower"] = new("object"),
            ["upper"] = new("object"),
            ["waitingJoints"] = new("array"),
            ["transmissions"] = new("array"),
            ["catches"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckTravelQuery
    {
        QueryId = input.QueryId,
        JointId = (Guid)input.Parameters["jointId"]!,
        Tolerance = input.Parameters.GetValueOrDefault("tolerance") as double?,
    };

    // A body of the travel: its solid and the tree of its pieces in the Document now, or the solid of its shape for a body that
    // turns. ADR-0206 items 1 and 2 (phase K24, TASK-0493): each solid is a copy with its tiles joined.
    private sealed record Part(Guid Id, KernelSolid Solid, NearestPoints.Tree Tree, Vector3R Low, Vector3R High);

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => SplitQuery.Whole(this, query, document, backend, ct);

    // ADR-0276 item 4 (P0.248, TASK-0616; finding E275): the part in the serial section reads the joint, the solids of the bodies
    // that turn and of the bodies that stay, the joints, the order of the log and the live bodies. The joins of the tiles and the
    // samples come after the section, in Rest.
    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        var travel = (CheckTravelQuery)query;
        var tolerance = travel.Tolerance ?? DefaultTolerance;
        if (!(tolerance > 0 && double.IsFinite(tolerance)))
            return Refused(DiagnosticCodes.CheckTravelInvalid, $"The tolerance of a travel is a finite length above zero, and the query gives {tolerance} (ADR-0195 item 3).");
        if (document.Joints.FirstOrDefault(joint => joint.Id == travel.JointId) is not { } joint)
            return Refused(DiagnosticCodes.JointNotFound, $"No joint with id '{travel.JointId}' exists in the document.");
        // ADR-0231 item 5 (phase P11c2, TASK-0543): a planar joint has no travel.
        if (joint.Kind == JointRecord.Planar)
            return Refused(DiagnosticCodes.JointKindUnsupported, $"The joint '{joint.Id}' is planar, and CheckTravel moves a pivot or a slider only (ADR-0231 item 5).");
        // ADR-0237 item 6 (phase P11d2, TASK-0550): the travel moves the tree under the joint, so a body with several parents is refused.
        if (JointTree.SeveralParentsBelow(document, joint.ChildBodyId) is { } several)
            return Refused(DiagnosticCodes.JointParentsUnsupported, $"The joint '{joint.Id}' moves the body '{several}' has several parent joints, and CheckTravel moves a body with one parent joint only (ADR-0237 item 6).");
        // ADR-0196 item 1 (phase K12b, TASK-0491): a slider with limits has a travel too.
        if (joint.Kind is not (JointRecord.Pivot or JointRecord.Slider) || joint.Limits is not { } limits)
            return Refused(DiagnosticCodes.CheckTravelInvalid, $"The joint '{joint.Id}' is not a pivot or a slider with limits, and a travel moves a joint from its lower to its upper limit (ADR-0195 item 1, ADR-0196 item 1).");
        if (joint.State == JointRecord.Waiting)
            return Refused(DiagnosticCodes.CheckTravelInvalid, $"The joint '{joint.Id}' waits, so it moves nothing (ADR-0807 item 6).");
        var parent = document.Bodies.FirstOrDefault(body => body.Handle.Id == joint.ParentBodyId);
        var child = document.Bodies.FirstOrDefault(body => body.Handle.Id == joint.ChildBodyId);
        if (parent is null || child is null)
            return Refused(DiagnosticCodes.GeomBodyNotFound, $"The parent or the child of the joint '{joint.Id}' is not a live body, so the joint places nothing.");

        // Item 2: the bodies that turn are the child and each body under it through tight joints; each other live body does not
        // turn. ADR-0239 item 2 (phase P11e, TASK-0552): a pair of the two bodies of a joint is no longer exempt. Its contact does not
        // stop the travel, and its overlap does.
        var parentPlacement = Placements.Of(parent);
        var moving = new List<(BodyRecord Body, KernelSolid Shape)>();
        foreach (var body in new[] { child }.Concat(JointTree.Subtree(document, document.Joints, child.Handle.Id, BodyPlacement.Identity).Select(item => item.Body)))
        {
            var (solid, error) = MeasureTarget.SolidOf(document, body.Handle.Id);
            if (solid is null)
                return Refused(error!);
            if (KernelProjection.OfRecord(document, body, local: true).Solid is not { } shape)
                return Refused(DiagnosticCodes.GeomFacesFailed, $"The body '{body.Handle.Id}' has no solid of its shape.");
            moving.Add((body, shape));
        }

        var turning = moving.Select(item => item.Body.Handle.Id).ToHashSet();
        var still = new List<(Guid Id, KernelSolid Solid)>();
        foreach (var body in LogOrder.Bodies(document).Where(body => !turning.Contains(body.Handle.Id)))
        {
            var (solid, error) = MeasureTarget.SolidOf(document, body.Handle.Id);
            if (solid is null)
                return Refused(error!);
            still.Add((body.Handle.Id, solid));
        }

        // ADR-0206 items 3 and 4 (phase K24, TASK-0493): the count of the pieces before the join, with the limit of the pair check;
        // then each sample counts its tests as they run, with the limit of one check.
        var pieces = moving.Sum(m => (long)m.Shape.Polygons.Count) + still.Sum(s => (long)s.Solid.Polygons.Count);
        if (pieces > CheckInterferenceQueryHandler.PieceLimit)
            return Refused(DiagnosticCodes.CheckWorkLimit, $"The travel holds {pieces} pieces of its bodies, above the limit of {CheckInterferenceQueryHandler.PieceLimit} (ADR-0206 item 4).");
        var joints = document.Joints.ToList();
        var order = JointTree.LogOrder(document);
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        var waiting = JointTree.WaitingAt(document, turning, asOnePiece: true);
        var transmissions = JointTree.TransmissionsLeftOut(document, new HashSet<Guid> { joint.Id });
        // ADR-0618 item 6: only a slider moves a lid along its way with no turn.
        var catches = joint.Kind == JointRecord.Slider ? LidCatch.Of(document, document.Bodies) : [];
        return token => WithLeftOut(Rest(travel, tolerance, joint, limits, parentPlacement, child, moving, still, catches, joints, order, live, token), waiting, transmissions);
    }

    // ADR-0807 item 6 (row S3.2, TASK-1626): the bodies behind a waiting joint or a transmission did not move, so a travel with no contact is not verified. A
    // contact that the travel found stays a contact.
    private static QueryHandlerResult WithLeftOut(QueryHandlerResult result, IReadOnlyList<Guid> waiting, IReadOnlyList<Guid> transmissions)
        => waiting.Count + transmissions.Count > 0 && result.Result is TravelInfo info
            ? Success(info with { Free = info.Free == true ? null : info.Free, WaitingJoints = waiting.Count > 0 ? waiting : null, Transmissions = transmissions.Count > 0 ? transmissions : null })
            : result;

    // ADR-0276 item 4: the part after the section. It reads the copy that Begin made, and no Document and no backend.
    private static QueryHandlerResult Rest(
        CheckTravelQuery travel,
        double tolerance,
        JointRecord joint,
        JointLimits limits,
        BodyPlacement parentPlacement,
        BodyRecord child,
        List<(BodyRecord Body, KernelSolid Shape)> moving,
        List<(Guid Id, KernelSolid Solid)> still,
        IReadOnlyList<LidCatch> catches,
        List<JointRecord> joints,
        Dictionary<Guid, (int Entry, int Index)> order,
        Dictionary<Guid, BodyRecord> live,
        CancellationToken ct)
    {
        moving = [.. moving.Select(m => (m.Body, m.Shape.JoinedTiles(ct)))];
        var parts = still.Select(s => Of(s.Id, s.Solid.JoinedTiles(ct))).ToList();

        var joined = joints.Select(other => Key(other.ParentBodyId, other.ChildBodyId)).ToHashSet();
        var all = moving.SelectMany(m => parts.Select(s => (Moving: m, Still: s))).ToList();
        var touches = new List<CatchTouch>();
        foreach (var lid in catches)
            all = Bent(lid, all);
        var pairs = all.Where(pair => !joined.Contains(Key(pair.Moving.Body.Handle.Id, pair.Still.Id))).ToList();
        var jointPairs = all.Where(pair => joined.Contains(Key(pair.Moving.Body.Handle.Id, pair.Still.Id))).ToList();

        // Item 2: the placement of each body that turns at a value of the joint.
        Dictionary<Guid, BodyPlacement> At(JointValue value)
        {
            var at = JointTree.Child(parentPlacement, joint with { Value = value });
            var placed = new Dictionary<Guid, BodyPlacement> { [child.Handle.Id] = at };
            foreach (var (body, placement) in JointTree.Subtree(order, live, joints, child.Handle.Id, at))
                placed[body.Handle.Id] = placement;
            return placed;
        }

        if (joint.Kind == JointRecord.Slider)
        {
            var slid = Slide(joint, limits, parentPlacement, At, pairs, jointPairs, tolerance, travel.WorkLimit, ct);
            return slid.Result is TravelInfo way && touches.FindAll(touch => way.Contact is null || touch.Touch < way.Contact.Distance - way.Lower.Distance) is { Count: > 0 } passed
                ? Success(way with { Catches = passed })
                : slid;
        }

        // ADR-0618 item 6 (row B5.5, TASK-1229): when the arms of a lid can bend past the bumps of its box, the lid with full slits goes against the box
        // without the bumps, and each hook goes past its own bump only. All the other parts of the two bodies stop each other as before.
        List<((BodyRecord Body, KernelSolid Shape) Moving, Part Still)> Bent(LidCatch lid, List<((BodyRecord Body, KernelSolid Shape) Moving, Part Still)> before)
        {
            var goes = moving.Exists(m => m.Body.Handle.Id == lid.LidId);
            if (goes == moving.Exists(m => m.Body.Handle.Id == lid.BoxId))
                return before;
            var (one, other) = goes ? (lid.LidId, lid.BoxId) : (lid.BoxId, lid.LidId);
            var frame = joint.Parent.Frame;
            var (x, y, z) = Placements.Direction(parentPlacement, frame.Normal.X, frame.Normal.Y, frame.Normal.Z);
            var placed = At(limits.Lower);
            BodyPlacement Where(Guid id) => placed.TryGetValue(id, out var moved) ? moved : Placements.Of(live[id]);
            var beside = moving.Where(m => m.Body.Handle.Id != one && goes).Select(m => Placements.Apply(placed[m.Body.Handle.Id], m.Shape))
                .Concat(goes ? [] : parts.Where(part => part.Id != other).Select(part => part.Solid)).Select(solid => (solid, true));
            // A still body can be fixed to a still lid, so each one counts as fixed.
            var span = Rational.FromDouble(limits.Upper.Distance) - Rational.FromDouble(limits.Lower.Distance);
            if (lid.Touches(Where(lid.LidId), Where(lid.BoxId), goes, Vector3R.FromDoubles(x, y, z), span, beside, ct) is not { } found || lid.Made(ct) is not { } made)
                return before;
            touches.AddRange(found);
            Part Still(KernelSolid solid) => Of(other, Placements.Apply(Where(other), solid));
            var body = moving.Find(m => m.Body.Handle.Id == one).Body;
            return
            [
                .. before.Where(pair => pair.Moving.Body.Handle.Id != lid.LidId && pair.Still.Id != lid.LidId),
                .. goes
                    ? parts.Where(part => part.Id != other).Select(part => ((body, made.Full), part))
                    : moving.Where(m => m.Body.Handle.Id != one).Select(m => (m, Still(made.Full))),
                .. made.Pairs().Select(pair => goes ? ((body, pair.Lid), Still(pair.Box)) : ((body, pair.Box), Still(pair.Lid))),
            ];
        }

        var (lower, upper) = (Unit(limits.Lower.Cos, limits.Lower.Sin), Unit(limits.Upper.Cos, limits.Upper.Sin));

        // Item 3: the radius is the largest distance of a vertex that turns from the axis of the pivot, with a margin for the
        // rounding of the doubles.
        var frame = joint.Parent.Frame;
        var (ox, oy, oz) = Placements.Apply(parentPlacement, frame.Origin.X, frame.Origin.Y, frame.Origin.Z);
        var (nx, ny, nz) = Placements.Direction(parentPlacement, frame.Normal.X, frame.Normal.Y, frame.Normal.Z);
        var length = Math.Sqrt((nx * nx) + (ny * ny) + (nz * nz));
        (nx, ny, nz) = (nx / length, ny / length, nz / length);
        var start = At(Value(lower));
        var squared = 0.0;
        foreach (var (body, shape) in moving)
        {
            foreach (var vertex in shape.Polygons.SelectMany(polygon => polygon.Vertices))
            {
                var (vx, vy, vz) = vertex.ToDoubles();
                var (px, py, pz) = Placements.Apply(start[body.Handle.Id], vx, vy, vz);
                var (dx, dy, dz) = (px - ox, py - oy, pz - oz);
                var along = (dx * nx) + (dy * ny) + (dz * nz);
                squared = Math.Max(squared, (dx * dx) + (dy * dy) + (dz * dz) - (along * along));
            }
        }

        var radius = Math.Sqrt(squared);
        var bound = (radius * (1 + 1e-9)) + 1e-9;

        // Item 3: the smallest gap of a pair at a value of the joint. The first sample also finds an overlap, which has the gap 0;
        // after it a contact comes before an overlap, because no step passes a gap. ADR-0206 item 3: a sample whose tests pass the
        // limit of one check gives null. ADR-0239 item 2: a joint pair whose overlap is thicker than the global length value gives
        // the gap 0 at each sample; its contact gives no gap.
        (double Gap, Guid Moving, Guid Still, bool Joint)? Sample((double C, double S) value, bool first)
        {
            var placed = At(Value(value));
            var work = new NearestPoints.WorkCount(travel.WorkLimit);
            switch (JointOverlap(jointPairs, placed, work, ct))
            {
                case null:
                    return null;
                case ({ } overlapMoving, { } overlapStill):
                    return (0, overlapMoving, overlapStill, true);
            }

            var best = (Gap: double.PositiveInfinity, Moving: Guid.Empty, Still: Guid.Empty, Joint: false);
            foreach (var group in pairs.GroupBy(pair => pair.Moving.Body.Handle.Id))
            {
                var shape = group.First().Moving.Shape;
                var part = Of(group.Key, Placements.Apply(placed[group.Key], shape));
                foreach (var (_, other) in group)
                {
                    ct.ThrowIfCancellationRequested();
                    var overlap = false;
                    if (first && ShareVolume(part, other))
                    {
                        var (done, solid) = CheckInterferenceQueryHandler.Boolean(count => PlanarBoolean.Intersect(part.Solid, other.Solid, count, ct), work);
                        if (!done)
                            return null;
                        overlap = solid is not null;
                    }

                    double gap;
                    if (overlap)
                        gap = 0;
                    else if (NearestPoints.Nearest(part.Tree, other.Tree, work, ct) is { } near)
                        gap = Math.Sqrt(near.Squared.ToDouble());
                    else
                        return null;
                    if (gap < best.Gap)
                        best = (gap, group.Key, other.Id, false);
                }
            }

            return best;
        }

        // Items 3 and 4: the conservative advance. At each sample the gap g bounds the turn to the next sample: each point that
        // turns moves at most the radius times the chord of the step, so a step whose chord times the bound is below g passes no
        // contact. The step is the rest of the travel, halved until it is not above a half turn and its chord is small enough.
        // Finding E259 of the third codebase review of 2026-11-28 (TASK-0498): the turn from the lower to the upper limit in exact
        // numbers, as JointTree.InLimits takes it. When it is below a half turn and the doubles of the first rest round to a turn
        // just below a whole turn, the rest is below the rounding, so no travel is left (ADR-0195, History).
        var (lc, ls) = (Rational.FromDouble(limits.Lower.Cos), Rational.FromDouble(limits.Lower.Sin));
        var (uc, us) = (Rational.FromDouble(limits.Upper.Cos), Rational.FromDouble(limits.Upper.Sin));
        var (rc, rs) = ((uc * lc) + (us * ls), (us * lc) - (uc * ls));
        var belowHalf = rs.Sign > 0 || (rs.Sign == 0 && rc.Sign > 0);

        // ADR-0616 item 7: the middle of the turn between two values, or null when no point goes more than the length between them.
        (double C, double S)? Middle((double C, double S) from, (double C, double S) to, double length)
        {
            var turn = Divide(to, from);
            return !Beyond(turn) && Chord(turn) * bound <= length ? null : Unit(Multiply(from, Half(turn)));
        }

        var value = lower;
        var clear = new List<(double C, double S)>();
        for (var samples = 1; ; samples++)
        {
            if (samples > SampleLimit)
                return Failure(DiagnosticCodes.CheckWorkLimit, $"The travel needs more than {SampleLimit} samples at the tolerance {tolerance} mm (ADR-0195 item 5).");
            if ((pairs.Count + jointPairs.Count == 0 ? (double.PositiveInfinity, Guid.Empty, Guid.Empty, false) : Sample(value, samples == 1)) is not var (gap, movingId, stillId, overlaps))
                return Failure(DiagnosticCodes.CheckWorkLimit, $"One sample of the travel passed the limit of {travel.WorkLimit} tests of the pieces of its bodies (ADR-0206 item 3).");
            if (overlaps)
            {
                if (FirstOverlap(clear, value, (movingId, stillId), Middle, turn => At(Value(turn)), jointPairs, travel.WorkLimit, ct) is not var (place, one, other))
                    return Failure(DiagnosticCodes.CheckWorkLimit, $"One sample of the travel passed the limit of {travel.WorkLimit} tests of the pieces of its bodies (ADR-0206 item 3).");
                (value, movingId, stillId) = (place, one, other);
            }

            if (gap <= tolerance)
                return Success(new TravelInfo(joint.Id, false, Value(value), movingId, stillId, gap, samples, radius, tolerance, Value(lower), Value(upper)));
            clear.Add(value);

            var rest = Divide(upper, value);

            // Finding E264 of the codebase review of 2026-11-29 (TASK-0502): the other direction of E259. When the exact turn is
            // beyond a half turn and the doubles of the first rest round to a turn at or just above zero, the travel is a turn just
            // below a whole turn, which starts with a half turn (ADR-0195, History).
            var nearWhole = samples == 1 && !belowHalf && rest.C > 0 && !Beyond(rest);
            if (nearWhole)
                rest = (1, -double.Epsilon);
            else if ((rest.S == 0 && rest.C > 0) || value == upper || (samples == 1 && belowHalf && rest.C > 0 && Beyond(rest)))
                return Success(new TravelInfo(joint.Id, true, null, null, null, null, samples, radius, tolerance, Value(lower), Value(upper)));

            var step = rest;
            var whole = true;
            var allowed = gap * (1 - 1e-9) / bound;

            // ADR-0239 item 2: with a joint pair, no point turns more than JointStep between two samples.
            if (jointPairs.Count > 0)
                allowed = Math.Min(allowed, JointStep / bound);
            while (Beyond(step) || Chord(step) > allowed)
            {
                step = Half(step);
                whole = false;
            }

            value = whole ? upper : Unit(Multiply(value, step));
        }
    }

    // ADR-0196 items 2 and 3 (phase K12b, TASK-0491): the exact sweep of a slider. The bodies that move go along the normal n of the
    // parent connector in the Document, from the lower to the upper distance, with no turn. Two polyhedra that move apart from an
    // overlap first touch at a vertex of the one on a face of the other, or at an edge of the one on an edge of the other, so the
    // first contact is the smallest distance of these events, each the root of one linear equation in rational numbers. The first
    // value also finds an overlap. The answer has the gap 0 at the contact; the tolerance is not used.
    // ADR-0239 item 2 (phase P11e, TASK-0552): a joint pair has no event of the sweep. Its overlap is tested at samples from the lower
    // distance, at most JointStep apart, until the first contact of the sweep; the first sample with an overlap stops the travel. ADR-0616 item 7:
    // the place of that contact is the last sample, so an overlap that comes just before it is found, and the place of an overlap is found by halving.
    private static QueryHandlerResult Slide(
        JointRecord joint,
        JointLimits limits,
        BodyPlacement parentPlacement,
        Func<JointValue, Dictionary<Guid, BodyPlacement>> at,
        List<((BodyRecord Body, KernelSolid Shape) Moving, Part Still)> pairs,
        List<((BodyRecord Body, KernelSolid Shape) Moving, Part Still)> jointPairs,
        double tolerance,
        long limit,
        CancellationToken ct)
    {
        var frame = joint.Parent.Frame;
        var (nx, ny, nz) = Placements.Direction(parentPlacement, frame.Normal.X, frame.Normal.Y, frame.Normal.Z);
        var n = Vector3R.FromDoubles(nx, ny, nz);
        var low = Rational.FromDouble(limits.Lower.Distance);
        var span = Rational.FromDouble(limits.Upper.Distance) - low;
        var sweeps = pairs.Sum(pair => ExactSweep.Work(pair.Moving.Shape, pair.Still.Solid));
        if (sweeps > ExactSweep.SweepLimit)
            return Failure(DiagnosticCodes.CheckWorkLimit, $"The sweep of the slider needs {sweeps} tests of the features of its bodies, above the limit of {ExactSweep.SweepLimit} (ADR-0196 item 3).");
        var start = at(limits.Lower);
        var work = new NearestPoints.WorkCount(limit);
        var refused = Failure(DiagnosticCodes.CheckWorkLimit, $"The test of the contacts at the lower limit of the slider passed the limit of {limit} tests of the pieces of its bodies (ADR-0206 item 3).");

        Rational? best = null;
        var (movingId, stillId) = (Guid.Empty, Guid.Empty);
        foreach (var (moving, still) in pairs)
        {
            ct.ThrowIfCancellationRequested();
            var solid = Placements.Apply(start[moving.Body.Handle.Id], moving.Shape);
            var part = Of(moving.Body.Handle.Id, solid);

            // Finding E257 of the third codebase review of 2026-11-28 (TASK-0498): a pair that touches at the lower limit, at an
            // exact distance of zero, has its contact there, as a pivot has (ADR-0196, History). A face parallel to the direction
            // gives no event of the sweep, so the sweep alone takes a later vertex for the first contact.
            var overlap = false;
            if (ShareVolume(part, still))
            {
                var (done, shared) = CheckInterferenceQueryHandler.Boolean(count => PlanarBoolean.Intersect(solid, still.Solid, count, ct), work);
                if (!done)
                    return refused;
                overlap = shared is not null;
            }

            var touch = false;
            if (!overlap)
            {
                if (NearestPoints.Nearest(part.Tree, still.Tree, work, ct) is not { } near)
                    return refused;
                touch = near.Squared.IsZero;
            }

            var first = overlap || touch ? Rational.Zero : ExactSweep.First(solid, still.Solid, n, span, ct);
            if (first is { } distance && (best is null || distance < best.Value))
                (best, movingId, stillId) = (distance, moving.Body.Handle.Id, still.Id);
        }

        // ADR-0239 item 2: the samples of the joint pairs, each a distance in doubles as SetJointValue takes it.
        var samples = 1;
        if (jointPairs.Count > 0)
        {
            var (lower, upper) = (limits.Lower.Distance, limits.Upper.Distance);
            var steps = Math.Ceiling((upper - lower) / JointStep);
            if (!(steps + 1 <= SampleLimit))
                return Failure(DiagnosticCodes.CheckWorkLimit, $"The travel needs more than {SampleLimit} samples of its joint pairs (ADR-0195 item 5, ADR-0239 item 2).");
            var count = (int)steps;
            var clear = new List<double>();
            for (var k = 0; k <= count; k++)
            {
                var distance = k == count ? upper : lower + ((upper - lower) * k / count);
                var last = best is { } sweep && Rational.FromDouble(distance) - low >= sweep;
                if (last)
                    distance = (low + best!.Value).ToDouble();
                // The sweep names a contact at the lower limit, and an overlap at the same place says nothing more.
                if (last && best!.Value.IsZero)
                    break;
                if (!last)
                    samples = k + 1;
                switch (JointOverlap(jointPairs, at(new JointValue(1, 0, distance)), new NearestPoints.WorkCount(limit), ct))
                {
                    case null:
                        return Failure(DiagnosticCodes.CheckWorkLimit, $"One sample of the travel passed the limit of {limit} tests of the pieces of its bodies (ADR-0206 item 3).");
                    case ({ } overlapMoving, { } overlapStill):
                        if (FirstOverlap(clear, distance, (overlapMoving, overlapStill), Middle, value => at(new JointValue(1, 0, value)), jointPairs, limit, ct) is not var (place, one, other))
                            return Failure(DiagnosticCodes.CheckWorkLimit, $"One sample of the travel passed the limit of {limit} tests of the pieces of its bodies (ADR-0206 item 3).");
                        return Success(new TravelInfo(joint.Id, false, new JointValue(1, 0, place), one, other, 0, samples, 0, tolerance, limits.Lower, limits.Upper));
                }

                if (count == 0 || last)
                    break;
                clear.Add(distance);
            }
        }

        return Success(best is { } contact
            ? new TravelInfo(joint.Id, false, new JointValue(1, 0, (low + contact).ToDouble()), movingId, stillId, 0, samples, 0, tolerance, limits.Lower, limits.Upper)
            : new TravelInfo(joint.Id, true, null, null, null, null, samples, 0, tolerance, limits.Lower, limits.Upper));
    }

    // ADR-0616 item 7: the middle of two distances, or null when they are not more than the length apart.
    private static double? Middle(double from, double to, double length) => to - from <= length ? null : from + ((to - from) / 2);

    // ADR-0616 item 7 (row B5.2, TASK-1225): the first place of an overlap of a joint pair between the last clear sample and the sample that found it,
    // by halving. The answer is the end of the last half that has the overlap. A stop starts with an overlap of no thickness, so a half counts each
    // overlap of a pair, and not only a thick one. A pair with a thin overlap at the clear sample is a contact that goes along, so it still needs a
    // thick one. When that thin overlap was not at the sample before, it can be the start of the stop, so the search starts one sample earlier.
    // A thin overlap that does not grow with the way is a contact too, and the search goes on from there.
    // Null when the work of one test passes its limit.
    private static (T Place, Guid Moving, Guid Still)? FirstOverlap<T>(
        List<T> clear,
        T found,
        (Guid Moving, Guid Still) pair,
        Func<T, T, double, T?> middle,
        Func<T, Dictionary<Guid, BodyPlacement>> at,
        List<((BodyRecord Body, KernelSolid Shape) Moving, Part Still)> jointPairs,
        long limit,
        CancellationToken ct)
        where T : struct
    {
        if (clear.Count == 0)
            return (found, pair.Moving, pair.Still);
        HashSet<(Guid, Guid)>? Thin(T place)
        {
            var thin = new HashSet<(Guid, Guid)>();
            foreach (var (moving, still, done, shared) in Overlaps(jointPairs, at(place), new NearestPoints.WorkCount(limit), ct))
            {
                if (!done)
                    return null;
                if (shared is not null && !LengthTolerance.IsRounding(shared))
                    thin.Add((moving, still));
            }

            return thin;
        }

        double? Thickness(T place)
        {
            foreach (var (moving, still, done, shared) in Overlaps(jointPairs, at(place), new NearestPoints.WorkCount(limit), ct))
            {
                if (!done)
                    return null;
                if ((moving, still) == pair && shared is not null)
                    return 2 * shared.Volume().ToDouble() / LengthTolerance.Area(shared);
            }

            return 0;
        }

        var low = clear[^1];
        if (Thin(low) is not { } layers)
            return null;
        if (layers.Count > 0 && clear.Count > 1)
        {
            if (Thin(clear[^2]) is not { } earlier)
                return null;
            if (!layers.IsSubsetOf(earlier))
                (low, layers) = (clear[^2], earlier);
        }

        var (thick, thickPair) = (found, pair);
        while (true)
        {
            // Each half is one half of the one before, so the count stops only a length that the doubles cannot hold.
            for (var i = 0; i < 100 && middle(low, found, Fine) is { } half; i++)
            {
                switch (JointOverlap(jointPairs, at(half), new NearestPoints.WorkCount(limit), ct, layers))
                {
                    case null:
                        return null;
                    case ({ } moving, { } still):
                        (found, pair) = (half, (moving, still));
                        break;
                    default:
                        low = half;
                        break;
                }
            }

            // A pair that is a contact needs a thick overlap, so its place is a stop. The overlap of another pair must be thick just after, or grow.
            if (layers.Contains(pair))
                return (found, pair.Moving, pair.Still);
            var next = thick;
            for (var i = 0; i < 100 && middle(found, next, Ahead) is { } nearer; i++)
                next = nearer;
            switch (JointOverlap(jointPairs, at(next), new NearestPoints.WorkCount(limit), ct))
            {
                case null:
                    return null;
                case ({ }, { }):
                    return (found, pair.Moving, pair.Still);
            }

            // The mean thickness of a stop is proportional to the way after its start, at each angle, and the one of a layer stays.
            if (middle(found, next, Fine) is not { } between || Thickness(next) is not { } far || Thickness(between) is not { } near)
                return null;
            if (far >= 1.5 * near && far > 0)
                return (found, pair.Moving, pair.Still);

            // Each turn adds one pair at least, so the loop ends.
            if (Thin(next) is not { } more)
                return null;
            layers.Add(pair);
            layers.UnionWith(more);
            (low, found, pair) = (next, thick, thickPair);
        }
    }

    // ADR-0239 item 2 (phase P11e, TASK-0552): the first joint pair whose overlap at the placements is thicker than the global length
    // value, as (Moving, Still); (null, null) when no joint pair overlaps; null when the work passes its limit. With layers, each overlap of a pair
    // that is not one of them counts (ADR-0616 item 7).
    private static (Guid? Moving, Guid? Still)? JointOverlap(
        List<((BodyRecord Body, KernelSolid Shape) Moving, Part Still)> jointPairs,
        Dictionary<Guid, BodyPlacement> placed,
        NearestPoints.WorkCount work,
        CancellationToken ct,
        HashSet<(Guid, Guid)>? layers = null)
    {
        foreach (var (moving, still, done, shared) in Overlaps(jointPairs, placed, work, ct))
        {
            if (!done)
                return null;
            if (shared is not null && !(layers is null || layers.Contains((moving, still)) ? LengthTolerance.IsContactOverlap(shared) : LengthTolerance.IsRounding(shared)))
                return (moving, still);
        }

        return (null, null);
    }

    // The solid that each joint pair shares at the placements, or null when it shares none. Done is false when the work passes its limit.
    private static IEnumerable<(Guid Moving, Guid Still, bool Done, KernelSolid? Shared)> Overlaps(
        List<((BodyRecord Body, KernelSolid Shape) Moving, Part Still)> jointPairs,
        Dictionary<Guid, BodyPlacement> placed,
        NearestPoints.WorkCount work,
        CancellationToken ct)
    {
        foreach (var (moving, still) in jointPairs)
        {
            ct.ThrowIfCancellationRequested();
            var part = Of(moving.Body.Handle.Id, Placements.Apply(placed[moving.Body.Handle.Id], moving.Shape));
            if (!ShareVolume(part, still))
                continue;
            var (done, shared) = CheckInterferenceQueryHandler.Boolean(count => PlanarBoolean.Intersect(part.Solid, still.Solid, count, ct), work);
            yield return (moving.Body.Handle.Id, still.Id, done, shared);
        }
    }

    private static Part Of(Guid id, KernelSolid solid)
    {
        var vertices = solid.Polygons.SelectMany(polygon => polygon.Vertices).ToList();
        var low = new Vector3R(vertices.Min(v => v.X), vertices.Min(v => v.Y), vertices.Min(v => v.Z));
        var high = new Vector3R(vertices.Max(v => v.X), vertices.Max(v => v.Y), vertices.Max(v => v.Z));
        return new Part(id, solid, new NearestPoints.Tree([.. solid.Polygons.Select(polygon => new NearestPoints.Piece(polygon.Vertices))]), low, high);
    }

    // True when two boxes share a length above zero on each axis, as in CheckInterference.
    private static bool ShareVolume(Part a, Part b)
    {
        static bool Axis(Rational lowA, Rational highA, Rational lowB, Rational highB)
            => (highA < highB ? highA : highB) > (lowA > lowB ? lowA : lowB);

        return Axis(a.Low.X, a.High.X, b.Low.X, b.High.X) && Axis(a.Low.Y, a.High.Y, b.Low.Y, b.High.Y) && Axis(a.Low.Z, a.High.Z, b.Low.Z, b.High.Z);
    }

    private static (Guid, Guid) Key(Guid a, Guid b) => a.CompareTo(b) < 0 ? (a, b) : (b, a);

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

    // True for a turn of more than a half turn, or of a half turn.
    private static bool Beyond((double C, double S) turn) => turn.S < 0 || (turn.S == 0 && turn.C < 0);

    // The chord of a turn of a length of one, with no cancellation for a small turn.
    private static double Chord((double C, double S) turn) => Math.Sqrt(((1 - turn.C) * (1 - turn.C)) + (turn.S * turn.S));

    // The half of a turn from 0 to 360 degrees: a turn from 0 to 180 degrees. A turn below 90 degrees uses s / (2 c') for the
    // sine, so a small turn keeps its bits.
    private static (double C, double S) Half((double C, double S) turn)
    {
        if (turn.C >= 0 && turn.S >= 0)
        {
            var c = Math.Sqrt((1 + turn.C) / 2);
            return (c, turn.S / (2 * c));
        }

        var cosine = Math.Sqrt(Math.Max(0, (1 + turn.C) / 2));
        return (Beyond(turn) ? -cosine : cosine, Math.Sqrt(Math.Max(0, (1 - turn.C) / 2)));
    }

    private static QueryHandlerResult Success(TravelInfo info) => QueryHandlerResult.Success(info);

    private static QueryHandlerResult Failure(string code, string message) => QueryHandlerResult.Failure(new ErrorDetail(code, message));

    private static Func<CancellationToken, QueryHandlerResult> Refused(string code, string message) => SplitQuery.Done(Failure(code, message));

    private static Func<CancellationToken, QueryHandlerResult> Refused(ErrorDetail error) => SplitQuery.Done(QueryHandlerResult.Failure(error));
}
