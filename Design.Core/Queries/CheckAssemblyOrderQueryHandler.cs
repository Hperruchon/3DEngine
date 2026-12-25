using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Exact;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0200 (phase K19, TASK-0499): the order of assembly along the six axis directions of the Document. The query reads the solid
// of each body in the owned kernel, as the pair check does, moves the solids in memory, and writes nothing to the log. Each
// decision uses + - * / and comparisons on exact rationals; a distance leaves as the nearest double.
public sealed class CheckAssemblyOrderQueryHandler : IQueryHandler
{
    public string QueryName => "CheckAssemblyOrder";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyIds"] = new("string"),
            ["groups"] = new("string"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["outcome"] = new("string"),
            ["complete"] = new("boolean"),
            ["steps"] = new("array"),
            ["stuck"] = new("array"),
            ["fault"] = new("string"),
        };

    // Per ADR-0016.
    public Query Create(QueryInput input) => new CheckAssemblyOrderQuery
    {
        QueryId = input.QueryId,
        BodyIds = input.Parameters.GetValueOrDefault("bodyIds") as string,
        Groups = input.Parameters.GetValueOrDefault("groups") as string,
    };

    // Item 2: the six directions, in this order.
    internal static readonly (string Name, int Axis, int Sign)[] Directions =
        [("+x", 0, 1), ("-x", 0, -1), ("+y", 1, 1), ("-y", 1, -1), ("+z", 2, 1), ("-z", 2, -1)];

    // A body of the order: its solid in the Document, its exact box and the count of its polygons.
    internal sealed record Part(Guid Id, KernelSolid Solid, Vector3R Low, Vector3R High)
    {
        public static Part Of(Guid id, KernelSolid solid)
        {
            ArgumentNullException.ThrowIfNull(solid);
            var vertices = solid.Polygons.SelectMany(polygon => polygon.Vertices).ToList();
            return new Part(
                id,
                solid,
                new Vector3R(vertices.Min(v => v.X), vertices.Min(v => v.Y), vertices.Min(v => v.Z)),
                new Vector3R(vertices.Max(v => v.X), vertices.Max(v => v.Y), vertices.Max(v => v.Z)));
        }
    }

    // Item 5: the work of the query, the sweeps and the intersections, each one at most the limit of the pair check.
    internal sealed class Work(long limit)
    {
        public long Intersections { get; private set; }

        public bool Add(long products)
        {
            Intersections += products;
            return Intersections <= limit;
        }
    }

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(document);
        var order = (CheckAssemblyOrderQuery)query;
        var (ids, listError) = CheckInterferenceQueryHandler.BodyList(document, order.BodyIds);
        if (ids is null)
            return Failure(listError!);
        // Finding E261 of the codebase review of 2026-11-29 (TASK-0502): no bodyIds gives each live body, and the order needs two
        // or more of them too, as an explicit list does (item 1, History).
        if (ids.Count < 2)
            return Failure(new ErrorDetail(DiagnosticCodes.CheckPairInvalid, $"The Document has {ids.Count} live bodies; an order of assembly needs two bodies or more (ADR-0200 item 1)."));
        var (units, groupError) = Units(order.Groups, ids);
        if (units is null)
            return Failure(groupError!);

        var parts = new List<Part>(ids.Count);
        foreach (var id in ids)
        {
            var (solid, error) = MeasureTarget.SolidOf(document, id);
            if (solid is null)
                return Failure(error!);
            parts.Add(Part.Of(id, solid));
        }

        // Item 5: the work of the sweeps of each pair that a move can bring together, before the first sweep.
        var unitOf = new int[parts.Count];
        for (var u = 0; u < units.Count; u++)
        {
            foreach (var member in units[u])
                unitOf[member] = u;
        }

        // ADR-0283 (TASK-0630, finding E262): the rule of a convex prism in a passage of another body comes before the sweeps. A
        // pair that the rule decides has no sweep. The key of a passage is the pair (prism, other body).
        var work = new Work(ExactSweep.SweepLimit);
        var prisms = parts.Select(part => PrismPassage.PrismOf(part.Solid)).ToArray();
        var passages = new Dictionary<(int Prism, int Other), PrismPassage.Passage>();
        for (var a = 0; a < parts.Count; a++)
        {
            for (var q = a + 1; q < parts.Count; q++)
            {
                if (unitOf[a] == unitOf[q])
                    continue;
                foreach (var (p, o) in new[] { (a, q), (q, a) })
                {
                    if (prisms[p] is not { } prism)
                        continue;
                    ct.ThrowIfCancellationRequested();
                    var (passage, within) = PrismPassage.Of(prism, parts[o].Solid, d => Reach(parts[p], parts[o], Directions[d].Axis, Directions[d].Sign), work, ct);
                    if (!within)
                        return Failure(Limit($"The rule of a prism in a passage needs at least {work.Intersections} products of the polygons of the bodies"));
                    if (passage is not null)
                    {
                        passages[(p, o)] = passage;
                        break;
                    }
                }
            }
        }

