using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// A step that moves one body: a Translate or a Rotate.
internal abstract class MoveStep(Command command, Guid body) : LaterStep(command)
{
    public sealed override IReadOnlyList<Guid> Operands => [body];

    public sealed override IReadOnlyList<Guid> Names => [];

    public sealed override IReadOnlyDictionary<string, double>? Sizes => null;

    public sealed override Command? Resized(Command size) => null;

    public sealed override IEnumerable<Guid> Copies => [];

    public sealed override Guid? Source => null;

    public sealed override bool Freezes => false;

    // ADR-0191 item 6: the move goes into the shape, so the result starts at the identity.
    public sealed override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (null, BodyPlacement.Identity);

    public sealed override ChainPart Chain => ChainPart.Moves;

    public sealed override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => null;

    public sealed override bool Turns(Guid operand) => false;

    public sealed override CutMass.Removal? Removal => null;

    // The call of the backend for the step.
    protected abstract void Run(ITransformOps ops, BodyHandle result, BodyHandle source);

    // ADR-0039 item 3 and ADR-0112 item 6 (TASK-0335): a move with a changed operand runs again.
    public sealed override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (source, sourceChanged, failure) = run.Evaluate(body);
        if (failure is not null)
            return (handle, false, failure);
        if (!sourceChanged)
            return (handle, false, null);
        if (!Move!.Known)
            return (handle, false, $"the {Command.Name} '{handle}' has a quaternion that gives no turn");
        if (run.Backend.TryGet<ITransformOps>() is not { } ops)
            return (handle, false, "the active backend does not implement ITransformOps");
        // ADR-0191 item 6 (TASK-0474): the shape of the operand in its place at the step, as the command moved it.
        var placement = run.PlacementAt(body, Command);
        return Regeneration.Solids.Call(handle, key, () => Run(ops, new BodyHandle(key), new BodyHandle(Placements.Placed(ops, source, placement, Placements.OperandKey(key, body)))));
    }

    // The move applies in a method of its own after the recursive call, so the frame of the walk stays small.
    public sealed override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        if (!Move!.Known)
            return (null, $"The {Command.Name} '{Command.CommandId}' has a quaternion that gives no turn.");
        var (solid, reason) = KernelProjection.Solid(walk, body);
        return (solid is null ? null : Applied(walk.Graph, solid), reason);
    }

    private KernelSolid Applied(FeatureGraph graph, KernelSolid solid) => Move!.Apply(Placements.Apply(KernelProjection.AtStep(graph, body, this), solid));

    public sealed override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
        => Move is { Known: true } move
            ? KernelProjection.Moved(KernelProjection.CurvesOf(walk, body), KernelProjection.AtStep(walk.Graph, body, this))
                .ToDictionary(entry => entry.Key, entry => entry.Value with { Base = move.Point(entry.Value.Base), Axis = move.Direction(entry.Value.Axis) })
            : [];

    public sealed override KernelProjection.Placement? Placed(FeatureGraph graph) => After(graph, KernelProjection.PlacedOf(graph, body));

    // The map of the body with this move after it.
    internal KernelProjection.Placement? After(FeatureGraph graph, KernelProjection.Placement? before)
        => Move is { Known: true } move && KernelProjection.Compose(before, KernelProjection.AtStep(graph, body, this)) is { } map
            ? map with { X = move.Direction(map.X), Y = move.Direction(map.Y), Z = move.Direction(map.Z), Offset = move.Point(map.Offset) }
            : null;
}

internal sealed class TranslateStep(TranslateCommand translate) : MoveStep(translate, translate.BodyId)
{
    public override StepMove? Move => new(translate);

    protected override void Run(ITransformOps ops, BodyHandle result, BodyHandle source) => ops.Translate(result, source, translate.Dx, translate.Dy, translate.Dz);
}

internal sealed class RotateStep(RotateCommand rotate) : MoveStep(rotate, rotate.BodyId)
{
    public override StepMove? Move => new(rotate);

    protected override void Run(ITransformOps ops, BodyHandle result, BodyHandle source) => ops.Rotate(result, source, RotateCommandHandler.Turn(rotate)!.Value);
}
