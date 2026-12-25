using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.Features;

// ADR-0058 items 1 to 3 (phase K4b, TASK-0184): the solid of a body in the owned kernel, as a projection of the steps in
// effect. Manifold still makes the solid and the mesh of each body; the kernel gives the faces and their names. The
// walk goes from the body to the command that creates it, as the regeneration does, and the step of that command gives the solid
// (ADR-0602, Design.Core/ShapeSteps/). The kernel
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
        var walk = KernelWalk.Of(document);
        KeepBooleans(document.DocumentId, walk.Graph);
        return Of(document.DocumentId, walk.Graph, body, walk.State, walk.FrameOf);
    }

    // The kernel solid of the body in one state of the Document: state gives the sketch and the distance of an extrude, and
    // frameOf the frame of a datum. ADR-0191 item 5: the solid is in the frame of the Document, with the placement of the body.
    public static (KernelSolid? Solid, string? Reason) Of(
        Guid document, FeatureGraph graph, Guid body, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        ArgumentNullException.ThrowIfNull(graph);
        var (solid, reason) = Solid(new KernelWalk(document, graph, state, frameOf), body);
        return (solid is null ? null : Placements.Apply(graph.Placement(body), solid), reason);
    }

    // ADR-0191 item 6: the kernel solid of the body in the committed state, in the frame of the body, with no placement. A
    // boolean reads its operands in this form.
    public static (KernelSolid? Solid, string? Reason) Local(Document document, Guid body)
    {
        ArgumentNullException.ThrowIfNull(document);
        var walk = KernelWalk.Of(document);
        KeepBooleans(document.DocumentId, walk.Graph);
        return Solid(walk, body);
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

        var combine = ShapeStepList.Of(step)?.Combine
            ?? throw new ArgumentException($"The command '{step.Name}' is not a Subtract, a Union, an Intersect or a Hole.", nameof(step));
        var result = combine(first, second);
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

    public static (Guid? End, bool Cut) End(FeatureGraph graph, Guid feature)
    {
        ArgumentNullException.ThrowIfNull(graph);
        var (handle, cut) = (feature, false);
        while (graph.Consumer(handle) is { } consumer)
        {
            var chain = ShapeStepList.Of(consumer)?.Chain ?? ChainPart.Ends;
            if (chain == ChainPart.Ends)
                return (null, cut);
            // ADR-0198 item 5: a Hole is a cut too.
            cut |= chain == ChainPart.Cuts;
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
        var walk = KernelWalk.Of(document);
        return Moved(CurvesOf(walk, body), walk.Graph.Placement(body));
    }

    // ADR-0191 item 5: each curve with the placement: the base as a point, the axis as a direction.
    internal static Dictionary<FaceTag, Drawing.SideCurve> Moved(Dictionary<FaceTag, Drawing.SideCurve> curves, BodyPlacement placement)
        => Placements.Moves(placement)
            ? curves.ToDictionary(entry => entry.Key, entry => entry.Value with { Base = Placements.Point(placement, entry.Value.Base), Axis = Placements.Direction(placement, entry.Value.Axis) })
            : curves;

    // ADR-0191 items 5 and 6: the placement of an operand at the step that consumes it. A Translate and a Rotate move the shape
    // of the operand in its place; a boolean takes its second operand in the frame of the first.
    internal static BodyPlacement AtStep(FeatureGraph graph, Guid operand, ShapeStep step)
    {
        var at = graph.Order(step.Command.CommandId);
        var placement = graph.Placement(operand, at);
        if (step.Chain != ChainPart.Cuts)
            return placement;
        // ADR-0198 item 5: a Hole cuts its body in the frame of the body.
        var first = step.Operands[0];
        return operand == first ? BodyPlacement.Identity : Placements.Relative(graph.Placement(first, at), placement);
    }

    // The curves of the handle in one state of the Document, in the frame of the body: the answer of the step that creates it.
    internal static Dictionary<FaceTag, Drawing.SideCurve> CurvesOf(KernelWalk walk, Guid handle) => walk.Graph.Step(handle)?.Curves(walk, handle) ?? [];

    // ADR-0180 item 10 (phase K15b, TASK-0434): the command that creates a live body, and the exact map of the Translate and
    // Rotate steps after it, as the walk of the solid applies them: a point q of the command is at X q.X + Y q.Y + Z q.Z +
    // Offset. Null when the chain holds another step, as a Subtract, or a Rotate that gives no turn: the faces of the body are
    // then not the whole faces of one command.
    internal sealed record Placement(Command Creator, Vector3R X, Vector3R Y, Vector3R Z, Vector3R Offset)
    {
        // The map of a command with no move after it.
        public static Placement At(Command creator)
        {
            var (zero, one) = (Rational.Zero, Rational.One);
            return new Placement(creator, new(one, zero, zero), new(zero, one, zero), new(zero, zero, one), new(zero, zero, zero));
        }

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
    internal static Placement? Compose(Placement? map, BodyPlacement placement)
        => map is null || !Placements.Moves(placement)
            ? map
            : map with
            {
                X = Placements.Direction(placement, map.X), Y = Placements.Direction(placement, map.Y), Z = Placements.Direction(placement, map.Z),
                Offset = Placements.Point(placement, map.Offset),
            };

    internal static Placement? PlacedOf(FeatureGraph graph, Guid handle) => graph.Step(handle)?.Placed(graph);

    // ADR-0180 item 10: the sketch in effect of an extrude, the exact frame of its datum and the distance in effect, as the
    // walk of the solid reads them; null when the kernel cannot build the extrude from them.
    internal static (SketchRecord Sketch, Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal, Rational Distance)? ExtrudeDesign(
        Document document, ExtrudeCommand extrude)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(extrude);
        var walk = KernelWalk.Of(document);
        var state = walk.State(extrude);
        if (state.Sketch is not { } sketch || state.Distance == 0 || !double.IsFinite(state.Distance)
            || ExactFrame(walk, sketch.DatumId) is not var (origin, u, v, n))
            return null;
        return (sketch, origin, u, v, n, Rational.FromDouble(state.Distance));
    }

    // ADR-0602 item 4: the solid of the handle in one state of the Document, in the frame of the body: the answer of the step that creates it.
    internal static (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
        => walk.Graph.Step(handle) is { } step ? step.Solid(walk, handle) : (null, $"No command in effect creates the body '{handle}'.");

    // ADR-0198 item 6 (phase K23, TASK-0496): the kernel solid of the body in one state of the Document, in the frame of the
    // body, as the walk reads it. The rebuild of a Hole reads its body in this form.
    internal static (KernelSolid? Solid, string? Reason) Local(
        Guid document, FeatureGraph graph, Guid body, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf)
    {
        ArgumentNullException.ThrowIfNull(graph);
        return Solid(new KernelWalk(document, graph, state, frameOf), body);
    }

    // Finding E200 of the codebase review of 2026-11-10 (phase P0.140, TASK-0338): the frame of a datum on a face in exact
    // numbers, built as the kernel builds the solid of that face: a face of an extrude from the exact frame of its own
    // sketch, then the Translate and Rotate steps of its chain; so the start face of a pocket and the face are one plane.
    // An origin plane, and a datum that does not resolve, keep the frame of the Document. Until TASK-0338 the kernel read
    // that frame for each datum, which the Document builds in doubles, and a pocket left the face whole and a closed cavity
    // under it.
    internal static (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExactFrame(KernelWalk walk, Guid datum)
    {
        var create = walk.Graph.Datum(datum);
        var reference = create is null ? null : new DatumReference(create.FeatureId, create.Element, create.ItemId);
        var placed = reference is not null ? DatumResolver.Placement(reference, walk.Graph, walk.Graph.Order(datum), walk.State, walk.FrameOf) : null;
        var carrier = placed is { } p ? ShapeStepList.Of(p.Feature)?.ExactFace(walk, reference!, p.Carrier) : null;
        if (placed is not { } place || carrier is not { } frame)
            return walk.FrameOf(datum) is { } stored ? Exact(stored) : null;

        var (origin, u, v, n) = frame;
        foreach (var step in place.Steps)
        {
            // ADR-0191 item 5: the placement of a body on the chain, as DatumResolver gives it.
            if (step is PlaceBodyCommand body)
            {
                var where = body.Placement;
                (origin, u, v, n) = (Placements.Point(where, origin), Placements.Direction(where, u), Placements.Direction(where, v), Placements.Direction(where, n));
            }
            else if (ShapeStepList.Of(step)?.Move is { } move)
            {
                (origin, u, v, n) = (move.Point(origin), move.Direction(u), move.Direction(v), move.Direction(n));
            }
        }

        // ADR-0059 item 4: a face of a subtrahend is a wall of the hole, so (u, v, n) becomes (u, -v, -n).
        return place.Turned ? (origin, u, -v, -n) : (origin, u, v, n);
    }

    internal static (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal) Exact(DatumFrame frame)
        => (Vector3R.FromDoubles(frame.Origin.X, frame.Origin.Y, frame.Origin.Z), Vector3R.FromDoubles(frame.U.X, frame.U.Y, frame.U.Z),
            Vector3R.FromDoubles(frame.V.X, frame.V.Y, frame.V.Z), Vector3R.FromDoubles(frame.Normal.X, frame.Normal.Y, frame.Normal.Z));

}