        var sweeps = 0L;
        for (var a = 0; a < parts.Count; a++)
        {
            for (var q = 0; q < parts.Count; q++)
            {
                if (unitOf[a] == unitOf[q] || passages.ContainsKey((a, q)) || passages.ContainsKey((q, a)))
                    continue;
                foreach (var direction in Directions)
                {
                    if (Reach(parts[a], parts[q], direction.Axis, direction.Sign) is not null)
                        sweeps += ExactSweep.Work(parts[a].Solid, parts[q].Solid);
                }
            }
        }

        if (sweeps > ExactSweep.SweepLimit)
            return Failure(Limit($"The sweeps of the order need {sweeps} tests of the features of the bodies"));

        // Item 3: for each part and each direction, the distance at which each other body stops it. A body stops a part when it
        // stops one of its bodies, at the smallest distance.
        // ADR-0283 item 3: a passage gives no distance; a stop that it decides waits in later until a stuck part needs its distance.
        var stops = new Dictionary<int, Rational>[units.Count, Directions.Length];
        var later = new HashSet<int>[units.Count, Directions.Length];
        for (var u = 0; u < units.Count; u++)
        {
            for (var d = 0; d < Directions.Length; d++)
            {
                var found = new Dictionary<int, Rational>();
                var waiting = new HashSet<int>();
                foreach (var a in units[u])
                {
                    for (var q = 0; q < parts.Count; q++)
                    {
                        if (unitOf[q] == u)
                            continue;
                        ct.ThrowIfCancellationRequested();
                        if (Passed(passages, a, q, d) is { } passed)
                        {
                            if (passed.Blocked && passed.Overlap)
                                found[q] = Rational.Zero;
                            else if (passed.Blocked)
                                waiting.Add(q);
                            continue;
                        }

                        var (distance, within) = Stop(parts[a], parts[q], d, work, ct);
                        if (!within)
                            return Failure(Limit($"The intersections of the order need at least {work.Intersections} products of the polygons of the bodies"));
                        if (distance is { } t && (!found.TryGetValue(q, out var known) || t < known))
                            found[q] = t;
                    }
                }

                stops[u, d] = found;
                later[u, d] = waiting;
            }
        }

