using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0262 item 1 (phase P20a, TASK-0578): a step that shows the shape of a source body in other places and consumes nothing: an instance or
// a pattern. It has the shape, the curves and the map of the live end of the chain of its source.
internal abstract class SharedShapeStep(Command command, Guid source) : LaterStep(command)
{
    public sealed override IReadOnlyList<Guid> Operands => [];

    public sealed override IReadOnlyList<Guid> Names => [];

    public sealed override IReadOnlyDictionary<string, double>? Sizes => null;

    public sealed override Command? Resized(Command size) => null;

    public sealed override Guid? Source => source;

    public sealed override bool Freezes => false;

    public sealed override ChainPart Chain => ChainPart.Ends;

    public sealed override StepMove? Move => null;

    public sealed override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => null;

    public sealed override bool Turns(Guid operand) => false;

    public sealed override CutMass.Removal? Removal => null;

    // An instance follows its source after the rebuild (InstanceFollow).
    // ADR-0609 item 7: a MakeIndependent step reads the shape of its instance, which is the shape of the source.
    public sealed override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
        => KernelProjection.Source(run.After.Graph, source) is { } end ? run.Evaluate(end) : Unknown(handle);

    public sealed override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
        => KernelProjection.Source(walk.Graph, source) is { } end
            ? KernelProjection.Solid(walk, end)
            : (null, $"The source '{source}' of the instance '{handle}' is gone (ADR-0262 item 4).");

    public sealed override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
        => KernelProjection.Source(walk.Graph, source) is { } end ? KernelProjection.CurvesOf(walk, end) : [];

    public sealed override KernelProjection.Placement? Placed(FeatureGraph graph)
        => KernelProjection.Source(graph, source) is { } end ? KernelProjection.PlacedOf(graph, end) : null;
}

internal sealed class InstanceStep(AddInstanceCommand add) : SharedShapeStep(add, add.SourceId)
{
    public override IEnumerable<Guid> Copies => [];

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

    // ADR-0263 item 3: a copy starts at the placement of PatternSteps, from the source at the step.
    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle)
        => (null, PatternSteps.Copies(pattern, list.BodyPlacement(pattern.SourceId, list.Order(pattern.CommandId))).First(copy => copy.Handle == handle).Placement);
}
