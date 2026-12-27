using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Exact;
using Design.Core.Features;
using Design.Core.Sketch;
using Design.Core.ShapeSteps;
using Design.Kernel;

namespace Design.Core.Queries;

// ADR-0618 item 6 (row B5.5, TASK-1229): one hook that bends past its bump on the way. Touch is the length of the way before the hook touches the
// bump, and Overlap is how deep the drawn hook and the drawn bump go into each other, both in millimetres. The check of the arms reads the two.
public sealed record CatchTouch(Guid LidId, Guid BoxId, double Touch, double Overlap);

// ADR-0618 item 6 (row B5.5, TASK-1229): a lid with a catch and its box, both live in the Document. The lid moves against the box without its bumps, with
// its slits full. Then each hook is measured against its bump alone. Each solid is in the frame of its body, so it moves with the placement of the body.
internal sealed class LidCatch
{
    // The deepest overlap that the arms take: the case of the box 1 gives 1.125 mm. The margin is for the rounding of the doubles.
    private const double Deepest = 1.125 + 1e-9;

    // The largest sine between two directions that are the same.
    private const double Straight = 1e-9;

    private static readonly int[] Sides = [1, -1];

    private readonly LidShape _shape;
    private readonly LidArms _arms;
    private readonly Side _lid;
    private readonly Side _box;
    private (bool Known, Parts? Value) _made;

    private LidCatch(LidShape shape, LidArms arms, Side lid, Side box) => (_shape, _arms, _lid, _box) = (shape, arms, lid, box);

    public Guid LidId => _lid.Body;

    public Guid BoxId => _box.Body;

    // One of the two bodies: its solid, the map from the frame of the box before its moves to the frame of the body, and if another step cut it or
    // added to it.
    private sealed record Side(Guid Body, KernelSolid Solid, KernelProjection.Placement Placed, bool Changed);

    // Where a body comes from: the cut, the lid when the body is one, and the values of Side.
    private sealed record Origin(Guid Cut, Guid? Lid, LidShape Shape, KernelProjection.Placement Placed, bool Changed);

    // Full is the lid with its slits filled, Less is Full less one hook, Bare is the box less its two bumps. A hook or a bump is null when another
    // step took it away.
    public sealed record Parts(KernelSolid Full, KernelSolid?[] Less, KernelSolid?[] Hooks, KernelSolid Bare, KernelSolid?[] Bumps)
    {
        // What stops the lid against the box: all of it but a hook against its own bump.
        public IEnumerable<(KernelSolid Lid, KernelSolid Box)> Pairs()
        {
            yield return (Full, Bare);
            for (var i = 0; i < Bumps.Length; i++)
            {
                if (Less[i] is { } rest && Bumps[i] is { } bump)
                    yield return (rest, bump);
            }
        }
    }

    // Each pair of a lid with a catch and its box among the bodies. The booleans come later, because a query calls this in the serial section.
    public static IReadOnlyList<LidCatch> Of(Document document, IEnumerable<BodyRecord> bodies)
    {
        var graph = FeatureGraph.Of(document);
        var found = bodies.Select(body => (Body: body, From: Follow(graph, body.Handle.Id))).Where(item => item.From is not null).ToList();
        Side? Own((BodyRecord Body, Origin? From) item)
            => KernelProjection.OfRecord(document, item.Body, local: true).Solid is { } solid ? new(item.Body.Handle.Id, solid, item.From!.Placed, item.From.Changed) : null;
        var catches = new List<LidCatch>();
        foreach (var lid in found.Where(item => item.From!.Lid is not null))
        {
            var box = found.Find(item => item.From!.Lid is null && item.From.Cut == lid.From!.Cut);
            if (box.Body is not null && Own(lid) is { } plate && Own(box) is { } own)
                catches.Add(new LidCatch(lid.From!.Shape, lid.From.Shape.Arms!, plate, own));
        }

        return catches;
    }

