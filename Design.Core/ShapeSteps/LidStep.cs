using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0616 item 4 (row B5.2, TASK-1225): the lid of a CutForLid. The step consumes no body: it reads the cut, so the lid is a body of its own that
// is made again when the cut or its box changes.
internal sealed class LidStep(CreateLidCommand lid) : LaterStep(lid)
{
    public Guid Cut => lid.CutId;

    public override IReadOnlyList<Guid> Operands => [];

    // The lid needs the cut, so no RemoveFeature takes it out.
    public override IReadOnlyList<Guid> Names => [lid.CutId];

    public override IReadOnlyDictionary<string, double>? Sizes => null;

    public override Command? Resized(Command size) => null;

    public override IEnumerable<Guid> Copies => [];

    public override Guid? Source => null;

    public override bool Freezes => false;

    // The lid starts where the box is at the step. The step was refused when the box had no such body.
    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle)
        => (LidShape.BoxOf(list, lid.CutId, list.Order(lid.CommandId)) ?? lid.CutId, BodyPlacement.Identity);

    public override ChainPart Chain => ChainPart.Ends;

    public override StepMove? Move => null;

    public override bool Turns(Guid operand) => false;

    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => null;

    // The solid of the handle can come from an earlier size of the box, so each rebuild makes the plate again.
    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (shape, message) = Shape(run.After.Graph);
        if (shape is null)
            return (handle, false, $"the CreateLid '{handle}': {message}");
        var (calls, missing) = shape.PlateCalls(run.Backend);
        return calls is null ? (handle, false, missing) : Regeneration.Solids.Call(handle, key, () => calls(key));
    }

    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (shape, message) = Shape(walk.Graph);
        return shape is null ? (null, $"The CreateLid '{lid.CommandId}': {message}")
            : shape.Plate(lid.CommandId) is { } plate ? (plate, null)
            : (null, $"The CreateLid '{lid.CommandId}' leaves no solid in the owned kernel.");
    }

    private (LidShape? Shape, string? Message) Shape(FeatureGraph graph)
    {
        if (graph.Step(lid.CutId)?.LidCut is not { } cut)
            return (null, $"no CutForLid in effect has the id '{lid.CutId}'.");
        var (shape, _, message) = LidShape.Of(cut, graph);
        return (shape, message);
    }

    // ADR-0618 item 2: the round end of each slit, and no curve for a lid with no catch.
    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
        => Shape(walk.Graph).Shape is { Arms: { } arms, Placed: var placed }
            ? arms.Rounds().ToDictionary(
                round => new FaceTag(lid.CommandId, round.Element),
                round => round.Curve with { Base = placed.Point(round.Curve.Base), Axis = placed.Direction(round.Curve.Axis) })
            : [];

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    public override CutMass.Removal? Removal => null;
}
