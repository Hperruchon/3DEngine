using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0609 item 3: the command in effect of a step that a RemoveFeature took out, with the identifier and the name of that step. No log holds it.
internal sealed record RemovedFeature : Command
{
    public RemovedFeature(Command feature, Guid bodyId)
    {
        (Feature, BodyId) = (feature, bodyId);
        CommandId = feature.CommandId;
    }

    public Command Feature { get; }

    public Guid BodyId { get; }

    public override string Name => Feature.Name;

    public override int SchemaVersion => Feature.SchemaVersion;
}

// ADR-0609 item 3: a step that adds nothing. The step stays in the chain, so the body keeps its handle and each later step keeps its body; each
// answer is the answer of the body before the step.
internal sealed class RemovedStep(RemovedFeature removed) : LaterStep(removed)
{
    public Guid Body => removed.BodyId;

    public override IReadOnlyList<Guid> Operands => [removed.BodyId];

    public override IReadOnlyList<Guid> Names => [];

    public override IReadOnlyDictionary<string, double>? Sizes => null;

    public override Command? Resized(Command size) => null;

    public override IEnumerable<Guid> Copies => [];

    public override Guid? Source => null;

    public override bool Freezes => false;

    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (removed.BodyId, BodyPlacement.Identity);

    public override ChainPart Chain => ChainPart.Cuts;

    public override StepMove? Move => null;

    public override bool Turns(Guid operand) => false;

    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => null;

    // The kept solid of the handle comes from the time before the removal, so the step always counts as changed.
    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
        => run.Evaluate(removed.BodyId) is var (source, _, failure) && failure is null ? (source, true, null) : (handle, false, failure);

    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle) => KernelProjection.Solid(walk, removed.BodyId);

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle) => KernelProjection.CurvesOf(walk, removed.BodyId);

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => KernelProjection.PlacedOf(graph, removed.BodyId);

    public override CutMass.Removal? Removal => null;
}
