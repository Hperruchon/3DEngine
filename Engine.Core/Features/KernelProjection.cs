using Engine.Contracts;
using Engine.Contracts.Sketch;
using Engine.Core.Commands;
using Engine.Core.Sketch;
using Engine.Kernel;

namespace Engine.Core.Features;

// ADR-0058 items 1 to 3 (phase K4b, TASK-0184): the solid of a body in the owned kernel, as a projection of the steps in
// effect. Manifold still makes the solid and the mesh of each body; the kernel gives the faces and their names. The
// walk goes from the body to the command that creates it, as the regeneration does: a CreateBox, a CreateCylinder
// (ADR-0076), a CreateCone (ADR-0089; finding E188 of the codebase review of 2026-11-08, TASK-0296), a CreateSphere
// or a CreateTorus (ADR-0089 item 5, TASK-0289), an Extrude of the
// sketch and the distance in effect on the frame of its datum, a Translate, a Rotate (ADR-0112 item 5), or a Subtract of two bodies. The kernel
// reads each input double exactly, so the projection does not depend on the platform, and it does not enter the log.
//
// ADR-0059 items 1 and 2 (phase K4c, TASK-0185): the projection also reads a state that is not committed yet, the state
// of an edit before its commit, and it keeps the solid of each committed geometry key.
internal static class KernelProjection
{
    // ADR-0059 item 2: the count of the committed solids that the projection keeps; the oldest goes first.
    public const int CacheSize = 64;

    private static readonly object Gate = new();
    // Finding E135 of the codebase review of 2026-11-05 (b) (TASK-0192): the key was the geometry key alone, which is
    // unique in one Document only (a client chooses the command identifier of a box), so two sessions in one process
    // read the solid of each other. The key holds the identity of the Document too.
    // ADR-0191 item 5 (phase P11.0, TASK-0474): the key also holds the placement of the solid, null for the shape in the frame
    // of the body, so a PlaceBody, which keeps the geometry key, does not give the solid of the old placement.
    private static readonly Dictionary<(Guid Document, Guid Key, BodyPlacement? Placement), KernelSolid> Kept = [];
    private static readonly Queue<(Guid Document, Guid Key, BodyPlacement? Placement)> KeptOrder = new();

    // ADR-0059 item 2, amended by TASK-0454 (phase P0.184): the count of the kept results of the boolean steps; the result of
    // the oldest use goes first.
    public const int BooleanLimit = 256;

    // TASK-0454: the kept result of each boolean step, under the Document and the identifier of the step, with the kind of
    // the step and its two operands. The list holds the order of use, the last use first.
    private sealed record KeptBoolean((Guid Document, Guid Step) Key, string Kind, KernelSolid First, KernelSolid Second, KernelSolid? Result);

    // A store of kept results: at most BooleanLimit, and the result of the oldest use goes first. Each call holds Gate.
    private sealed class BooleanStore
    {
        private readonly Dictionary<(Guid Document, Guid Step), LinkedListNode<KeptBoolean>> _entries = [];
        private readonly LinkedList<KeptBoolean> _use = new();

        public int Count => _entries.Count;

        public KeptBoolean? Find((Guid Document, Guid Step) key) => _entries.TryGetValue(key, out var node) ? node.Value : null;

        public bool Contains((Guid Document, Guid Step) key) => _entries.ContainsKey(key);

        // The entry goes to the front of the order of use, when the store still holds it.
        public void Used(KeptBoolean kept)
        {
            if (_entries.TryGetValue(kept.Key, out var node) && ReferenceEquals(node.Value, kept))
            {
                _use.Remove(node);
                _use.AddFirst(node);
            }
        }

        public void Put(KeptBoolean kept)
        {
            if (_entries.Remove(kept.Key, out var old))
                _use.Remove(old);
            _entries[kept.Key] = _use.AddFirst(kept);
            while (_use.Count > BooleanLimit)
            {
                _entries.Remove(_use.Last!.Value.Key);
                _use.RemoveLast();
            }
        }

        public void RemoveWhere(Func<(Guid Document, Guid Step), bool> gone)
        {
            foreach (var key in _entries.Keys.Where(gone).ToList())
            {
                _use.Remove(_entries[key]);
                _entries.Remove(key);
            }
        }
    }

    // The store of each Document that is not a fork.
    private static readonly BooleanStore Booleans = new();

    // ADR-0185 item 11, amended by TASK-0461 (finding E239 of the codebase review of 2026-11-23): a fork of a preview replays
    // the log of its source Document in a new Document with a new identity. So under the key of its own identity a fork found
    // no kept result: each fork and each base made each boolean of the log again, and its results pushed out the results of
    // the first Document. Now each open fork has its source and its own store. A fork reads its own store first, then the store
    // of its source with no change of it, and puts each new result in its own store, which leaves when the fork ends
    // (EndFork). The kind and the exact operands still decide each hit, so a result of the source answers a step of the fork
    // only when the boolean gives that same result; a replay gives the same Document with or without the store.
    private static readonly Dictionary<Guid, (Guid Source, BooleanStore Store)> Forks = [];

    // Finding E243 of the codebase review of 2026-11-25 (register entry R-0082, TASK-0480): the kept solids of each open fork,
    // under the geometry key and the placement, at most CacheSize, the oldest first. A fork replays the log of its source, and a
    // committed key names one solid (ADR-0059 item 2), so a fork reads a solid of its source under the same key and puts each
    // solid that it makes in its own store, which leaves with the fork. Until TASK-0480 a fork put its solids under its own
    // identity in the store of the Documents, and they pushed out the solids of its source.
    private static readonly Dictionary<Guid, (Dictionary<(Guid Key, BodyPlacement? Placement), KernelSolid> Solids, Queue<(Guid Key, BodyPlacement? Placement)> Order)> ForkSolids = [];

    // A fork Document starts: until EndFork, it reads the kept results of the source Document and keeps its own results apart.
    internal static void BeginFork(Guid fork, Guid source)
    {
        lock (Gate)
        {
            Forks[fork] = (source, new BooleanStore());
            ForkSolids[fork] = ([], new Queue<(Guid Key, BodyPlacement? Placement)>());
        }
    }

    // The fork Document ends, and its own kept results leave with it.
    internal static void EndFork(Guid fork)
    {
        lock (Gate)
        {
            Forks.Remove(fork);
            ForkSolids.Remove(fork);
        }
    }

