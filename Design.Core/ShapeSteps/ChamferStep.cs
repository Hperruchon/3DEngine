using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0301 (row B3.1, TASK-0662): a flat chamfer on edges of one body. Its tools come from the solid of the body, so the cut follows a face
// that a rebuild moves.
internal sealed class ChamferStep(ChamferEdgesCommand chamfer) : LaterStep(chamfer)
{
    public override IReadOnlyList<Guid> Operands => [chamfer.BodyId];

    public override IEnumerable<Guid> Copies => [];

    public override Guid? Source => null;

    public override bool Freezes => false;

    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (chamfer.BodyId, BodyPlacement.Identity);

    public override ChainPart Chain => ChainPart.Cuts;

    public override StepMove? Move => null;

    public override bool Turns(Guid operand) => false;

    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => PlanarBoolean.Subtract;

    // Item 8: the step reads the edges and their law again in the state after the edit.
    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (source, changed, failure) = run.Evaluate(chamfer.BodyId);
        if (failure is not null)
            return (handle, false, failure);
        if (!changed)
            return (handle, false, null);
        if (run.Backend.TryGet<IExtrudeOps>() is not { } extrude || run.Backend.TryGet<IBooleanOps>() is not { } boolean)
            return (handle, false, "the active backend does not implement IExtrudeOps and IBooleanOps");
        var (body, reason) = run.Kernel(chamfer.BodyId);
        if (body is null)
            return (handle, false, $"the ChamferEdges '{handle}': {reason}");
        var (edges, _, message) = FlatCut.Edges(chamfer, body, KernelProjection.CurvesOf(run.After, chamfer.BodyId).ContainsKey);
        return edges is null
            ? (handle, false, $"the ChamferEdges '{handle}': {message}")
            : Regeneration.Solids.Call(handle, key, () => FlatCut.Run(extrude, boolean, source, key, edges, chamfer.Size));
    }

    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (body, reason) = KernelProjection.Solid(walk, chamfer.BodyId);
        if (body is null)
            return (null, reason);
        var (edges, _, message) = FlatCut.Edges(chamfer, body, curved: null);
        if (edges is null)
            return (null, $"The ChamferEdges '{chamfer.CommandId}': {message}");
        var result = KernelProjection.Boolean(walk.Document, chamfer, body, FlatCut.Tool(chamfer, edges));
        return result is null ? (null, $"The ChamferEdges '{chamfer.CommandId}' leaves no solid in the owned kernel.") : (result, null);
    }

    // The faces of the cut are flat, so the curves are those of the body.
    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle) => KernelProjection.CurvesOf(walk, chamfer.BodyId);

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    public override CutMass.Removal? Removal => null;
}
