using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Exact;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0299 items 3 to 7 (row B1.2, TASK-0660): the gap and the word of each function between flat faces. A word is "good" only when each
// test ended: the faces, the range, an overlap of the two bodies, a round face and a nearer place. Each other line says its reason.
public sealed class CheckFitsQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "CheckFits";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema> { ["verdict"] = new("string"), ["lines"] = new("array") };

    public Query Create(QueryInput input) => new CheckFitsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => SplitQuery.Whole(this, query, document, backend, ct);

    // One function with the bodies of its faces, or with the line that says why it cannot be measured.
    private sealed record Job(FitRecord Fit, Guid BodyA, Guid BodyB, FitLine? Stopped);

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        var jobs = new List<Job>();
        var parts = new Dictionary<Guid, CheckInterferenceQueryHandler.Part>();
        foreach (var fit in GetSheetsQueryHandler.InLogOrder(document, FitResults.All(document).ToDictionary(fit => fit.Id)))
        {
            ct.ThrowIfCancellationRequested();
            var job = Find(document, fit);
            foreach (var id in job.Stopped is null ? new[] { job.BodyA, job.BodyB } : [])
            {
                if (parts.ContainsKey(id))
                    continue;
                if (CheckInterferenceQueryHandler.Prepare(document, backend, document.Bodies.First(body => body.Handle.Id == id)).Part is { } part)
                    parts.Add(id, part);
                else
                    job = job with { Stopped = Line(fit, FitReason.BodyFault) };
            }

            jobs.Add(job);
        }

        // Item 7: a pair of bodies with no function. The row B1.4 gives its distance, and leaves out the bodies that are far.
        var live = LogOrder.Bodies(document).Where(body => body.Role != BodyRecord.Excluded).ToList();
        var known = jobs.Where(job => job.BodyA != default).Select(job => CheckInterferenceQueryHandler.Key(job.BodyA, job.BodyB)).ToHashSet();
        var others = new List<FitLine>();
        for (var i = 0; i < live.Count; i++)
        {
            for (var j = i + 1; j < live.Count; j++)
            {
                var (a, b) = (live[i], live[j]);
                if (known.Contains(CheckInterferenceQueryHandler.Key(a.Handle.Id, b.Handle.Id)))
                    continue;
                var mesh = a.Kind == ImportStlCommandHandler.MeshKind || b.Kind == ImportStlCommandHandler.MeshKind;
                others.Add(Unknown(mesh ? FitReason.MeshBody : FitReason.NoFunction) with { BodyIdA = a.Handle.Id, BodyIdB = b.Handle.Id });
            }
        }

        var declared = ContactResults.Pairs(document, [.. parts.Keys]);
        return token => Rest(jobs, parts, declared, others, token);
    }

    private static FitLine Unknown(string reason) => new(Verdicts.Token(Verdict.NotVerified), reason);

    private static FitLine Line(FitRecord fit, string reason) => Unknown(reason) with { FitId = fit.Id, Function = fit.Function };

    // Item 3: the bodies of the faces of a function. A face that no body has now, or that two bodies have, gives no body.
    private static Job Find(Document document, FitRecord fit)
    {
        var bodies = new List<Guid>();
        foreach (var face in Faces(fit))
        {
            var (found, fault) = FitResults.Holders(document, face);
            if (fault is not null || found.Count != 1)
            {
                var reason = fault is not null ? FitReason.BodyFault : found.Count == 0 ? FitReason.LostFace : FitReason.FaceOnTwoBodies;
                return new Job(fit, default, default, Line(fit, reason) with { LostFace = found.Count == 0 && fault is null ? face : null });
            }

            bodies.Add(found[0]);
        }

        // A later step can join the two bodies, or can cut one of them in two.
        var one = bodies[0] == bodies[1] || (bodies.Count == 4 && (bodies[2] != bodies[0] || bodies[3] != bodies[1]));
        return one ? new Job(fit, default, default, Line(fit, FitReason.OneBody)) : new Job(fit, bodies[0], bodies[1], null);
    }

    private static List<DatumReference> Faces(FitRecord fit)
        => fit is { OppositeA: { } a, OppositeB: { } b } ? [fit.FaceA, fit.FaceB, a, b] : [fit.FaceA, fit.FaceB];

    private static FaceTag Tag(DatumReference face) => new(face.FeatureId, face.Element, face.ItemId);

    // ADR-0276 item 4: the part after the section. It reads no Document and no backend.
    private static QueryHandlerResult Rest(List<Job> jobs, Dictionary<Guid, CheckInterferenceQueryHandler.Part> parts, HashSet<(Guid, Guid)> declared, List<FitLine> others, CancellationToken ct)
    {
        var lines = jobs.Select(job => job.Stopped ?? Measure(job.Fit, parts[job.BodyA].Solid!, parts[job.BodyB].Solid!) with { BodyIdA = job.BodyA, BodyIdB = job.BodyB }).ToList();

        // Item 6: a word "good" waits for the test of the two bodies. The test runs one time for each pair.
        var good = Verdicts.Token(Verdict.Good);
        foreach (var pair in Enumerable.Range(0, jobs.Count).Where(i => jobs[i].Stopped is null).GroupBy(i => CheckInterferenceQueryHandler.Key(jobs[i].BodyA, jobs[i].BodyB)).ToList())
        {
            ct.ThrowIfCancellationRequested();
            if (pair.All(i => lines[i].Verdict != good))
                continue;

            // An overlap that the faces of a function show is the fault of this function, and not of the others.
            var explained = pair.Any(i => lines[i].Overlap is not null);
            var functions = pair.SelectMany(i => Sides(jobs[i].Fit)).ToHashSet();
            var test = new BodyTest(parts[pair.Key.Item1], parts[pair.Key.Item2], declared.Contains(pair.Key), explained, ct);
            foreach (var i in pair.Where(i => lines[i].Verdict == good))
            {
                if (test.Fault(jobs[i].Fit, lines[i], functions) is { } fault)
                    lines[i] = lines[i] with { Verdict = fault.Verdict, Reason = fault.Reason, NotCounted = null, OverlapPlace = fault.OverlapPlace };
            }
        }

        lines.AddRange(others);
        var worst = Verdicts.Worst([.. lines.Select(line => Verdicts.Of(line.Verdict))]);
        return QueryHandlerResult.Success(new FitsCheckInfo(Verdicts.Token(worst), lines));
    }

    private static IEnumerable<(FaceTag, FaceTag)> Sides(FitRecord fit)
    {
        var faces = Faces(fit).Select(Tag).ToList();
        for (var i = 0; i < faces.Count; i += 2)
        {
            yield return (faces[i], faces[i + 1]);
            yield return (faces[i + 1], faces[i]);
        }
    }

    // Items 4 and 5: the word from the faces of the function alone.
    private static FitLine Measure(FitRecord fit, KernelSolid solidA, KernelSolid solidB)
    {
        if (fit.Function == FitRecord.LockTurn)
            return Line(fit, FitReason.TurnNotCalculated);
        var references = Faces(fit);
        if (references.Where((face, i) => MeasureTarget.IsCurved(i % 2 == 0 ? solidA : solidB, Tag(face))).Any())
            return Line(fit, FitReason.RoundFace);
        var faces = references.Select((face, i) => FaceOf(i % 2 == 0 ? solidA : solidB, Tag(face))).ToList();
        var (a, b) = (faces[0], faces[1]);
        if (Look(a, b) is { } look)
            return Line(fit, look);
        if (faces.Count == 2 && fit.Function is not (FitRecord.Rest or FitRecord.NeverTouch))
            return Line(fit, FitReason.NoOppositeFace) with { Opposite = OppositeOf(solidA, solidB, a, b) };

        return faces.Count == 2 ? OneSide(fit, a, b) : TwoSides(fit, a, b, faces[2], faces[3]);
    }

    private static FlatGap.Face FaceOf(KernelSolid solid, FaceTag tag) => FlatGap.Face.Of([.. solid.Polygons.Where(polygon => polygon.Tag == tag)]);

    // Null when two faces look at each other. The exact test of parallel faces comes from their gap; here a wide angle stops.
    private static string? Look(FlatGap.Face a, FlatGap.Face b)
    {
        var cosine = a.Normal.Dot(b.Normal);
        return cosine < -0.9 ? null : cosine > 0.999999 ? FitReason.NotFacing : FitReason.NotParallel;
    }

    private static FitLine OneSide(FitRecord fit, FlatGap.Face a, FlatGap.Face b)
    {
        var view = new FlatGap(a.Normal);
        var common = view.Common(a, b);
        if (common.Count == 0)
            return Line(fit, FitReason.NotFacing);
        var gap = FlatGap.Over(common, at => view.Height(b, at) - view.Height(a, at));
        if (!gap.Constant)
            return Line(fit, FitReason.NotParallel) with { GapFrom = gap.Low, GapTo = gap.High };

        var range = fit.Function == FitRecord.Rest ? new FitRange(0, 0) : new FitRange(fit.Minimum!.Value, double.PositiveInfinity);
        var line = Word(fit, range, gap.Middle, [gap.Middle], gap.Middle);
        return fit.Function == FitRecord.Rest ? line with { Touch = Math.Abs(gap.Middle) <= LengthTolerance.Length } : line;
    }

    // The part is between the two faces of the slot. The heights go along the normal of A or against the normal of B, whichever is on the slot.
    private static FitLine TwoSides(FitRecord fit, FlatGap.Face a, FlatGap.Face b, FlatGap.Face oppositeA, FlatGap.Face oppositeB)
    {
        foreach (var look in new[] { Look(oppositeA, oppositeB), Look(a, oppositeA), Look(b, oppositeB) })
        {
            if (look is not null)
                return Line(fit, look == FitReason.NotFacing ? FitReason.NotASlot : look);
        }

        var view = new FlatGap(a.Normal);
        var all = view.Common(a, b, oppositeA, oppositeB);
        if (all.Count == 0)
            return Line(fit, FitReason.NotFacing);
        bool SlotIsA() => view.Height(oppositeA, all[0][0]) > view.Height(a, all[0][0]);
        bool SlotIsB() => view.Height(b, all[0][0]) > view.Height(oppositeB, all[0][0]);
        var slotIsA = SlotIsA();
        if (slotIsA == SlotIsB())
            return Line(fit, FitReason.NotASlot);
        if (!slotIsA)
            view = new FlatGap(-b.Normal);

        all = view.Common(a, b, oppositeA, oppositeB);
        var (first, second) = (view.Common(a, b), view.Common(oppositeA, oppositeB));
        if (all.Count == 0)
            return Line(fit, FitReason.NotFacing);
        var side = FlatGap.Over(first, at => view.Height(b, at) - view.Height(a, at));
        var other = FlatGap.Over(second, at => view.Height(oppositeA, at) - view.Height(oppositeB, at));
        var width = FlatGap.Over(all, at => slotIsA ? view.Height(oppositeA, at) - view.Height(a, at) : view.Height(b, at) - view.Height(oppositeB, at));
        var total = FlatGap.Over(all, at => view.Height(b, at) - view.Height(a, at) + view.Height(oppositeA, at) - view.Height(oppositeB, at));
        if (!side.Constant || !other.Constant || !width.Constant)
            return Line(fit, FitReason.NotParallel) with { GapFrom = total.Constant ? null : total.Low, GapTo = total.Constant ? null : total.High };

        var size = width.Middle;
        IReadOnlyList<double> sides = [side.Middle, other.Middle];
        var range = fit.Function == FitRecord.NeverTouch ? new FitRange(fit.Minimum!.Value, double.PositiveInfinity)
            : fit is { Minimum: { } low, Maximum: { } high } ? new FitRange(low, high)
            : FitTable.Range(FitResults.ClassOf(fit.Function)!, size);
        if (range is null)
            return Line(fit, FitReason.NoRange) with { Size = size, TotalGap = total.Middle, SideGaps = sides };

        // "never-touch" has its minimum on each side, so the smaller side decides.
        return Word(fit, range, total.Middle, sides, fit.Function == FitRecord.NeverTouch ? sides.Min() : total.Middle) with { Size = size };
    }

    // Item 5: the order is an overlap of the faces, the range, then what the function needs more.
    private static FitLine Word(FitRecord fit, FitRange range, double total, IReadOnlyList<double> sides, double decides)
    {
        var line = Line(fit, "") with
        {
            Minimum = range.Minimum,
            Maximum = double.IsFinite(range.Maximum) ? range.Maximum : null,
            TotalGap = total,
            SideGaps = sides,
        };
        var refused = Verdicts.Token(Verdict.Refused);

        // The overlap is the sum of the sides that are in each other. A "press" is made with an overlap, so its range decides.
        var overlap = -sides.Where(side => side < 0).Sum();
        if (total < -FitTable.OnLimit || sides.Any(side => side < -FitTable.OnLimit))
        {
            line = line with { Overlap = overlap };
            if (fit.Function != FitRecord.Press)
                return line with { Verdict = refused, Reason = FitReason.Overlap };
        }

        if (range.VerdictOf(LowHigh.Exact(decides)) == Verdict.Refused)
        {
            return decides < range.Minimum
                ? line with { Verdict = refused, Reason = FitReason.TooTight, TooTightBy = range.Minimum - decides }
                : line with { Verdict = refused, Reason = FitReason.TooWide, TooWideBy = decides - range.Maximum };
        }

        if (fit.Function == FitRecord.Press)
            return line with { Reason = FitReason.HoldNotCalculated };
        if (fit.Function == FitRecord.Center && Math.Abs(sides[0] - sides[1]) / 2 > FitTable.OnLimit)
            return line with { Reason = FitReason.NotInLine };
        return line with
        {
            Verdict = Verdicts.Token(Verdict.Good),
            Reason = null,
            NotCounted = fit.Function switch
            {
                FitRecord.SlideFine or FitRecord.SlideWide => "the travel",
                FitRecord.TurnFine or FitRecord.TurnWide => "the turn",
                FitRecord.DropIn => "the way in",
                FitRecord.NeverTouch => "the movement",
                _ => null,
            },
        };
    }

    // Item 4, two taps: the only pair of opposite faces that makes a slot and a part with the faces A and B, or null.
    private static OppositeFaces? OppositeOf(KernelSolid solidA, KernelSolid solidB, FlatGap.Face a, FlatGap.Face b)
    {
        var view = new FlatGap(a.Normal);
        List<FlatGap.Face> Behind(KernelSolid solid, FlatGap.Face face) => [.. solid.Polygons.GroupBy(polygon => polygon.Tag)
            .Where(group => !MeasureTarget.IsCurved(solid, group.Key))
            .Select(group => FlatGap.Face.Of([.. group]))
            .Where(other => 1 + other.Normal.Dot(face.Normal) < 1e-12)];

        var found = new List<OppositeFaces>();
        foreach (var oppositeA in Behind(solidA, a))
        {
            foreach (var oppositeB in Behind(solidB, b))
            {
                var common = view.Common(a, b, oppositeA, oppositeB);
                if (common.Count == 0)
                    continue;
                var at = common[0][0];
                var widthA = view.Height(a, at) - view.Height(oppositeA, at);
                var widthB = view.Height(b, at) - view.Height(oppositeB, at);
                if (widthA > 0 == widthB > 0)
                    found.Add(new OppositeFaces(Reference(oppositeA.Tag), Reference(oppositeB.Tag), Math.Abs(widthA), Math.Abs(widthB)));
            }
        }

        return found.Count == 1 ? found[0] : null;
    }

    private static DatumReference Reference(FaceTag tag) => new(tag.Feature, tag.Element, tag.Item);

    // Item 6: the tests of the two bodies of a function that is good on its faces.
    private sealed class BodyTest(CheckInterferenceQueryHandler.Part partA, CheckInterferenceQueryHandler.Part partB, bool declared, bool explained, CancellationToken ct)
    {
        // The product of the counts of the pieces above which the search of a nearer place does not run.
        private const long PlaceLimit = 4_000_000;

        // The depth of a facet under its true surface is at most this part of the diagonal of the box of the face: 0.0012 of the radius for
        // the 64 facets of a cylinder, and more for a ball or a ring, which have fewer facets along one way.
        private const double FacetDepth = 0.01;

        private readonly NearestPoints.WorkCount _work = new(CheckInterferenceQueryHandler.WorkLimit);
        private CheckInterferenceQueryHandler.Body? _a, _b;
        private FitLine? _shared;
        private bool _ready;

        public FitLine? Fault(FitRecord fit, FitLine line, HashSet<(FaceTag, FaceTag)> functions)
        {
            if (!_ready)
            {
                (_shared, _ready) = (Shared(), true);
            }

            if (_shared is not null)
                return _shared;
            if (Nearer(fit, line, functions))
                return Unknown(FitReason.NearerPlace);
            if (fit.Function != FitRecord.NeverTouch)
                return null;

            // "never-touch" is for the two bodies: no other place can be nearer than its minimum.
            if (NearestPoints.Nearest(_a!.Tree, _b!.Tree, _work, ct) is not { } nearest)
                return Unknown(FitReason.WorkLimit);
            return Math.Sqrt(nearest.Squared.ToDouble()) < fit.Minimum!.Value - FitTable.OnLimit ? Unknown(FitReason.NearerPlace) : null;
        }

        // What is the same for each function of the pair: an overlap of the bodies, and a round face whose facets hide the true surface.
        private FitLine? Shared()
        {
            if (partA.Pieces + partB.Pieces > CheckInterferenceQueryHandler.PieceLimit || partA.Pieces * partB.Pieces > PlaceLimit)
                return Unknown(FitReason.WorkLimit);
            (_a, _b) = (CheckInterferenceQueryHandler.Resolve(partA, ct).Body, CheckInterferenceQueryHandler.Resolve(partB, ct).Body);
            if (_a is null || _b is null)
                return Unknown(FitReason.BodyFault);

            // A round pin is larger than its facets, so a pin that is near can touch where its facets do not. A round hole is not.
            if (RoundNear(partA.Solid!, _b, holes: false) || RoundNear(partB.Solid!, _a, holes: false))
                return Unknown(_work.Over ? FitReason.WorkLimit : FitReason.RoundFaceNear);
            if (explained || !CheckInterferenceQueryHandler.ShareVolume(_a.Low, _a.High, _b.Low, _b.High))
                return null;

            var (done, overlap) = CheckInterferenceQueryHandler.Boolean(count => PlanarBoolean.Intersect(_a.Solid, _b.Solid, count, ct), _work);
            if (!done)
                return Unknown(FitReason.WorkLimit);
            if (overlap is null)
                return null;

            // The mean depth of the overlap. Two faces that touch can leave a layer of about 1e-14 mm from the rounding of a double. Between
            // this layer and the limit of 0.000001 mm the mean can hide a small deep place, so nothing is proved.
            var depth = 2 * overlap.Volume().ToDouble() / LengthTolerance.Area(overlap);
            if (depth <= 1e-12)
                return null;
            var (low, high) = CheckInterferenceQueryHandler.BoxOf(overlap);
            var ((x0, y0, z0), (x1, y1, z1)) = (low.ToDoubles(), high.ToDoubles());
            var place = new Aabb(x0, y0, z0, x1, y1, z1);
            if (RoundNear(partA.Solid!, _b, holes: true) || RoundNear(partB.Solid!, _a, holes: true))
                return Unknown(FitReason.RoundFaceNear) with { OverlapPlace = place };
            if (declared)
                return Unknown(FitReason.DeclaredOverlap) with { OverlapPlace = place };
            return new FitLine(Verdicts.Token(depth > FitTable.OnLimit ? Verdict.Refused : Verdict.NotVerified), FitReason.Overlap) { OverlapPlace = place };
        }

        // True when a round face is nearer to the other body than the depth of a facet can be, or when the work passed its limit.
        private bool RoundNear(KernelSolid solid, CheckInterferenceQueryHandler.Body other, bool holes)
        {
            foreach (var face in solid.Polygons.GroupBy(polygon => polygon.Tag).Where(group => MeasureTarget.IsCurved(solid, group.Key)))
            {
                var pieces = face.Select(polygon => new NearestPoints.Piece(polygon.Vertices)).ToList();
                if (!holes && Hollow(pieces))
                    continue;
                var box = new NearestPoints.Tree(pieces).Nodes[0];
                var depth = Rational.FromDouble(FacetDepth) * Rational.FromDouble(FacetDepth) * (box.High - box.Low).Dot(box.High - box.Low);
                foreach (var piece in pieces)
                {
                    foreach (var near in other.Tree.Pieces)
                    {
                        if (NearestPoints.BoxGap(piece, near) > depth)
                            continue;
                        if (_work.Add((long)piece.Vertices.Count * near.Vertices.Count) || NearestPoints.Between(piece, near).Squared <= depth)
                            return true;
                    }
                }
            }

            return false;
        }

        // True when the facets of a face turn around air: no corner is behind the plane of a facet. The corners have the rounding of a double.
        private static bool Hollow(List<NearestPoints.Piece> pieces)
        {
            var corners = pieces.SelectMany(piece => piece.Vertices).Distinct().Select(FlatGap.Point.Of).ToList();
            return pieces.All(piece =>
            {
                var (normal, first) = (FlatGap.Point.Unit(FlatGap.Point.Of(piece.Normal)), FlatGap.Point.Of(piece.Vertices[0]));
                return corners.All(corner => normal.Dot(corner) - normal.Dot(first) >= -1e-9);
            });
        }

        // True when, in the direction of the function, another place of the two bodies has a smaller gap than its faces. A place that has its
        // own function is judged there.
        private bool Nearer(FitRecord fit, FitLine line, HashSet<(FaceTag, FaceTag)> functions)
        {
            var (solidA, solidB) = partA.Solid!.Polygons.Any(polygon => polygon.Tag == Tag(fit.FaceA)) ? (partA.Solid!, partB.Solid!) : (partB.Solid!, partA.Solid!);
            var normal = FaceOf(solidA, Tag(fit.FaceA)).Normal;
            for (var i = 0; i < line.SideGaps!.Count; i++)
            {
                var direction = i == 0 ? normal : -normal;
                var view = new FlatGap(direction);
                var from = Toward(solidA, direction);
                var to = Toward(solidB, -direction);
                foreach (var p in from)
                {
                    foreach (var q in to)
                    {
                        if (functions.Contains((p.Tag, q.Tag)))
                            continue;
                        ct.ThrowIfCancellationRequested();
                        var common = view.Common(p, q);
                        if (common.Count == 0)
                            continue;
                        var gap = FlatGap.Over(common, at => view.Height(q, at) - view.Height(p, at));
                        if (gap.High >= -FitTable.OnLimit && gap.Low < line.SideGaps[i] - FitTable.OnLimit)
                            return true;
                    }
                }
            }

            return false;
        }

        // The polygons whose normal has a part along a direction. A polygon almost along the direction has no area in the view.
        private static List<FlatGap.Face> Toward(KernelSolid solid, FlatGap.Point direction)
            => [.. solid.Polygons.Select(polygon => FlatGap.Face.Of([polygon])).Where(face => face.Normal.Dot(direction) > 1e-6)];
    }
}
