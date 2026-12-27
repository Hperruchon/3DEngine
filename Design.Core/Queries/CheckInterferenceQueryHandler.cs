using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Drawing;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0182 (phase K11, TASK-0436): the pair check at one position. The query reads the solid of each body in the owned
// kernel, as the measure queries do, and computes each overlap with the exact intersection of the kernel in memory: it writes
// nothing to the log and makes no body. Each step that decides a class uses + - * / and comparisons on exact rationals; the
// gap leaves as the root of an exact square, and each other value as the nearest double to an exact value.
public sealed class CheckInterferenceQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "CheckInterference";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyIds"] = new("string"),
            ["intendedPairs"] = new("string"),
            ["gapRequirementId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["pairs"] = new("array"),
            ["gaps"] = new("object"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckInterferenceQuery
    {
        QueryId = input.QueryId,
        BodyIds = input.Parameters.GetValueOrDefault("bodyIds") as string,
        IntendedPairs = input.Parameters.GetValueOrDefault("intendedPairs") as string,
        GapRequirementId = input.Parameters.GetValueOrDefault("gapRequirementId") as Guid?,
    };

    public Task<QueryHandlerResult> Handle(
        Query query,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct)
        => SplitQuery.Whole(this, query, document, backend, ct);

    // ADR-0276 item 4 (P0.248, TASK-0616; finding E275): the part in the serial section reads the list of the bodies, the
    // pairs, the requirement and the solid or the triangles of each body. The joins of the tiles and the tests of the pairs come
    // after the section, in Rest.
    public Func<CancellationToken, QueryHandlerResult> Begin(
        Query query,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        var check = (CheckInterferenceQuery)query;
        var (ids, listError) = BodyList(document, check.BodyIds);
        if (ids is null)
            return Refused(listError!);
        var (intended, pairError) = Intended(check.IntendedPairs, ids);
        if (intended is null)
            return Refused(pairError!);

        // ADR-0254 item 4 (row P13b, TASK-0570): each intended contact of the Document is an intended pair too.
        intended.UnionWith(Commands.ContactResults.Pairs(document, ids));

        // ADR-0253 item 1 (row P13b, TASK-0569): the requirement of the rule of a gap, checked before the geometry.
        var (gapRule, ruleError) = CheckWallsAndGapsQueryHandler.LimitOf(document, check.GapRequirementId, "gapRequirementId");
        if (ruleError is not null)
            return Refused(ruleError);

        // ADR-0239 item 1 (phase P11e, TASK-0552): a joint declares a contact of its two bodies, not an overlap, so
        // its pair is not intended, and an overlap of it is a fault. Item 3: a joined pair whose class comes from crossings has none.
        var joined = Joined(document, ids);

        var parts = new List<Part>(ids.Count);
        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            var (part, error) = Prepare(document, backend, id);
            if (part is null)
                return Refused(error!);
            parts.Add(part);
        }

        // ADR-0206 item 4 (phase K24, TASK-0493): the count of the pieces of the bodies before their solids. TASK-0449 (finding
        // E237 of the third codebase review of 2026-11-21) refused a large STL file before its exact volume, its B-Rep and its
        // shells; this count keeps that rule, from the count of the triangles of a mesh body.
        var pieces = parts.Sum(part => part.Pieces);
        if (pieces > PieceLimit)
            return Refused(new ErrorDetail(DiagnosticCodes.CheckWorkLimit,
                $"The check holds {pieces} pieces of its bodies, above the limit of {PieceLimit} (ADR-0206 item 4). Give fewer bodies with bodyIds, or bodies with fewer facets."));

        // ADR-0403 items 1 and 4: the round faces of the design for the gap rule. An excluded body has no check of the gap, unless the query names it.
        var curves = gapRule is null ? []
            : GapLimit.Curves(document, check.BodyIds is not null ? parts : parts.Where(part => part.Record.RoleOrPrint != BodyRecord.Excluded));

        var workLimit = check.WorkLimit;
        return token => Rest(parts, intended, joined, gapRule, curves, workLimit, token);
    }

    // ADR-0276 item 4: the part after the section. It reads the copy that Begin made, and no Document and no backend.
    private static QueryHandlerResult Rest(List<Part> parts, HashSet<(Guid, Guid)> intended, HashSet<(Guid, Guid)> joined, (Guid Id, double Limit)? gapRule,
        Dictionary<Guid, IReadOnlyDictionary<FaceTag, SideCurve>?> curves, long workLimit, CancellationToken ct)
    {
        var bodies = new List<Body>(parts.Count);
        foreach (var part in parts)
        {
            ct.ThrowIfCancellationRequested();
            var (body, error) = Resolve(part, ct);
            if (body is null)
                return QueryHandlerResult.Failure(error!);
            bodies.Add(body);
        }

        // ADR-0206 item 3: the work of the check is a count of its tests as they run (Work). When the count passes the limit,
        // the check stops and is refused, so it cannot hold the session for minutes. ADR-0188 item 8 (phase P16, TASK-0463, Q6 A):
        // the fork of a preview gives a smaller limit, the work that the bound of the preview leaves, and reads the work of the
        // check in its answer.
        var work = new NearestPoints.WorkCount(Math.Max(0L, Math.Min(WorkLimit, workLimit)));
        foreach (var body in bodies)
        {
            if (Crossing(body, work, ct) is { } crossing)
                return QueryHandlerResult.Failure(crossing);
        }

        // Items 2 and 8: each pair once, in the order of the bodies.
        var pairs = new List<PairCheck>(bodies.Count * (bodies.Count - 1) / 2);
        for (var i = 0; i < bodies.Count; i++)
        {
            for (var j = i + 1; j < bodies.Count; j++)
            {
                ct.ThrowIfCancellationRequested();
                var key = Key(bodies[i].Id, bodies[j].Id);
                if (Check(bodies[i], bodies[j], intended.Contains(key), joined.Contains(key), work, ct) is not { } pair)
                    return QueryHandlerResult.Failure(Limit(work.Limit));
                pairs.Add(pair);
            }
        }

        // ADR-0253 items 2 and 3: each pair against the value of the requirement. ADR-0303 item 5: the function of a contact decides, and
        // CheckFits reads it, so a contact is undecided, also for a joint, a group or an intended pair. ADR-0403: one function gives the word.
        var sides = bodies.Where(body => curves.ContainsKey(body.Id)).ToDictionary(body => body.Id, body => new GapLimit.Side(body, curves[body.Id]));
        var gaps = gapRule is { } rule
            ? CheckWallsAndGapsQueryHandler.Verdict(rule.Id, LimitCheck.Gap, rule.Limit, [.. pairs
                .Where(pair => sides.ContainsKey(pair.BodyIdA) && sides.ContainsKey(pair.BodyIdB))
                .Select(pair => GapLimit.Item(pair, sides[pair.BodyIdA], sides[pair.BodyIdB], rule.Limit, ct))])
            : null;

        return QueryHandlerResult.Success(new InterferenceInfo(pairs) { Work = work.Used, Gaps = gaps });
    }

    // ADR-0206 item 3 (phase K24, TASK-0493; it amends ADR-0182 item 8): the greatest work of one check, as a count of tests. A
    // test of two boxes of the trees of the gap is 1, a test of two pieces is the product of the counts of their vertices, and
    // SplitsPerTest splits of an intersection or a subtract of the kernel are 1. On the computer of the owner (a Debug build,
    // 2026-12-04) a unit took from 30 to 80 µs, so at this limit one check takes about 12 s at most. The 21 pairs of the lamp
    // case of K10b need about 92,000 tests; until TASK-0493 the limit of 100,000 products refused 8 of them.
    internal const long WorkLimit = 150_000;

    // ADR-0206 item 3: the count of the splits of the kernel that are one test of the work. A split took from 0.2 to 0.64 µs.
    internal const long SplitsPerTest = 100;

    // ADR-0206 item 4: the greatest count of the pieces of the bodies of one check, before their solids.
    internal const long PieceLimit = 40_000;

    private static ErrorDetail Limit(long limit) => new(DiagnosticCodes.CheckWorkLimit,
        $"The check passed the limit of {limit} tests of the pieces of its bodies before its end (ADR-0206 item 3). Give fewer bodies with bodyIds, or bodies with fewer facets.");

    // Finding E267 of the codebase review of 2026-12-06 (TASK-0552): true when a check with the work limit given stopped on its count
    // of tests. The refusal of the piece limit (ADR-0206 item 4) has the same code and no test, so it is false for it. The two
    // messages come from this class only.
    internal static bool StoppedOnCount(ErrorDetail? error, long given)
        => error is { Code: DiagnosticCodes.CheckWorkLimit } && error.Message == Limit(Math.Max(0L, Math.Min(WorkLimit, given))).Message;

    // ADR-0206 item 3: an intersection or a subtract of the kernel under the count of the work. The walk stops at the split that
    // passes the work that the count leaves; then the count is over and the result is not given.
    internal static (bool Done, KernelSolid? Solid) Boolean(Func<SplitCount, KernelSolid?> boolean, NearestPoints.WorkCount work)
    {
        ArgumentNullException.ThrowIfNull(boolean);
        ArgumentNullException.ThrowIfNull(work);
        var left = Math.Max(0L, work.Limit - work.Used);
        var count = new SplitCount(left * SplitsPerTest);
        try
        {
            var solid = boolean(count);
            return (!work.Add((count.Used + SplitsPerTest - 1) / SplitsPerTest), solid);
        }
        catch (SplitLimitException)
        {
            work.Add(left + 1);
            return (false, null);
        }
    }

    // TASK-0449 (finding E237): one body of the check before its solid. A body of the kernel has its solid and the count of its
    // polygons; a mesh body has its triangles from the backend and the count of its triangles, which is the count of the
    // polygons of its solid, one for each triangle.
    internal sealed record Part(Guid Id, BodyRecord Record, KernelSolid? Solid, Tessellation? Mesh, long Pieces);

    // One body of the check: its solid in the owned kernel with its tiles joined (ADR-0206 item 1), its exact box, the tree of
    // its pieces for the gap (ADR-0206 item 2), and the mark of item 4. A mesh body of more than one shell also gives the solid
    // and the box of each outer shell and of each void. ADR-0210 (phase K27, TASK-0516): Mesh is true for a mesh body of an STL
    // file, and OneShell for a mesh body of one shell with no void.
    internal sealed record Body(Guid Id, KernelSolid Solid, Vector3R Low, Vector3R High, NearestPoints.Tree Tree, bool MeshOnly)
    {
        public bool Mesh { get; init; }

        public bool OneShell { get; init; }

        public IReadOnlyList<Shell> Shells { get; init; } = [];

        public IReadOnlyList<Shell> Voids { get; init; } = [];
    }

    // One outer shell of a mesh body, as a solid alone, with its exact box.
    internal sealed record Shell(KernelSolid Solid, Vector3R Low, Vector3R High);

    // Items 3 and 8: the class of one pair. Boxes that share no volume cannot hold an overlap, so the intersection of the
    // kernel runs only for boxes that share a volume. With no shared volume, the nearest pair of the pieces gives the gap: 0
    // is a contact on a face, an edge or a point, and above 0 the bodies are apart. A body cannot lie inside the other with no
    // shared volume, so the gap needs no test of inside. ADR-0206 item 3: null when the work passes its limit. ADR-0239 item 3
    // (phase P11e, TASK-0552): joined is true for the pair of the two bodies of a joint.
    internal static PairCheck? Check(Body a, Body b, bool intended, bool joined, NearestPoints.WorkCount work, CancellationToken ct)
    {
        var meshOnly = a.MeshOnly || b.MeshOnly;
        var shared = ShareVolume(a.Low, a.High, b.Low, b.High);
        NearestPoints.Pair? known = null;
        if (shared && (a.Mesh || b.Mesh))
        {
            var (done, result, gap) = MeshPair(a, b, intended, joined, meshOnly, work, ct);
            if (!done)
                return null;
            if (result is not null)
                return result;
            known = gap;
        }

        KernelSolid? overlap = null;
        if (shared)
        {
            var (done, solid) = Boolean(count => PlanarBoolean.Intersect(a.Solid, b.Solid, count, ct), work);
            if (!done)
                return null;
            overlap = solid;
        }

        // ADR-0225 item 3 (row K33, TASK-0537): an overlap whose mean thickness is at most the global length value is a contact,
        // as the layer that the rounding of two placements leaves between two faces that touch (R-0093). Its class comes from
        // the gap, as for two bodies that share no volume.
        if (overlap is not null && !Exact.LengthTolerance.IsContactOverlap(overlap))
        {
            var (low, high) = BoxOf(overlap);
            var (minX, minY, minZ) = low.ToDoubles();
            var (maxX, maxY, maxZ) = high.ToDoubles();
            return new PairCheck(a.Id, b.Id, PairClass.Overlapping, overlap.Volume().ToDouble(), new Aabb(minX, minY, minZ, maxX, maxY, maxZ),
                0, null, null, intended, !intended, meshOnly, CheckBasis.Guaranteed);
        }

        if ((known ?? NearestPoints.Nearest(a.Tree, b.Tree, work, ct)) is not { } pair)
            return null;
        return Gap(a, b, pair, intended, meshOnly);
    }

    // The answer of a pair that does not overlap: Touching at a gap of zero, else Apart, with the gap and its two points. ADR-0225
    // item 2 (row K33, TASK-0537): a gap of at most the global length value is Touching, and the gap keeps its value.
    private static PairCheck Gap(Body a, Body b, NearestPoints.Pair pair, bool intended, bool meshOnly)
    {
        var (ax, ay, az) = pair.A.ToDoubles();
        var (bx, by, bz) = pair.B.ToDoubles();
        return new PairCheck(a.Id, b.Id, Exact.LengthTolerance.IsContactGap(pair.Squared) ? PairClass.Touching : PairClass.Apart, 0, null,
            Math.Sqrt(pair.Squared.ToDouble()), new DatumPoint(ax, ay, az), new DatumPoint(bx, by, bz), intended, false, meshOnly, CheckBasis.Guaranteed);
    }

    // ADR-0210 items 1 to 4 (phase K27, TASK-0516; the answers of the owner of 2026-12-04): a pair with a mesh body whose boxes
    // share a volume, with no exact intersection when the geometry decides the class first:
    // 1. evidence of a crossing (MeshCrossings.Evidence) gives Overlapping with the basis Crossings, and no volume and no box;
    // 2. else the gap: above zero, the boundaries do not meet, so for two bodies of one shell each, one body is inside the other
    //    or the two are apart. A body is inside the other when its box is in the box of the other and its first vertex is inside
    //    the other; then the overlap is the whole body, with its exact volume and box, and the basis Guaranteed;
    // 3. else the caller runs the exact intersection, with the gap of step 2, as for two solids: for a contact with no crossing,
    //    a native body or a mesh body of more than one shell with no crossing, and a point whose six rays each meet an edge.
    // Done is false when the work passes its limit; Result is null for step 3.
    // ADR-0239 item 3 (phase P11e, TASK-0552, the answer of the owner of 2026-12-14): the crossings give no thickness, and the
    // triangles of two meshes that a joint puts in contact cross from the rounding of their files (R-0098). So a joined pair with
    // the basis Crossings keeps the class Overlapping and has no fault.
    private static (bool Done, PairCheck? Result, NearestPoints.Pair? Gap) MeshPair(Body a, Body b, bool intended, bool joined, bool meshOnly, NearestPoints.WorkCount work, CancellationToken ct)
    {
        switch (MeshCrossings.Evidence(a.Tree, b.Tree, work, ct))
        {
            case MeshCrossings.Outcome.Over:
                return (false, null, null);
            case MeshCrossings.Outcome.Found:
                return (true, new PairCheck(a.Id, b.Id, PairClass.Overlapping, 0, null, 0, null, null, intended, !intended && !joined, meshOnly, CheckBasis.Crossings), null);
        }

        if (NearestPoints.Nearest(a.Tree, b.Tree, work, ct) is not { } pair)
            return (false, null, null);
        if (pair.Squared.IsZero || !a.OneShell || !b.OneShell)
            return (true, null, pair);

        foreach (var (inner, outer) in new[] { (a, b), (b, a) })
        {
            if (!Within(inner.Low, inner.High, outer.Low, outer.High))
                continue;
            switch (MeshCrossings.Inside(inner.Solid.Polygons[0].Vertices[0], outer.Tree.Pieces, work, ct))
            {
                case MeshCrossings.Outcome.Over:
                    return (false, null, null);
                case null:
                    return (true, null, pair);
                case MeshCrossings.Outcome.Found:
                    var (minX, minY, minZ) = inner.Low.ToDoubles();
                    var (maxX, maxY, maxZ) = inner.High.ToDoubles();
                    return (true, new PairCheck(a.Id, b.Id, PairClass.Overlapping, inner.Solid.Volume().ToDouble(), new Aabb(minX, minY, minZ, maxX, maxY, maxZ),
                        0, null, null, intended, !intended, meshOnly, CheckBasis.Guaranteed), null);
            }
        }

        return (true, Gap(a, b, pair, intended, meshOnly), null);
    }

    // True when the box of the first body is inside the box of the second, its faces included.
    private static bool Within(Vector3R low, Vector3R high, Vector3R outerLow, Vector3R outerHigh)
        => low.X >= outerLow.X && low.Y >= outerLow.Y && low.Z >= outerLow.Z && high.X <= outerHigh.X && high.Y <= outerHigh.Y && high.Z <= outerHigh.Z;

    // True when two boxes share a length above zero on each axis.
    internal static bool ShareVolume(Vector3R lowA, Vector3R highA, Vector3R lowB, Vector3R highB)
    {
        static bool Axis(Rational lowA, Rational highA, Rational lowB, Rational highB)
            => (highA < highB ? highA : highB) > (lowA > lowB ? lowA : lowB);

        return Axis(lowA.X, highA.X, lowB.X, highB.X)
            && Axis(lowA.Y, highA.Y, lowB.Y, highB.Y)
            && Axis(lowA.Z, highA.Z, lowB.Z, highB.Z);
    }

    // Item 7 (TASK-0438, finding E234): the outer shells of a mesh body share no volume, or the body is refused. The tree of
    // the kernel takes a solid that does not cross itself: with two shells that overlap, a point inside the mesh can fall in
    // a leaf outside it, and a box inside the mesh was "apart". Each pair of outer shells whose boxes share a volume runs the
    // exact intersection of the kernel. A void shell, and a shell that crosses itself, are not tested (ADR-0182 "Bad").
    // TASK-0449 (finding E236 of the third codebase review of 2026-11-21): an island in a void is an outer shell inside the box
    // of the shell around the void, and the two share the volume of the island. The voids leave the shared volume first, as a
    // subtract of each void whose box shares a volume with it, so only a volume of material in both shells refuses the body.
    // TASK-0461 (finding E241 of the codebase review of 2026-11-23): the subtract of a void reads the token too (item 8).
    // ADR-0206 item 3 (phase K24, TASK-0493): each intersection and each subtract counts in the work of the check, in the place
    // of a count of products before the test.
    internal static ErrorDetail? Crossing(Body body, NearestPoints.WorkCount work, CancellationToken ct)
    {
        for (var i = 0; i < body.Shells.Count; i++)
        {
            for (var j = i + 1; j < body.Shells.Count; j++)
            {
                var (a, b) = (body.Shells[i], body.Shells[j]);
                if (!ShareVolume(a.Low, a.High, b.Low, b.High))
                    continue;
                var (done, shared) = Boolean(count => PlanarBoolean.Intersect(a.Solid, b.Solid, count, ct), work);
                foreach (var hollow in body.Voids)
                {
                    ct.ThrowIfCancellationRequested();
                    if (!done || shared is null)
                        break;
                    var (low, high) = BoxOf(shared);
                    if (ShareVolume(low, high, hollow.Low, hollow.High))
                    {
                        var rest = shared;
                        (done, shared) = Boolean(count => PlanarBoolean.Subtract(rest, hollow.Solid, count, ct), work);
                    }
                }

                if (!done)
                    return Limit(work.Limit);

                if (shared is not null)
                {
                    return new ErrorDetail(DiagnosticCodes.MeshUnsupported,
                        $"Two shells of the triangles of the mesh body '{body.Id}' share a volume, so the pair check cannot give its overlap.");
                }
            }
        }

        return null;
    }

    // The exact box of a solid: the least and the greatest coordinate of its vertices on each axis.
    internal static (Vector3R Low, Vector3R High) BoxOf(KernelSolid solid)
    {
        var first = solid.Polygons[0].Vertices[0];
        var (lx, ly, lz, hx, hy, hz) = (first.X, first.Y, first.Z, first.X, first.Y, first.Z);
        foreach (var polygon in solid.Polygons)
        {
            foreach (var v in polygon.Vertices)
            {
                lx = v.X < lx ? v.X : lx;
                ly = v.Y < ly ? v.Y : ly;
                lz = v.Z < lz ? v.Z : lz;
                hx = v.X > hx ? v.X : hx;
                hy = v.Y > hy ? v.Y : hy;
                hz = v.Z > hz ? v.Z : hz;
            }
        }

        return (new Vector3R(lx, ly, lz), new Vector3R(hx, hy, hz));
    }

    // Items 4 and 8 (TASK-0449, finding E237): one body before its solid. A mesh body of an STL file gives the triangles of
    // the backend and their count. Each other body gives the solid of the measure queries, with their refusals, and the count
    // of its polygons.
    private static (Part? Part, ErrorDetail? Error) Prepare(Document document, IGeometryBackend backend, Guid id)
        => Prepare(document, backend, document.Bodies.First(body => body.Handle.Id == id));

    // ADR-0215 item 2 (phase K28 step 2, TASK-0524): the same body at another placement, for CheckPoses. The record is the record of
    // the Document with the placement of a pose, and the solid and the triangles follow that placement.
    internal static (Part? Part, ErrorDetail? Error) Prepare(Document document, IGeometryBackend backend, BodyRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var id = record.Handle.Id;
        if (record.HasExactSolid())
        {
            var (solid, error) = MeasureTarget.SolidOf(document, record);
            return solid is null ? (null, error) : (new Part(id, record, solid, null, solid.Polygons.Count), null);
        }

        // ADR-0879: the triangles of a free form are near its skin, not on it. A gap or a clash from them can be false.
        if (record.Kind == ExactSolid.FreeKind)
            return (null, new ErrorDetail(DiagnosticCodes.FreeUnsupported, $"The body '{id}' is not checked. {ExactSolid.FreeText}"));
        if (backend.TryGet<ITessellationOps>() is not { } ops)
            return (null, new ErrorDetail(DiagnosticCodes.GeomCapMissing, "Active backend does not implement ITessellationOps; cannot give the triangles of a mesh body."));
        try
        {
            // ADR-0191 items 4 and 7 (phase P11.0, TASK-0474): the triangles of a mesh body in the Document, with its placement.
            var mesh = Placements.Tessellate(ops, record);
            return (new Part(id, record, null, mesh, mesh.Indices.Length / 3), null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (null, new ErrorDetail(DiagnosticCodes.GeomNativeOp, $"The backend could not give the triangles of the body '{record.Handle.Id}': {ex.GetType().Name}: {ex.Message}"));
        }
    }

    // Items 4 and 7: the solid of one body. A mesh body of an STL file gives the solid of its triangles, from the doubles of
    // the backend, when they close a solid; else it is refused. Each other body has the solid of the measure queries.
    internal static (Body? Body, ErrorDetail? Error) Resolve(Part part, CancellationToken ct = default)
    {
        KernelSolid? solid = part.Solid;
        IReadOnlyList<Shell> shells = [], voids = [];
        if (part.Mesh is { } mesh)
        {
            (solid, shells, voids, var error) = MeshSolid(part.Record, mesh);
            if (solid is null)
                return (null, error);
        }

        // ADR-0206 items 1 and 2: the check reads a copy of the solid with its tiles joined, and the tree of its pieces. The solid
        // of the Document does not change.
        var joined = solid!.JoinedTiles(ct);
        var (low, high) = BoxOf(joined);
        return (new Body(part.Id, joined, low, high, new NearestPoints.Tree([.. joined.Polygons.Select(polygon => new NearestPoints.Piece(polygon.Vertices))]), part.Mesh is not null || MeasureTarget.HasCurve(solid))
        {
            Shells = shells,
            Voids = voids,
            Mesh = part.Mesh is not null,
            OneShell = part.Mesh is not null && shells.Count == 0 && voids.Count == 0,
        }, null);
    }

    // The point of a vertex of the backend as "(x, y, z)" in mm, each number in its shortest form that reads back the same.
    private static string Point(Tessellation mesh, int vertex)
        => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"({mesh.Positions[3 * vertex]:R}, {mesh.Positions[(3 * vertex) + 1]:R}, {mesh.Positions[(3 * vertex) + 2]:R})");

    // Item 4: the triangles of a mesh body as an exact solid of the kernel. Each double of the backend enters exactly. The
    // solid is valid when each edge has one coedge in each direction (Brep.Valid) and its volume is above zero. Item 7: a
    // valid mesh of more than one shell also gives its outer shells, which the check tests before its pairs, and its voids.
    private static (KernelSolid? Solid, IReadOnlyList<Shell> Shells, IReadOnlyList<Shell> Voids, ErrorDetail? Error) MeshSolid(BodyRecord record, Tessellation mesh)
    {
        var vertices = new Vector3R[mesh.VertexCount];
        var points = new int[mesh.VertexCount];
        var known = new Dictionary<(double, double, double), int>();
        for (var i = 0; i < vertices.Length; i++)
        {
            var (x, y, z) = (mesh.Positions[3 * i], mesh.Positions[(3 * i) + 1], mesh.Positions[(3 * i) + 2]);
            vertices[i] = Vector3R.FromDoubles(x, y, z);

            // Item 7: one number for each point, so two vertices of the backend at one point are one point of a shell. The
            // sum with +0 makes -0 equal to +0.
            if (!known.TryGetValue((x + 0.0, y + 0.0, z + 0.0), out points[i]))
                known[(x + 0.0, y + 0.0, z + 0.0)] = points[i] = known.Count;
        }

        var open = new ErrorDetail(DiagnosticCodes.MeshUnsupported,
            $"The triangles of the mesh body '{record.Handle.Id}' do not close a solid, so the pair check cannot give its overlap.");
        try
        {
            int[] indices = [.. mesh.Indices.Select(index => (int)index)];

            // Row P0.213 (TASK-0517, R-0091 Q2 A of the owner): a triangle whose three points are on one line has no plane, and
            // the solid cannot hold it. The message names the first such triangle and its three points, not an open solid.
            for (var t = 0; t + 2 < indices.Length; t += 3)
            {
                var (a, b, c) = (vertices[indices[t]], vertices[indices[t + 1]], vertices[indices[t + 2]]);
                if ((b - a).Cross(c - a).IsZero)
                    return (null, [], [], new ErrorDetail(DiagnosticCodes.MeshUnsupported, $"The triangle {t / 3} of the mesh body '{record.Handle.Id}' has no plane: its points {Point(mesh, indices[t])}, {Point(mesh, indices[t + 1])} and {Point(mesh, indices[t + 2])} are on one line. So the pair check cannot make its solid. Remove the triangles of zero area from the STL file."));
            }

            var solid = KernelSolid.Mesh(record.Handle.Id, "mesh", vertices, indices);
            if (solid.Volume().Sign <= 0 || !Brep.Of(solid).Valid)
                return (null, [], [], open);
            var (shells, voids) = OuterShells(record.Handle.Id, vertices, indices, points);
            return (solid, shells, voids, null);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return (null, [], [], open);
        }
    }

    // Item 7 (TASK-0438, finding E234): the outer shells of a closed mesh of more than one shell, each as a solid alone. Two
    // triangles with a common edge of two points are in one shell; the backend can give one point as several vertices.
    // A shell whose signed volume has the sign of the whole mesh is an outer shell; a shell of the other sign is a void. A mesh
    // of one shell gives no shell, because it has no pair to test. TASK-0449 (finding E236): each void too, as the solid that
    // it bounds, whose volume is above zero, because KernelSolid.Mesh turns a solid of negative volume.
    private static (IReadOnlyList<Shell> Shells, IReadOnlyList<Shell> Voids) OuterShells(Guid body, Vector3R[] vertices, int[] indices, int[] points)
    {
        var count = indices.Length / 3;
        var parent = Enumerable.Range(0, count).ToArray();
        int Root(int t)
        {
            while (parent[t] != t)
                t = parent[t] = parent[parent[t]];
            return t;
        }

        var edges = new Dictionary<(int, int), int>();
        for (var t = 0; t < count; t++)
        {
            for (var k = 0; k < 3; k++)
            {
                var (p, q) = (points[indices[(3 * t) + k]], points[indices[(3 * t) + ((k + 1) % 3)]]);
                if (edges.TryGetValue(p < q ? (p, q) : (q, p), out var other))
                    parent[Root(t)] = Root(other);
                else
                    edges[p < q ? (p, q) : (q, p)] = t;
            }
        }

        var groups = new List<List<int>>();
        var group = new Dictionary<int, int>();
        for (var t = 0; t < count; t++)
        {
            var root = Root(t);
            if (!group.TryGetValue(root, out var index))
            {
                group[root] = index = groups.Count;
                groups.Add([]);
            }

            groups[index].AddRange([indices[3 * t], indices[(3 * t) + 1], indices[(3 * t) + 2]]);
        }

        if (groups.Count < 2)
            return ([], []);
        var signs = groups.Select(shell => Signed(vertices, shell).Sign).ToList();
        var whole = groups.Aggregate(Rational.Zero, (sum, shell) => sum + Signed(vertices, shell)).Sign;
        var (shells, voids) = (new List<Shell>(), new List<Shell>());
        for (var g = 0; g < groups.Count; g++)
        {
            var solid = KernelSolid.Mesh(body, "mesh", vertices, groups[g]);
            var (low, high) = BoxOf(solid);
            (signs[g] == whole ? shells : voids).Add(new Shell(solid, low, high));
        }

        return (shells, voids);
    }

    // Six times the signed volume of the triangles of a shell, the sum of a · (b × c) over each triangle.
    private static Rational Signed(Vector3R[] vertices, List<int> shell)
    {
        var sum = Rational.Zero;
        for (var t = 0; t < shell.Count; t += 3)
            sum += vertices[shell[t]].Dot(vertices[shell[t + 1]].Cross(vertices[shell[t + 2]]));
        return sum;
    }

    // Item 2: the bodies of the check. With no text, each live body in the order of the log (ADR-0192, phase K25, TASK-0478);
    // else two identifiers or more, separated by commas, each of a live body and each once.
    // ADR-0200 item 1 (phase K19, TASK-0499): CheckAssemblyOrder reads its list of bodies with the same rules.
    internal static (List<Guid>? Ids, ErrorDetail? Error) BodyList(Document document, string? text)
    {
        if (text is null)
            return ([.. LogOrder.Bodies(document).Select(body => body.Handle.Id)], null);

        var ids = new List<Guid>();
        foreach (var item in text.Split(','))
        {
            if (!Guid.TryParse(item.Trim(), out var id))
                return (null, Invalid($"The item '{item.Trim()}' of bodyIds is not an identifier of a body."));
            if (ids.Contains(id))
                return (null, Invalid($"The body '{id}' is twice in bodyIds."));
            ids.Add(id);
        }

        if (ids.Count < 2)
            return (null, Invalid("bodyIds gives one body only; a check needs two bodies or more, or no bodyIds for each live body."));
        foreach (var id in ids)
        {
            if (document.Bodies.All(body => body.Handle.Id != id))
                return (null, new ErrorDetail(DiagnosticCodes.GeomBodyNotFound, $"No live body with id '{id}' exists in the Document."));
        }

        return (ids, null);
    }

    // ADR-0239 items 1 and 3 (phase P11e, TASK-0552): the pair of the two bodies of each joint of the Document, tight or loose,
    // when the check holds the two bodies. A joint that waits places nothing, so it excuses no crossing (ADR-0807 item 5).
    internal static HashSet<(Guid, Guid)> Joined(Document document, List<Guid> ids)
        => document.Joints.Where(joint => joint.State != JointRecord.Waiting && ids.Contains(joint.ParentBodyId) && ids.Contains(joint.ChildBodyId))
            .Select(joint => Key(joint.ParentBodyId, joint.ChildBodyId)).ToHashSet();

    // Items 2 and 5: the intended pairs, each as "a:b", separated by commas. The two bodies of a pair are two bodies of the check,
    // and each pair is given once, in either order.
    internal static (HashSet<(Guid, Guid)>? Pairs, ErrorDetail? Error) Intended(string? text, List<Guid> ids)
    {
        var pairs = new HashSet<(Guid, Guid)>();
        if (text is null)
            return (pairs, null);

        foreach (var item in text.Split(','))
        {
            var parts = item.Split(':');
            if (parts.Length != 2 || !Guid.TryParse(parts[0].Trim(), out var a) || !Guid.TryParse(parts[1].Trim(), out var b))
                return (null, Invalid($"The item '{item.Trim()}' of intendedPairs is not two identifiers of bodies separated by a colon."));
            if (a == b)
                return (null, Invalid($"The intended pair '{item.Trim()}' names one body twice."));
            if (!ids.Contains(a) || !ids.Contains(b))
                return (null, Invalid($"The intended pair '{item.Trim()}' names a body that the check does not hold."));
            if (!pairs.Add(Key(a, b)))
                return (null, Invalid($"The intended pair '{item.Trim()}' is given twice."));
        }

        return (pairs, null);
    }

    // The key of a pair in either order.
    internal static (Guid, Guid) Key(Guid a, Guid b) => a.CompareTo(b) < 0 ? (a, b) : (b, a);

    private static ErrorDetail Invalid(string message) => new(DiagnosticCodes.CheckPairInvalid, message);

    private static Func<CancellationToken, QueryHandlerResult> Refused(ErrorDetail error) => SplitQuery.Done(QueryHandlerResult.Failure(error));
}
