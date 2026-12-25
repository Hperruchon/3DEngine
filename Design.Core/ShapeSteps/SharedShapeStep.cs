using Design.Contracts;
using Design.Contracts.Making;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0262 item 1 (phase P20a, TASK-0578): a step that shows the shape of a source body in other places and consumes nothing: an instance or
// a pattern, and since ADR-0617 (row B6.6, TASK-1227) a mirrored copy. It has the shape, the curves and the map of the live end of the chain of its source.
internal abstract class SharedShapeStep(Command command, Guid source) : LaterStep(command)
{
    public sealed override IReadOnlyList<Guid> Operands => [];

    public sealed override IReadOnlyList<Guid> Names => [];

    public sealed override IReadOnlyDictionary<string, double>? Sizes => null;

    public sealed override Guid? Source => source;

    public sealed override bool Freezes => false;

    public sealed override ChainPart Chain => ChainPart.Ends;

    public sealed override StepMove? Move => null;

    public sealed override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => null;

    public sealed override bool Turns(Guid operand) => false;

    public sealed override CutMass.Removal? Removal => null;

    // An instance follows its source after the rebuild (InstanceFollow).
    // ADR-0609 item 7: a MakeIndependent step reads the shape of its instance, which is the shape of the source.
    // ADR-0617 item 4: or the mirrored shape of the source.
    public sealed override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (end, mirror, gone) = Shape(run.After.Graph, handle);
        if (end is not { } shown)
            return gone is null ? Unknown(handle) : (handle, false, gone);
        var (shape, changed, failure) = run.Evaluate(shown);
        if (mirror is null || failure is not null)
            return (shape, changed, failure);
        var (mirrored, reason) = Mirrors.Held(run.Backend, shape, mirror);
        return (mirrored, changed, reason);
    }

    public sealed override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (end, mirror, gone) = Shape(walk.Graph, handle);
        if (end is not { } shown)
            return (null, gone ?? $"The source '{source}' of the instance '{handle}' is gone (ADR-0262 item 4).");
        var (solid, reason) = KernelProjection.Solid(walk, shown);
        return (mirror is null ? solid : solid?.Mirror(Mirrors.Plane(mirror)), reason);
    }

    public sealed override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
    {
        var (end, mirror, _) = Shape(walk.Graph, handle);
        var curves = end is { } shown ? KernelProjection.CurvesOf(walk, shown) : [];
        return mirror is null ? curves : curves.ToDictionary(entry => entry.Key, entry => Mirrors.Curve(entry.Value, Mirrors.Plane(mirror)));
    }

    public sealed override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    // ADR-0617 item 4: the map of one copy, with its mirror.
    public KernelProjection.Placement? PlacedCopy(FeatureGraph graph, Guid handle)
    {
        var (end, mirror, _) = Shape(graph, handle);
        var map = end is { } shown ? KernelProjection.PlacedOf(graph, shown) : null;
        return mirror is null || map is null ? map : Mirrors.Map(map, Mirrors.Plane(mirror));
    }

    // ADR-0617 item 4: the live end of the chain of the body that gives the shape, and the mirror of the copy. The source of a copy can be a copy, whose
    // record names its own source, so the walk goes to the body with a shape. A mirror comes from the project at the step: a log with no project has
    // no entry for it, and the copy then has no shape instead of the wrong one.
    private (Guid? End, BodyDirection? Mirror, string? Reason) Shape(FeatureGraph graph, Guid handle)
    {
        var (shape, mirrored) = (source, this is MirrorCopyStep);
        while (graph.Step(shape) is SharedShapeStep { Source: { } next } copy)
            (shape, mirrored) = (next, mirrored || copy is MirrorCopyStep);
        var place = graph.Place(handle);
        return mirrored && place is null or { FromLog: true }
            ? (null, null, $"The mirror of the copy '{handle}' is not known without its project (ADR-0617 item 4).")
            : (KernelProjection.Source(graph, shape), place?.Mirror, null);
    }
}

internal sealed class InstanceStep(AddInstanceCommand add) : SharedShapeStep(add, add.SourceId)
{
    public override IEnumerable<Guid> Copies => [];

    public override Command? Resized(Command size) => null;

    // ADR-0262 item 2: an instance starts at the placement of its command.
    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (null, add.Placement);
}

internal sealed class PatternStep(AddPatternCommand pattern) : SharedShapeStep(pattern, pattern.SourceId)
{
    // ADR-0263 item 3: the identifier of each copy; a pattern with a refusal never enters the log.
    public override IEnumerable<Guid> Copies
        => PatternSteps.Refusal(pattern) is null
            ? Enumerable.Range(1, (int)((pattern.Count * (pattern.Kind == AddPatternCommand.Grid ? pattern.Count2!.Value : 1)) - 1)).Select(k => PatternSteps.Handle(pattern.CommandId, k))
            : [];

    public override Command? Resized(Command size) => null;

    // ADR-0263 item 3: a copy starts at the placement of PatternSteps, from the source at the step.
    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle)
        => (null, PatternSteps.Copies(pattern, list.BodyPlacement(pattern.SourceId, list.Order(pattern.CommandId))).First(copy => copy.Handle == handle).Placement);
}

// ADR-0617 item 3 (row B6.6, TASK-1227): the mirrored copy of a body. Its placement and its mirror are in the record of the project, because they come from
// the place of the body and of the plane at the step.
internal sealed class MirrorCopyStep(MirrorBodyCommand mirror) : SharedShapeStep(mirror, mirror.BodyId)
{
    public override IEnumerable<Guid> Copies => [];

    public override Command? Resized(Command size) => With(mirror, size);

    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (null, BodyPlacement.Identity);

    // Item 9: the mode and the plane in effect, with the names of the parameters.
    public static IReadOnlyDictionary<string, string> Words(MirrorBodyCommand mirror)
        => new[] { ("mode", mirror.Mode), ("plane", mirror.Plane), ("datumId", mirror.DatumId?.ToString()), ("featureId", mirror.FeatureId?.ToString()), ("element", mirror.Element), ("itemId", mirror.ItemId?.ToString()) }
            .Where(word => word.Item2 is not null).ToDictionary(word => word.Item1, word => word.Item2!, StringComparer.Ordinal);

    // Item 7: the mirror with the plane of a SetMirror. It keeps its body and its mode.
    public static MirrorBodyCommand? With(MirrorBodyCommand mirror, Command size) => size is not SetMirrorCommand set ? null : mirror with
    {
        Plane = set.Plane,
        DatumId = set.DatumId,
        FeatureId = set.FeatureId,
        Element = set.Element,
        ItemId = set.ItemId,
    };
}
