using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Exact;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0299 items 3 to 8 (rows B1.2 and B1.3): the gap and the word of each function. A word is "good" only when each
// test ended: the faces, the range, an overlap of the two bodies, a round face and a nearer place. Each other line says its reason.
// ADR-0303 (row B1.4): then the bodies with no function that overlap, touch or are near. No line of them is "good".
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

    // A piece and its box in normal numbers, and how far the true surface can come out of it: 0 for a piece of a flat face.
    private sealed record Boxed(NearestPoints.Piece Piece, double Out)
    {
        private readonly FlatGap.Point _low = FlatGap.Point.Of(Piece.Low), _high = FlatGap.Point.Of(Piece.High);

        // True when one axis alone shows that the two boxes are farther from each other than a length. The exact test then says the same, for each
        // coordinate below 4e9 mm: above it, a normal number has no more digits for the margin.
        public bool IsFar(Boxed other, double length)
        {
            var (gap, back) = (other._low.Less(_high), _low.Less(other._high));
            return Math.Max(Math.Max(Math.Max(gap.X, back.X), Math.Max(gap.Y, back.Y)), Math.Max(gap.Z, back.Z)) > length + FitTable.OnLimit;
        }
    }

    // A body with the round faces of its design. A cut can leave one facet of a round face, which looks flat, so the design says what is round.
    private sealed class Shape(CheckInterferenceQueryHandler.Part part, IReadOnlyDictionary<FaceTag, SideCurve> curves)
    {
        private readonly Lazy<(Vector3R Low, Vector3R High)> _box = new(() => part.Solid is { } solid ? CheckInterferenceQueryHandler.BoxOf(solid) : BoxOf(part.Mesh!));
        private double? _depth;

        public CheckInterferenceQueryHandler.Part Part => part;

        public IReadOnlyDictionary<FaceTag, SideCurve> Curves => curves;

        public KernelSolid Solid => part.Solid!;

        public bool IsMesh => part.Mesh is not null;

        public (Vector3R Low, Vector3R High) Box => _box.Value;

        // The body with its pieces, for the exact tests. It is made one time for all the pairs of the body, and only when a pair needs it.
        public CheckInterferenceQueryHandler.Body? Body { get; private set; }

        public int Reads { get; private set; }

        public CheckInterferenceQueryHandler.Body? Pieces(CancellationToken ct)
        {
            if (Reads == 0)
                (Body, Reads) = (CheckInterferenceQueryHandler.Resolve(part, ct).Body, Reads + 1);
            return Body;
        }

        private DrawnPieces? _drawn;

        public DrawnPieces Drawn => _drawn ??= new DrawnPieces(Body!);

        // Each polygon as a flat face, for all the functions of the body. A big body has thousands of them.
        private List<FlatGap.Face>? _polygons;

        public IReadOnlyList<FlatGap.Face> Polygons => _polygons ??= [.. Solid.Polygons.Select(polygon => FlatGap.Face.Of([polygon]))];

        private List<FlatGap.Face>? _flats;

        public IReadOnlyList<FlatGap.Face> Flats => _flats ??= [.. Polygons.Where(face => !IsRound(face.Tag))];

        // The pieces of the body, each one with its box in normal numbers.
        private List<Boxed>? _boxed;

        public IReadOnlyList<Boxed> Boxes => _boxed ??= [.. Body!.Tree.Pieces.Zip(Body.Solid.Polygons, (piece, facet) => new Boxed(piece, Outward.GetValueOrDefault(facet.Tag)))];

        // More than the depth of the facets under a true surface of the body, and 0 for a body with flat faces only. A file of triangles does
        // not say its true faces, so it has the depth of a round face with no curve.
        public double Depth => _depth ??= IsMesh ? 0.01 * Diagonal(Box) : Faces.Depth;

        // ADR-0403 item 1: the round faces, with the same depths as the gap limits.
        private RoundFaces? _faces;

        private RoundFaces Faces => _faces ??= new RoundFaces(Solid, Curves);

        public IReadOnlyDictionary<FaceTag, double> Outward => Faces.Outward;

        public double Reach(FaceTag tag) => Faces.Reach(tag);

        private static double Diagonal((Vector3R Low, Vector3R High) box) => Math.Sqrt((box.High - box.Low).Dot(box.High - box.Low).ToDouble());

        private static (Vector3R Low, Vector3R High) BoxOf(Tessellation mesh)
        {
            var (low, high) = (new[] { double.MaxValue, double.MaxValue, double.MaxValue }, new[] { double.MinValue, double.MinValue, double.MinValue });
            for (var i = 0; i < mesh.Positions.Length; i++)
                (low[i % 3], high[i % 3]) = (Math.Min(low[i % 3], mesh.Positions[i]), Math.Max(high[i % 3], mesh.Positions[i]));
            return (Vector3R.FromDoubles(low[0], low[1], low[2]), Vector3R.FromDoubles(high[0], high[1], high[2]));
        }

        // Item 8.6: for each wall of a hole on the axis of a function, the steps that can hide a part behind it.
        public Dictionary<FaceTag, List<HiddenParts.Meet>> Meets { get; } = [];

        public RoundGap.Shape Round => new(Solid, Curves, Meets);

        public bool IsRound(FaceTag tag) => Faces.IsRound(tag);
    }

    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        var jobs = new List<Job>();
        var parts = new Dictionary<Guid, Shape>();
        var hidden = new HiddenParts(KernelWalk.Of(document));
        foreach (var fit in GetSheetsQueryHandler.InLogOrder(document, FitResults.All(document).ToDictionary(fit => fit.Id)))
        {
            ct.ThrowIfCancellationRequested();
            var job = Find(document, fit);

            // ADR-0403 item 4: an excluded body has no check of a gap, so a function on one of its faces does not count.
            if (job.Stopped is null && document.Bodies.Any(body => (body.Handle.Id == job.BodyA || body.Handle.Id == job.BodyB) && body.Role == BodyRecord.Excluded))
                continue;
            foreach (var id in job.Stopped is null ? new[] { job.BodyA, job.BodyB } : [])
            {
                if (parts.ContainsKey(id))
                    continue;
                if (CheckInterferenceQueryHandler.Prepare(document, backend, document.Bodies.First(body => body.Handle.Id == id)).Part is { } part)
                    parts.Add(id, new Shape(part, KernelProjection.Curves(document, id)));
                else
                    job = job with { Stopped = Line(fit, FitReason.BodyFault) };
            }

            if (job.Stopped is null)
                AddMeets(hidden, fit, (job.BodyA, parts[job.BodyA]), (job.BodyB, parts[job.BodyB]));

            jobs.Add(job);
        }

        // ADR-0303: each other body too. A name of a face on two live bodies does not say which body it means, so AddFit refuses it.
        var live = new List<Guid>();
        var names = new Dictionary<FaceTag, Guid>();
        var twice = new HashSet<FaceTag>();
        foreach (var body in LogOrder.Bodies(document))
        {
            ct.ThrowIfCancellationRequested();
            var id = body.Handle.Id;
            if (!parts.ContainsKey(id) && (body.Role != BodyRecord.Excluded || body.HasExactSolid()) && CheckInterferenceQueryHandler.Prepare(document, backend, body).Part is { } part)
                parts.Add(id, new Shape(part, part.Mesh is null ? KernelProjection.Curves(document, id) : new Dictionary<FaceTag, SideCurve>()));
            if (body.Role != BodyRecord.Excluded)
                live.Add(id);
            foreach (var tag in parts.GetValueOrDefault(id)?.Part.Solid?.Polygons.Select(polygon => polygon.Tag).Distinct() ?? [])
            {
                if (!names.TryAdd(tag, id))
                    twice.Add(tag);
            }
        }

        var declared = ContactResults.Pairs(document, [.. parts.Keys]);
        // An excluded body is in no pair, but its joints still place their bodies.
        var open = new OpenJoints(document.Joints, [.. document.Bodies.Select(body => body.Handle.Id)]);
        // A loop and not a lambda: a lambda would keep the Document for the part after the section.
        var free = new HashSet<Guid>();
        foreach (var id in live)
        {
            if (document.WhyNoSolid(id) == FitReason.FreeForm)
                free.Add(id);
        }

        return token => Rest(jobs, parts, declared, open, live, free, twice, token);
    }

    // Item 8.6: for each wall of a hole on the axis of the function, the steps that can hide a part behind its facets.
    private static void AddMeets(HiddenParts hidden, FitRecord fit, (Guid Id, Shape Shape) a, (Guid Id, Shape Shape) b)
    {
        if (FaceOf(a.Shape, Tag(fit.FaceA)) is not { } axis || FaceOf(b.Shape, Tag(fit.FaceB)) is null)
            return;
        foreach (var (id, shape) in new[] { a, b })
        {
            foreach (var tag in shape.Curves.Keys.Where(tag => !shape.Meets.ContainsKey(tag)))
            {
                if (FaceOf(shape, tag) is { Hole: true } wall && wall.InLine(axis))
                    shape.Meets.Add(tag, hidden.Of(id, tag));
            }
        }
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

    // ADR-0620 item 1: each pin with the function "press" on its hole, when the drawn tightening is in the range of the function. The pair comes from the
    // same faces, and its word from the same rule, as the line of this check. An excluded body has no check of a gap.
    internal static IEnumerable<(Guid Hole, Guid Pin, RoundGap Gap)> Pressed(Document document, Func<Guid, KernelSolid?> solidOf)
    {
        foreach (var fit in FitResults.All(document).Where(fit => fit is { Function: FitRecord.Press, OppositeA: null, OppositeB: null }))
        {
            var job = Find(document, fit);
            if (job.Stopped is not null || document.Bodies.Any(body => (body.Handle.Id == job.BodyA || body.Handle.Id == job.BodyB) && body.Role == BodyRecord.Excluded)
                || solidOf(job.BodyA) is not { } solidA || solidOf(job.BodyB) is not { } solidB)
                continue;
            var (a, b) = (Of(document, job.BodyA, solidA), Of(document, job.BodyB, solidB));
            RoundFace? Face(RoundGap.Shape body, DatumReference face) => RoundFace.Of(body.Solid, Tag(face), body.Curves.GetValueOrDefault(Tag(face)));
            if (RoundGap.Between(Face(a, fit.FaceA), a, Face(b, fit.FaceB), b).Gap is not { } gap
                || OneAxis(fit, gap) is not { Reason: FitReason.HoldNotCalculated })
                continue;
            yield return gap.IsHole(solidA) ? (job.BodyA, job.BodyB, gap) : (job.BodyB, job.BodyA, gap);
        }

        static RoundGap.Shape Of(Document document, Guid id, KernelSolid solid) => new(solid, KernelProjection.Curves(document, id), new Dictionary<FaceTag, List<HiddenParts.Meet>>());
    }

    private static List<DatumReference> Faces(FitRecord fit)
        => fit is { OppositeA: { } a, OppositeB: { } b } ? [fit.FaceA, fit.FaceB, a, b] : [fit.FaceA, fit.FaceB];

    private static FaceTag Tag(DatumReference face) => new(face.FeatureId, face.Element, face.ItemId);

    // ADR-0276 item 4: the part after the section. It reads no Document and no backend.
    private static QueryHandlerResult Rest(List<Job> jobs, Dictionary<Guid, Shape> parts, HashSet<(Guid, Guid)> declared, OpenJoints open, List<Guid> live, HashSet<Guid> free, HashSet<FaceTag> twice, CancellationToken ct)
    {
        var (others, contacts) = (new List<FitLine>(), new List<FitContact>());
        var work = 0L;
        var rounds = new RoundGap?[jobs.Count];
        var lines = jobs.Select((job, i) => job.Stopped ?? Measure(job.Fit, parts[job.BodyA], parts[job.BodyB], out rounds[i]) with { BodyIdA = job.BodyA, BodyIdB = job.BodyB }).ToList();

        // Item 6: a word "good" waits for the test of the two bodies. The test runs one time for each pair.
        var good = Verdicts.Token(Verdict.Good);
        foreach (var pair in Enumerable.Range(0, jobs.Count).Where(i => jobs[i].Stopped is null).GroupBy(i => CheckInterferenceQueryHandler.Key(jobs[i].BodyA, jobs[i].BodyB)).ToList())
        {
            ct.ThrowIfCancellationRequested();
            var layers = pair.SelectMany(i => Measured(jobs[i].Fit, lines[i])).SelectMany(one => Layers(one.Fit, one.Line, parts[one.Line.BodyIdA!.Value].Solid, parts[one.Line.BodyIdB!.Value].Solid)).ToList();
            var round = pair.Where(i => rounds[i] is not null).Select(i => rounds[i]!).ToList();
            foreach (var gap in round)
                gap.Group = round;
            var test = new BodyTest(parts[pair.Key.Item1], parts[pair.Key.Item2], declared.Contains(pair.Key), layers, round, ct);
            foreach (var i in pair.Where(i => lines[i].Verdict == good))
            {
                if (Measured(jobs[i].Fit, lines[i]).Select(one => test.Fault(one.Fit, one.Line, rounds[i])).FirstOrDefault(found => found is not null) is { } fault)
                    lines[i] = lines[i] with { Verdict = fault.Verdict, Reason = fault.Reason, NotCounted = null, OverlapPlace = fault.OverlapPlace, OverlapVolume = fault.OverlapVolume };
            }

            // ADR-0303 item 3: the two bodies also touch or overlap in a place with no function. No line of the pair is good when Shared gives a line.
            var facts = Facts([.. pair.SelectMany(i => Measured(jobs[i].Fit, lines[i])).Select(one => (one.Fit, one.Line, one.Line.BodyIdA == pair.Key.Item1))], round, parts[pair.Key.Item1], parts[pair.Key.Item2]);
            if (test.Shared() is { } overlap)
            {
                if (overlap.Verdict == Verdicts.Token(Verdict.Refused) && pair.All(i => lines[i].OverlapPlace is null))
                    others.Add(overlap with { BodyIdA = pair.Key.Item1, BodyIdB = pair.Key.Item2 });
            }
            else if (test.Places(facts) is { } places)
            {
                contacts.AddRange(places.Where(place => place.Gap <= LengthTolerance.Length).Select(place => Contact(pair.Key, parts, place, twice)));
                if (pair.Any(i => lines[i].Verdict == good) && places.FirstOrDefault(place => place.Gap > LengthTolerance.Length) is { } hidden)
                    others.Add(Unknown(FitReason.RoundFaceNear) with { BodyIdA = pair.Key.Item1, BodyIdB = pair.Key.Item2, NearestDistance = hidden.Gap });
            }
            else
                others.Add(Unknown(FitReason.WorkLimit) with { BodyIdA = pair.Key.Item1, BodyIdB = pair.Key.Item2 });
            work += test.Work;

            // R-0502: a lid that is open leaves its faces, and this says nothing of the design, good or bad. An overlap stays refused: it is in the place that
            // the person sees.
            foreach (var i in pair.Where(i => open.Between(pair.Key.Item1, pair.Key.Item2) && (lines[i].Verdict == good || lines[i].Reason is FitReason.TooWide or FitReason.TooTight)))
                lines[i] = lines[i] with { Verdict = Verdicts.Token(Verdict.NotVerified), Reason = FitReason.JointOpen, TooTightBy = null, TooWideBy = null };
        }

        // ADR-0303 item 1: each pair of bodies with no function. A function whose faces are lost leaves its bodies with no function.
        var pairs = jobs.Where(job => job.BodyA != default).Select(job => CheckInterferenceQueryHandler.Key(job.BodyA, job.BodyB)).ToHashSet();
        for (var i = 0; i < live.Count; i++)
        {
            for (var j = i + 1; j < live.Count; j++)
            {
                ct.ThrowIfCancellationRequested();
                if (pairs.Contains(CheckInterferenceQueryHandler.Key(live[i], live[j])))
                    continue;
                var line = WithNoFunction((live[i], live[j]), parts, free, declared, twice, contacts, ref work, ct);
                if (line is not null)
                    others.Add(line with { BodyIdA = live[i], BodyIdB = live[j] });
            }
        }

        lines.AddRange(others);
        if (contacts.Count > 0)
            lines.Add(Unknown(FitReason.Contact) with { NearestDistance = contacts.Min(contact => contact.Gap), Contacts = contacts });
        var worst = Verdicts.Worst([.. lines.Select(line => Verdicts.Of(line.Verdict))]);
        return QueryHandlerResult.Success(new FitsCheckInfo(Verdicts.Token(worst), lines) { BodiesRead = parts.Values.Sum(shape => shape.Reads), Work = work });
    }

    // ADR-0303 item 1: the line of two bodies with no function, or null when they are far, or when they touch: the contacts then go in the
    // list. The boxes come first, so two bodies that are far need no exact test.
    private static FitLine? WithNoFunction((Guid A, Guid B) pair, Dictionary<Guid, Shape> parts, HashSet<Guid> free, HashSet<(Guid, Guid)> declared, HashSet<FaceTag> twice, List<FitContact> contacts, ref long work, CancellationToken ct)
    {
        if (parts.GetValueOrDefault(pair.A) is not { } a || parts.GetValueOrDefault(pair.B) is not { } b)
            return Unknown(free.Contains(pair.A) || free.Contains(pair.B) ? FitReason.FreeForm : FitReason.BodyFault);

        // The true surface of a round face is outside its facets, so two bodies can be nearer than their drawings.
        var near = FitTable.NearDistance(SizeOf(a, b));
        var reach = near + FitTable.OnLimit + a.Depth + b.Depth;
        if (NearestPoints.Gap(a.Box.Low, a.Box.High, b.Box.Low, b.Box.High) > Rational.FromDouble(reach) * Rational.FromDouble(reach))
            return null;

        var test = new BodyTest(a, b, declared.Contains(CheckInterferenceQueryHandler.Key(pair.A, pair.B)), [], [], ct);
        var line = Unknown(FitReason.NoFunction) with { NearDistance = near };
        try
        {
            // A file of triangles does not say its true faces, so nothing more than "near" is known.
            if (a.IsMesh || b.IsMesh)
                return test.MeshDistance() is { } gap ? gap > reach ? null : line with { Reason = FitReason.MeshBody, NearestDistance = gap } : line with { Reason = FitReason.MeshBody };
            if (test.Shared() is { } fault)
                return fault;
            if (test.Distance() is not { } nearest)
                return line with { Reason = FitReason.WorkLimit };
            if (nearest > reach)
                return null;
            line = line with { NearestDistance = nearest };
            if (nearest > LengthTolerance.Length)
                return line;
            if (test.Places(ContactPlaces.Facts.None) is not { Count: > 0 } places)
                return line with { Reason = test.Over ? FitReason.WorkLimit : FitReason.Contact };
            contacts.AddRange(places.Select(place => Contact(pair, parts, place, twice)));
            return null;
        }
        finally
        {
            work += test.Work;
        }
    }

    // The largest side of the box of the smaller body. The smaller body has the box with the smaller volume.
    private static double SizeOf(Shape a, Shape b)
    {
        static (Rational Volume, double Side) Of(Shape shape)
        {
            var size = shape.Box.High - shape.Box.Low;
            return (size.X * size.Y * size.Z, Math.Max(size.X.ToDouble(), Math.Max(size.Y.ToDouble(), size.Z.ToDouble())));
        }

        var (first, second) = (Of(a), Of(b));
        return first.Volume == second.Volume ? Math.Max(first.Side, second.Side) : first.Volume < second.Volume ? first.Side : second.Side;
    }

    // ADR-0303 item 2: a contact as the person or the agent gives it to AddFit. "rest" takes two flat faces, each one on one live body.
    private static FitContact Contact((Guid A, Guid B) pair, Dictionary<Guid, Shape> parts, ContactPlaces.Place place, HashSet<FaceTag> twice)
    {
        var reason = place.A is not { } a || place.B is not { } b ? FitReason.EdgeOrPoint
            : parts[pair.A].IsRound(a) || parts[pair.B].IsRound(b) ? FitReason.RoundFace
            : twice.Contains(a) || twice.Contains(b) ? FitReason.FaceOnTwoBodies
            : null;
        return new FitContact(pair.A, pair.B, place.Gap, new DatumPoint(place.At.X, place.At.Y, place.At.Z), reason is null ? $"face:{place.A},face:{place.B}" : null, reason);
    }

    // ADR-0303 item 3: what the functions of two bodies say of their contacts, in the order of the two bodies of the test.
    private static ContactPlaces.Facts Facts(List<(FitRecord Fit, FitLine Line, bool InOrder)> fits, List<RoundGap> rounds, Shape first, Shape second)
    {
        var (flat, own) = (new List<ContactPlaces.Known>(), new HashSet<(FaceTag A, FaceTag B)>());
        foreach (var (fit, line, inOrder) in fits)
        {
            var faces = Faces(fit).Select(Tag).ToList();
            for (var i = 0; i < faces.Count; i += 2)
            {
                var (a, b) = inOrder ? (faces[i], faces[i + 1]) : (faces[i + 1], faces[i]);
                if (rounds.Any(round => (round.Hole.Tag, round.Shaft.Tag) == (a, b) || (round.Hole.Tag, round.Shaft.Tag) == (b, a)))
                    own.Add((a, b));
                else if (first.IsRound(a) || second.IsRound(b))
                {
                    // This function has no gap, so its line is never good. The facets around its two faces are a part of the same fault.
                    own.Add((a, b));
                    flat.Add(new ContactPlaces.Known(a, b, first.Outward.GetValueOrDefault(a) + second.Outward.GetValueOrDefault(b), Flat: false));
                }
                else
                    flat.Add(new ContactPlaces.Known(a, b, Math.Max(0, -(line.SideGaps?.ElementAtOrDefault(i / 2) ?? 0))));
            }
        }

        return new ContactPlaces.Facts(flat, own, (a, b) => first.Outward.GetValueOrDefault(a) + second.Outward.GetValueOrDefault(b),
            (a, b) => rounds.Any(round => round.IsHole(first.Solid) ? round.Explains(a, b) : round.Explains(b, a)));
    }

    // The layer between two faces of a function that are in each other. This overlap is the fault of this function, and not of the others.
    // The layer is over the area that the two faces have in common.
    private sealed record Layer(FlatGap View, FlatGap.Face A, FlatGap.Face B)
    {
        private readonly IReadOnlyList<IReadOnlyList<(double S, double T)>> _common = View.Common(A, B);

        public bool Holds(FlatGap.Face face) => face.Pieces.All(piece => piece.All(point =>
        {
            var (at, height) = View.Seen(point);
            return height <= View.Height(A, at) + FitTable.OnLimit && height >= View.Height(B, at) - FitTable.OnLimit && FlatGap.Within(_common, at);
        }));
    }

    private static IEnumerable<Layer> Layers(FitRecord fit, FitLine line, KernelSolid solidA, KernelSolid solidB)
    {
        var faces = Faces(fit).Select(Tag).ToList();
        for (var i = 0; line.Overlap is not null && i < (line.SideGaps?.Count ?? 0); i++)
        {
            if (line.SideGaps![i] >= 0)
                continue;
            var (a, b) = (FaceOf(solidA, faces[2 * i]), FaceOf(solidB, faces[(2 * i) + 1]));
            yield return new Layer(new FlatGap(a.Normal), a, b);
        }
    }

    // Items 4 and 5: the word from the faces of the function alone.
    private static FitLine Measure(FitRecord fit, Shape bodyA, Shape bodyB, out RoundGap? round)
    {
        round = null;
        var references = Faces(fit);
        var turned = references.Where((face, i) => (i % 2 == 0 ? bodyA : bodyB).IsRound(Tag(face))).Count();
        if (turned == 2 && references.Count == 2 && fit.Function != FitRecord.LockTurn)
        {
            (round, var reason, var distance) = RoundGap.Between(FaceOf(bodyA, Tag(fit.FaceA)), bodyA.Round, FaceOf(bodyB, Tag(fit.FaceB)), bodyB.Round);
            return round is null ? Line(fit, reason!) with { AxisDistance = distance } : OneAxis(fit, round) with { Gap = new MeasuredGap(round.Hole.View.Normal, round.IsHole(bodyA.Solid)) { Round = true } };
        }

        if (turned > 0)
            return Line(fit, FitReason.RoundFace);
        var faces = references.Select((face, i) => FaceOf((i % 2 == 0 ? bodyA : bodyB).Solid, Tag(face))).ToList();
        var (a, b) = (faces[0], faces[1]);
        if (Look(a, b) is { } look)
            return Line(fit, look);
        if (fit.Function == FitRecord.LockTurn)
            return Turn(fit, bodyA, bodyB, a, b);
        if (faces.Count == 2 && fit.Function is not (FitRecord.Rest or FitRecord.NeverTouch))
            return Line(fit, FitReason.NoOppositeFace) with { Opposite = OppositeOf(bodyA, bodyB, a, b) };

        return Placed(faces.Count == 2 ? OneSide(fit, a, b) : Slanted(fit, faces, bodyA, bodyB) ?? TwoSides(fit, a, b, faces[2], faces[3]), faces, bodyA, bodyB);
    }

    private static FitLine Placed(FitLine line, List<FlatGap.Face> faces, Shape bodyA, Shape bodyB)
        => line.Gap is { } gap ? line with { Gap = gap with { A = [.. faces.Where((_, i) => i % 2 == 0)], B = [.. faces.Where((_, i) => i % 2 == 1)], SolidA = bodyA.Solid, SolidB = bodyB.Solid } } : line;

    // ADR-0311 (row B7.5): each pair of opposite sides is a part in a slot with the range of the function, and the worst pair gives the line.
    private static FitLine Turn(FitRecord fit, Shape bodyA, Shape bodyB, FlatGap.Face a, FlatGap.Face b)
    {
        if (fit is not { Maximum: { } high } || FlatSides.Of(bodyA.Solid, bodyA.IsRound, a, bodyB.Solid, bodyB.IsRound, b) is not { } sides
            || (fit is { OppositeA: { } c, OppositeB: { } d } && (Tag(c), Tag(d)) != (sides.Pairs[0].OppositeA, sides.Pairs[0].OppositeB)))
            return Line(fit, FitReason.TurnNotCalculated);
        var pairs = new List<(FitRecord Fit, FitLine Line)>();
        foreach (var pair in sides.Pairs)
        {
            var own = fit with { FaceA = Reference(pair.A), FaceB = Reference(pair.B), OppositeA = Reference(pair.OppositeA), OppositeB = Reference(pair.OppositeB) };
            List<FlatGap.Face> faces = [FaceOf(bodyA.Solid, pair.A), FaceOf(bodyB.Solid, pair.B), FaceOf(bodyA.Solid, pair.OppositeA), FaceOf(bodyB.Solid, pair.OppositeB)];
            pairs.Add((own, Placed(TwoSides(own, faces[0], faces[1], faces[2], faces[3]), faces, bodyA, bodyB)));
        }

        var worst = Verdicts.Worst([.. pairs.Select(pair => Verdicts.Of(pair.Line.Verdict))]);
        if (worst == Verdict.Good && !sides.Locks(pairs.Select(pair => pair.Line.Size!.Value - pair.Line.TotalGap!.Value + high)))
            return Line(fit, FitReason.TurnNotCalculated);
        // An overlap comes before a gap that is too wide: an open joint takes the word of the gap away, and never the one of the overlap.
        var found = pairs.Where(pair => pair.Line.Verdict == Verdicts.Token(worst)).ToList();
        return (found.Find(pair => pair.Line.Reason == FitReason.Overlap).Line ?? found[0].Line) with { Pairs = pairs, Sides = sides };
    }

    // The faces that a line measured: those of the function, or each pair of sides of "lock-turn".
    private static IEnumerable<(FitRecord Fit, FitLine Line)> Measured(FitRecord fit, FitLine line)
        => line.Pairs is { } pairs ? pairs.Select(pair => (pair.Fit, pair.Line with { BodyIdA = line.BodyIdA, BodyIdB = line.BodyIdB })) : [(fit, line)];

    private static RoundFace? FaceOf(Shape body, FaceTag tag) => RoundFace.Of(body.Solid, tag, body.Curves.GetValueOrDefault(tag));

    // Item 8: a hole and its shaft on one axis. Each side has the half of the total gap.
    private static FitLine OneAxis(FitRecord fit, RoundGap round)
    {
        var side = round.Total / 2;
        var range = fit.Function switch
        {
            FitRecord.Rest => new FitRange(0, 0),
            FitRecord.NeverTouch => new FitRange(fit.Minimum!.Value, double.PositiveInfinity),
            _ => fit is { Minimum: { } low, Maximum: { } high } ? new FitRange(low, high) : FitTable.Range(FitResults.ClassOf(fit.Function)!, round.Size),
        };
        if (range is null)
            return Line(fit, FitReason.NoRange) with { Size = round.Size, TotalGap = round.Total };
        var line = Word(fit, range, round.Total, [side, side], fit.Function == FitRecord.NeverTouch ? side : round.Total) with { Size = round.Size, SideGaps = null };
        return fit.Function == FitRecord.Rest ? line with { Touch = Math.Abs(side) <= LengthTolerance.Length } : line;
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
        var line = Word(fit, range, gap.Middle, [gap.Middle], gap.Middle) with { Gap = new MeasuredGap(a.Normal, null) };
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
        return Word(fit, range, total.Middle, sides, fit.Function == FitRecord.NeverTouch ? sides.Min() : total.Middle) with { Size = size, Gap = new MeasuredGap(view.Normal, slotIsA) };
    }

    // ADR-0869 (row B8.4): a part that two mirrored slopes hold down on a floor, as the ribs of a lid under two sloped lips. The gap is the height that the
    // part can go up. A move of the part across opens one side as much as it closes the other, so the mean of the two sides gives the height.
    // Null when the faces are not two such slopes, or when the function is not one of a part that slides.
    private static FitLine? Slanted(FitRecord fit, List<FlatGap.Face> faces, Shape bodyA, Shape bodyB)
    {
        var (a, b, oppositeA, oppositeB) = (faces[0], faces[1], faces[2], faces[3]);
        if (fit.Function is not (FitRecord.SlideFine or FitRecord.SlideWide) || Math.Abs(a.Normal.Dot(oppositeA.Normal)) > 0.9 || Look(oppositeA, oppositeB) is not null)
            return null;
        var between = FlatGap.Point.Middle([.. oppositeA.Pieces.SelectMany(piece => piece)]).Less(FlatGap.Point.Middle([.. a.Pieces.SelectMany(piece => piece)]));
        var slotIsA = a.Normal.Dot(between) > 0;
        var (one, two) = slotIsA ? (b, oppositeB) : (a, oppositeA);
        var (part, slot) = slotIsA ? (bodyB, bodyA) : (bodyA, bodyB);
        if (one.Normal.Dot(between) >= 0 || two.Normal.Dot(between) <= 0)
            return null;

        var up = FlatGap.Point.Unit(one.Normal.Less(-two.Normal));
        var side = Side(a, b);
        var other = Side(oppositeA, oppositeB);
        if (side is null || other is null)
            return Line(fit, FitReason.NotFacing);
        if (!side.Value.Constant || !other.Value.Constant)
            return Line(fit, FitReason.NotParallel);
        if (FloorOf(part, slot, up) is not { } floor)
            return Line(fit, FitReason.NotASlot);

        var across = FlatGap.Point.Unit(two.Normal.Less(one.Normal));
        var rise = one.Normal.Dot(up);
        var ahead = (side.Value.Middle + other.Value.Middle) / (2 * rise);
        var size = Highest([one, two], across) + Highest([one, two], -across);
        IReadOnlyList<double> sides = [side.Value.Middle, other.Value.Middle];
        var range = fit is { Minimum: { } low, Maximum: { } high } ? new FitRange(low, high) : FitTable.Range(FitResults.ClassOf(fit.Function)!, size);
        if (range is null)
            return Line(fit, FitReason.NoRange) with { Size = size, TotalGap = ahead + floor.Gap, SideGaps = sides };
        var slopes = new Slopes(ahead, floor.Gap, two.Normal.Dot(across) / rise, Highest([one, two], up) - floor.Part, Highest(slotIsA ? [a, oppositeA] : [b, oppositeB], up) - floor.Slot);
        return Word(fit, range, ahead + floor.Gap, sides, ahead + floor.Gap) with { Size = size, Gap = new MeasuredGap(up, slotIsA) { Slopes = slopes } };

        static FlatGap.Span? Side(FlatGap.Face from, FlatGap.Face to)
        {
            var view = new FlatGap(from.Normal);
            var common = view.Common(from, to);
            return common.Count == 0 ? null : FlatGap.Over(common, at => view.Height(to, at) - view.Height(from, at));
        }

        static double Highest(FlatGap.Face[] all, FlatGap.Point way) => all.SelectMany(face => face.Pieces).SelectMany(piece => piece).Max(point => point.Dot(way));
    }

    // The first flat place where a part stops when it goes down: its gap, and the height of the part and of the slot there.
    private static (double Gap, double Part, double Slot)? FloorOf(Shape part, Shape slot, FlatGap.Point up)
    {
        var view = new FlatGap(up);
        (double Gap, double Part, double Slot)? found = null;
        var floors = slot.Polygons.Where(face => face.Normal.Dot(up) > 1 - 1e-9).ToList();
        foreach (var under in part.Polygons.Where(face => face.Normal.Dot(up) < -1 + 1e-9))
        {
            var from = view.Seen(under.Pieces[0][0]).Height;
            foreach (var floor in floors)
            {
                var gap = from - view.Seen(floor.Pieces[0][0]).Height;
                if (gap >= -FitTable.OnLimit && (found is null || gap < found.Value.Gap) && view.Common(under, floor).Count > 0)
                    found = (gap, from, from - gap);
            }
        }

        return found;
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
                FitRecord.LockTurn => "the corners",
                _ => null,
            },
        };
    }

    // Item 4, two taps: the only pair of opposite faces that makes a slot and a part with the faces A and B, or null.
    private static OppositeFaces? OppositeOf(Shape bodyA, Shape bodyB, FlatGap.Face a, FlatGap.Face b)
    {
        var view = new FlatGap(a.Normal);
        List<FlatGap.Face> Behind(Shape body, FlatGap.Face face) => [.. body.Solid.Polygons.GroupBy(polygon => polygon.Tag)
            .Where(group => !body.IsRound(group.Key))
            .Select(group => FlatGap.Face.Of([.. group]))
            .Where(other => 1 + other.Normal.Dot(face.Normal) < 1e-12)];

        var found = new List<OppositeFaces>();
        foreach (var oppositeA in Behind(bodyA, a))
        {
            foreach (var oppositeB in Behind(bodyB, b))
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
    private sealed class BodyTest(Shape first, Shape second, bool declared, List<Layer> layers, List<RoundGap> rounds, CancellationToken ct)
    {
        // The product of the counts of the pieces above which the search of a nearer place does not run.
        private const long PlaceLimit = 4_000_000;

        private readonly NearestPoints.WorkCount _work = new(CheckInterferenceQueryHandler.WorkLimit);
        private CheckInterferenceQueryHandler.Body? _a, _b;
        private FitLine? _shared;
        private bool _ready;

        public long Work => _work.Used;

        public bool Over => _work.Over;

        public FitLine? Fault(FitRecord fit, FitLine line, RoundGap? round)
        {
            if (Shared() is { } shared)
                return shared;
            if (first.Part.Pieces * second.Part.Pieces > PlaceLimit)
                return Unknown(FitReason.WorkLimit);

            // A round pin is larger than its facets, so its true surface can be nearer than what decides. A round hole is not.
            var decides = line.Gap?.Slopes is { } slopes ? slopes.Ahead + slopes.Floor : fit.Function != FitRecord.NeverTouch ? line.SideGaps?.Max() ?? round!.Total / 2 : Math.Max(line.SideGaps?.Max() ?? 0, fit.Minimum!.Value);
            // Two bodies that turn or rest can be near along the axis. Each other flat function counts each direction there.
            var anywhere = fit.Function == FitRecord.NeverTouch || (round is null && decides > FitTable.OnLimit);

            if (round is { Clean: false })
                return Unknown(FitReason.HiddenPart);
            if (round?.Nearer(decides, fit.Function == FitRecord.NeverTouch, _work, ct) == true)
                return Unknown(_work.Over ? FitReason.WorkLimit : FitReason.NearerPlace);

            // Between flat faces, only the direction of the function counts, as for the flat places of `Nearer`. "never-touch" also has its minimum in each direction.
            var (wayA, wayB) = round is null ? Ways(fit, line, decides) : default;
            if (RoundNear(first, false, decides, anywhere, wayA) || RoundNear(second, false, decides, anywhere, wayB)
                || (round is null && fit.Function == FitRecord.NeverTouch
                    && (RoundNear(first, false, fit.Minimum!.Value, true) || RoundNear(second, false, fit.Minimum!.Value, true))))
                return Unknown(_work.Over ? FitReason.WorkLimit : FitReason.RoundFaceNear);
            if (round is null && Nearer(fit, line))
                return Unknown(FitReason.NearerPlace);
            if (fit.Function != FitRecord.NeverTouch || round is not null)
                return null;

            // "never-touch" is for the two bodies: no other place can be nearer than its minimum.
            if (NearestPoints.Nearest(_a!.Tree, _b!.Tree, _work, ct) is not { } nearest)
                return Unknown(FitReason.WorkLimit);
            return Math.Sqrt(nearest.Squared.ToDouble()) < fit.Minimum!.Value - FitTable.OnLimit ? Unknown(FitReason.NearerPlace) : null;
        }

        // The direction in which each body goes to the other one, with the gap of each side. One gap alone counts in the two directions.
        private (TrueRoundSpace.Way? First, TrueRoundSpace.Way? Second) Ways(FitRecord fit, FitLine line, double decides)
        {
            var isFirst = first.Solid.Polygons.Any(polygon => polygon.Tag == Tag(fit.FaceA));
            var normal = FaceOf((isFirst ? first : second).Solid, Tag(fit.FaceA)).Normal;
            var (ahead, behind) = (decides, decides);
            if (line.Gap?.Slopes is { } slopes)
                (normal, ahead, behind) = (line.Gap.SlotIsA == true ? -line.Gap.Direction : line.Gap.Direction, line.SideGaps!.Min() * slopes.Along, slopes.Floor);
            else if (line.SideGaps is [var one, var two])
                (ahead, behind) = fit.Function != FitRecord.NeverTouch ? (one, two) : (Math.Max(one, fit.Minimum!.Value), Math.Max(two, fit.Minimum!.Value));
            TrueRoundSpace.Way a = new(normal, ahead, behind), b = new(-normal, ahead, behind);
            return isFirst ? (a, b) : (b, a);
        }

        // What is the same for each function of the pair: an overlap of the bodies in a place that no function shows.
        public FitLine? Shared()
        {
            if (!_ready)
                (_shared, _ready) = (Overlap(), true);
            return _shared;
        }

        // The smallest distance of the two bodies, or null when the work passed its limit. The caller read Shared first.
        public double? Distance() => DrawnPieces.Nearest(first.Drawn, second.Drawn, _work, ct)?.Distance;

        // The distance of a pair with a body of an STL file, 0 for an overlap, or null when the triangles or the limit of the work do not give it.
        public double? MeshDistance()
        {
            if (first.Part.Pieces + second.Part.Pieces > CheckInterferenceQueryHandler.PieceLimit || first.Pieces(ct) is not { } a || second.Pieces(ct) is not { } b
                || CheckInterferenceQueryHandler.Crossing(a, _work, ct) is not null || CheckInterferenceQueryHandler.Crossing(b, _work, ct) is not null)
                return null;
            return CheckInterferenceQueryHandler.Check(a, b, intended: false, joined: false, _work, ct)?.Gap;
        }

        // ADR-0303 item 2: the places where the two bodies touch and that are on no known contact, or null when the work passed its limit.
        public List<ContactPlaces.Place>? Places(ContactPlaces.Facts facts)
            => Shared() is not null ? null : ContactPlaces.Of(first.Drawn, second.Drawn, facts, _work, ct);

        private FitLine? Overlap()
        {
            if (first.Part.Pieces + second.Part.Pieces > CheckInterferenceQueryHandler.PieceLimit)
                return Unknown(FitReason.WorkLimit);
            (_a, _b) = (first.Pieces(ct), second.Pieces(ct));
            if (_a is null || _b is null)
                return Unknown(FitReason.BodyFault);
            if (!CheckInterferenceQueryHandler.ShareVolume(_a.Low, _a.High, _b.Low, _b.High))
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

            // ADR-0303 item 1: with no function, an overlap that is not deeper than the limit of a length is a contact.
            var alone = layers.Count == 0 && rounds.Count == 0;
            if (alone && depth <= FitTable.OnLimit)
                return null;

            // A face of the overlap that is not in the layer of one function shows an overlap in another place.
            var faces = overlap.Polygons.Where(polygon => !layers.Any(layer => layer.Holds(FlatGap.Face.Of([polygon]))) && !rounds.Any(round => round.Holds(polygon))).ToList();
            if (faces.Count == 0)
                return null;
            var box = new NearestPoints.Tree([.. faces.Select(face => new NearestPoints.Piece(face.Vertices))]).Nodes[0];
            var ((x0, y0, z0), (x1, y1, z1)) = (box.Low.ToDoubles(), box.High.ToDoubles());
            var place = new Aabb(x0, y0, z0, x1, y1, z1);
            var volume = overlap.Volume().ToDouble();

            // The part of a body between its facets and its true surface is a layer. An overlap that is in two such layers only has a mean depth of at
            // most their two depths, so a deeper one is an overlap of the true bodies.
            var proved = alone && depth > first.Depth + second.Depth;
            if (!proved && (RoundNear(first, true, 0, false) || RoundNear(second, true, 0, false)))
                return Unknown(FitReason.RoundFaceNear) with { OverlapPlace = place, OverlapVolume = volume };
            if (declared)
                return Unknown(FitReason.DeclaredOverlap) with { OverlapPlace = place, OverlapVolume = volume };
            if (layers.Count > 0 || rounds.Count > 0)
                depth = Math.Min(x1 - x0, Math.Min(y1 - y0, z1 - z0));
            return new FitLine(Verdicts.Token(depth > FitTable.OnLimit ? Verdict.Refused : Verdict.NotVerified), FitReason.Overlap) { OverlapPlace = place, OverlapVolume = volume };
        }

        // True when a round face can be nearer to the other body than a length, or when the work passed its limit. With a direction, the lengths count
        // along it only, and beside it the true surface must not go into the other body.
        private bool RoundNear(Shape body, bool holes, double length, bool anywhere, TrueRoundSpace.Way? way = null)
        {
            var others = ReferenceEquals(body, first) ? second : first;
            // Item 8: a round face on the axis of a hole with its shaft has its true radius in the test of this gap.
            var proved = rounds.Where(round => (length <= 0 || round.Total / 2 >= length - FitTable.OnLimit) && round.Clean && !round.Nearer(length, anywhere, _work, ct)).ToList();
            foreach (var face in body.Solid.Polygons.GroupBy(polygon => polygon.Tag).Where(group => body.IsRound(group.Key) && !proved.Any(round => round.OnAxis(body.Solid, group.Key))))
            {
                var pieces = face.Select(polygon => new NearestPoints.Piece(polygon.Vertices)).ToList();
                var curve = body.Curves.GetValueOrDefault(face.Key);

                if (!holes && !body.Outward.ContainsKey(face.Key))
                    continue;
                var depth = Math.Max(RoundGap.FacetDepth(curve, pieces), body.Reach(face.Key));
                foreach (var (piece, facet) in pieces.Zip(face))
                {
                    var spaces = new Dictionary<double, TrueRoundSpace>();
                    Boxed boxed = new(piece, depth);
                    foreach (var candidate in others.Boxes)
                    {
                        // ADR-0859 item 7: the drawn facets of the other body can also be inside its true surface. Each facet counts the depth
                        // of its own face only: each point between the drawn and the true body is that near to a facet of its round face.
                        var both = way is null ? depth : depth + candidate.Out;
                        if (boxed.IsFar(candidate, length + both))
                            continue;
                        var reach = Rational.FromDouble(length + both);
                        var near = candidate.Piece;
                        if (NearestPoints.BoxGap(piece, near) > reach * reach)
                            continue;
                        if (_work.Add((long)piece.Vertices.Count * near.Vertices.Count))
                            return true;
                        // The exact distance costs much more than the space, so the space goes first.
                        if ((way is not { } along || Space(both).Meets(near.Vertices, along)) && NearestPoints.Between(piece, near).Squared <= reach * reach)
                            return true;
                    }

                    TrueRoundSpace Space(double both) => spaces.TryGetValue(both, out var space) ? space : spaces[both] = new TrueRoundSpace(facet, both, body.Flats);
                }
            }

            return false;
        }

        // True when, in the direction of the function, another place of the two bodies has a smaller gap than its faces. A place that has its
        // own function counts too, because it also stops the movement.
        private bool Nearer(FitRecord fit, FitLine line)
        {
            var own = Faces(fit).Select(Tag).ToList();
            var (shapeA, shapeB) = first.Solid.Polygons.Any(polygon => polygon.Tag == own[0]) ? (first, second) : (second, first);
            var normal = FaceOf(shapeA.Solid, own[0]).Normal;
            var limits = line.SideGaps!;

            // Under two slopes, the part goes up and down only. Its two pairs of slopes have their own number, so no other place counts with them.
            var slopes = line.Gap?.Slopes;
            if (slopes is not null)
                (normal, limits) = (line.Gap!.SlotIsA == true ? -line.Gap.Direction : line.Gap.Direction, [slopes.Ahead, slopes.Floor]);
            for (var i = 0; i < limits.Count; i++)
            {
                var direction = i == 0 ? normal : -normal;
                var view = new FlatGap(direction);
                var to = Toward(shapeB, -direction);
                foreach (var p in Toward(shapeA, direction))
                {
                    foreach (var q in to)
                    {
                        if (slopes is null ? (p.Tag, q.Tag) == (own[2 * i], own[(2 * i) + 1]) : (p.Tag, q.Tag) == (own[0], own[1]) || (p.Tag, q.Tag) == (own[2], own[3]))
                            continue;
                        ct.ThrowIfCancellationRequested();
                        var common = view.Common(p, q);
                        if (common.Count == 0)
                            continue;
                        var gap = FlatGap.Over(common, at => view.Height(q, at) - view.Height(p, at));
                        // A slope with another place of the other body: only the side of this slope counts.
                        var side = slopes is null || i > 0 ? -1 : own.FindIndex(tag => tag == (line.Gap!.SlotIsA == true ? p.Tag : q.Tag));
                        var limit = side >= 0 && side % 2 == (line.Gap!.SlotIsA == true ? 0 : 1) ? line.SideGaps![side / 2] * slopes!.Along : limits[i];
                        if (gap.High >= -FitTable.OnLimit && gap.Low < limit - FitTable.OnLimit)
                            return true;
                    }
                }
            }

            return false;
        }

        // The polygons whose normal has a part along a direction. A polygon almost along the direction has no area in the view.
        private static List<FlatGap.Face> Toward(Shape shape, FlatGap.Point direction)
            => [.. shape.Polygons.Where(face => face.Normal.Dot(direction) > 1e-6)];
    }
}
