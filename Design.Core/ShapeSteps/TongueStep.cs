using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0315 item 8 (row B5.12, TASK-0693): the part that the tongue and its groove share: blocks that join one body or cut it, made again from the state
// after each edit.
internal abstract class BlockStep(Command command, Guid body, bool cut) : LaterStep(command)
{
    protected abstract (KernelSolid? Body, IReadOnlyList<KernelSolid> Blocks, string? Message) Shape(KernelWalk walk);

    public sealed override IReadOnlyList<Guid> Operands => [body];

    public sealed override IEnumerable<Guid> Copies => [];

    public sealed override Guid? Source => null;

    public sealed override bool Freezes => false;

    public sealed override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (body, BodyPlacement.Identity);

    public sealed override ChainPart Chain => ChainPart.Cuts;

    public sealed override StepMove? Move => null;

    public sealed override bool Turns(Guid operand) => false;

    public sealed override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => cut ? PlanarBoolean.Subtract : PlanarBoolean.Union;

    public sealed override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    public sealed override CutMass.Removal? Removal => null;

    public sealed override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (source, changed, failure) = run.Evaluate(body);
        if (failure is not null)
            return (handle, false, failure);
        // The groove reads its tongue, which can change with no change of the body of the groove.
        if (!changed && Reads is null && !run.HasNewSize(handle))
            return (handle, false, null);
        var (solid, blocks, message) = Shape(run.After);
        if (solid is null)
            return (handle, false, $"the {Command.Name} '{handle}': {message}");
        var (calls, missing) = TongueBlock.Calls(run.Backend, blocks, cut);
        return calls is null ? (handle, false, missing) : Regeneration.Solids.Call(handle, key, () => calls(source, key));
    }

    public sealed override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (solid, blocks, message) = Shape(walk);
        if (solid is null)
            return (null, $"The {Command.Name} '{Command.CommandId}': {message}");
        var tool = blocks.Aggregate((a, b) => PlanarBoolean.Union(a, b)!);
        return KernelProjection.Boolean(walk.Document, Command, solid, tool) is { } result ? (result, null) : (null, $"The {Command.Name} '{Command.CommandId}' leaves no solid in the owned kernel.");
    }

    public sealed override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle) => KernelProjection.CurvesOf(walk, body);
}

internal sealed class TongueStep(AddTongueCommand tongue) : BlockStep(tongue, tongue.BodyId, cut: false)
{
    public AddTongueCommand Values => tongue;

    public override IReadOnlyList<Guid> Names => [.. EdgeName.Read(tongue.Edges).Edges.SelectMany(edge => new[] { edge.First.Feature, edge.Second.Feature }).Distinct()];

    public override IReadOnlyDictionary<string, double>? Sizes => new Dictionary<string, double>(StringComparer.Ordinal) { ["thickness"] = tongue.Thickness, ["height"] = tongue.Height };

    public override Command? Resized(Command size) => size is SetTongueCommand set ? tongue with { Thickness = set.Thickness, Height = set.Height } : null;

    protected override (KernelSolid? Body, IReadOnlyList<KernelSolid> Blocks, string? Message) Shape(KernelWalk walk)
        => TongueShape.Of(walk, tongue) is var (shape, _, message) && shape is not null ? (KernelProjection.Solid(walk, tongue.BodyId).Solid, shape.Solids(tongue.CommandId), null) : (null, [], message);
}

internal sealed class GrooveStep(CutTongueGrooveCommand groove) : BlockStep(groove, groove.BodyId, cut: true)
{
    public Guid TongueId => groove.TongueId;

    // The groove needs the tongue, so no RemoveFeature takes the tongue out.
    public override IReadOnlyList<Guid> Names => [groove.TongueId];

    public override IReadOnlyDictionary<string, double>? Sizes => null;

    public override Command? Resized(Command size) => null;

    protected override (KernelSolid? Body, IReadOnlyList<KernelSolid> Blocks, string? Message) Shape(KernelWalk walk)
        => GrooveShape.Of(walk, groove) is var (shape, _, message) && shape is not null ? (shape.Body, shape.Solids, null) : (null, [], message);
}