        // Item 3: the order. A part that no body that stays stops in one direction leaves in the first such direction; the first
        // such part in the order of the bodies goes first. A part that is free stays free when another part leaves, so this
        // order finds an order of this family when one exists (item 3). ADR-0305 item 5: a part that slides with a gap goes before a part that
        // slides with none, and a part with a gap keeps it when another part leaves.
        var staying = Enumerable.Range(0, units.Count).ToList();
        var steps = new List<OrderStep>();
        var pinched = new List<OrderStep>();
        var contacts = new Dictionary<(int A, int Q, int Direction), IReadOnlyList<PinchedSlide.Contact>>();
        while (staying.Count > 1)
        {
            var bodies = staying.SelectMany(u => units[u]).ToHashSet();
            var free = staying.SelectMany(u => Enumerable.Range(0, Directions.Length).Select(d => (Unit: u, Direction: d)))
                .Where(move => !stops[move.Unit, move.Direction].Keys.Any(bodies.Contains) && !later[move.Unit, move.Direction].Any(bodies.Contains))
                .Select(move => ((int Unit, int Direction)?)move).ToList();
            var next = free.Find(move => !Pinched(move!.Value.Unit, move.Value.Direction));
            var gap = next is not null;
            next ??= free.FirstOrDefault();
            bool Pinched(int u, int d) => PinchedSlide.IsPinched([.. units[u].SelectMany(a => bodies.Where(q => unitOf[q] != u).SelectMany(q =>
            {
                if (!contacts.TryGetValue((a, q, d), out var known))
                    contacts[(a, q, d)] = known = PinchedSlide.Contacts(parts[a].Solid, parts[q].Solid, Directions[d].Axis, Directions[d].Sign, ct);
                return known;
            }))]);

            if (next is not { } step)
            {
                // ADR-0283 item 3: the distance of a stop that a passage decided comes from the sweeps of the features now, as each
                // other stop, under the same bound of work.
                foreach (var u in staying)
                {
                    for (var d = 0; d < Directions.Length; d++)
                    {
                        foreach (var q in later[u, d].Where(bodies.Contains).Order())
                        {
                            foreach (var a in units[u])
                            {
                                ct.ThrowIfCancellationRequested();
                                if (!work.Add(ExactSweep.Work(parts[a].Solid, parts[q].Solid)))
                                    return Failure(Limit($"The sweeps of the order need at least {work.Intersections} tests of the features of the bodies"));
                                var (distance, within) = Stop(parts[a], parts[q], d, work, ct);
                                if (!within)
                                    return Failure(Limit($"The intersections of the order need at least {work.Intersections} products of the polygons of the bodies"));
                                if (distance is { } t && (!stops[u, d].TryGetValue(q, out var known) || t < known))
                                    stops[u, d][q] = t;
                            }
                        }
                    }
                }

                var stuck = staying.Select(u => new StuckPart(Ids(parts, units[u]), [.. Enumerable.Range(0, Directions.Length).Select(d =>
                {
                    var first = stops[u, d].Where(stop => bodies.Contains(stop.Key)).OrderBy(stop => stop.Value).ThenBy(stop => stop.Key).First();
                    return new OrderBlock(Directions[d].Name, parts[first.Key].Id, first.Value.ToDouble());
                })])).ToList();
                return Success(new AssemblyOrderInfo(CheckScrewsQueryHandler.Fail, false, steps, stuck, null));
            }

            steps.Add(new OrderStep(Ids(parts, units[step.Unit]), Directions[step.Direction].Name));
            if (!gap)
                pinched.Add(steps[^1]);
            staying.Remove(step.Unit);
        }

        steps.Add(new OrderStep(Ids(parts, units[staying[0]]), null));

