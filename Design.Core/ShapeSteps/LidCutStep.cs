using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0616 (row B5.2, TASK-1225): a hollow box with the walls, the groove and the opening of its lid. The solids come from the box and from the
// hollow with their sizes in effect, so the cut follows them.
internal sealed class LidCutStep(CutForLidCommand cut) : LaterStep(cut)
{
    public CutForLidCommand Values => cut;

    public override IReadOnlyList<Guid> Operands => [cut.BodyId];

    // The cut needs the hollow under its body, so no RemoveFeature takes it out, also behind moves.
    public override IReadOnlyList<Guid> Names => [cut.BodyId];

    // Item 6: the values in effect, with the names of the parameters of SetLid.
    public override IReadOnlyDictionary<string, double>? Sizes => ((IEnumerable<(string Name, double? Value)>)
    [
        ("directionX", cut.DirectionX), ("directionY", cut.DirectionY), ("directionZ", cut.DirectionZ), .. LidPair.SlideSizes(cut), .. LidPair.HingeSizes(cut),
        ("lipRise", cut.LipRise), ("lidLengthExtra", cut.LidLengthExtra), ("lidWidthExtra", cut.LidWidthExtra), .. LidPair.CatchSizes(cut), .. LidPair.RimSizes(cut),
    ]).Where(item => item.Value is not null).ToDictionary(item => item.Name, item => item.Value!.Value, StringComparer.Ordinal);

    public IReadOnlyDictionary<string, string> Words
        => new Dictionary<string, string>(StringComparer.Ordinal) { ["kind"] = cut.Kind, ["openFace"] = cut.OpenFace, ["gapFunction"] = cut.GapFunction, ["catch"] = cut.Catch ?? CutForLidCommand.NoCatch };

    public override Command? Resized(Command size) => size is not SetLidCommand set ? null : cut with
    {
        Kind = set.Kind,
        OpenFace = set.OpenFace,
        DirectionX = set.DirectionX,
        DirectionY = set.DirectionY,
        DirectionZ = set.DirectionZ,
        WallSide = set.WallSide,
        GrooveDepth = set.GrooveDepth,
        GrooveHeight = set.GrooveHeight,
        LidThickness = set.LidThickness,
        LipThickness = set.LipThickness,
        LipRise = set.LipRise,
        GapFunction = set.GapFunction,
        LidLengthExtra = set.LidLengthExtra,
        LidWidthExtra = set.LidWidthExtra,
        Catch = set.Catch,
        ArmLength = set.ArmLength,
        ArmWidth = set.ArmWidth,
        SlitWidth = set.SlitWidth,
        HookLength = set.HookLength,
        NotchLength = set.NotchLength,
        NotchDepth = set.NotchDepth,
        BumpHeight = set.BumpHeight,
        BumpCrest = set.BumpCrest,
        PinDiameter = set.PinDiameter,
        PinLength = set.PinLength,
        KnuckleDiameter = set.KnuckleDiameter,
        KnuckleWidth = set.KnuckleWidth,
        KnuckleCount = set.KnuckleCount,
        LidHeight = set.LidHeight,
        Wall = set.Wall,
        RimDepth = set.RimDepth,
        RimThickness = set.RimThickness,
        Gap = set.Gap,
    };

    public override IEnumerable<Guid> Copies => [];

    public override Guid? Source => null;

    public override bool Freezes => false;

    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (cut.BodyId, BodyPlacement.Identity);

    public override ChainPart Chain => ChainPart.Cuts;

    public override StepMove? Move => null;

    public override bool Turns(Guid operand) => false;

    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine => PlanarBoolean.Subtract;

    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (_, changed, failure) = run.Evaluate(cut.BodyId);
        if (failure is not null)
            return (handle, false, failure);
        if (!changed && !run.HasNewSize(handle))
            return (handle, false, null);
        var (shape, _, message) = LidPair.Of(cut, run.After.Graph);
        if (shape is null)
            return (handle, false, $"the CutForLid '{handle}': {message}");
        var (calls, missing) = shape.Calls(run.Backend);
        return calls is null ? (handle, false, missing) : Regeneration.Solids.Call(handle, key, () => calls(key));
    }

    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (shape, _, message) = LidPair.Of(cut, walk.Graph);
        if (shape is null)
            return (null, $"The CutForLid '{cut.CommandId}': {message}");
        return shape.Box(walk.Document, cut) is { } solid ? (solid, null) : (null, $"The CutForLid '{cut.CommandId}' leaves no solid in the owned kernel.");
    }

    // ADR-0620 item 7: the round side of the knuckles and their hole, and no curve for a lid that slides.
    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle)
        => LidPair.Of(cut, walk.Graph).Pair?.BoxCurves.ToDictionary(round => new FaceTag(cut.CommandId, round.Element), round => round.Curve) ?? [];

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    public override CutMass.Removal? Removal => null;
}
