using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0265 (phase P20b, TASK-0581): MakeIndependent gives an instance a shape of its own: the shape of the instance before the step. The
// distance of an extrude is the distance before the step too.
internal sealed class IndependentStep(MakeIndependentCommand make) : LaterStep(make)
{
    public override IReadOnlyList<Guid> Operands => [make.BodyId];

    public override IReadOnlyList<Guid> Names => [];

    public override IReadOnlyDictionary<string, double>? Sizes => null;

    public override Command? Resized(Command size) => null;

    public override IEnumerable<Guid> Copies => [];

    public override Guid? Source => null;

    public override bool Freezes => true;

    // Item 2: the new body keeps the placement of the instance.
    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (make.BodyId, BodyPlacement.Identity);

    public override ChainPart Chain => ChainPart.Ends;

    public override StepMove? Move => null;

    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => null;

    public override bool Turns(Guid operand) => false;

    public override CutMass.Removal? Removal => null;

    // ADR-0609 item 7: the solid of the state before the step. An edit changes nothing in that state, so the step never changes.
    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (frozen, _, failure) = run.Frozen(key, make, Before(run.After)).Evaluate(make.BodyId);
        return failure is null ? (frozen, false, null) : (handle, false, failure);
    }

    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle) => KernelProjection.Solid(Before(walk), make.BodyId);

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle) => KernelProjection.CurvesOf(Before(walk), make.BodyId);

    // ADR-0617 item 4: a mirror is no move, and the hollow step reads this map as a move. So the shape of a mirrored copy has no map.
    public override KernelProjection.Placement? Placed(FeatureGraph graph)
        => graph.Before(graph.Order(make.CommandId)) is var before && before.Place(make.BodyId)?.Mirror is null ? KernelProjection.PlacedOf(before, make.BodyId) : null;

    // Item 2: the state before the step. R-0103 (ADR-0286, TASK-0634): the sketches and the frames of the datums at the step, which the bus
    // froze; a log with no Document has no frozen state and reads them as they are now. An origin plane does not move.
    private KernelWalk Before(KernelWalk walk)
    {
        var before = walk.Graph.Before(walk.Graph.Order(make.CommandId));
        var frozen = walk.Graph.Frozen(make.CommandId);
        return walk with
        {
            Graph = before,
            State = extrude => walk.State(extrude) with
            {
                Distance = before.Distance(extrude),
                Sketch = frozen is not null && frozen.Sketches.TryGetValue(extrude.SketchId, out var sketch) ? sketch : walk.State(extrude).Sketch,
            },
            FrameOf = frozen is null ? walk.FrameOf : id => DatumResolver.OriginPlane(id) ?? (frozen.Frames.TryGetValue(id, out var frame) ? frame : walk.FrameOf(id)),
        };
    }
}
