using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Drawing;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0250 (row K30a, TASK-0565): the thinnest walls and the smallest gap. The query reads the solid of each body as the pair check
// reads it (ADR-0250 item 2), and writes nothing to the log. Each decision uses + - * / and comparisons on exact
// rationals; a distance leaves as the root of an exact square.
public sealed class CheckWallsAndGapsQueryHandler : IQueryHandler, ISplitQueryHandler
{
    public string QueryName => "CheckWallsAndGaps";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyIds"] = new("string"),
            ["wallRequirementId"] = new("guid"),
            ["gapRequirementId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyIds"] = new("array"),
            ["walls"] = new("array"),
            ["gap"] = new("object"),
            ["contacts"] = new("integer", Unit: UnitKinds.Count),
            ["basis"] = new("string"),
            ["limits"] = new("array"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckWallsAndGapsQuery
    {
        QueryId = input.QueryId,
        BodyIds = input.Parameters.GetValueOrDefault("bodyIds") as string,
        WallRequirementId = input.Parameters.GetValueOrDefault("wallRequirementId") as Guid?,
        GapRequirementId = input.Parameters.GetValueOrDefault("gapRequirementId") as Guid?,
    };

    // Item 4: the depth of the splits of one pair of opposite pieces. Each split cuts the larger piece in four triangles or
    // fewer, so a pair at the limit is at most a 4^6 part of each side of the first pair.
    internal const int SplitDepth = 6;

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        => SplitQuery.Whole(this, query, document, backend, ct);

    // ADR-0276 item 4 (P0.248, TASK-0616; finding E275): the part in the serial section reads the list of the bodies, the two
    // requirements and the solid or the triangles of each body. The walls and the gap come after the section, in Rest.
    public Func<CancellationToken, QueryHandlerResult> Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        var print = (CheckWallsAndGapsQuery)query;
        var (ids, listError) = BodyList(document, print.BodyIds);
        if (ids is null)
            return Refused(listError!);

        // ADR-0252 item 2: each requirement is checked before the geometry, so a wrong requirement costs no search.
        // ADR-0307 item 2: with no name, the wall requirements of the Document give the limits.
        var (wallRules, wallError) = WallLimit.Rules(document, print.WallRequirementId, ids);
        if (wallError is not null)
            return Refused(wallError);
        var (gapLimit, gapError) = LimitOf(document, print.GapRequirementId, "gapRequirementId");
        if (gapError is not null)
            return Refused(gapError);

        // Item 2: each body as the pair check prepares it, with the same refusals and the same limit of pieces.
        var parts = new List<CheckInterferenceQueryHandler.Part>(ids.Count);
        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            var (part, error) = CheckInterferenceQueryHandler.Prepare(document, backend, document.Bodies.First(body => body.Handle.Id == id));
            if (part is null)
                return Refused(error!);
            parts.Add(part);
        }

        var pieces = parts.Sum(part => part.Pieces);
        if (pieces > CheckInterferenceQueryHandler.PieceLimit)
            return Refused(new ErrorDetail(DiagnosticCodes.CheckWorkLimit,
                $"The check of the walls and gaps holds {pieces} pieces of their bodies, above the limit of {CheckInterferenceQueryHandler.PieceLimit} (ADR-0250 item 2). Give fewer bodies with bodyIds, or bodies with fewer facets."));

        // ADR-0299 item 1: an overlap that the Document declares (ADR-0254) is no fault here.
        var intended = Commands.ContactResults.Pairs(document, ids);
        var joined = CheckInterferenceQueryHandler.Joined(document, ids);

