using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0607 (row B4.1, TASK-1210): a box or a cylinder with a space and walls. The two solids come from the first command of the body with its size in
// effect, so the walls keep their thickness when the size changes.
internal sealed class HollowStep(HollowBodyCommand hollow) : LaterStep(hollow)
{
    private bool KeepsInside => hollow.Keep == HollowBodyCommand.Inside;

    public override IReadOnlyList<Guid> Operands => [hollow.BodyId];

    public override IEnumerable<Guid> Copies => [];

    public override Guid? Source => null;

    public override bool Freezes => false;

    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (hollow.BodyId, BodyPlacement.Identity);

    public override ChainPart Chain => ChainPart.Cuts;

    public override StepMove? Move => null;

    // Item 3: when the body becomes the space, each of its faces that stays is a wall of that space.
    public override bool Turns(Guid operand) => KeepsInside;

    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => PlanarBoolean.Subtract;

    // Item 7: the two solids again from the size after the edit, with each check of the command.
    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (_, changed, failure) = run.Evaluate(hollow.BodyId);
        if (failure is not null)
            return (handle, false, failure);
        if (!changed)
            return (handle, false, null);
        if (run.Backend.TryGet<ISolidMeshOps>() is not { } mesh || run.Backend.TryGet<IBooleanOps>() is not { } boolean)
            return (handle, false, "the active backend does not implement ISolidMeshOps and IBooleanOps");
        var (shape, _, message) = HollowShape.Of(hollow, KernelProjection.PlacedOf(run.After.Graph, hollow.BodyId));
        return shape is null
            ? (handle, false, $"the HollowBody '{handle}': {message}")
            : Regeneration.Solids.Call(handle, key, () => shape.Run(mesh, boolean, key));
    }

    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (shape, _, message) = Shape(walk.Graph);
        if (shape is null)
            return (null, $"The HollowBody '{hollow.CommandId}': {message}");
        var result = KernelProjection.Boolean(walk.Document, hollow, shape.Outer, shape.Cutter);
        return result is null ? (null, $"The HollowBody '{hollow.CommandId}' leaves no solid in the owned kernel.") : (result, null);
    }

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
        => Shape(walk.Graph).Shape?.Round is { } round ? new() { [round.OuterTag] = round.Outer, [round.InnerTag] = round.Inner } : [];

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    // Item 8: the space of a cylinder is a cylinder on the same axis. The faces of a box are flat, and the solid of the kernel is exact.
    public override CutMass.Removal? Removal => new(
        document => Shape(FeatureGraph.Of(document)).Shape?.Round is not null,
        (_, graph) => Shape(graph).Shape?.Round is { } round ? Tool(graph, round.InnerTag, round.Inner) : null,
        First: KeepsInside ? (_, graph) => Shape(graph).Shape?.Round is { } round ? Tool(graph, round.OuterTag, round.Outer) : null : null);

    // A curve of the shape in the Document, with the placement of the body at the step.
    private CutMass.Tool Tool(FeatureGraph graph, FaceTag side, SideCurve curve)
    {
        var placement = graph.Placement(hollow.BodyId, graph.Order(hollow.CommandId));
        return new CutMass.Tool(Placements.Point(placement, curve.Base), Placements.Direction(placement, curve.Axis), curve.Radius, CutMass.Kind.Cylinder, side.Feature, side);
    }

    private (HollowShape? Shape, string? Code, string? Message) Shape(FeatureGraph graph) => HollowShape.Of(hollow, KernelProjection.PlacedOf(graph, hollow.BodyId));
}
