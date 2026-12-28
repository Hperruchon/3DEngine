using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Schema;
using Design.Core.Commands;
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
            ["catches"] = new("array"),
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

    // A body of the order: its solid in the Document, its joined tiles and its exact box.
    // ADR-0611 item 1: the sweeps and the intersections read the joined tiles, as the travel does.
    internal sealed record Part(Guid Id, KernelSolid Solid, KernelSolid Tiles, ExactSweep.Features Features, Vector3R Low, Vector3R High)
    {
        public double Area { get; } = LengthTolerance.Area(Tiles);

        public static Part Of(Guid id, KernelSolid solid)
        {
            ArgumentNullException.ThrowIfNull(solid);
            var vertices = solid.Polygons.SelectMany(polygon => polygon.Vertices).ToList();
            var tiles = solid.JoinedTiles();
            return new Part(
                id,
                solid,
                tiles,
                ExactSweep.Features.Of(tiles),
                new Vector3R(vertices.Min(v => v.X), vertices.Min(v => v.Y), vertices.Min(v => v.Z)),
                new Vector3R(vertices.Max(v => v.X), vertices.Max(v => v.Y), vertices.Max(v => v.Z)));
        }
    }

    // Item 5 and ADR-0611 item 4: the work of one kind of test in the query, with its own limit.
    internal sealed class Work(long limit)
    {
        public long Limit => limit;

        public long Count { get; private set; }

        public bool Passed => Count > limit;

        public bool Add(long tests)
        {
            Count += tests;
            return !Passed;
        }
    }

    // ADR-0611 item 4: the most work of one query: the products of the rule of the prism, the tests of the sweeps and the products of the intersections.
    // Each kind has its own limit, so the pairs that one kind decides take nothing from the others. The hinge box with its 13 bodies needs 10,348, 81,843
    // and 1,938. Its sweeps end in 1.9 s on the PC of the owner, so 200,000 tests take about 5 s.
    internal (long Rule, long Sweeps, long Shares) Limits { get; init; } = (100_000, 200_000, 100_000);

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

        var unitOf = new int[parts.Count];
        for (var u = 0; u < units.Count; u++)
        {
            foreach (var member in units[u])
                unitOf[member] = u;
        }

        var sameCut = LidCatch.SameCut(document, ids);

        // ADR-0618 item 6 (row B5.5, TASK-1229): the lids with a catch, each with the index of the lid and of its box in two different units.
        var catches = LidCatch.Of(document, ids.Select(id => document.Bodies.First(body => body.Handle.Id == id)))
            .Select(item => (Item: item, Lid: ids.IndexOf(item.LidId), Box: ids.IndexOf(item.BoxId)))
            .Where(item => unitOf[item.Lid] != unitOf[item.Box]).ToList();

        // ADR-0620 (row B5.8, TASK-1645): for a pin with the function "press", the body with the hole at the size of the pin, for the moves along the axis of the hole.
        var pressed = PressedPins.Of(document, id => ids.IndexOf(id) is >= 0 and var at ? parts[at].Solid : null, ct)
            .ToDictionary(item => (Hole: ids.IndexOf(item.Key.Hole), Pin: ids.IndexOf(item.Key.Pin), item.Key.Axis), item => Part.Of(item.Key.Hole, item.Value));

        // The two solids for a move of the body a at the body q along an axis.
        (Part A, Part Q) Pair(int a, int q, int axis)
            => (pressed.GetValueOrDefault((a, q, axis)) ?? parts[a], pressed.GetValueOrDefault((q, a, axis)) ?? parts[q]);

        // Item 7 of it: the bodies that go with the body at an index, through the groups of the query and through the fixed joints, also of a body that is not in the query.
        HashSet<Guid> Together(int index)
        {
            HashSet<Guid> found = [ids[index]];
            for (var before = 0; before != found.Count;)
            {
                before = found.Count;
                foreach (var joint in document.Joints.Where(joint => JointKinds.Of(joint.Kind, @fixed: true, pivot: false, slider: false, planar: false, ball: false, turningSlide: false) && joint.State == JointRecord.Tight))
                {
                    if (found.Contains(joint.ParentBodyId) || found.Contains(joint.ChildBodyId))
                        found.UnionWith([joint.ParentBodyId, joint.ChildBodyId]);
                }

                found.UnionWith(units.Where(unit => unit.Any(member => found.Contains(ids[member]))).SelectMany(unit => unit).Select(member => ids[member]).ToList());
            }

            return found;
        }

        // ADR-0283 (TASK-0630, finding E262): the rule of a convex prism in a passage of another body comes before the sweeps. A
        // pair that the rule decides has no sweep. The key of a passage is the pair (prism, other body).
        // ADR-0611 item 4: the rule of the prism, the sweeps and the intersections have each one their own work.
        var (rule, sweeps, shares) = (new Work(Limits.Rule), new Work(Limits.Sweeps), new Work(Limits.Shares));
        // The second and the third axis of a box have a count of their own: at its limit the rule uses the first axis only, and the sweeps give the answer.
        var more = new Work(Limits.Rule);
        var prisms = parts.Select(part => PrismPassage.PrismsOf(part.Tiles)).ToArray();
        var passages = new Dictionary<(int Prism, int Other), PrismPassage.Passage>();
        for (var a = 0; a < parts.Count; a++)
        {
            for (var q = a + 1; q < parts.Count; q++)
            {
                if (unitOf[a] == unitOf[q] || catches.Exists(item => item.Lid == a || item.Lid == q) || pressed.Keys.Any(key => (key.Hole, key.Pin) == (a, q) || (key.Hole, key.Pin) == (q, a)) || !Directions.Any(direction => Reach(parts[a], parts[q], direction.Axis, direction.Sign) is not null))
                    continue;
                foreach (var (p, o, at) in new[] { (a, q, 0), (q, a, 0), (a, q, 1), (q, a, 1), (a, q, 2), (q, a, 2) })
                {
                    if (at >= prisms[p].Count || (at > 0 && more.Passed))
                        continue;
                    ct.ThrowIfCancellationRequested();
                    var (passage, within) = PrismPassage.Of(prisms[p][at], parts[o], d => Reach(parts[p], parts[o], Directions[d].Axis, Directions[d].Sign), at == 0 ? rule : more, ct);
                    if (!within && at == 0)
                        return Failure(Limit("The rule of a prism in a passage needs", "products of the polygons of the bodies", rule));
                    if (passage is not null)
                    {
                        passages[(p, o)] = passage;
                        break;
                    }
                }
            }
        }

        // Item 3: for each part and each direction, the distance at which each other body stops it. A body stops a part when it
        // stops one of its bodies, at the smallest distance.
        // ADR-0283 item 3: a passage gives no distance; a stop that it decides waits in later until a stuck part needs its distance.
        // ADR-0611 item 5: a move of a past q is the opposite move of q past a, so the two have one distance and one calculation.
        var moves = new Dictionary<(int A, int Q, int Direction), Rational?>();
        // Item 3 of it: two bodies that share nothing at the start need no look after the start of each move.
        var aparts = new Dictionary<(int A, int Q), bool>();
        // ADR-0618 item 6: the parts of a lid with a catch and of its box, and the touches of the hooks for a direction of the lid. A body that is in the way of
        // an arm keeps it straight, even when the body can leave first.
        var bent = new Dictionary<(int Catch, int Direction), IReadOnlyList<CatchTouch>?>();
        var made = new Dictionary<int, (Part Full, List<(Part Lid, Part Box)> Pairs)>();
        IReadOnlyList<CatchTouch>? Bent(int index, int d)
        {
            if (bent.TryGetValue((index, d), out var known))
                return known;
            var (item, lid, box) = catches[index];
            var together = Together(lid);
            var (axis, sign) = (Directions[d].Axis, Directions[d].Sign);
            BodyPlacement Where(Guid id) => Placements.Of(document.Bodies.First(body => body.Handle.Id == id));
            var touches = Reach(parts[lid], parts[box], axis, sign) is { } span
                ? item.Touches(Where(item.LidId), Where(item.BoxId), true, Axis(axis, sign), span, Enumerable.Range(0, parts.Count).Where(k => k != lid && k != box).Select(k => (parts[k].Tiles, together.Contains(ids[k]))), ct)
                : null;
            if (touches is not null && !made.ContainsKey(index) && item.Made(ct) is { } solids)
            {
                Part Whole(Guid id, KernelSolid solid) => Part.Of(id, Placements.Apply(Where(id), solid));
                made[index] = (Whole(item.LidId, solids.Full), [.. solids.Pairs().Select(pair => (Whole(item.LidId, pair.Lid), Whole(item.BoxId, pair.Box)))]);
            }

            return bent[(index, d)] = touches;
        }

        // The pairs of solids that stop the body a, moved in the direction d, at the body q, or null when the two bodies are the pair.
        List<(Part A, Part Q)>? Instead(int a, int q, int d)
        {
            for (var index = 0; index < catches.Count; index++)
            {
                var (_, lid, box) = catches[index];
                if ((a != lid && q != lid) || Bent(index, a == lid ? d : d ^ 1) is null)
                    continue;
                var (full, pairs) = made[index];
                if (a == box || q == box)
                    return [.. pairs.Select(pair => a == lid ? (pair.Lid, pair.Box) : (pair.Box, pair.Lid))];
                return [a == lid ? (full, parts[q]) : (parts[a], full)];
            }

            var pair = Pair(a, q, Directions[d].Axis);
            return pair == (parts[a], parts[q]) ? null : [pair];
        }

        (Rational? Distance, bool Within) StopOf(int a, int q, int d)
        {
            var key = a < q ? (a, q, d) : (a: q, q: a, d: d ^ 1);
            if (moves.TryGetValue(key, out var known))
                return (known, true);
            if (Instead(a, q, d) is { } instead)
            {
                Rational? least = null;
                foreach (var (one, other) in instead)
                {
                    var (distance, within) = Stop(one, other, d, false, sweeps, shares, ct);
                    if (!within)
                        return (null, false);
                    if (distance is { } t && (least is null || t < least.Value))
                        least = t;
                }

                moves[key] = least;
                return (least, true);
            }

            if (!aparts.TryGetValue((key.a, key.q), out var apart))
            {
                if (LookAt(parts[a], parts[q], new Vector3R(Rational.Zero, Rational.Zero, Rational.Zero), shares, ct) is not { } look)
                    return (null, false);
                aparts[(key.a, key.q)] = apart = look == Look.Clear;
            }

            var stop = Stop(parts[a], parts[q], d, apart, sweeps, shares, ct);
            if (stop.Within)
                moves[key] = stop.Distance;
            return stop;
        }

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
                        if (Passed(passages, a, q, d) is { } decided)
                        {
                            if (decided.Blocked && decided.Overlap)
                                found[q] = Rational.Zero;
                            else if (decided.Blocked)
                                waiting.Add(q);
                            continue;
                        }

                        var (distance, within) = StopOf(a, q, d);
                        if (!within)
                            return Failure(Limit(sweeps, shares));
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
        var passed = new List<CatchTouch>();
        var overs = new List<string>();
        var budget = ShallowPassage.Budget();

        // ADR-0859: no part leaves in the open air. The first move with short and shallow overlaps only is the step, and the order is not verified. A true
        // obstacle after such an overlap gives the distance of the stop. The known catches and the pressed pins keep their own rules.
        (int Unit, int Direction)? Over(IReadOnlySet<int> bodies)
        {
            // The new distances count only when the order ends here: a later step must not find a way free without its reason.
            var told = new List<(Dictionary<int, Rational> Stops, int Body, Rational? Wall)>();
            foreach (var u in staying)
            {
                for (var d = 0; d < Directions.Length; d++)
                {
                    // A stop that the rule of the prisms knows and that no sweep found stays a stop.
                    if (later[u, d].Any(q => bodies.Contains(q) && !stops[u, d].ContainsKey(q)))
                        continue;
                    var (way, walls, found) = (Directions[d], new Dictionary<int, Rational>(), new List<string>());
                    foreach (var q in stops[u, d].Keys.Where(bodies.Contains).Order())
                    {
                        // An overlap at rest that the rule of the prisms knows needs no sweep. Only a sweep that finds a stop as near can open the way.
                        if (units[u].Exists(a => Passed(passages, a, q, d) is { Blocked: true, Overlap: true }))
                        {
                            walls[q] = stops[u, d][q];
                            continue;
                        }

                        Rational? first = null;
                        foreach (var a in units[u])
                        {
                            ct.ThrowIfCancellationRequested();
                            if (StopOf(a, q, d).Distance is not { } stop)
                                continue;
                            if (first is not { } least || stop < least)
                                first = stop;
                            if (Instead(a, q, d) is null && !sameCut(ids[a], ids[q]) && Reach(parts[a], parts[q], way.Axis, way.Sign) is { } span
                                && ShallowPassage.Walk(parts[a], parts[q], Axis(way.Axis, way.Sign), span + Rational.One, LengthTolerance.IsRounding, budget, ct) is { Passed.Count: > 0 } walk)
                            {
                                found.Add($"The bodies '{ids[a]}' and '{ids[q]}' pass over each other in the step '{way.Name}', as a catch can do. The check does not know if a part bends enough. The tool 'Held by a catch' makes a catch that the check knows.");
                                if (walk.Stop is not { } wall)
                                    continue;
                                stop = wall;
                            }

                            if (!walls.TryGetValue(q, out var known) || stop < known)
                                walls[q] = stop;
                        }

                        if (first is not { } nearest || stops[u, d][q] < nearest)
                            walls[q] = stops[u, d][q];
                    }

                    if (walls.Count == 0)
                    {
                        overs.AddRange(found);
                        return (u, d);
                    }

                    told.AddRange(stops[u, d].Keys.Where(bodies.Contains).Select(q => (stops[u, d], q, walls.TryGetValue(q, out var wall) ? wall : (Rational?)null)));
                }
            }

            foreach (var (known, q, wall) in told)
            {
                if (wall is { } distance)
                    known[q] = distance;
                else
                    known.Remove(q);
            }

            return null;
        }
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
                if (contacts.TryGetValue((a, q, d), out var known))
                    return known;
                var (one, other) = Pair(a, q, Directions[d].Axis);
                return contacts[(a, q, d)] = PinchedSlide.Contacts(one.Solid, other.Solid, Directions[d].Axis, Directions[d].Sign, ct);
            }))]);

            var over = false;
            if (next is null)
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
                                var (distance, within) = StopOf(a, q, d);
                                if (!within)
                                    return Failure(Limit(sweeps, shares));
                                if (distance is { } t && (!stops[u, d].TryGetValue(q, out var known) || t < known))
                                    stops[u, d][q] = t;
                            }
                        }
                    }
                }

                next = Over(bodies);
                over = next is not null;
            }

            if (next is not { } step)
            {
                var stuck = staying.Select(u => new StuckPart(Ids(parts, units[u]), [.. Enumerable.Range(0, Directions.Length).Select(d =>
                {
                    var first = stops[u, d].Where(stop => bodies.Contains(stop.Key)).OrderBy(stop => stop.Value).ThenBy(stop => stop.Key).First();
                    return new OrderBlock(Directions[d].Name, parts[first.Key].Id, first.Value.ToDouble());
                })])).ToList();
                return Success(new AssemblyOrderInfo(CheckScrewsQueryHandler.Fail, false, steps, stuck, null) { Catches = passed.Count > 0 ? passed : null });
            }

            steps.Add(new OrderStep(Ids(parts, units[step.Unit]), Directions[step.Direction].Name));
            for (var index = 0; index < catches.Count; index++)
            {
                var (lid, box) = (unitOf[catches[index].Lid], unitOf[catches[index].Box]);
                if (staying.Contains(lid) && staying.Contains(box) && (step.Unit == lid || step.Unit == box))
                    passed.AddRange(Bent(index, step.Unit == lid ? step.Direction : step.Direction ^ 1) ?? []);
            }

            if (!gap && !over)
                pinched.Add(steps[^1]);
            staying.Remove(step.Unit);
        }

        steps.Add(new OrderStep(Ids(parts, units[staying[0]]), null));

        // ADR-0305 item 5: the steps move only the bodies, and they need a gap.
        var reasons = pinched.Select(step => $"The step '{step.Direction}' of the body '{step.BodyIds[0]}' slides between two sides that it touches, with no gap.").ToList();
        reasons.AddRange(overs);
        if (ScrewWay.Held(document, backend, parts, ct) is { } screw)
            reasons.Add(CheckScrewsQueryHandler.Check(document, backend, document.Screws.First(item => item.Id == screw), ScrewWay.Spaces(document), ct).Fault is { } fault
                ? $"The check of the screw '{screw}' does not say that it is good. {fault}"
                : $"The check finds no straight way out for the screw '{screw}'.");
        var answer = reasons.Count == 0
            ? new AssemblyOrderInfo(CheckScrewsQueryHandler.Pass, true, steps, [], null)
            : new AssemblyOrderInfo(CheckScrewsQueryHandler.Undecided, false, steps, [], string.Join(' ', reasons));
        return Success(answer with { Catches = passed.Count > 0 ? passed : null });
    }

    // What two solids share: nothing, a volume that the rounding of the numbers explains (ADR-0305 item 6), or a volume.
    private enum Look { Clear, Rounding, Share }

    private static Look Shared(KernelSolid a, KernelSolid q, CancellationToken ct)
        => PlanarBoolean.Intersect(a, q, ct) is not { } shared ? Look.Clear : LengthTolerance.IsRounding(shared) ? Look.Rounding : Look.Share;

    // ADR-0305 item 6: true when the two solids share a volume that the rounding of the numbers alone does not explain.
    internal static bool ShareVolume(KernelSolid a, KernelSolid q, CancellationToken ct) => Shared(a, q, ct) == Look.Share;

    // ADR-0611 item 3: the part of the way in which the next event is looked for.
    private const int Window = 4_096;

    // Item 4: the distance at which the body a, moved along the direction, first shares a volume with the body q, or null when it
    // never does; within is false when the sweeps or the intersections pass their limit. The sweep gives each distance at which the
    // two solids touch. Between two of those distances the two solids keep the same faces in contact, so they share a volume at
    // each distance of the interval or at none; the exact intersection at the middle of each interval decides. A touch that
    // slides along a face or leaves it stops nothing; a touch that goes into the other body stops at its distance.
    internal static (Rational? Distance, bool Within) Stop(Part a, Part q, int direction, bool apart, Work sweeps, Work shares, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(q);
        ArgumentNullException.ThrowIfNull(shares);
        var (_, axis, sign) = Directions[direction];
        if (Reach(a, q, axis, sign) is not { } span)
            return (null, true);
        var n = Axis(axis, sign);

        // ADR-0611 item 3: nothing goes in before the entry, so the move needs a look after its start and after its entry only. A share that is only a
        // rounding decides nothing: then each interval from there gets its own look, as before.
        var from = Rational.Zero;
        if ((apart ? (Look.Clear, from) : Near(from, null)) is not { } start)
            return (null, false);
        if (start.Look == Look.Share)
            return (start.Distance, true);
        if (start.Look == Look.Clear)
        {
            var (entry, within) = ExactSweep.Entry(a.Features, q.Features, n, span, sweeps, ct);
            if (entry is null)
                return (null, within);
            from = entry.Distance;
            if (Near(from, entry) is not { } entered)
                return (null, false);
            if (entered.Look == Look.Share)
                return (entered.Distance, true);
        }

        if (ExactSweep.Events(a.Features, q.Features, n, from, span, sweeps, ct) is not { } events)
            return (null, false);
        var list = new SortedSet<Rational>(events) { from, span }.ToList();
        for (var i = 0; i + 1 < list.Count; i++)
        {
            if (LookAt(a, q, n * Place(list[i], list[i + 1]), shares, ct) is not { } look)
                return (null, false);
            if (look == Look.Share)
                return (list[i], true);
        }

        return (null, true);

        // What the two solids share just after the distance: near the middle of the way to the next event. The way on which that event is looked for is
        // short, and its end is a good end also, because the faces in contact stay the same between two events. After an entry, the intervals of this
        // short way come one after the other until one shows a share. Null when the work passes its limit.
        (Look Look, Rational Distance)? Near(Rational distance, ExactSweep.Way? entry)
        {
            var end = distance + ((span - distance) / (Rational)Window);
            if (ExactSweep.Events(a.Features, q.Features, n, distance, end, sweeps, ct) is not { } near)
                return null;
            var ends = new SortedSet<Rational>(near) { distance, end }.ToList();
            for (var i = 0; i + 1 < ends.Count; i++)
            {
                var place = Place(ends[i], ends[i + 1]);
                // Each line along the way holds at most the length since the entry in each piece of what they share, and each piece has two sides. So
                // the mean thickness is at most this length, and under LengthTolerance.IsRounding it is a rounding for sure.
                if (entry is not null && (place - distance).ToDouble() < 0.9e-12)
                    continue;
                // The boundary of what they share is a part of their two boundaries, so this volume is no rounding, with a margin of two for the
                // numbers in doubles.
                if (entry is not null && entry.Shared(a.Features, q.Features, n, place).ToDouble() > 1e-12 * (a.Area + q.Area))
                    return (Look.Share, ends[i]);
                if (LookAt(a, q, n * place, shares, ct) is not { } look)
                    return null;
                if (look == Look.Share || entry is null)
                    return (look, ends[i]);
            }

            return (Look.Rounding, distance);
        }
    }

    // What the body a, moved by the offset, shares with the body q, or null when the work passes its limit.
    private static Look? LookAt(Part a, Part q, Vector3R offset, Work shares, CancellationToken ct)
    {
        if (!Share(a.Low + offset, a.High + offset, q.Low, q.High))
            return Look.Clear;
        if (!shares.Add(1 + a.Features.Pairs(offset, q.Features)))
            return null;
        return Shared(a.Tiles.Translate(offset), q.Tiles, ct);
    }

    // ADR-0611 item 3: a place near the middle between two distances. It is a multiple of a power of two, because an exact middle has long numbers and makes
    // the intersection some times slower. The exact middle stays when a double gives no such place.
    internal static Rational Place(Rational low, Rational high)
    {
        var middle = (low + high) / (Rational)2;
        var (step, gap) = (1.0, (high - low).ToDouble());
        while (step * 8 > gap && step > 1e-100)
            step /= 2;
        var place = Rational.FromDouble(Math.Floor(middle.ToDouble() / step) * step);
        return place > low && place < high ? place : middle;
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
    internal static bool Share(Vector3R lowA, Vector3R highA, Vector3R lowB, Vector3R highB)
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

    private static ErrorDetail Limit(Work sweeps, Work shares) => sweeps.Passed
        ? Limit("The sweeps of the order need", "tests of the features of the bodies", sweeps)
        : Limit("The intersections of the order need", "products of the polygons of the bodies", shares);

    private static ErrorDetail Limit(string what, string tests, Work work) => new(DiagnosticCodes.CheckWorkLimit,
        $"{what} at least {work.Count} {tests}, above the limit of {work.Limit} (ADR-0200 item 5, ADR-0611 item 4). Give fewer bodies with bodyIds, or bodies with fewer facets.");

    private static Task<QueryHandlerResult> Success(AssemblyOrderInfo info) => Task.FromResult(QueryHandlerResult.Success(info));

    private static Task<QueryHandlerResult> Failure(ErrorDetail error) => Task.FromResult(QueryHandlerResult.Failure(error));
}
