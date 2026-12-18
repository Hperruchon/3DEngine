using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Contracts.Sketch;
using Engine.Kernel;

namespace Engine.Core.Queries;

// ADR-0250 (row K30a, TASK-0565): the print measures of the geometry. The query reads the solid of each body as the pair check
// reads it (ADR-0250 item 2), and writes nothing to the log. Each decision uses + - * / and comparisons on exact
// rationals; a distance leaves as the root of an exact square.
public sealed class CheckPrintMeasuresQueryHandler : IQueryHandler
{
    public string QueryName => "CheckPrintMeasures";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyIds"] = new("string"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyIds"] = new("array"),
            ["walls"] = new("array"),
            ["gap"] = new("object"),
            ["contacts"] = new("integer"),
            ["basis"] = new("string"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckPrintMeasuresQuery
    {
        QueryId = input.QueryId,
        BodyIds = input.Parameters.GetValueOrDefault("bodyIds") as string,
    };

    // Item 4: the depth of the splits of one pair of opposite pieces. Each split cuts the larger piece in four triangles or
    // fewer, so a pair at the limit is at most a 4^6 part of each side of the first pair.
    internal const int SplitDepth = 6;

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        var print = (CheckPrintMeasuresQuery)query;
        var (ids, listError) = BodyList(document, print.BodyIds);
        if (ids is null)
            return Failure(listError!);

        // Item 2: each body as the pair check prepares it, with the same refusals and the same limit of pieces.
        var parts = new List<CheckInterferenceQueryHandler.Part>(ids.Count);
        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            var (part, error) = CheckInterferenceQueryHandler.Prepare(document, backend, document.Bodies.First(body => body.Handle.Id == id));
            if (part is null)
                return Failure(error!);
            parts.Add(part);
        }

        var pieces = parts.Sum(part => part.Pieces);
        if (pieces > CheckInterferenceQueryHandler.PieceLimit)
            return Failure(new ErrorDetail(DiagnosticCodes.CheckWorkLimit,
                $"The print measures hold {pieces} pieces of their bodies, above the limit of {CheckInterferenceQueryHandler.PieceLimit} (ADR-0250 item 2). Give fewer bodies with bodyIds, or bodies with fewer facets."));

        var bodies = new List<CheckInterferenceQueryHandler.Body>(parts.Count);
        foreach (var part in parts)
        {
            ct.ThrowIfCancellationRequested();
            var (body, error) = CheckInterferenceQueryHandler.Resolve(part);
            if (body is null)
                return Failure(error!);
            bodies.Add(body);
        }

        // Items 3 and 4: the wall of each body, with one count of work for each body.
        var walls = new List<WallMeasure>(bodies.Count);
        foreach (var body in bodies)
        {
            var work = new NearestPoints.WorkCount(CheckInterferenceQueryHandler.WorkLimit);
            if (Thinnest(body.Tree, work, ct) is not { } wall)
                return Failure(Limit($"the thinnest wall of the body '{body.Id}'"));
            walls.Add(Measure(body, wall));
        }

        // Item 5: the gap, from the pairs of the pair check, with one count of work for each pair.
        GapMeasure? gap = null;
        var contacts = 0;
        if (bodies.Count >= 2)
        {
            foreach (var body in bodies)
            {
                if (CheckInterferenceQueryHandler.Crossing(body, new NearestPoints.WorkCount(CheckInterferenceQueryHandler.WorkLimit), ct) is { } crossing)
                    return Failure(crossing);
            }

            for (var i = 0; i < bodies.Count; i++)
            {
                for (var j = i + 1; j < bodies.Count; j++)
                {
                    ct.ThrowIfCancellationRequested();
                    var work = new NearestPoints.WorkCount(CheckInterferenceQueryHandler.WorkLimit);
                    if (CheckInterferenceQueryHandler.Check(bodies[i], bodies[j], intended: false, joined: false, work, ct) is not { } pair)
                        return Failure(Limit($"the gap of the bodies '{bodies[i].Id}' and '{bodies[j].Id}'"));
                    if (pair.Class != PairClass.Apart)
                    {
                        contacts++;
                        continue;
                    }

                    if (gap is null || pair.Gap < gap.Gap)
                        gap = new GapMeasure(pair.BodyIdA, pair.BodyIdB, pair.Gap, pair.PointA!, pair.PointB!, pair.MeshOnly);
                }
            }
        }

        return Task.FromResult(QueryHandlerResult.Success(new PrintMeasuresInfo(ids, walls, gap, contacts, CheckBasis.Guaranteed)));
    }

    // Item 3: the answer of one body from its search.
    private static WallMeasure Measure(CheckInterferenceQueryHandler.Body body, Wall wall)
    {
        if (wall.Pair is not { } pair)
            return new WallMeasure(body.Id, null, null, null, wall.Complete, body.MeshOnly);
        var (ax, ay, az) = pair.A.ToDoubles();
        var (bx, by, bz) = pair.B.ToDoubles();
        return new WallMeasure(body.Id, Math.Sqrt(pair.Squared.ToDouble()), new DatumPoint(ax, ay, az), new DatumPoint(bx, by, bz), wall.Complete, body.MeshOnly);
    }

    // The answer of the search of one body: the nearest valid pair, or null, and the mark of item 4.
    internal sealed record Wall(NearestPoints.Pair? Pair, bool Complete);

    // Items 3 and 4: the thinnest wall of the solid of the pieces of a tree. A piece is a convex polygon whose vertices turn
    // counter-clockwise about its Newell normal, which points out of the solid. Two pieces are opposite when their normals
    // point in opposite directions (a dot product below zero). A wall is a segment from a point a of a piece P to a point b of
    // an opposite piece Q that:
    // 1. leaves P into the material: (b - a) · nP < 0;
    // 2. comes to Q from the material: (b - a) · nQ > 0;
    // 3. goes through no piece of the solid strictly inside it.
    // The answer is the shortest wall. Two pieces that meet (a gap of at most the global length value, ADR-0250 item 3) give no
    // wall: they meet at an edge or at a corner. Of two pieces, the nearest pair of points is the first candidate. When it is no
    // wall and is nearer than the best wall, the larger piece splits and each part is a pair again, to the depth SplitDepth (a test gives
    // another depth). A part pair that is still undecided at that depth makes the answer incomplete when it is nearer than the answer. Null when
    // the work passes its limit.
    internal static Wall? Thinnest(NearestPoints.Tree tree, NearestPoints.WorkCount work, CancellationToken ct, int depth = SplitDepth)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(work);
        var search = new Search(tree, work, depth, ct);
        if (tree.Nodes.Count == 0)
            return new Wall(null, true);

        // The walk of the tree against itself: each pair of nodes once, a node with itself included. A pair of nodes further
        // apart than the best wall holds no better wall. The order of the walk does not change the answer: a better wall is
        // always nearer, and a tie goes to the first pair of pieces in the order of the tree.
        var stack = new Stack<(int A, int B)>();
        stack.Push((0, 0));
        while (stack.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var (i, j) = stack.Pop();
            var (x, y) = (tree.Nodes[i], tree.Nodes[j]);
            if (work.Add(1))
                return null;
            if (search.Beyond(NearestPoints.Gap(x.Low, x.High, y.Low, y.High)))
                continue;
            if (x.Leaf && y.Leaf)
            {
                for (var m = x.Start; m < x.Start + x.Count; m++)
                {
                    for (var n = i == j ? m + 1 : y.Start; n < y.Start + y.Count; n++)
                    {
                        var (first, second) = (tree.Order[m], tree.Order[n]);
                        if (!search.Pair(Math.Min(first, second), Math.Max(first, second)))
                            return null;
                    }
                }

                continue;
            }

            if (i == j)
            {
                stack.Push((x.Left, x.Right));
                stack.Push((x.Right, x.Right));
                stack.Push((x.Left, x.Left));
                continue;
            }

            var openA = !x.Leaf && (y.Leaf || x.Count >= y.Count);
            stack.Push(openA ? (x.Right, j) : (i, y.Right));
            stack.Push(openA ? (x.Left, j) : (i, y.Left));
        }

        return search.Answer();
    }

    // The state of one search: the best wall, the key of its pair of pieces, and the squares of the undecided part pairs.
    private sealed class Search(NearestPoints.Tree tree, NearestPoints.WorkCount work, int limit, CancellationToken ct)
    {
        private readonly List<Rational> open = [];
        private NearestPoints.Pair? best;
        private (int P, int Q) key;

        // True when a square of a distance is above the best wall, so nothing there can be better or equal.
        public bool Beyond(Rational squared) => best is { } known && squared > known.Squared;

        public Wall Answer()
            => new(best, !open.Any(squared => best is not { } known || squared < known.Squared));

        // One pair of pieces of the tree, p before q in the order of the pieces. False when the work passes its limit.
        public bool Pair(int p, int q)
        {
            if (work.Add(1))
                return false;
            var (pieceP, pieceQ) = (tree.Pieces[p], tree.Pieces[q]);
            if (!pieceP.IsPolygon || !pieceQ.IsPolygon || pieceP.Normal.Dot(pieceQ.Normal).Sign >= 0)
                return true;
            if (Beyond(NearestPoints.BoxGap(pieceP, pieceQ)))
                return true;
            if (work.Add((long)pieceP.Vertices.Count * pieceQ.Vertices.Count))
                return false;

            // Two pieces that meet give no wall, and no part of them is tested.
            if (Exact.LengthTolerance.IsContactGap(NearestPoints.Between(pieceP, pieceQ).Squared))
                return true;
            return Part(pieceP, pieceQ, pieceP, pieceQ, (p, q), 0);
        }

        // A part p of the piece P against a part q of the piece Q.
        private bool Part(NearestPoints.Piece p, NearestPoints.Piece q, NearestPoints.Piece wholeP, NearestPoints.Piece wholeQ, (int P, int Q) pairKey, int depth)
        {
            ct.ThrowIfCancellationRequested();
            var (nP, nQ) = (wholeP.Normal, wholeQ.Normal);

            // No point of q is on the inner side of the plane of P, or no point of p is on the inner side of the plane of Q: no
            // segment between the parts can satisfy condition 1 or condition 2.
            var offsetP = nP.Dot(wholeP.Vertices[0]);
            var offsetQ = nQ.Dot(wholeQ.Vertices[0]);
            if (q.Vertices.All(v => (nP.Dot(v) - offsetP).Sign >= 0) || p.Vertices.All(v => (nQ.Dot(v) - offsetQ).Sign >= 0))
                return true;
            if (work.Add((long)p.Vertices.Count * q.Vertices.Count))
                return false;
            var pair = NearestPoints.Between(p, q);
            if (Beyond(pair.Squared))
                return true;

            var d = pair.B - pair.A;
            if (nP.Dot(d).Sign < 0 && nQ.Dot(d).Sign > 0)
            {
                var (through, within) = Through(pair.A, pair.B);
                if (!within)
                    return false;
                if (!through)
                {
                    if (best is not { } known || pair.Squared < known.Squared || (pair.Squared == known.Squared && pairKey.CompareTo(key) < 0))
                        (best, key) = (pair, pairKey);
                    return true;
                }
            }

            if (depth == limit)
            {
                open.Add(pair.Squared);
                return true;
            }

            var splitP = Size(p) >= Size(q);
            foreach (var part in Split(splitP ? p : q))
            {
                if (!(splitP ? Part(part, q, wholeP, wholeQ, pairKey, depth + 1) : Part(p, part, wholeP, wholeQ, pairKey, depth + 1)))
                    return false;
            }

            return true;
        }

        // Condition 3: true when the segment goes through a piece of the solid strictly inside it. Within is false when the work
        // passes its limit.
        private (bool Through, bool Within) Through(Vector3R a, Vector3R b)
        {
            var segment = new NearestPoints.Piece([a, b]);
            var stack = new Stack<int>();
            stack.Push(0);
            while (stack.Count > 0)
            {
                var node = tree.Nodes[stack.Pop()];
                if (work.Add(1))
                    return (false, false);
                if (!NearestPoints.Gap(node.Low, node.High, segment.Low, segment.High).IsZero)
                    continue;
                if (!node.Leaf)
                {
                    stack.Push(node.Right);
                    stack.Push(node.Left);
                    continue;
                }

                for (var k = node.Start; k < node.Start + node.Count; k++)
                {
                    var piece = tree.Pieces[tree.Order[k]];
                    if (!piece.IsPolygon || !NearestPoints.BoxGap(piece, segment).IsZero)
                        continue;
                    if (work.Add(piece.Vertices.Count))
                        return (false, false);
                    if (MeshCrossings.Pierces(segment, piece))
                        return (true, true);
                }
            }

            return (false, true);
        }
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

    // Item 2: the bodies of the measures. With no text, each live body in the order of the log (ADR-0250 item 2); else one identifier
    // or more, separated by commas, each of a live body and each once.
    internal static (List<Guid>? Ids, ErrorDetail? Error) BodyList(Document document, string? text)
    {
        if (text is null)
            return ([.. LogOrder.Bodies(document).Select(body => body.Handle.Id)], null);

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
        $"The print measures passed the limit of {CheckInterferenceQueryHandler.WorkLimit} tests for {what} (ADR-0250 item 7). Give fewer bodies with bodyIds, or bodies with fewer facets.");

    private static Task<QueryHandlerResult> Failure(ErrorDetail error) => Task.FromResult(QueryHandlerResult.Failure(error));
}
