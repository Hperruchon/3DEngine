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
// tight joints in memory, from the lower limit to the upper limit, and gives the first contact with a body that does not turn.
// ADR-0619 (row B5.11): the turn of a pivot is cells (TravelCells), and the way of a slider is an exact sweep. Each step uses + - * /
// and sqrt only, so each platform gives the same answer, and the query writes nothing to the log.
public sealed class CheckTravelQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "CheckTravel";
    public int SchemaVersion => 1;

    // Item 3: the gap of a contact by default, in millimetres. Finding E273 of the codebase review of 2026-12-13: the value is the
    // global length value, so a change of it reaches this query.
    public const double DefaultTolerance = LengthTolerance.Length;

    // ADR-0239 item 2 (phase P11e, TASK-0552, the answer of the owner of 2026-12-14): the most distance in millimetres that a point
    // moves between two samples of a slider that moves a body of a joint pair.
    public const double JointStep = 1.0;

    // ADR-0616 item 7: the length in millimetres at which the halving of a joint overlap stops, so the place is right to 0.001 mm.
    private const double Fine = 0.0001;

    // ADR-0616 item 7: the length in millimetres after the start of an overlap at which the travel looks if the overlap grows.
    private const double Ahead = 0.05;

    // Item 5: the most samples of one slider. A travel that needs more is refused, so it cannot hold the session.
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
            ["verifiedTo"] = new("object"),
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
        if (JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: true, turningSlide: true))
            return Refused(DiagnosticCodes.JointKindUnsupported, $"The joint '{joint.Id}' is {joint.Kind}, and CheckTravel moves a pivot or a slider only (ADR-0231 item 5).");
        // ADR-0237 item 6 (phase P11d2, TASK-0550): the travel moves the tree under the joint, so a body with several parents is refused.
        if (JointTree.SeveralParentsBelow(document, joint.ChildBodyId) is { } several)
            return Refused(DiagnosticCodes.JointParentsUnsupported, $"The joint '{joint.Id}' moves the body '{several}' has several parent joints, and CheckTravel moves a body with one parent joint only (ADR-0237 item 6).");
        // ADR-0196 item 1 (phase K12b, TASK-0491): a slider with limits has a travel too.
        if (!JointKinds.Of(joint.Kind, @fixed: false, pivot: true, slider: true, planar: false, ball: false, turningSlide: false) || joint.Limits is not { } limits)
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
        // then each exact test counts its work as it runs, with the limit of one check.
        var pieces = moving.Sum(m => (long)m.Shape.Polygons.Count) + still.Sum(s => (long)s.Solid.Polygons.Count);
        if (pieces > CheckInterferenceQueryHandler.PieceLimit)
            return Refused(DiagnosticCodes.CheckWorkLimit, $"The travel holds {pieces} pieces of its bodies, above the limit of {CheckInterferenceQueryHandler.PieceLimit} (ADR-0206 item 4).");
        var joints = document.Joints.ToList();
        var order = JointTree.LogOrder(document);
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        var waiting = JointTree.WaitingAt(document, turning, asOnePiece: true);
        var transmissions = JointTree.TransmissionsLeftOut(document, new HashSet<Guid> { joint.Id });
        // ADR-0618 item 6: only a slider moves a lid along its way with no turn.
        var catches = JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: true, planar: false, ball: false, turningSlide: false) ? LidCatch.Of(document, document.Bodies) : [];
        var sameCut = LidCatch.SameCut(document, live.Keys);
        return token => WithLeftOut(Rest(travel, tolerance, joint, limits, parentPlacement, child, moving, still, catches, sameCut, joints, order, live, token), waiting, transmissions);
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
        Func<Guid, Guid, bool> sameCut,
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

        if (JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: true, planar: false, ball: false, turningSlide: false))
        {
            var slid = Slide(joint, limits, parentPlacement, At, pairs, jointPairs, sameCut, tolerance, travel.WorkLimit, ct);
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

        var (lower, upper) = (Turns.Unit((limits.Lower.Cos, limits.Lower.Sin)), Turns.Unit((limits.Upper.Cos, limits.Upper.Sin)));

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

        // ADR-0619 item 1: the two bodies of a pair at the lower limit. A body inside another one has no face that meets, so the exact overlap of each
        // pair comes first. The bodies of a joint may touch, so only an overlap thicker than a contact counts there.
        var work = new NearestPoints.WorkCount(travel.WorkLimit);
        QueryHandlerResult PastLimit() => Failure(DiagnosticCodes.CheckWorkLimit, $"One test of the travel passed the limit of {travel.WorkLimit} tests of the pieces of its bodies (ADR-0206 item 3).");
        TravelInfo Contact((double C, double S) value, Guid movingId, Guid stillId, double gap, int samples)
            => new(joint.Id, false, Value(value), movingId, stillId, gap, samples, radius, tolerance, Value(lower), Value(upper));
        if (work.Add(pairs.Count + jointPairs.Count))
            return PastLimit();
        switch (JointOverlap(jointPairs, start, work, ct))
        {
            case null:
                return PastLimit();
            case ({ } movingId, { } stillId):
                return Success(Contact(lower, movingId, stillId, 0, 1));
        }

        var bodies = new List<TravelCells.BodyPair>();
        var placed = moving.ToDictionary(m => m.Body.Handle.Id, m => Of(m.Body.Handle.Id, Placements.Apply(start[m.Body.Handle.Id], m.Shape)));
        foreach (var (turning, other) in pairs)
        {
            ct.ThrowIfCancellationRequested();
            var part = placed[turning.Body.Handle.Id];
            if (ShareVolume(part, other))
            {
                var (done, solid) = CheckInterferenceQueryHandler.Boolean(count => PlanarBoolean.Intersect(part.Solid, other.Solid, count, ct), work);
                if (!done)
                    return PastLimit();
                if (solid is not null)
                    return Success(Contact(lower, part.Id, other.Id, 0, 1));
            }

            bodies.Add(new(part.Solid, other.Solid, Joint: false));
        }

        bodies.AddRange(jointPairs.Select(pair => new TravelCells.BodyPair(placed[pair.Moving.Body.Handle.Id].Solid, pair.Still.Solid, Joint: true)));
        List<((BodyRecord Body, KernelSolid Shape) Moving, Part Still)> each = [.. pairs, .. jointPairs];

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
            var turn = Turns.Divide(to, from);
            return !Turns.Beyond(turn) && Turns.Chord(turn) * bound <= length ? null : Turns.Unit(Turns.Multiply(from, Turns.Half(turn)));
        }

        // Finding E264 of the codebase review of 2026-11-29 (TASK-0502): the other direction of E259. When the exact turn is
        // beyond a half turn and the doubles of the turn round to a turn at or just above zero, the travel is a turn just
        // below a whole turn, which starts with a half turn (ADR-0195, History).
        var range = Turns.Divide(upper, lower);
        if (!belowHalf && range.C > 0 && !Turns.Beyond(range))
            range = (1, -double.Epsilon);
        else if (upper == lower || (range.S == 0 && range.C > 0) || (belowHalf && range.C > 0 && Turns.Beyond(range)))
            range = (1, 0);

        // ADR-0619 items 2 to 6: the turn as cells.
        (double C, double S) From((double C, double S) turn) => Turns.Unit(Turns.Multiply(lower, turn));
        var cells = TravelCells.Run(
            bodies, (ox, oy, oz), (nx, ny, nz), range, tolerance,
            (pair, turn) =>
            {
                var tests = new NearestPoints.WorkCount(travel.WorkLimit);
                return JointOverlap([each[pair]], At(Value(From(turn))), tests, ct) is { } overlap ? (overlap.Moving is not null, tests.Used) : null;
            },
            travel.CellLimit, travel.DistanceLimit, ct);
        if (cells.Refused)
            return PastLimit();
        if (cells.Free)
            return Success(new TravelInfo(joint.Id, true, null, null, null, null, cells.Cells + 1, radius, tolerance, Value(lower), Value(upper)));

        // ADR-0619 item 7: a limit was reached, so the travel is proved only up to a value of the joint.
        var verified = cells.Done == cells.Place ? null : Value(From(cells.Done));
        if (cells.Place is not { } touch)
            return Success(new TravelInfo(joint.Id, null, null, null, null, null, cells.Cells + 1, radius, tolerance, Value(lower), Value(upper)) { VerifiedTo = verified });
        var (value, first, second) = (From(touch), each[cells.Pair].Moving.Body.Handle.Id, each[cells.Pair].Still.Id);
        if (cells.Pair >= pairs.Count)
        {
            List<(double C, double S)> clear = [lower, .. cells.Clear.Select(From)];
            if (FirstOverlap(clear, value, (first, second), Middle, turn => At(Value(turn)), jointPairs, travel.WorkLimit, ct) is not var (place, one, other))
                return PastLimit();
            (value, first, second) = (place, one, other);
        }

        return Success(Contact(value, first, second, cells.Gap, cells.Cells + 1) with { VerifiedTo = verified });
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
        Func<Guid, Guid, bool> sameCut,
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

        var shallow = new List<(int Pair, ShallowPassage.Passage Way)>();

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
                // ADR-0859: the pairs with no passage before this sample go together, as always. A pair that passed over a shallow place goes alone, from the end
                // of that place. The least stop is the contact.
                (double Place, Guid One, Guid Other)? stop = null;
                foreach (var alone in shallow.Select(item => item.Pair).Distinct().Prepend(-1).ToList())
                {
                    while (true)
                    {
                        var ended = alone < 0 ? null : shallow.FindLast(item => item.Pair == alone).Way;
                        if (ended is not null && Rational.FromDouble(distance) - low <= ended.To)
                            break;
                        var asked = alone < 0 ? jointPairs.Where((_, i) => !shallow.Exists(item => item.Pair == i)).ToList() : [jointPairs[alone]];
                        var places = ended is null ? clear : clear.FindAll(value => Rational.FromDouble(value) - low > ended.To);
                        if (ended is not null && places.Count == 0)
                            places = [Math.Min((low + ended.Clear).ToDouble(), distance)];
                        if (JointOverlap(asked, at(new JointValue(1, 0, distance)), new NearestPoints.WorkCount(limit), ct) is not { } found)
                            return Failure(DiagnosticCodes.CheckWorkLimit, $"One sample of the travel passed the limit of {limit} tests of the pieces of its bodies (ADR-0206 item 3).");
                        if (found is not ({ } overlapMoving, { } overlapStill))
                            break;
                        if (FirstOverlap(places, distance, (overlapMoving, overlapStill), Middle, value => at(new JointValue(1, 0, value)), asked, limit, ct) is not var (place, one, other))
                            return Failure(DiagnosticCodes.CheckWorkLimit, $"One sample of the travel passed the limit of {limit} tests of the pieces of its bodies (ADR-0206 item 3).");
                        if (places.Count > 0 && !sameCut(one, other) && Passage(places[Math.Max(places.Count - 2, 0)], distance, one, other) is { } passage)
                        {
                            shallow.Add(passage);
                            continue;
                        }

                        if (stop is not { } least || place < least.Place)
                            stop = (place, one, other);
                        break;
                    }
                }

                if (stop is { } contactAt)
                    return Success(new TravelInfo(joint.Id, false, new JointValue(1, 0, contactAt.Place), contactAt.One, contactAt.Other, 0, samples, 0, tolerance, limits.Lower, limits.Upper) { Shallow = Before(contactAt.Place) });

                if (count == 0 || last)
                    break;
                clear.Add(distance);
            }
        }

        return Success(best is { } contact
            ? new TravelInfo(joint.Id, false, new JointValue(1, 0, (low + contact).ToDouble()), movingId, stillId, 0, samples, 0, tolerance, limits.Lower, limits.Upper) { Shallow = Before((low + contact).ToDouble()) }
            : new TravelInfo(joint.Id, shallow.Count > 0 ? null : true, null, null, null, null, samples, 0, tolerance, limits.Lower, limits.Upper) { Shallow = Before(double.PositiveInfinity) });

        IReadOnlyList<ShallowTouch>? Before(double place)
        {
            var before = shallow.Where(item => (low + item.Way.From).ToDouble() < place).Select(item => new ShallowTouch(
                jointPairs[item.Pair].Moving.Body.Handle.Id, jointPairs[item.Pair].Still.Id, (low + item.Way.From).ToDouble(), (low + item.Way.To).ToDouble(), item.Way.Depth)).ToList();
            return before.Count > 0 ? before : null;
        }

        // ADR-0859: the first passage of the pair after a clear place, when it starts before the sample that found the overlap. The bodies of a lid with known catches
        // are in more than one pair, and keep the rule of ADR-0618.
        (int Pair, ShallowPassage.Passage Way)? Passage(double from, double found, Guid one, Guid other)
        {
            bool Same(((BodyRecord Body, KernelSolid Shape) Moving, Part Still) pair) => pair.Moving.Body.Handle.Id == one && pair.Still.Id == other;
            var index = jointPairs.FindIndex(Same);
            if (jointPairs.FindLastIndex(Same) != index)
                return null;
            var (moving, still) = jointPairs[index];
            var begin = Rational.FromDouble(from);
            var way = Rational.FromDouble(Math.Min(found + ShallowPassage.Longest + JointStep, limits.Upper.Distance)) - begin;
            if (way.Sign <= 0 || ShallowPassage.Walk(
                    CheckAssemblyOrderQueryHandler.Part.Of(one, Placements.Apply(at(new JointValue(1, 0, from))[one], moving.Shape)),
                    CheckAssemblyOrderQueryHandler.Part.Of(other, still.Solid), n, way, LengthTolerance.IsContactOverlap, ShallowPassage.Budget(), ct) is not { Passed: [var first, ..] })
                return null;
            var gone = begin - low;
            return Rational.FromDouble(found) - begin > first.From ? (index, new ShallowPassage.Passage(first.From + gone, first.To + gone, first.Clear + gone, first.Depth)) : null;
        }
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

    private static JointValue Value((double C, double S) turn) => new(turn.C, turn.S, 0);

    private static QueryHandlerResult Success(TravelInfo info) => QueryHandlerResult.Success(info);

    private static QueryHandlerResult Failure(string code, string message) => QueryHandlerResult.Failure(new ErrorDetail(code, message));

    private static Func<CancellationToken, QueryHandlerResult> Refused(string code, string message) => SplitQuery.Done(Failure(code, message));

    private static Func<CancellationToken, QueryHandlerResult> Refused(ErrorDetail error) => SplitQuery.Done(QueryHandlerResult.Failure(error));
}
