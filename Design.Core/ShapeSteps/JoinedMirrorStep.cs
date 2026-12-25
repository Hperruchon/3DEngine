using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0617 item 5 (row B6.6, TASK-1227): the mirror that joins the two halves in one body. The half comes from the solid of the body, so it follows a
// new size and a later hole of the half.
internal sealed class JoinedMirrorStep(MirrorBodyCommand mirror) : LaterStep(mirror)
{
    public override IReadOnlyList<Guid> Operands => [mirror.BodyId];

    public override IReadOnlyList<Guid> Names => mirror.FeatureId is { } face ? [face] : [];

    public override IReadOnlyDictionary<string, double>? Sizes => null;

    public override Command? Resized(Command size) => MirrorCopyStep.With(mirror, size);

    public override IEnumerable<Guid> Copies => [];

    public override Guid? Source => null;

    public override bool Freezes => false;

    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (mirror.BodyId, BodyPlacement.Identity);

    // The half can cover the face on the plane, so the step can remove a face, as a union does.
    public override ChainPart Chain => ChainPart.Cuts;

    public override StepMove? Move => null;

    public override bool Turns(Guid operand) => false;

    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => PlanarBoolean.Union;

    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (source, changed, failure) = run.Evaluate(mirror.BodyId);
        if (failure is not null)
            return (handle, false, failure);
        if (!changed && !run.HasNewSize(handle))
            return (handle, false, null);
        if (run.Backend.TryGet<ISolidMeshOps>() is not { } mesh || run.Backend.TryGet<IBooleanOps>() is not { } boolean || run.Backend.TryGet<ITessellationOps>() is not { } triangles)
            return (handle, false, "the active backend does not implement ISolidMeshOps, ITessellationOps and IBooleanOps");
        var (body, reason) = run.Kernel(mirror.BodyId);
        if (body is null)
            return (handle, false, $"the MirrorBody '{handle}': {reason}");
        var (half, _, _, message) = JoinedMirror.Made(mirror, body, run.After, run.PlacementAt(mirror.BodyId, mirror));
        return half is null
            ? (handle, false, $"the MirrorBody '{handle}': {message}")
            : Regeneration.Solids.Call(handle, key, () => half.Run(mesh, triangles, boolean, source, key));
    }

    // The engine accepted the step before, so its checks do not run again.
    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (half, body, reason) = Half(walk);
        if (half is null)
            return (null, reason);
        var result = KernelProjection.Boolean(walk.Document, mirror, body!, half.Kernel);
        return result is null ? (null, $"The MirrorBody '{mirror.CommandId}' leaves no solid in the owned kernel.") : (result, null);
    }

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle) => Half(walk).Half?.Curves ?? KernelProjection.CurvesOf(walk, mirror.BodyId);

    public (KernelSolid Solid, IReadOnlyDictionary<FaceTag, SideCurve> Curves)? Joined(KernelWalk walk) => Half(walk).Half is { } half ? (half.Kernel, half.Curves) : null;

    private (JoinedMirror? Half, KernelSolid? Body, string? Reason) Half(KernelWalk walk)
    {
        var (body, reason) = KernelProjection.Solid(walk, mirror.BodyId);
        if (body is null)
            return (null, null, reason);
        var (half, message) = JoinedMirror.Of(mirror, body, walk, walk.Graph.Placement(mirror.BodyId, walk.Graph.Order(mirror.CommandId)));
        return (half, body, half is null ? $"The MirrorBody '{mirror.CommandId}': {message}" : null);
    }

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    public override CutMass.Removal? Removal => null;
}