    // ADR-0859 item 6: true for two bodies that both come from one cut of a lid with a catch, through each kind of step. Their overlap keeps the word of
    // ADR-0618, also when a later step stops the arms.
    public static Func<Guid, Guid, bool> SameCut(Document document, IEnumerable<Guid> bodies)
    {
        var graph = FeatureGraph.Of(document);
        var cuts = bodies.Distinct().ToDictionary(body => body, body =>
        {
            var (found, seen, next) = (new HashSet<Guid>(), new HashSet<Guid>(), new Stack<Guid>([body]));
            while (next.TryPop(out var handle))
            {
                if (!seen.Add(handle) || graph.Step(handle) is not { } step)
                    continue;
                if (step.LidCut is { } cut && LidShape.Of(cut, graph).Shape is { Arms: not null })
                    found.Add(cut.CommandId);
                foreach (var before in (Guid?[])[step.Skips, step.CutOfLid, .. step.Operands])
                {
                    if (before is { } one)
                        next.Push(one);
                }
            }

            return found;
        });
        return (a, b) => cuts[a].Overlaps(cuts[b]);
    }

    // The way back from a body to the cut, through moves and through steps that keep the frame of the body, or null.
    private static Origin? Follow(FeatureGraph graph, Guid handle) => DeepWalk.Step((graph, handle), static at => Back(at.graph, at.handle));

    private static Origin? Back(FeatureGraph graph, Guid handle)
    {
        if (graph.Step(handle) is not { } step)
            return null;
        if (step.Skips is { } same)
            return Follow(graph, same);
        if ((step.CutOfLid is { } closed ? graph.Step(closed) : step)?.LidCut is { } cut)
            return LidShape.Of(cut, graph).Shape is { Arms: not null } shape ? new(cut.CommandId, step.CutOfLid is null ? null : step.Command.CommandId, shape, shape.Placed, false) : null;
        if (step.Move is not null)
            return Follow(graph, step.Operands[0]) is { } before && step.Moved(graph, before.Placed) is { } after ? before with { Placed = after } : null;
        return step.Chain == ChainPart.Cuts && Follow(graph, step.Operands[0]) is { } origin ? origin with { Changed = true } : null;
    }

    // The parts of the two bodies, or null when another step added a part to the arms or to their slits, which stops them.
    public Parts? Made(CancellationToken ct)
    {
        if (!_made.Known)
            _made = (true, Make(ct));
        return _made.Value;
    }

    private Parts? Make(CancellationToken ct)
    {
        KernelSolid OnLid(KernelSolid solid) => HollowShape.Moved(solid, _lid.Placed);
        KernelSolid OnBox(KernelSolid solid) => HollowShape.Moved(solid, _box.Placed);
        KernelSolid? Tiles(KernelSolid? solid) => solid?.JoinedTiles(ct);
        KernelSolid? Shared(KernelSolid solid, KernelSolid cell) => PlanarBoolean.Intersect(solid, cell, ct) is { } part && !LengthTolerance.IsRounding(part) ? Tiles(part) : null;
        if (_lid.Changed)
        {
            if (_shape.Drawn(LidId) is not { } drawn)
                return null;
            foreach (var side in Sides)
            {
                if (PlanarBoolean.Intersect(_lid.Solid, OnLid(_arms.ArmZone(side)), ct) is { } arms && PlanarBoolean.Subtract(arms, OnLid(drawn), ct) is { } added && !LengthTolerance.IsRounding(added))
                    return null;
            }
        }

        KernelSolid? full = _lid.Solid;
        foreach (var part in Sides.SelectMany(_arms.Fill))
            full = full is null ? null : PlanarBoolean.Union(full, OnLid(part));
        var cells = Sides.Select(side => OnBox(_arms.Bump(side))).ToArray();
        var bare = cells.Aggregate((KernelSolid?)_box.Solid, (left, cell) => left is null ? null : PlanarBoolean.Subtract(left, cell, ct));
        if (Tiles(full) is not { } whole || Tiles(bare) is not { } box)
            return null;
        var hooks = Sides.Select(side => OnLid(_arms.HookCell(side))).ToArray();
        return new(
            whole,
            [.. hooks.Select(cell => Tiles(PlanarBoolean.Subtract(whole, cell, ct)))],
            [.. hooks.Select(cell => Shared(_lid.Solid, cell))],
            box,
            [.. cells.Select(cell => Shared(_box.Solid, cell))]);
    }