        // ADR-0403 item 1: the round faces of the design for the limits.
        var curves = gapLimit is null && wallRules.Count == 0 ? [] : GapLimit.Curves(document, parts);
        return token => Rest(ids, parts, intended, joined, wallRules, gapLimit, curves, token);
    }

    // ADR-0276 item 4: the part after the section. It reads the copy that Begin made, and no Document and no backend.
    private static QueryHandlerResult Rest(List<Guid> ids, List<CheckInterferenceQueryHandler.Part> parts, HashSet<(Guid, Guid)> intended, HashSet<(Guid, Guid)> joined, IReadOnlyList<WallLimit.Rule> wallRules, (Guid Id, double Limit)? gapLimit,
        Dictionary<Guid, IReadOnlyDictionary<FaceTag, SideCurve>?> curves, CancellationToken ct)
    {
        var bodies = new List<CheckInterferenceQueryHandler.Body>(parts.Count);
        foreach (var part in parts)
        {
            ct.ThrowIfCancellationRequested();
            var (body, error) = CheckInterferenceQueryHandler.Resolve(part, ct);
            if (body is null)
                return QueryHandlerResult.Failure(error!);
            bodies.Add(body);
        }

        // Items 3 and 4: the wall of each body, with one count of work for each body.
        var walls = new List<WallMeasure>(bodies.Count);
        foreach (var body in bodies)
        {
            var work = new NearestPoints.WorkCount(CheckInterferenceQueryHandler.WorkLimit);
            if (Thinnest(body.Tree, work, ct) is not { } wall)
                return QueryHandlerResult.Failure(Limit($"the thinnest wall of the body '{body.Id}'"));
            walls.Add(Measure(body, wall));
        }

        // Item 5: the gap, from the pairs of the pair check, with one count of work for each pair.
        GapMeasure? gap = null;
        LimitItem? worst = null;
        var contacts = 0;
        var contactItems = new List<LimitItem>();
        var sides = gapLimit is null ? [] : bodies.Select(body => new GapLimit.Side(body, curves[body.Id])).ToList();
        if (bodies.Count >= 2)
        {
            foreach (var body in bodies)
            {
                if (CheckInterferenceQueryHandler.Crossing(body, new NearestPoints.WorkCount(CheckInterferenceQueryHandler.WorkLimit), ct) is { } crossing)
                    return QueryHandlerResult.Failure(crossing);
            }

            for (var i = 0; i < bodies.Count; i++)
            {
                for (var j = i + 1; j < bodies.Count; j++)
                {
                    ct.ThrowIfCancellationRequested();
                    var work = new NearestPoints.WorkCount(CheckInterferenceQueryHandler.WorkLimit);
                    var key = CheckInterferenceQueryHandler.Key(bodies[i].Id, bodies[j].Id);
                    if (CheckInterferenceQueryHandler.Check(bodies[i], bodies[j], intended.Contains(key), joined.Contains(key), work, ct) is not { } pair)
                        return QueryHandlerResult.Failure(Limit($"the gap of the bodies '{bodies[i].Id}' and '{bodies[j].Id}'"));
                    var item = gapLimit is { } gapRule ? GapLimit.Item(pair, sides[i], sides[j], gapRule.Limit, ct) : null;
                    if (pair.Class != PairClass.Apart)
                    {
                        // ADR-0299 item 1: the gap of two bodies in contact is 0 or less. An overlap that nobody declared fails, and
                        // for each other contact its function decides, which CheckFits reads.
                        contacts++;
                        if (item is not null)
                            contactItems.Add(item);
                        continue;
                    }

                    // ADR-0403 item 3: a pair with a larger gap can have a worse word, because of its round faces.
                    if (item is not null && (worst is null || (Rank(item), item.Value!.Value).CompareTo((Rank(worst), worst.Value!.Value)) < 0))
                        worst = item;
                    if (gap is null || pair.Gap < gap.Gap)
                        gap = new GapMeasure(pair.BodyIdA, pair.BodyIdB, pair.Gap, pair.PointA!, pair.PointB!, pair.MeshOnly);
                }
            }
        }

        var limits = new List<LimitCheck>(wallRules.Count + 1);
        foreach (var rule in wallRules)
        {
            List<LimitItem> items = [.. bodies.Zip(walls).Where(pair => rule.Covers(pair.First.Id))
                .Select(pair => new LimitItem(pair.First.Id, null, pair.Second.Thickness, WallLimit.Word(pair.First, curves[pair.First.Id], pair.Second, rule, ct), pair.Second.MeshOnly))];
            limits.Add(Verdict(rule.Id, LimitCheck.Wall, rule.Limit, items) with { Source = rule.Source, Guess = rule.Guess });
        }

        if (gapLimit is { } gapRequirement)
            limits.Add(Verdict(gapRequirement.Id, LimitCheck.Gap, gapRequirement.Limit, worst is null ? contactItems : [worst, .. contactItems]));

        return QueryHandlerResult.Success(new WallsAndGapsInfo(ids, walls, gap, contacts, CheckBasis.Guaranteed, limits));
    }

    // The worst word comes first.
    private static int Rank(LimitItem item) => item.Outcome switch { LimitCheck.Fail => 0, LimitCheck.Undecided => 1, _ => 2 };

    // ADR-0252 item 2: the limit of a requirement that the query names. The requirement is in the Document, its unit is mm, and its
    // value is a finite length above zero. Null and no error when the query names no requirement. ADR-0253 item 1: CheckInterference
    // reads its requirement with this rule too.
    internal static ((Guid Id, double Limit)? Limit, ErrorDetail? Error) LimitOf(Document document, Guid? id, string parameter)
    {
        if (id is not { } requirementId)
            return (null, null);
        if (document.Requirements.FirstOrDefault(requirement => requirement.Id == requirementId) is not { } found)
            return (null, new ErrorDetail(DiagnosticCodes.RequirementNotFound, $"The Document holds no requirement '{requirementId}' ({parameter})."));
        if (found.Unit != "mm" || found.Value is not { } value || !double.IsFinite(value) || value <= 0)
            return (null, new ErrorDetail(DiagnosticCodes.CheckLimitInvalid,
                $"The requirement '{requirementId}' ({parameter}) is no limit of a length: its unit must be mm and its value a finite length above zero (ADR-0252 item 2)."));

        // ADR-0307 item 1: a limit of a wall is no limit of a gap.
        if (found.Measure is not null && parameter != "wallRequirementId")
            return (null, new ErrorDetail(DiagnosticCodes.CheckLimitInvalid, $"The requirement '{requirementId}' ({parameter}) has the measure '{found.Measure}', so it is no limit of a gap (ADR-0307 item 1)."));
        return ((requirementId, value), null);
    }

    // ADR-0252 item 3: a wall below the limit fails, even when the search is not complete, because the wall exists. A wall at or
    // above the limit passes when the search is complete, and is undecided when it is not, because a thinner wall can exist. ADR-0305
    // item 1: a body with no wall was not measured, so it is undecided.
    internal static string WallOutcome(WallMeasure wall, double limit)
        => wall.Thickness is { } thickness && IsBelow(thickness, limit) ? LimitCheck.Fail
            : wall.Complete && wall.Thickness is not null ? LimitCheck.Pass
            : LimitCheck.Undecided;

    // ADR-0401 item 5: a length on a limit counts as inside, as for a gap of CheckFits.
    private static bool IsBelow(double length, double limit) => length < limit - FitTable.OnLimit;

    // ADR-0252 item 4: the outcome of the check is the worst outcome of its items, with fail before undecided before pass. ADR-0401
    // item 6: a check that measured nothing is undecided.
    internal static LimitCheck Verdict(Guid id, string measure, double limit, IReadOnlyList<LimitItem> items)
    {
        var outcome = items.Any(item => item.Outcome == LimitCheck.Fail) ? LimitCheck.Fail
            : items.Count == 0 || items.Any(item => item.Outcome == LimitCheck.Undecided) ? LimitCheck.Undecided
            : LimitCheck.Pass;
        return new LimitCheck(id, measure, limit, outcome, items, CheckBasis.DependsOnData);
    }

    // Item 3: the answer of one body from its search.
    internal static WallMeasure Measure(CheckInterferenceQueryHandler.Body body, Wall wall)
    {
        if (wall.Pair is not { } pair)
            return new WallMeasure(body.Id, null, null, null, wall.Complete, body.MeshOnly);
        var (ax, ay, az) = pair.A.ToDoubles();
        var (bx, by, bz) = pair.B.ToDoubles();
        return new WallMeasure(body.Id, Math.Sqrt(pair.Squared.ToDouble()), new DatumPoint(ax, ay, az), new DatumPoint(bx, by, bz), wall.Complete, body.MeshOnly);
    }

    // The exact square of 1E-9 mm. Two faces of one solid at most this length apart meet: only the rounding of a number is between them.
    private static readonly Rational Rounding = Rational.FromDouble(1e-9) * Rational.FromDouble(1e-9);

    // The answer of the search of one body: the nearest valid pair, or null, and the mark of item 4.
    internal sealed record Wall(NearestPoints.Pair? Pair, bool Complete);

    // Items 3 and 4: the thinnest wall of the solid of the pieces of a tree. A piece is a convex polygon whose vertices turn
    // counter-clockwise about its Newell normal, which points out of the solid. Two pieces are opposite when their normals
    // point in opposite directions (a dot product below zero). ADR-0299 item 2: with less than 120 degrees between the normals, the pair is
    // a wall only at its nearest place (NearestPlaces). A wall is a segment from a point a of a piece P to a point b of
    // an opposite piece Q that:
    // 1. leaves P into the material: (b - a) · nP < 0;
    // 2. comes to Q from the material: (b - a) · nQ > 0;
    // 3. goes through no piece of the solid strictly inside it.
    // The answer is the shortest wall. Two pieces that meet (a gap of at most the global length value, ADR-0250 item 3) give no
    // wall: they meet at an edge or at a corner. ADR-0305 item 2: at an edge of at most 60 degrees of material (NearestPlaces.Wide), and at a
    // place where the solid holds by an edge or by a point only (PinchedPlaces), the material goes down to nothing, so the answer is not
    // complete. Null when the work passes its limit.
    //
    // Item 4: the search takes the nearest item first. An item is a pair of nodes of the tree, with the gap of their boxes; a pair
    // of pieces, with the gap of their boxes; or a pair of parts of two pieces, with the exact square of the distance of its
    // nearest points. Each bound is at most the length of each wall in the item, so the first pair of parts whose nearest points
    // are a wall gives the answer. A pair of parts whose nearest points are no wall splits its larger part, to the depth
    // SplitDepth (a test gives another depth); a pair that is still undecided at that depth makes the answer incomplete. A pair
    // of pieces or parts in which no segment can satisfy conditions 1 and 2 together is left out (Apart). Items of the same
    // bound come in the order in which the search made them, so each run gives the same answer. With only, a wall has one end on such a piece (WallLimit).
    internal static Wall? Thinnest(NearestPoints.Tree tree, NearestPoints.WorkCount work, CancellationToken ct, int depth = SplitDepth, long pinchedLimit = PinchedPlaces.WorkLimit, Func<int, bool>? only = null)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(work);
        if (tree.Nodes.Count == 0)
            return new Wall(null, true);

        var queue = new PriorityQueue<Item, (Rational Bound, long Order)>(ItemOrder.Instance);
        long made = 0;
        void Add(Item item, Rational bound) => queue.Enqueue(item, (bound, made++));

        // The search of the pinched places has its own limit. Above it the walls still have their answer, and that answer is not complete.
        var complete = PinchedPlaces.Any(tree, new NearestPoints.WorkCount(pinchedLimit)) == false;

        Add(new Item(0, 0, -1, -1, null, null, 0, null), Rational.Zero);
        while (queue.TryDequeue(out var item, out _))
        {
            ct.ThrowIfCancellationRequested();
            if (work.Add(1))
                return null;

            // A pair of nodes: each pair of nodes once, a node with itself included.
            if (item.Part is null && item.P < 0)
            {
                var (i, j) = (item.NodeA, item.NodeB);
                var (x, y) = (tree.Nodes[i], tree.Nodes[j]);
                if (x.Leaf && y.Leaf)
                {
                    for (var m = x.Start; m < x.Start + x.Count; m++)
                    {
                        for (var n = i == j ? m + 1 : y.Start; n < y.Start + y.Count; n++)
                        {
                            var (p, q) = (Math.Min(tree.Order[m], tree.Order[n]), Math.Max(tree.Order[m], tree.Order[n]));
                            var (pieceP, pieceQ) = (tree.Pieces[p], tree.Pieces[q]);
                            if (only?.Invoke(p) == false && !only(q))
                                continue;
                            if (!pieceP.IsPolygon || !pieceQ.IsPolygon || pieceP.Normal.Dot(pieceQ.Normal).Sign >= 0)
                                continue;
                            if (work.Add(1))
                                return null;
                            if (!Apart(pieceP, pieceQ, pieceP.Normal, pieceQ.Normal))
                                Add(new Item(i, j, p, q, null, null, 0, null), NearestPoints.BoxGap(pieceP, pieceQ));
                        }
                    }

                    continue;
                }

                IEnumerable<(int, int)> children = i == j
                    ? [(x.Left, x.Left), (x.Left, x.Right), (x.Right, x.Right)]
                    : !x.Leaf && (y.Leaf || x.Count >= y.Count) ? [(x.Left, j), (x.Right, j)] : [(i, y.Left), (i, y.Right)];
                foreach (var (a, b) in children)
                    Add(new Item(a, b, -1, -1, null, null, 0, null), NearestPoints.Gap(tree.Nodes[a].Low, tree.Nodes[a].High, tree.Nodes[b].Low, tree.Nodes[b].High));
                continue;
            }

            // A pair of pieces: two pieces that meet give no wall, and no part of them is tested.
            if (item.Part is null)
            {
                var (pieceP, pieceQ) = (tree.Pieces[item.P], tree.Pieces[item.Q]);
                if (work.Add((long)pieceP.Vertices.Count * pieceQ.Vertices.Count))
                    return null;
                var whole = NearestPoints.Between(pieceP, pieceQ);
                if (Exact.LengthTolerance.IsContactGap(whole.Squared) && (whole.Squared <= Rounding || NearestPlaces.Wide(pieceP.Normal, pieceQ.Normal)))
                {
                    complete &= !NearestPlaces.Wide(pieceP.Normal, pieceQ.Normal);
                    continue;
                }

                Add(item with { Part = pieceP, Other = pieceQ, Nearest = whole }, whole.Squared);
                continue;
            }

            // ADR-0299 item 2: two whole faces with less than 120 degrees between their normals. This pair never splits.
            if (item.Depth == 0 && !NearestPlaces.Wide(tree.Pieces[item.P].Normal, tree.Pieces[item.Q].Normal))
            {
                var place = NearestPlaces.Wall(tree, item.Part, item.Other!, item.Nearest!.Value, (a, b) => Through(tree, a, b, work), work);
                if (work.Over)
                    return null;

                // ADR-0305 item 2: two faces that nearly meet, such as a notch that goes down to 0.005 mm above the other side.
                if (place.Pair is { } thin && Exact.LengthTolerance.IsContactGap(thin.Squared))
                {
                    complete = false;
                    continue;
                }

                if (place.Pair is not null)
                    return new Wall(place.Pair, complete);
                complete &= !place.Open;
                continue;
            }

            // A pair of parts with its nearest points.
            var (nP, nQ) = (tree.Pieces[item.P].Normal, tree.Pieces[item.Q].Normal);
            var pair = item.Nearest!.Value;
            var wall = IsWall(tree, nP, nQ, pair.A, pair.B, work);
            if (work.Over)
                return null;
            if (wall)
                return new Wall(pair, complete);

            if (item.Depth == depth)
            {
                complete = false;
                continue;
            }

            var (part, other) = (item.Part, item.Other!);
            var splitP = Size(part) >= Size(other);
            foreach (var piece in Split(splitP ? part : other))
            {
                var (p, q) = splitP ? (piece, other) : (part, piece);
                if (Apart(p, q, nP, nQ))
                    continue;
                if (work.Add((long)p.Vertices.Count * q.Vertices.Count))
                    return null;
                var nearest = NearestPoints.Between(p, q);
                Add(item with { Part = p, Other = q, Nearest = nearest, Depth = item.Depth + 1 }, nearest.Squared);
            }
        }

        return new Wall(null, complete);
    }

    // One item of the search: a pair of nodes (P < 0), a pair of pieces P and Q of the tree (Part null), or a pair of parts of P and
    // Q with its nearest points and its depth.
    private sealed record Item(int NodeA, int NodeB, int P, int Q, NearestPoints.Piece? Part, NearestPoints.Piece? Other, int Depth, NearestPoints.Pair? Nearest);

    // The order of the items: the bound, then the order in which the search made them.
    private sealed class ItemOrder : IComparer<(Rational Bound, long Order)>
    {
        public static readonly ItemOrder Instance = new();

        public int Compare((Rational Bound, long Order) x, (Rational Bound, long Order) y)
        {
            var bound = x.Bound.CompareTo(y.Bound);
            return bound != 0 ? bound : x.Order.CompareTo(y.Order);
        }
    }

    // Item 4: true when no segment from a point a of p to a point b of q satisfies conditions 1 and 2 together: (b - a) · nP < 0
    // and (b - a) · nQ > 0. The two values are linear on the pairs of points, so the pairs give a convex set of value pairs, which
    // misses the open quarter of the plane exactly when a line through the origin with a normal of no negative part separates them.
    // So the pair is apart when, for a t in [0, 1], t (b - a) · nP - (1 - t) (b - a) · nQ is at least 0 for each pair of points. The
    // least value over the pairs is the least over the vertices of q of b · w plus the least over the vertices of p of -a · w, with
    // w = t nP - (1 - t) nQ; it is concave and piecewise linear in t, so its greatest value is at 0, at 1 or where two vertices of
    // one part give the same value.
    internal static bool Apart(NearestPoints.Piece p, NearestPoints.Piece q, Vector3R nP, Vector3R nQ)
    {
        ArgumentNullException.ThrowIfNull(p);
        ArgumentNullException.ThrowIfNull(q);

        // Two corners that satisfy the two conditions are such a segment, and most pairs of large faces have them.
        var starts = p.Vertices.Select(v => (P: v.Dot(nP), Q: v.Dot(nQ))).ToList();
        var ends = q.Vertices.Select(v => (P: v.Dot(nP), Q: v.Dot(nQ))).ToList();
        if (starts.Any(a => ends.Any(b => b.P < a.P && b.Q > a.Q)))
            return false;
        var at = new List<Rational> { Rational.Zero, Rational.One };

        // For a vertex v the value v · w is v · (nP + nQ) t - v · nQ, so two vertices give the same value at one t at most.
        void Crossings(IReadOnlyList<Vector3R> vertices)
        {
            var sum = nP + nQ;
            for (var i = 0; i < vertices.Count; i++)
            {
                for (var k = i + 1; k < vertices.Count; k++)
                {
                    var slope = (vertices[i] - vertices[k]).Dot(sum);
                    if (slope.IsZero)
                        continue;
                    var t = (vertices[i] - vertices[k]).Dot(nQ) / slope;
                    if (t.Sign > 0 && t < Rational.One)
                        at.Add(t);
                }
            }
        }

        Crossings(p.Vertices);
        Crossings(q.Vertices);
        foreach (var t in at)
        {
            var w = (nP * t) - (nQ * (Rational.One - t));
            var least = q.Vertices.Min(v => v.Dot(w)) - p.Vertices.Max(v => v.Dot(w));
            if (least.Sign >= 0)
                return true;
        }

        return false;
    }

    // Item 3, conditions 1 to 3, for a segment from a point a of a face to a point b of an opposite face. GetWallRange asks this rule too
    // (ADR-0302). The caller looks at Over of the count: a test that stopped proves nothing.
    internal static bool IsWall(NearestPoints.Tree tree, Vector3R nP, Vector3R nQ, Vector3R a, Vector3R b, NearestPoints.WorkCount work)
        => nP.Dot(b - a).Sign < 0 && nQ.Dot(b - a).Sign > 0 && !Through(tree, a, b, work);

    // Condition 3: true when the segment goes through a piece of the solid strictly inside it. The caller looks at Over of the count.
    private static bool Through(NearestPoints.Tree tree, Vector3R a, Vector3R b, NearestPoints.WorkCount work)
    {
        var segment = new NearestPoints.Piece([a, b]);
        return NearestPlaces.Touching(tree, segment, work).Any(piece => piece.IsPolygon && !work.Add(piece.Vertices.Count) && MeshCrossings.Pierces(segment, piece));
    }

    // The square of the diagonal of the box of a piece.
    private static Rational Size(NearestPoints.Piece piece)
    {
        var d = piece.High - piece.Low;
        return d.Dot(d);
    }

    // Item 4: the parts of a convex piece, each counter-clockwise about the same normal. A triangle gives four triangles from
    // the middles of its sides; a polygon of more vertices gives one triangle for each side, to the mean of its vertices.
    internal static IReadOnlyList<NearestPoints.Piece> Split(NearestPoints.Piece piece)
    {
        ArgumentNullException.ThrowIfNull(piece);
        var v = piece.Vertices;
        var half = Rational.One / 2;
        if (v.Count == 3)
        {
            var (ab, bc, ca) = ((v[0] + v[1]) * half, (v[1] + v[2]) * half, (v[2] + v[0]) * half);
            return [new([v[0], ab, ca]), new([ab, v[1], bc]), new([ca, bc, v[2]]), new([ab, bc, ca])];
        }

        var sum = v.Aggregate(new Vector3R(Rational.Zero, Rational.Zero, Rational.Zero), (total, point) => total + point);
        var centre = sum * (Rational.One / v.Count);
        return [.. Enumerable.Range(0, v.Count).Select(k => new NearestPoints.Piece([v[k], v[(k + 1) % v.Count], centre]))];
    }

    // Item 2: the bodies of the measures. With no text, each live body in the order of the log (ADR-0250 item 2) that the person did not
    // exclude (ADR-0401 item 7); else one identifier or more, separated by commas, each of a live body and each once.
    internal static (List<Guid>? Ids, ErrorDetail? Error) BodyList(Document document, string? text)
    {
        if (text is null)
            return ([.. LogOrder.Bodies(document).Where(body => body.RoleOrPrint != BodyRecord.Excluded).Select(body => body.Handle.Id)], null);

        var ids = new List<Guid>();
        foreach (var item in text.Split(','))
        {
            if (!Guid.TryParse(item.Trim(), out var id))
                return (null, new ErrorDetail(DiagnosticCodes.CheckPairInvalid, $"The item '{item.Trim()}' of bodyIds is not an identifier of a body."));
            if (ids.Contains(id))
                return (null, new ErrorDetail(DiagnosticCodes.CheckPairInvalid, $"The body '{id}' is twice in bodyIds."));
            ids.Add(id);
        }

        foreach (var id in ids)
        {
            if (document.Bodies.All(body => body.Handle.Id != id))
                return (null, new ErrorDetail(DiagnosticCodes.GeomBodyNotFound, $"No live body with id '{id}' exists in the Document."));
        }

        return (ids, null);
    }

    private static ErrorDetail Limit(string what) => new(DiagnosticCodes.CheckWorkLimit,
        $"The check of the walls and gaps passed the limit of {CheckInterferenceQueryHandler.WorkLimit} tests for {what} (ADR-0250 item 7). Give fewer bodies with bodyIds, or bodies with fewer facets.");

    private static Func<CancellationToken, QueryHandlerResult> Refused(ErrorDetail error) => SplitQuery.Done(QueryHandlerResult.Failure(error));
}
