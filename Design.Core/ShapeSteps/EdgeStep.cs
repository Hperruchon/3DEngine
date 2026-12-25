using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// A step that cuts square edges of one body: a ChamferEdges (ADR-0301) or a RoundEdges (ADR-0304). Its tools come from the solid of the body, so
// the cut follows a face that a rebuild moves.
internal abstract class EdgeStep(Command command, Guid body, string edges, Func<CutSection> sectionOf) : LaterStep(command)
{
    public sealed override IReadOnlyList<Guid> Operands => [body];

    public sealed override IEnumerable<Guid> Copies => [];

    public sealed override Guid? Source => null;

    public sealed override bool Freezes => false;

    public sealed override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (body, BodyPlacement.Identity);

    public sealed override ChainPart Chain => ChainPart.Cuts;

    public sealed override StepMove? Move => null;

    public sealed override bool Turns(Guid operand) => false;

    public sealed override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => PlanarBoolean.Subtract;

    public sealed override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    // ADR-0301 item 8: the step reads the edges and their law again in the state after the edit.
    public sealed override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (source, changed, failure) = run.Evaluate(body);
        if (failure is not null)
            return (handle, false, failure);
        if (!changed)
            return (handle, false, null);
        if (run.Backend.TryGet<IExtrudeOps>() is not { } extrude || run.Backend.TryGet<IBooleanOps>() is not { } boolean)
            return (handle, false, "the active backend does not implement IExtrudeOps and IBooleanOps");
        var (solid, reason) = run.Kernel(body);
        if (solid is null)
            return (handle, false, $"the {Command.Name} '{handle}': {reason}");
        var section = sectionOf();
        var (cuts, _, message) = EdgeCut.Edges(edges, section, solid, EdgeCut.Curved(run.After, body));
        return cuts is null
            ? (handle, false, $"the {Command.Name} '{handle}': {message}")
            : Regeneration.Solids.Call(handle, key, () => EdgeCut.Run(extrude, boolean, source, key, cuts, section));
    }

    public sealed override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (solid, reason) = KernelProjection.Solid(walk, body);
        if (solid is null)
            return (null, reason);
        var section = sectionOf();
        var (cuts, _, message) = EdgeCut.Edges(edges, section, solid, curved: null);
        if (cuts is null)
            return (null, $"The {Command.Name} '{Command.CommandId}': {message}");
        var result = KernelProjection.Boolean(walk.Document, Command, solid, EdgeCut.Tool(Command.CommandId, cuts, section));
        return result is null ? (null, $"The {Command.Name} '{Command.CommandId}' leaves no solid in the owned kernel.") : (result, null);
    }
}
