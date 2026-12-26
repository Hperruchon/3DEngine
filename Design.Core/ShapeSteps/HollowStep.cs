using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0607 (row B4.1, TASK-1210) and ADR-0608 (row B4.2, TASK-1211): a box, a cylinder or an extrude with a space and walls. The two solids come from the first command of the body with its size in
// effect, so the walls keep their thickness when the size changes.
internal sealed class HollowStep(HollowBodyCommand hollow) : LaterStep(hollow)
{
    public HollowBodyCommand Values => hollow;

    private bool KeepsInside => hollow.Keep == HollowBodyCommand.Inside;

    public override IReadOnlyList<Guid> Operands => [hollow.BodyId];

    // The open faces are elements of the first command of the body, which no RemoveFeature takes out.
    public override IReadOnlyList<Guid> Names => [];

    // ADR-0314 item 2: the values in effect, with the names of the parameters of SetHollow.
    public override IReadOnlyDictionary<string, double>? Sizes => new Dictionary<string, double> { ["thickness"] = hollow.Thickness };

    public IReadOnlyDictionary<string, string> Words => new Dictionary<string, string> { ["openFaces"] = hollow.OpenFaces, ["keep"] = hollow.Keep };

    public override Command? Resized(Command size)
        => size is not SetHollowCommand set ? null : hollow with { Thickness = set.Thickness, OpenFaces = set.OpenFaces, Keep = set.Keep };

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
        if (!changed && !run.HasNewSize(handle))
            return (handle, false, null);
        var (shape, _, message) = HollowShape.Of(hollow, run.After);
        if (shape is null)
            return (handle, false, $"the HollowBody '{handle}': {message}");
        var (calls, missing) = shape.Calls(run.Backend);
        return calls is null ? (handle, false, missing) : Regeneration.Solids.Call(handle, key, () => calls(key));
    }

    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (shape, _, message) = HollowShape.Of(hollow, walk);
        if (shape is null)
            return (null, $"The HollowBody '{hollow.CommandId}': {message}");
        var result = shape.Solid(walk.Document, hollow);
        return result is null ? (null, $"The HollowBody '{hollow.CommandId}' leaves no solid in the owned kernel.") : (result, null);
    }

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
        => HollowShape.Of(hollow, walk).Shape?.Curves() ?? [];

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    // ADR-0608 item 6: a contour and a body with rounds have a closed form of the whole hollow. Item 8: the space of a cylinder is a cylinder on the same axis. The faces of a box are flat, and the solid of the kernel is exact.
    public override CutMass.Removal? Removal => new(
        document => Shape(document) is { } shape && (shape.Bar is not null || shape.Whole() is not null),
        (document, graph) => Shape(document)?.Bar is { } bar ? Tool(graph, bar.InnerTag, bar.Inner) : null,
        First: KeepsInside ? (document, graph) => Shape(document)?.Bar is { } bar ? Tool(graph, bar.OuterTag, bar.Outer) : null : null,
        Whole: (document, graph) => Shape(document)?.Whole() is var (volume, centre) ? (volume, Placements.Point(graph.Placement(hollow.BodyId, graph.Order(hollow.CommandId)), centre)) : null);

    // A curve of the shape in the Document, with the placement of the body at the step.
    private CutMass.Tool Tool(FeatureGraph graph, FaceTag side, SideCurve curve)
    {
        var placement = graph.Placement(hollow.BodyId, graph.Order(hollow.CommandId));
        return new CutMass.Tool(Placements.Point(placement, curve.Base), Placements.Direction(placement, curve.Axis), curve.Radius, CutMass.Kind.Cylinder, side.Feature, side);
    }

    private HollowShape? Shape(Document document) => HollowShape.Of(hollow, KernelWalk.Of(document)).Shape;
}