    // ADR-0814 item 5 (row B5.6, TASK-1639): the way of the lid out of its box, in the frame of the project.
    public Vector3R Out(BodyPlacement lid) => Turned(lid, _lid, _arms.Along);

    // True when the way of the lid out of its box is along the direction n of the Document.
    public bool IsAlong(BodyPlacement lid, Vector3R n) => Same(Turned(lid, _lid, _arms.Along), n, both: true);

    // The touches of the hooks when the catch lets the lid go past the bumps, or null when the overlap of the two bodies is a fault. The placements are the
    // ones at the start of the way, n goes with the body that moves, and beside are
    // the bodies that can hold an arm. Fixed is true for a body that goes with the lid.
    public IReadOnlyList<CatchTouch>? Touches(
        BodyPlacement lid, BodyPlacement box, bool lidMoves, Vector3R n, Rational span, IEnumerable<(KernelSolid Solid, bool Fixed)> beside, CancellationToken ct)
    {
        if (!IsAlong(lid, n) || !Same(Turned(lid, _lid, _arms.Along), Turned(box, _box, _arms.Along)) || !Same(Turned(lid, _lid, _arms.Across(1)), Turned(box, _box, _arms.Across(1))) || Made(ct) is not { } parts)
            return null;
        var touches = new List<CatchTouch>();
        var others = beside.ToList();
        for (var i = 0; i < Sides.Length; i++)
        {
            var places = new[] { false, true }.Select(touched => _arms.Place(Sides[i], touched).Select(cell => Placements.Apply(lid, HollowShape.Moved(cell, _lid.Placed))).ToList()).ToList();
            if (others.Exists(other => places[other.Fixed ? 1 : 0].Exists(place => Share(place, other.Solid, ct))))
                return null;
            if (parts.Hooks[i] is not { } ownHook || parts.Bumps[i] is not { } ownBump)
                continue;
            var (hook, bump) = (Placements.Apply(lid, ownHook), Placements.Apply(box, ownBump));
            var way = n * span;
            if (Share(hook, bump, ct) || (lidMoves ? Share(hook.Translate(way), bump, ct) : Share(hook, bump.Translate(way), ct)))
                return null;
            var side = Turned(box, _box, _arms.Across(Sides[i]));
            Rational Along(Vector3R corner) => side.Dot(corner);
            var depth = (hook.Polygons.SelectMany(polygon => polygon.Vertices).Max(Along) - bump.Polygons.SelectMany(polygon => polygon.Vertices).Min(Along)).ToDouble() / Math.Sqrt(side.Dot(side).ToDouble());
            if (!(depth <= Deepest))
                return null;
            if (depth > 0 && (lidMoves ? ExactSweep.First(hook, bump, n, span, ct) : ExactSweep.First(bump, hook, n, span, ct)) is { } touch)
                touches.Add(new(LidId, BoxId, touch.ToDouble() * Math.Sqrt(n.Dot(n).ToDouble()), depth));
        }

        return touches;
    }

    private static Vector3R Turned(BodyPlacement placement, Side side, Vector3R direction) => Placements.Direction(placement, side.Placed.Direction(direction));

    private static bool Same(Vector3R a, Vector3R b, bool both = false)
    {
        var cross = a.Cross(b);
        var length = Math.Sqrt(a.Dot(a).ToDouble() * b.Dot(b).ToDouble());
        return length > 0 && Math.Sqrt(cross.Dot(cross).ToDouble()) <= Straight * length && (both || a.Dot(b).Sign > 0);
    }

    private static bool Share(KernelSolid a, KernelSolid b, CancellationToken ct) => PlanarBoolean.Intersect(a, b, ct) is { } shared && !LengthTolerance.IsRounding(shared);
}
