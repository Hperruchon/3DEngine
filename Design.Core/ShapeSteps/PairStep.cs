using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// A step that makes one body from two: a Subtract, a Union or an Intersect. The result is in the frame of the first body.
internal abstract class PairStep(Command command, Guid first, Guid second) : LaterStep(command)
{
    public sealed override IReadOnlyList<Guid> Operands => [first, second];

    public sealed override IReadOnlyList<Guid> Names => [];

    public sealed override IReadOnlyDictionary<string, double>? Sizes => null;

    public sealed override Command? Resized(Command size) => null;

    public sealed override IEnumerable<Guid> Copies => [];

    public sealed override Guid? Source => null;

    public sealed override bool Freezes => false;

    public sealed override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (first, BodyPlacement.Identity);

    public sealed override ChainPart Chain => ChainPart.Cuts;

    public sealed override StepMove? Move => null;

    // The call of the backend for the step.
    protected abstract void Run(IBooleanOps ops, BodyHandle result, BodyHandle a, BodyHandle b);

    // ADR-0039 item 3 and ADR-0181 item 7 (phase K16, TASK-0433): a boolean with a changed operand runs again.
    public sealed override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (a, firstChanged, firstFailure) = run.Evaluate(first);
        var (b, secondChanged, secondFailure) = run.Evaluate(second);
        if ((firstFailure ?? secondFailure) is { } failure)
            return (handle, false, failure);
        if (!firstChanged && !secondChanged)
            return (handle, false, null);
        if (run.Backend.TryGet<IBooleanOps>() is not { } ops)
            return (handle, false, "the active backend does not implement IBooleanOps");
        if (run.Second(key, this, b) is not { } placed)
            return (handle, false, "the active backend does not implement ITransformOps");
        return Regeneration.Solids.Call(handle, key, () => Run(ops, new BodyHandle(key), new BodyHandle(a), new BodyHandle(placed())));
    }

    // ADR-0181 item 5: the solid of the step from the solids of its two bodies. TASK-0454: the step takes its kept result, which the
    // command made.
    public sealed override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (a, firstReason) = KernelProjection.Solid(walk, first);
        if (a is null)
            return (null, firstReason);
        var (b, secondReason) = Second(walk);
        if (b is null)
            return (null, secondReason);
        var result = KernelProjection.Boolean(walk.Document, Command, a, b);
        return result is null ? (null, $"The {Command.Name} '{Command.CommandId}' leaves no solid in the owned kernel.") : (result, null);
    }

    // The solid of the second body in the frame of the first.
    protected (KernelSolid? Solid, string? Reason) Second(KernelWalk walk)
    {
        var (solid, reason) = KernelProjection.Solid(walk, second);
        return solid is null ? (null, reason) : (Placements.Apply(KernelProjection.AtStep(walk.Graph, second, this), solid), null);
    }

    // ADR-0181 item 6: the step keeps the curves of the two bodies, as it keeps their tags.
    public sealed override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
    {
        var curves = KernelProjection.CurvesOf(walk, first);
        foreach (var (tag, curve) in KernelProjection.Moved(KernelProjection.CurvesOf(walk, second), KernelProjection.AtStep(walk.Graph, second, this)))
            curves.TryAdd(tag, curve);
        return curves;
    }

    // The faces of the body are then not the whole faces of one command.
    public sealed override KernelProjection.Placement? Placed(FeatureGraph graph) => null;
}

internal sealed class SubtractStep(SubtractCommand subtract) : PairStep(subtract, subtract.MinuendBodyId, subtract.SubtrahendBodyId), IZoneStep
{
    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => PlanarBoolean.Subtract;

    public (KernelSolid? Tool, string? Reason) ToolOn(KernelWalk walk, KernelSolid before) => Second(walk);

    public override bool Turns(Guid operand) => operand == subtract.SubtrahendBodyId;

    public override CutMass.Removal? Removal => new(
        document => CutMass.ToolOf(document, subtract.SubtrahendBodyId) is not null,
        (document, _) => CutMass.ToolOf(document, subtract.SubtrahendBodyId));

    protected override void Run(IBooleanOps ops, BodyHandle result, BodyHandle a, BodyHandle b) => ops.Subtract(result, a, b);
}

internal sealed class UnionStep(UnionCommand union) : PairStep(union, union.FirstBodyId, union.SecondBodyId), IZoneStep
{
    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => PlanarBoolean.Union;

    public (KernelSolid? Tool, string? Reason) ToolOn(KernelWalk walk, KernelSolid before) => Second(walk);

    public override bool Turns(Guid operand) => false;

    public override CutMass.Removal? Removal => null;

    protected override void Run(IBooleanOps ops, BodyHandle result, BodyHandle a, BodyHandle b) => ops.Union(result, a, b);
}

internal sealed class IntersectStep(IntersectCommand intersect) : PairStep(intersect, intersect.FirstBodyId, intersect.SecondBodyId)
{
    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => PlanarBoolean.Intersect;

    public override bool Turns(Guid operand) => false;

    public override CutMass.Removal? Removal => null;

    protected override void Run(IBooleanOps ops, BodyHandle result, BodyHandle a, BodyHandle b) => ops.Intersect(result, a, b);
}