        // ADR-0305 item 5: the steps move only the bodies, and they need a gap.
        var reasons = pinched.Select(step => $"The step '{step.Direction}' of the body '{step.BodyIds[0]}' slides between two sides that it touches, with no gap.").ToList();
        if (ScrewWay.Held(document, backend, parts, ct) is { } screw)
            reasons.Add($"The check finds no straight way out for the screw '{screw}'.");
        return Success(reasons.Count == 0
            ? new AssemblyOrderInfo(CheckScrewsQueryHandler.Pass, true, steps, [], null)
            : new AssemblyOrderInfo(CheckScrewsQueryHandler.Undecided, false, steps, [], string.Join(' ', reasons)));
    }

    // ADR-0305 item 6: true when the two solids share a volume that the rounding of the numbers alone does not explain.
    internal static bool ShareVolume(KernelSolid a, KernelSolid q, CancellationToken ct)
        => PlanarBoolean.Intersect(a, q, ct) is { } shared && !LengthTolerance.IsRounding(shared);

    // Item 4: the distance at which the body a, moved along the direction, first shares a volume with the body q, or null when it
    // never does; within is false when the intersections pass the limit of the work. The sweep gives each distance at which the
    // two solids touch. Between two of those distances the two solids keep the same faces in contact, so they share a volume at
    // each distance of the interval or at none; the exact intersection at the middle of each interval decides. A touch that
    // slides along a face or leaves it stops nothing; a touch that goes into the other body stops at its distance.
    internal static (Rational? Distance, bool Within) Stop(Part a, Part q, int direction, Work work, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(q);
        ArgumentNullException.ThrowIfNull(work);
        var (_, axis, sign) = Directions[direction];
        if (Reach(a, q, axis, sign) is not { } span)
            return (null, true);
        var n = Axis(axis, sign);
        var points = new SortedSet<Rational>(ExactSweep.Events(a.Solid, q.Solid, n, span, ct)) { Rational.Zero, span };
        var list = points.ToList();
        for (var i = 0; i + 1 < list.Count; i++)
        {
            var middle = (list[i] + list[i + 1]) / (Rational)2;
            var offset = n * middle;
            if (!Share(a.Low + offset, a.High + offset, q.Low, q.High))
                continue;
            if (!work.Add((long)a.Solid.Polygons.Count * q.Solid.Polygons.Count))
                return (null, false);
            if (ShareVolume(a.Solid.Translate(offset), q.Solid, ct))
                return (list[i], true);
        }

        return (null, true);
    }

    // ADR-0283 item 2: if the passage of the pair stops the body a moved in the direction d past the body q, and if the two bodies
    // already share a volume, or null when no passage decides the pair. A move of the other body in a direction is a move of the
    // prism in the opposite direction, and the directions come in pairs (+x, -x), (+y, -y), (+z, -z).
    private static (bool Blocked, bool Overlap)? Passed(Dictionary<(int Prism, int Other), PrismPassage.Passage> passages, int a, int q, int d)
    {
        if (passages.TryGetValue((a, q), out var passage))
            return (passage.Blocked[d], passage.Overlap);
        if (passages.TryGetValue((q, a), out passage))
            return (passage.Blocked[d ^ 1], passage.Overlap);
        return null;
    }

    // Item 4: the length of the move along the axis after which the box of a is past the box of q, or null when no move along the
    // direction makes the two boxes share a volume.
    private static Rational? Reach(Part a, Part q, int axis, int sign)
    {
        for (var other = 0; other < 3; other++)
        {
            if (other != axis && !(Get(a.Low, other) < Get(q.High, other) && Get(q.Low, other) < Get(a.High, other)))
                return null;
        }

        var span = sign > 0 ? Get(q.High, axis) - Get(a.Low, axis) : Get(a.High, axis) - Get(q.Low, axis);
        return span.Sign > 0 ? span : null;
    }

    // True when two boxes share a length above zero on each axis.
    private static bool Share(Vector3R lowA, Vector3R highA, Vector3R lowB, Vector3R highB)
        => lowA.X < highB.X && lowB.X < highA.X && lowA.Y < highB.Y && lowB.Y < highA.Y && lowA.Z < highB.Z && lowB.Z < highA.Z;

    private static Rational Get(Vector3R v, int axis) => axis == 0 ? v.X : axis == 1 ? v.Y : v.Z;

    private static Vector3R Axis(int axis, int sign)
    {
        var (zero, one) = (Rational.Zero, sign > 0 ? Rational.One : -Rational.One);
        return axis == 0 ? new(one, zero, zero) : axis == 1 ? new(zero, one, zero) : new(zero, zero, one);
    }

    // Item 1: the parts, each group and each other body alone, in the order of their first body in the list of the bodies. A group
    // names two bodies or more of the order, and a body is in one group at most.
    private static (List<List<int>>? Units, ErrorDetail? Error) Units(string? text, List<Guid> ids)
    {
        var grouped = new Dictionary<int, int>();
        var groups = new List<List<int>>();
        if (text is not null)
        {
            foreach (var item in text.Split(','))
            {
                var members = new List<int>();
                foreach (var name in item.Split(':'))
                {
                    if (!Guid.TryParse(name.Trim(), out var id))
                        return (null, Invalid($"The item '{name.Trim()}' of the group '{item.Trim()}' is not an identifier of a body."));
                    var index = ids.IndexOf(id);
                    if (index < 0)
                        return (null, Invalid($"The group '{item.Trim()}' names the body '{id}', which the order does not hold."));
                    if (members.Contains(index) || grouped.ContainsKey(index))
                        return (null, Invalid($"The body '{id}' is twice in the groups."));
                    members.Add(index);
                }

                if (members.Count < 2)
                    return (null, Invalid($"The group '{item.Trim()}' names one body only; a group has two bodies or more."));
                foreach (var member in members)
                    grouped[member] = groups.Count;
                groups.Add(members);
            }
        }

        var units = new List<List<int>>();
        var seen = new HashSet<int>();
        for (var i = 0; i < ids.Count; i++)
        {
            if (!grouped.TryGetValue(i, out var group))
                units.Add([i]);
            else if (seen.Add(group))
                units.Add([.. groups[group].Order()]);
        }

        return (units, null);
    }

    private static IReadOnlyList<Guid> Ids(List<Part> parts, List<int> unit) => [.. unit.Select(i => parts[i].Id)];

    private static ErrorDetail Invalid(string message) => new(DiagnosticCodes.CheckGroupInvalid, message);

    private static ErrorDetail Limit(string what) => new(DiagnosticCodes.CheckWorkLimit,
        $"{what}, above the limit of {ExactSweep.SweepLimit} (ADR-0200 item 5). Give fewer bodies with bodyIds, or bodies with fewer facets.");

    private static Task<QueryHandlerResult> Success(AssemblyOrderInfo info) => Task.FromResult(QueryHandlerResult.Success(info));

    private static Task<QueryHandlerResult> Failure(ErrorDetail error) => Task.FromResult(QueryHandlerResult.Failure(error));
}