    // The count of the fork Documents that have not ended, for a test.
    internal static int ForksOpen
    {
        get
        {
            lock (Gate)
                return Forks.Count;
        }
    }

    // The kernel solid of the body in the committed state of the Document, or the reason that the kernel cannot build it.
    // TASK-0454: the walk first removes the kept results of the steps of the Document that are no longer in effect.
    public static (KernelSolid? Solid, string? Reason) Of(Document document, Guid body)
    {
        ArgumentNullException.ThrowIfNull(document);
        var graph = FeatureGraph.Of(document);
        KeepBooleans(document.DocumentId, graph);
        return Of(document.DocumentId, graph, body, Committed(document), id => DatumResolver.Frame(document, id));
    }

    // The kernel solid of the body in one state of the Document: state gives the sketch and the distance of an extrude, and
    // frameOf the frame of a datum. ADR-0191 item 5: the solid is in the frame of the Document, with the placement of the body.
    public static (KernelSolid? Solid, string? Reason) Of(
        Guid document, FeatureGraph graph, Guid body, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        ArgumentNullException.ThrowIfNull(graph);
        var (solid, reason) = Solid(document, graph, body, state, frameOf);
        return (solid is null ? null : Placements.Apply(graph.Placement(body), solid), reason);
    }

    // ADR-0191 item 6: the kernel solid of the body in the committed state, in the frame of the body, with no placement. A
    // boolean reads its operands in this form.
    public static (KernelSolid? Solid, string? Reason) Local(Document document, Guid body)
    {
        ArgumentNullException.ThrowIfNull(document);
        var graph = FeatureGraph.Of(document);
        KeepBooleans(document.DocumentId, graph);
        return Solid(document.DocumentId, graph, body, Committed(document), id => DatumResolver.Frame(document, id));
    }

    // ADR-0059 item 2, amended by TASK-0454: the result of a boolean step (a Subtract, a Union or an Intersect) of the Document
    // from the solids of its two operands. The result is a function of the kind and of the exact content of the two operands
    // only, so the kept result of the step answers when its kind and its operands are the same, polygon for polygon; else the
    // kernel makes the boolean and the step keeps the new result. So the command, the regeneration and each reader make one
    // boolean for each change of the Document, and a kept result is the result that a new boolean gives. A boolean that throws
    // is not kept. The Document and the step only find the entry; they do not decide that the result answers.
    // TASK-0461 (finding E239): a fork Document reads its own store, then the store of its source (Forks).
    public static KernelSolid? Boolean(Guid document, Command step, KernelSolid first, KernelSolid second)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        var key = (document, step.CommandId);
        BooleanStore store;
        KeptBoolean? own;
        KeptBoolean? source = null;
        lock (Gate)
        {
            if (Forks.TryGetValue(document, out var fork))
            {
                store = fork.Store;
                source = Booleans.Find((fork.Source, step.CommandId));
            }
            else
            {
                store = Booleans;
            }

            own = store.Find(key);
        }

        if (Answers(own, step, first, second))
        {
            lock (Gate)
                store.Used(own!);
            return own!.Result;
        }

        if (Answers(source, step, first, second))
            return source!.Result;

        var result = step switch
        {
            SubtractCommand => PlanarBoolean.Subtract(first, second),
            UnionCommand => PlanarBoolean.Union(first, second),
            IntersectCommand => PlanarBoolean.Intersect(first, second),
            // ADR-0198 item 5 (phase K23, TASK-0496): a Hole subtracts its tool, which is the second solid.
            HoleCommand => PlanarBoolean.Subtract(first, second),
            _ => throw new ArgumentException($"The command '{step.Name}' is not a Subtract, a Union, an Intersect or a Hole.", nameof(step)),
        };
        lock (Gate)
            store.Put(new KeptBoolean(key, step.Name, first, second, result));

        return result;
    }

    // A kept result answers a step only for the same kind and the same exact operands.
    private static bool Answers(KeptBoolean? kept, Command step, KernelSolid first, KernelSolid second)
        => kept is not null && kept.Kind == step.Name && Same(kept.First, first) && Same(kept.Second, second);

    // TASK-0454: the kept results of the steps of the Document that are no longer in effect leave: a step that an undo
    // removed, or a step of a command that did not commit. A read that runs between a command and its commit removes the
    // result of that command too, and the next reader makes the boolean again. TASK-0461: a fork walks its own store only.
    private static void KeepBooleans(Guid document, FeatureGraph graph)
    {
        lock (Gate)
        {
            var store = Forks.TryGetValue(document, out var fork) ? fork.Store : Booleans;
            store.RemoveWhere(key => key.Document == document && graph.Creator(key.Step)?.CommandId != key.Step);
        }
    }

    // True when the projection keeps a result of the step of the Document, for a test.
    internal static bool IsBooleanKept(Guid document, Guid step)
    {
        lock (Gate)
            return Booleans.Contains((document, step));
    }

    // The count of the kept results of the boolean steps, for a test.
    internal static int BooleansKept
    {
        get
        {
            lock (Gate)
                return Booleans.Count;
        }
    }

    // TASK-0454: the exact content of two solids: each polygon with its vertices, its plane and its tag, in order.
    private static bool Same(KernelSolid kept, KernelSolid solid)
    {
        if (ReferenceEquals(kept, solid))
            return true;
        var (a, b) = (kept.Polygons, solid.Polygons);
        if (a.Count != b.Count)
            return false;
        for (var i = 0; i < a.Count; i++)
        {
            if (!ReferenceEquals(a[i], b[i]) && (a[i].Plane != b[i].Plane || a[i].Tag != b[i].Tag || !a[i].Vertices.SequenceEqual(b[i].Vertices)))
                return false;
        }

        return true;
    }

    // ADR-0059 item 2: the solid of a live body with no fault, kept under its geometry key. A rebuild gives a body a new
    // key (ADR-0037 item 2), and a key comes from the command and the body (ADR-0037 item 3), so a committed key names
    // one solid. A body with a fault keeps the solid of an earlier state, so it gives no solid.
    // ADR-0191 item 5: the solid is in the frame of the Document, with the placement of the record; local gives the solid in the
    // frame of the body (item 6).
    public static (KernelSolid? Solid, string? Reason) OfRecord(Document document, BodyRecord record, bool local = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(record);
        if (record.Fault is { } fault)
            return (null, $"The body '{record.Handle.Id}' has the fault {fault.Code}, so its solid comes from an earlier state.");
        var key = (document.DocumentId, record.GeometryKey, local ? null : record.Placement);
        lock (Gate)
        {
            // E243: a fork reads its own store, then the store of its source with no change of it.
            if (Forks.TryGetValue(document.DocumentId, out var fork))
            {
                if (ForkSolids[document.DocumentId].Solids.TryGetValue((key.GeometryKey, key.Item3), out var own))
                    return (own, null);
                if (Kept.TryGetValue((fork.Source, key.GeometryKey, key.Item3), out var source))
                    return (source, null);
            }
            else if (Kept.TryGetValue(key, out var kept))
            {
                return (kept, null);
            }
        }

        var (solid, reason) = local || record.Placement is null ? Local(document, record.Handle.Id) : Of(document, record.Handle.Id);
        if (solid is null)
            return (null, reason);
        lock (Gate)
        {
            if (ForkSolids.TryGetValue(document.DocumentId, out var own))
            {
                if (own.Solids.TryAdd((key.GeometryKey, key.Item3), solid))
                {
                    own.Order.Enqueue((key.GeometryKey, key.Item3));
                    if (own.Order.Count > CacheSize)
                        own.Solids.Remove(own.Order.Dequeue());
                }
            }
            else if (Kept.TryAdd(key, solid))
            {
                KeptOrder.Enqueue(key);
                if (KeptOrder.Count > CacheSize)
                    Kept.Remove(KeptOrder.Dequeue());
            }
        }

        return (solid, null);
    }

    // ADR-0191 item 6 (phase P11.0, TASK-0474): the two operands of a boolean in the frame of the first body: the shape of the
    // first, and the shape of the second with its placement in that frame. The walk of a boolean step reads them in the same
    // form, so the kept result of the step answers a later read.
    internal static (KernelSolid? First, KernelSolid? Second) Operands(Document document, BodyRecord first, BodyRecord second)
    {
        var a = OfRecord(document, first, local: true).Solid;
        var b = OfRecord(document, second, local: true).Solid;
        return (a, b is null ? null : Placements.Apply(Placements.Relative(Placements.Of(first), Placements.Of(second)), b));
    }

    // True when the projection keeps a solid of the Document under the key, for a test of item 2.
    // E243: the count of the solids that the store of the Documents keeps, for a test that a fork adds none.
    internal static int SolidsKept
    {
        get
        {
            lock (Gate)
                return Kept.Count;
        }
    }

    internal static bool IsKept(Guid document, Guid key)
    {
        lock (Gate)
            return Kept.Keys.Any(kept => kept.Document == document && kept.Key == key);
    }

    // ADR-0059 item 3: the names of the faces of a solid.
    public static IReadOnlySet<FaceTag> Tags(KernelSolid solid)
    {
        ArgumentNullException.ThrowIfNull(solid);
        return solid.Polygons.Select(polygon => polygon.Tag).ToHashSet();
    }

    // ADR-0059 item 3: the handle at the end of the chain of consumers of the body of a feature, and true when a Subtract
    // is on the chain. A consumer that is not a Translate, a Rotate (ADR-0112 item 6) or a Subtract gives no end. ADR-0181
    // item 6 (phase K16, TASK-0433): a Union and an Intersect can remove a face too, so each is on the chain as a Subtract is.
    // ADR-0262 item 1 (phase P20a, TASK-0578): the live end of the chain of the source of an instance, or null when the source is
    // gone: a RemoveBody, or a consumer that is not on a chain.
    // ADR-0263 item 3 (phase K21, TASK-0579): a copy of a pattern too.
    internal static Guid? Source(FeatureGraph graph, Guid sourceId)
    {
        ArgumentNullException.ThrowIfNull(graph);
        return End(graph, sourceId).End;
    }

    // The source that an AddInstance or an AddPattern names.
    private static Guid SourceOf(Command creator) => creator switch
    {
        AddInstanceCommand add => add.SourceId,
        AddPatternCommand pattern => pattern.SourceId,
        _ => throw new ArgumentException($"The command '{creator.Name}' makes no instance.", nameof(creator)),
    };

    public static (Guid? End, bool Cut) End(FeatureGraph graph, Guid feature)
    {
        ArgumentNullException.ThrowIfNull(graph);
        var (handle, cut) = (feature, false);
        while (graph.Consumer(handle) is { } consumer)
        {
            // ADR-0198 item 5: a Hole is a cut too.
            if (consumer is SubtractCommand or UnionCommand or IntersectCommand or HoleCommand)
                cut = true;
            else if (consumer is not (TranslateCommand or RotateCommand))
                return (null, cut);
            handle = consumer.CommandId;
        }

        return (handle, cut);
    }

    // ADR-0143 item 1 (phase K9b, TASK-0376): the curve of the design of each curved side of the live body, under the tag
    // of its faces: the base, the axis and the radius of a cylinder or a cone, and the centre and the radius of a sphere. The
    // walk is the walk of the solid: a Translate moves each curve, a Rotate turns it with the exact turn of the solid, and a
    // Subtract keeps the curves of the two bodies, as it keeps their tags. A torus and a box give no curve.
    // ADR-0191 item 5: the curves are in the frame of the Document, with the placement of the body.
    public static IReadOnlyDictionary<FaceTag, Drawing.SideCurve> Curves(Document document, Guid body)
    {
        ArgumentNullException.ThrowIfNull(document);
        var graph = FeatureGraph.Of(document);
        return Moved(CurvesOf(document.DocumentId, graph, body, Committed(document), id => DatumResolver.Frame(document, id)), graph.Placement(body));
    }

    // ADR-0191 item 5: each curve with the placement: the base as a point, the axis as a direction.
    private static Dictionary<FaceTag, Drawing.SideCurve> Moved(Dictionary<FaceTag, Drawing.SideCurve> curves, BodyPlacement placement)
        => Placements.Moves(placement)
            ? curves.ToDictionary(entry => entry.Key, entry => entry.Value with { Base = Placements.Point(placement, entry.Value.Base), Axis = Placements.Direction(placement, entry.Value.Axis) })
            : curves;

    // ADR-0191 items 5 and 6: the placement of an operand at the step that consumes it. A Translate and a Rotate move the shape
    // of the operand in its place; a boolean takes its second operand in the frame of the first.
    private static BodyPlacement AtStep(FeatureGraph graph, Guid operand, Command step)
    {
        var at = graph.Order(step.CommandId);
        var placement = graph.Placement(operand, at);
        return step switch
        {
            SubtractCommand or UnionCommand or IntersectCommand when Pair(step) is var (first, second) && operand == second
                => Placements.Relative(graph.Placement(first, at), placement),
            SubtractCommand or UnionCommand or IntersectCommand => BodyPlacement.Identity,
            // ADR-0198 item 5: a Hole cuts its body in the frame of the body.
            HoleCommand => BodyPlacement.Identity,
            _ => placement,
        };
    }

    // ADR-0198 item 4 (phase K23, TASK-0496): document is the identifier of the Document, under which the walk of a Hole reads
    // the solid of its body.
    private static Dictionary<FaceTag, Drawing.SideCurve> CurvesOf(
        Guid document, FeatureGraph graph, Guid handle, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var two = (Rational)2;
        switch (graph.Creator(handle))
        {
            // ADR-0262 item 1: an instance has the curves of its source.
            case AddInstanceCommand or AddPatternCommand:
                return Source(graph, SourceOf(graph.Creator(handle)!)) is { } source ? CurvesOf(document, graph, source, state, frameOf) : [];
            // ADR-0265 item 2: the curves of the instance before the step.
            case MakeIndependentCommand make:
                return FrozenCurves(document, graph, make, state, frameOf);
            case CreateCylinderCommand cylinder:
            {
                var height = Rational.FromDouble(cylinder.Height);
                return new() { [new FaceTag(cylinder.CommandId, "side")] = new(Drawing.SideCurveKind.Cylinder,
                    new Vector3R(Rational.Zero, Rational.Zero, -height / two), new Vector3R(Rational.Zero, Rational.Zero, height), Rational.FromDouble(cylinder.Radius)) };
            }
            case CreateConeCommand cone:
            {
                var height = Rational.FromDouble(cone.Height);
                return new() { [new FaceTag(cone.CommandId, "side")] = new(Drawing.SideCurveKind.Cone,
                    new Vector3R(Rational.Zero, Rational.Zero, -height / two), new Vector3R(Rational.Zero, Rational.Zero, height), Rational.FromDouble(cone.Radius)) };
            }
            case CreateSphereCommand sphere:
                return new() { [new FaceTag(sphere.CommandId, "surface")] = new(Drawing.SideCurveKind.Sphere,
                    new Vector3R(Rational.Zero, Rational.Zero, Rational.Zero), new Vector3R(Rational.Zero, Rational.Zero, Rational.Zero), Rational.FromDouble(sphere.Radius)) };
            case ExtrudeCommand extrude:
                return ExtrudeCurves(graph, extrude, state, frameOf);
            case TranslateCommand translate:
            {
                var offset = Vector3R.FromDoubles(translate.Dx, translate.Dy, translate.Dz);
                return Moved(CurvesOf(document, graph, translate.BodyId, state, frameOf), AtStep(graph, translate.BodyId, translate)).ToDictionary(entry => entry.Key, entry => entry.Value with { Base = entry.Value.Base + offset });
            }
            case RotateCommand rotate when RotateCommandHandler.Turn(rotate) is { } r:
            {
                var (x, y, z) = (Vector3R.FromDoubles(r.Xx, r.Xy, r.Xz), Vector3R.FromDoubles(r.Yx, r.Yy, r.Yz), Vector3R.FromDoubles(r.Zx, r.Zy, r.Zz));
                Vector3R Map(Vector3R q) => (x * q.X) + (y * q.Y) + (z * q.Z);
                return Moved(CurvesOf(document, graph, rotate.BodyId, state, frameOf), AtStep(graph, rotate.BodyId, rotate)).ToDictionary(entry => entry.Key, entry => entry.Value with { Base = Map(entry.Value.Base), Axis = Map(entry.Value.Axis) });
            }
            case SubtractCommand subtract:
            {
                var curves = CurvesOf(document, graph, subtract.MinuendBodyId, state, frameOf);
                foreach (var (tag, curve) in Moved(CurvesOf(document, graph, subtract.SubtrahendBodyId, state, frameOf), AtStep(graph, subtract.SubtrahendBodyId, subtract)))
                    curves.TryAdd(tag, curve);
                return curves;
            }
            // ADR-0181 item 6 (phase K16, TASK-0433): a Union and an Intersect keep the curves of the two bodies, as they keep
            // their tags. The step is a method of its own, so the frame of this recursive method stays small.
            case UnionCommand or IntersectCommand:
                return PairCurves(document, graph, graph.Creator(handle)!, state, frameOf);
            // ADR-0198 item 4: a Hole keeps the curves of its body and adds the curve of its wall. The step is a method of its own,
            // so the frame of this recursive method stays small.
            case HoleCommand hole:
                return HoleCurves(document, graph, hole, state, frameOf);
            default:
                return [];
        }
    }

    // ADR-0143 item 1: each circle and each arc of the sketch of an extrude is a cylinder: its centre on the exact frame of
    // the datum, the axis along the normal by the distance in effect, and the radius of the circle, or of the arc from its
    // centre to its start.
    private static Dictionary<FaceTag, Drawing.SideCurve> ExtrudeCurves(
        FeatureGraph graph, ExtrudeCommand extrude, Func<ExtrudeCommand, DatumResolver.ExtrudeState> stateOf, Func<Guid, DatumFrame?> frameOf)
    {
        var state = stateOf(extrude);
        if (state.Sketch is not { } sketch || ExactFrame(graph, sketch.DatumId, stateOf, frameOf) is not var (origin, u, v, n)
            || state.Distance == 0 || !double.IsFinite(state.Distance))
            return [];
        var axis = n * Rational.FromDouble(state.Distance);
        var points = sketch.Points.ToDictionary(point => point.Id);
        Vector3R At(SketchPoint p) => origin + (u * Rational.FromDouble(p.X)) + (v * Rational.FromDouble(p.Y));
        var curves = new Dictionary<FaceTag, Drawing.SideCurve>();
        foreach (var circle in sketch.Circles)
        {
            if (points.TryGetValue(circle.Center, out var c))
                curves[new FaceTag(extrude.CommandId, "side", circle.Id)] = new(Drawing.SideCurveKind.Cylinder, At(c), axis, Rational.FromDouble(circle.Radius));
        }

        foreach (var arc in sketch.Arcs)
        {
            if (points.TryGetValue(arc.Center, out var c) && points.TryGetValue(arc.Start, out var s))
            {
                var (dx, dy) = (s.X - c.X, s.Y - c.Y);
                curves[new FaceTag(extrude.CommandId, "side", arc.Id)] = new(Drawing.SideCurveKind.Cylinder, At(c), axis, Rational.FromDouble(Math.Sqrt((dx * dx) + (dy * dy))));
            }
        }

        return curves;
    }

    // ADR-0180 item 10 (phase K15b, TASK-0434): the command that creates a live body, and the exact map of the Translate and
    // Rotate steps after it, as the walk of the solid applies them: a point q of the command is at X q.X + Y q.Y + Z q.Z +
    // Offset. Null when the chain holds another step, as a Subtract, or a Rotate that gives no turn: the faces of the body are
    // then not the whole faces of one command.
    internal sealed record Placement(Command Creator, Vector3R X, Vector3R Y, Vector3R Z, Vector3R Offset)
    {
        public Vector3R Direction(Vector3R q) => (X * q.X) + (Y * q.Y) + (Z * q.Z);

        public Vector3R Point(Vector3R q) => Direction(q) + Offset;
    }

    // ADR-0191 item 5: the map holds the placement of the body.
    public static Placement? Placed(Document document, Guid body)
    {
        ArgumentNullException.ThrowIfNull(document);
        var graph = FeatureGraph.Of(document);
        return Compose(PlacedOf(graph, body), graph.Placement(body));
    }

    // ADR-0191 item 5: the map, then the placement.
    private static Placement? Compose(Placement? map, BodyPlacement placement)
        => map is null || !Placements.Moves(placement)
            ? map
            : map with
            {
                X = Placements.Direction(placement, map.X), Y = Placements.Direction(placement, map.Y), Z = Placements.Direction(placement, map.Z),
                Offset = Placements.Point(placement, map.Offset),
            };

    private static Placement? PlacedOf(FeatureGraph graph, Guid handle)
    {
        switch (graph.Creator(handle))
        {
            // ADR-0262 item 1: an instance has the map of its source.
            case AddInstanceCommand or AddPatternCommand:
                return Source(graph, SourceOf(graph.Creator(handle)!)) is { } source ? PlacedOf(graph, source) : null;
            // ADR-0265 item 2: the map of the instance before the step.
            case MakeIndependentCommand make:
                return PlacedOf(graph.Before(graph.Order(make.CommandId)), make.BodyId);
            case TranslateCommand translate:
                return Compose(PlacedOf(graph, translate.BodyId), AtStep(graph, translate.BodyId, translate)) is { } moved
                    ? moved with { Offset = moved.Offset + Vector3R.FromDoubles(translate.Dx, translate.Dy, translate.Dz) }
                    : null;
            case RotateCommand rotate when RotateCommandHandler.Turn(rotate) is { } r:
            {
                if (Compose(PlacedOf(graph, rotate.BodyId), AtStep(graph, rotate.BodyId, rotate)) is not { } turned)
                    return null;
                var (x, y, z) = (Vector3R.FromDoubles(r.Xx, r.Xy, r.Xz), Vector3R.FromDoubles(r.Yx, r.Yy, r.Yz), Vector3R.FromDoubles(r.Zx, r.Zy, r.Zz));
                Vector3R Map(Vector3R q) => (x * q.X) + (y * q.Y) + (z * q.Z);
                return turned with { X = Map(turned.X), Y = Map(turned.Y), Z = Map(turned.Z), Offset = Map(turned.Offset) };
            }
            case { } creator and (CreateBoxCommand or CreateCylinderCommand or CreateConeCommand or CreateSphereCommand or CreateTorusCommand or ExtrudeCommand):
            {
                var (zero, one) = (Rational.Zero, Rational.One);
                return new Placement(creator, new(one, zero, zero), new(zero, one, zero), new(zero, zero, one), new(zero, zero, zero));
            }
            default:
                return null;
        }
    }

    // ADR-0180 item 10: the sketch in effect of an extrude, the exact frame of its datum and the distance in effect, as the
    // walk of the solid reads them; null when the kernel cannot build the extrude from them.
    internal static (SketchRecord Sketch, Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal, Rational Distance)? ExtrudeDesign(
        Document document, ExtrudeCommand extrude)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(extrude);
        var stateOf = Committed(document);
        var state = stateOf(extrude);
        if (state.Sketch is not { } sketch || state.Distance == 0 || !double.IsFinite(state.Distance)
            || ExactFrame(FeatureGraph.Of(document), sketch.DatumId, stateOf, id => DatumResolver.Frame(document, id)) is not var (origin, u, v, n))
            return null;
        return (sketch, origin, u, v, n, Rational.FromDouble(state.Distance));
    }

    // The state of the committed Document: the sketch and the distance in effect of an extrude.
    private static Func<ExtrudeCommand, DatumResolver.ExtrudeState> Committed(Document document)
        => extrude => new DatumResolver.ExtrudeState(
            SketchModel.Find(document, extrude.SketchId),
            SketchRebuild.DistanceInEffect(document, extrude.CommandId) ?? extrude.Distance);

    // TASK-0454: document is the identifier of the Document of the graph, under which a boolean step keeps its result.
    private static (KernelSolid? Solid, string? Reason) Solid(
        Guid document, FeatureGraph graph, Guid handle, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        switch (graph.Creator(handle))
        {
            case CreateBoxCommand box:
                return (KernelSolid.Box(box.CommandId, Rational.FromDouble(box.SizeX), Rational.FromDouble(box.SizeY), Rational.FromDouble(box.SizeZ)), null);
            // ADR-0076 item 3: the polygon of the handler, read exactly.
            case CreateCylinderCommand cylinder:
                return (KernelSolid.Cylinder(
                    cylinder.CommandId,
                    [.. CreateCylinderCommandHandler.Circle(cylinder.Radius).Select(p => (Rational.FromDouble(p.X), Rational.FromDouble(p.Y)))],
                    Rational.FromDouble(cylinder.Height)), null);
            // ADR-0089 item 3: the polygon of the handler, read exactly.
            case CreateConeCommand cone:
                return (KernelSolid.Cone(
                    cone.CommandId,
                    [.. CreateCylinderCommandHandler.Circle(cone.Radius).Select(p => (Rational.FromDouble(p.X), Rational.FromDouble(p.Y)))],
                    Rational.FromDouble(cone.Height)), null);
            // ADR-0089 item 5: the mesh of the handler, read exactly.
            case CreateSphereCommand sphere:
                return (Mesh(sphere.CommandId, CreateSphereCommandHandler.Mesh(sphere.Radius)), null);
            case CreateTorusCommand torus:
                return (Mesh(torus.CommandId, CreateTorusCommandHandler.Mesh(torus.Radius, torus.TubeRadius)), null);
            case ExtrudeCommand extrude:
                return Extrude(graph, extrude, state, frameOf);
            case TranslateCommand translate:
            {
                var (solid, reason) = Solid(document, graph, translate.BodyId, state, frameOf);
                return (Moved(graph, translate.BodyId, translate, solid)?.Translate(Vector3R.FromDoubles(translate.Dx, translate.Dy, translate.Dz)), reason);
            }
            // ADR-0112 item 5: the kernel reads the nine doubles of the turn exactly, as the backend takes them.
            case RotateCommand rotate:
            {
                if (RotateCommandHandler.Turn(rotate) is not { } r)
                    return (null, $"The Rotate '{rotate.CommandId}' has a quaternion that gives no turn.");
                var (solid, reason) = Solid(document, graph, rotate.BodyId, state, frameOf);
                return (Moved(graph, rotate.BodyId, rotate, solid)?.Rotate(Vector3R.FromDoubles(r.Xx, r.Xy, r.Xz), Vector3R.FromDoubles(r.Yx, r.Yy, r.Yz), Vector3R.FromDoubles(r.Zx, r.Zy, r.Zz)), reason);
            }
            // ADR-0181 item 5 (phase K16, TASK-0433): the union and the intersection of the solids of the two bodies. The step
            // is a method of its own: a local of a case is a part of the frame of this recursive method, and a chain of 150
            // turns of the bookcase (K10a) overflowed the stack of a test with the larger frame. TASK-0454 (phase P0.184): the
            // parameter document made the frame larger, and the chain overflowed again, so the subtract is a step of that
            // method too, with the same message.
            case SubtractCommand or UnionCommand or IntersectCommand:
                return PairSolid(document, graph, graph.Creator(handle)!, state, frameOf);
            // ADR-0198 item 5 (phase K23, TASK-0496): the solid of the body less the tool of the hole, a method of its own for the
            // size of the frame.
            case HoleCommand hole:
                return HoleSolid(document, graph, hole, state, frameOf);
            case ImportStlCommand:
                return (null, $"The body '{handle}' is a mesh body of an STL file, which the owned kernel does not build (ADR-0083 item 4).");
            // ADR-0262 item 1 (phase P20a, TASK-0578): an instance has the shape of the live end of the chain of its source, in the
            // frame of that body. A method of its own for the size of the frame, as the Hole.
            // ADR-0263 item 3 (phase K21, TASK-0579): a copy of a pattern is an instance of its source. The case declares no
            // variable, so the frame of this recursive method does not grow.
            case AddInstanceCommand or AddPatternCommand:
                return InstanceSolid(document, graph, handle, state, frameOf);
            // ADR-0265 item 2 (phase P20b, TASK-0581): a body that MakeIndependent made has the shape of its instance in the state
            // before the step. A method of its own for the size of the frame.
            case MakeIndependentCommand:
                return FrozenSolid(document, graph, handle, state, frameOf);
            case null:
                return (null, $"No command in effect creates the body '{handle}'.");
            case var other:
                return (null, $"The owned kernel does not build the command '{other.Name}'.");
        }
    }

    // ADR-0265 item 2: the solid of the instance that MakeIndependent consumed, in the graph before its step. The distance of an
    // extrude is the distance before the step too.
    private static (KernelSolid? Solid, string? Reason) FrozenSolid(
        Guid document, FeatureGraph graph, Guid handle, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var make = (MakeIndependentCommand)graph.Creator(handle)!;
        var before = graph.Before(graph.Order(make.CommandId));
        return Solid(document, before, make.BodyId, Frozen(before, graph.Frozen(make.CommandId), state), Frozen(graph.Frozen(make.CommandId), frameOf));
    }

    // ADR-0265 item 2: the state of an extrude with the distance of the graph. R-0103 (ADR-0286, TASK-0634): and with the sketch
    // at the step, which the bus froze; a log with no Document has no frozen state and reads the sketch as it is now.
    private static Func<ExtrudeCommand, DatumResolver.ExtrudeState> Frozen(FeatureGraph before, FrozenState? frozen, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state)
        => extrude => state(extrude) with
        {
            Distance = before.Distance(extrude),
            Sketch = frozen is not null && frozen.Sketches.TryGetValue(extrude.SketchId, out var sketch) ? sketch : state(extrude).Sketch,
        };

    // R-0103: the frame of a datum at the step, which the bus froze. An origin plane does not move.
    private static Func<Guid, DatumFrame?> Frozen(FrozenState? frozen, Func<Guid, DatumFrame?> frameOf)
        => frozen is null ? frameOf : id => DatumResolver.OriginPlane(id) ?? (frozen.Frames.TryGetValue(id, out var frame) ? frame : frameOf(id));

    // ADR-0262 item 1: the solid of the source of an instance, or the reason that it has none.
    private static (KernelSolid? Solid, string? Reason) InstanceSolid(
        Guid document, FeatureGraph graph, Guid handle, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var sourceId = SourceOf(graph.Creator(handle)!);
        return Source(graph, sourceId) is { } source
            ? Solid(document, graph, source, state, frameOf)
            : (null, $"The source '{sourceId}' of the instance '{handle}' is gone (ADR-0262 item 4).");
    }

    // ADR-0265 item 2: the curves of the instance that MakeIndependent consumed, in the graph before its step.
    private static Dictionary<FaceTag, Drawing.SideCurve> FrozenCurves(
        Guid document, FeatureGraph graph, MakeIndependentCommand make, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var before = graph.Before(graph.Order(make.CommandId));
        return CurvesOf(document, before, make.BodyId, Frozen(before, graph.Frozen(make.CommandId), state), Frozen(graph.Frozen(make.CommandId), frameOf));
    }

    // ADR-0181 item 6: the curves of the two bodies of a Union or an Intersect.
    private static Dictionary<FaceTag, Drawing.SideCurve> PairCurves(
        Guid document, FeatureGraph graph, Command step, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var pair = Pair(step);
        var curves = CurvesOf(document, graph, pair.First, state, frameOf);
        foreach (var (tag, curve) in Moved(CurvesOf(document, graph, pair.Second, state, frameOf), AtStep(graph, pair.Second, step)))
            curves.TryAdd(tag, curve);
        return curves;
    }

    // ADR-0181 item 5: the solid of a Union or an Intersect from the solids of its two bodies. TASK-0454: a Subtract too, from
    // the solid of the minuend and of the subtrahend; each step takes its kept result, which the command made.
    private static (KernelSolid? Solid, string? Reason) PairSolid(
        Guid document, FeatureGraph graph, Command command, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var (firstId, secondId) = Pair(command);
        var (first, firstReason) = Solid(document, graph, firstId, state, frameOf);
        if (first is null)
            return (null, firstReason);
        var (second, secondReason) = Solid(document, graph, secondId, state, frameOf);
        if (second is null)
            return (null, secondReason);
        second = Placements.Apply(AtStep(graph, secondId, command), second);
        var result = Boolean(document, command, first, second);
        return result is null ? (null, $"The {command.Name} '{command.CommandId}' leaves no solid in the owned kernel.") : (result, null);
    }

    // ADR-0198 items 3 and 5: the tool of a Hole from the solid of its body in the frame of the body, with the placement of the
    // body at the step. The walk has no check of the point, so a hole follows a face that a rebuild moves (item 6).
    private static (KernelSolid? Body, HoleTool.Shape? Shape, string? Reason) HoleShape(
        Guid document, FeatureGraph graph, HoleCommand hole, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var (body, reason) = Solid(document, graph, hole.BodyId, state, frameOf);
        if (body is null)
            return (null, null, reason);
        var (shape, _, message) = HoleTool.Of(hole, body, graph.Placement(hole.BodyId, graph.Order(hole.CommandId)), check: false);
        return shape is null ? (null, null, $"The Hole '{hole.CommandId}' has no tool: {message}") : (body, shape, null);
    }

    // ADR-0198 item 5: the solid of a Hole, from the kept result of the step when the operands are the same.
    private static (KernelSolid? Solid, string? Reason) HoleSolid(
        Guid document, FeatureGraph graph, HoleCommand hole, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var (body, shape, reason) = HoleShape(document, graph, hole, state, frameOf);
        if (body is null || shape is null)
            return (null, reason);
        var result = Boolean(document, hole, body, HoleTool.Kernel(hole.CommandId, shape));
        return result is null ? (null, $"The Hole '{hole.CommandId}' leaves no solid in the owned kernel.") : (result, null);
    }

    // ADR-0198 item 4: the curves of the body of a Hole and the curve of its wall, in the frame of the body.
    private static Dictionary<FaceTag, Drawing.SideCurve> HoleCurves(
        Guid document, FeatureGraph graph, HoleCommand hole, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        var curves = CurvesOf(document, graph, hole.BodyId, state, frameOf);
        if (HoleShape(document, graph, hole, state, frameOf).Shape is { } shape)
            curves.TryAdd(new FaceTag(hole.CommandId, HoleTool.Wall), HoleTool.Curve(shape));
        return curves;
    }

    // ADR-0198 item 6 (phase K23, TASK-0496): the kernel solid of the body in one state of the Document, in the frame of the
    // body, as the walk reads it. The rebuild of a Hole reads its body in this form.
    internal static (KernelSolid? Solid, string? Reason) Local(
        Guid document, FeatureGraph graph, Guid body, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Solid(document, graph, body, state, frameOf);
    }

    // ADR-0191 items 5 and 6: the solid of an operand in its place at the step that consumes it. A method of its own, which the
    // walk calls after its recursive call, so the frame of the walk does not grow.
    private static KernelSolid? Moved(FeatureGraph graph, Guid operand, Command step, KernelSolid? solid)
        => solid is null ? null : Placements.Apply(AtStep(graph, operand, step), solid);

    // ADR-0181 item 1: the two operands of a Union or an Intersect. TASK-0454: the minuend and the subtrahend of a Subtract,
    // for PairSolid only.
    private static (Guid First, Guid Second) Pair(Command command) => command switch
    {
        SubtractCommand subtract => (subtract.MinuendBodyId, subtract.SubtrahendBodyId),
        UnionCommand union => (union.FirstBodyId, union.SecondBodyId),
        IntersectCommand intersect => (intersect.FirstBodyId, intersect.SecondBodyId),
        _ => throw new ArgumentException($"The command '{command.Name}' is not a Subtract, a Union or an Intersect.", nameof(command)),
    };

    // Item 2: the profile of the sketch in the state, with the item of each side, on the frame of its datum, by the
    // distance in the state. The distance keeps its sign, so the start face is on the plane of the sketch, as ADR-0051
    // item 1 says.
    private static (KernelSolid? Solid, string? Reason) Extrude(
        FeatureGraph graph, ExtrudeCommand extrude, Func<ExtrudeCommand, DatumResolver.ExtrudeState> stateOf, Func<Guid, DatumFrame?> frameOf)
    {
        var state = stateOf(extrude);
        if (state.Sketch is not { } sketch)
            return (null, $"The sketch '{extrude.SketchId}' of the Extrude '{extrude.CommandId}' is not in the Document.");
        if (!SketchSolver.Status(sketch).Solved)
            return (null, $"The sketch '{sketch.Id}' is not solved.");
        var (loop, reason) = SketchProfile.FindWithItems(sketch);
        if (loop is null)
            return (null, reason);
        if (ExactFrame(graph, sketch.DatumId, stateOf, frameOf) is not { } frame)
            return (null, $"The datum '{sketch.DatumId}' of the sketch '{sketch.Id}' is not in the Document.");
        var distance = state.Distance;
        if (distance == 0 || !double.IsFinite(distance))
            return (null, $"The Extrude '{extrude.CommandId}' has the distance {distance}.");

        var profile = loop.Select(vertex => new ProfileVertex(Rational.FromDouble(vertex.X), Rational.FromDouble(vertex.Y), vertex.Item)).ToList();
        return (KernelSolid.Extrude(
            extrude.CommandId,
            profile,
            frame.Origin,
            frame.U,
            frame.V,
            frame.Normal,
            Rational.FromDouble(distance)), null);
    }

    // Finding E200 of the codebase review of 2026-11-10 (phase P0.140, TASK-0338): the frame of a datum on a face in exact
    // numbers, built as the kernel builds the solid of that face: a face of an extrude from the exact frame of its own
    // sketch, then the Translate and Rotate steps of its chain; so the start face of a pocket and the face are one plane.
    // An origin plane, and a datum that does not resolve, keep the frame of the Document. Until TASK-0338 the kernel read
    // that frame for each datum, which the Document builds in doubles, and a pocket left the face whole and a closed cavity
    // under it.
    private static (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExactFrame(
        FeatureGraph graph, Guid datum, Func<ExtrudeCommand, DatumResolver.ExtrudeState> stateOf, Func<Guid, DatumFrame?> frameOf)
    {
        var placed = graph.Datum(datum) is { } create
            ? DatumResolver.Placement(new DatumReference(create.FeatureId, create.Element, create.ItemId), graph, graph.Order(create.CommandId), stateOf, frameOf)
            : null;
        var carrier = placed is { } p
            ? p.Feature is ExtrudeCommand extrude ? ExtrudeFace(graph, extrude, graph.Datum(datum)!, stateOf, frameOf) : Exact(p.Carrier)
            : null;
        if (placed is not { } place || carrier is not { } frame)
            return frameOf(datum) is { } stored ? Exact(stored) : null;

        var (origin, u, v, n) = frame;
        foreach (var step in place.Steps)
        {
            if (step is TranslateCommand translate)
            {
                origin += Vector3R.FromDoubles(translate.Dx, translate.Dy, translate.Dz);
            }
            // ADR-0191 item 5: the placement of a body on the chain, as DatumResolver gives it.
            else if (step is PlaceBodyCommand body)
            {
                var where = body.Placement;
                (origin, u, v, n) = (Placements.Point(where, origin), Placements.Direction(where, u), Placements.Direction(where, v), Placements.Direction(where, n));
            }
            else if (step is RotateCommand rotate && RotateCommandHandler.Turn(rotate) is { } r)
            {
                var (x, y, z) = (Vector3R.FromDoubles(r.Xx, r.Xy, r.Xz), Vector3R.FromDoubles(r.Yx, r.Yy, r.Yz), Vector3R.FromDoubles(r.Zx, r.Zy, r.Zz));
                Vector3R Map(Vector3R q) => (x * q.X) + (y * q.Y) + (z * q.Z);
                (origin, u, v, n) = (Map(origin), Map(u), Map(v), Map(n));
            }
        }

        // ADR-0059 item 4: a face of a subtrahend is a wall of the hole, so (u, v, n) becomes (u, -v, -n).
        return place.Turned ? (origin, u, -v, -n) : (origin, u, v, n);
    }

    // E200: the start, the end or a side of an extrude, from the exact frame of its sketch, as DatumResolver gives the face
    // in doubles. The axis along a side is the exact direction of the side over its length in doubles, so it lies in the
    // exact plane of the side and has the length 1 within the rounding; a sketch on that side keeps its sizes.
    private static (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExtrudeFace(
        FeatureGraph graph, ExtrudeCommand extrude, CreateDatumCommand create, Func<ExtrudeCommand, DatumResolver.ExtrudeState> stateOf, Func<Guid, DatumFrame?> frameOf)
    {
        var state = stateOf(extrude);
        if (state.Sketch is not { } sketch || ExactFrame(graph, sketch.DatumId, stateOf, frameOf) is not var (o, u, v, n)
            || frameOf(sketch.DatumId) is not { } stored || ExtrudeProfile.Parameters(sketch, state.Distance, stored).Parameters is not { } profile)
            return null;
        var d = Rational.FromDouble(state.Distance);
        var forward = state.Distance > 0;
        switch (create.Element)
        {
            case "start":
                return forward ? (o, u, -v, -n) : (o, u, v, n);
            case "end":
                var top = o + (n * d);
                return forward ? (top, u, v, n) : (top, u, -v, -n);
        }

        if (DatumResolver.SideEnds(extrude, sketch, new DatumReference(create.FeatureId, create.Element, create.ItemId), profile).Ends is not var (from, to))
            return null;
        var (px, py, qx, qy) = (Rational.FromDouble(from.X), Rational.FromDouble(from.Y), Rational.FromDouble(to.X), Rational.FromDouble(to.Y));
        var (tx, ty) = (to.X - from.X, to.Y - from.Y);
        var length = Math.Sqrt((tx * tx) + (ty * ty));
        if (!(length > 0) || !double.IsFinite(length))
            return null;
        var along = ((u * (qx - px)) + (v * (qy - py))) * Rational.FromDouble(1 / length);
        return (o + (u * px) + (v * py), along, n, along.Cross(n));
    }

    private static (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal) Exact(DatumFrame frame)
        => (Vector3R.FromDoubles(frame.Origin.X, frame.Origin.Y, frame.Origin.Z), Vector3R.FromDoubles(frame.U.X, frame.U.Y, frame.U.Z),
            Vector3R.FromDoubles(frame.V.X, frame.V.Y, frame.V.Z), Vector3R.FromDoubles(frame.Normal.X, frame.Normal.Y, frame.Normal.Z));

    // ADR-0089 item 5: the kernel solid of a closed mesh of a handler, with the face 'surface'.
    private static KernelSolid Mesh(Guid feature, (double[] Positions, int[] Triangles) mesh)
    {
        var vertices = new Vector3R[mesh.Positions.Length / 3];
        for (var i = 0; i < vertices.Length; i++)
            vertices[i] = Vector3R.FromDoubles(mesh.Positions[3 * i], mesh.Positions[(3 * i) + 1], mesh.Positions[(3 * i) + 2]);
        return KernelSolid.Mesh(feature, "surface", vertices, mesh.Triangles);
    }
}
