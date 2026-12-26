using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0606 (row B6.2, TASK-1209): a row of ribs on a flat face of one body. The ribs come from the solid of the body, so the row follows a face
// that a rebuild moves or makes longer.
internal sealed class RepeatStep(RepeatShapeCommand repeat) : LaterStep(repeat)
{
    public override IReadOnlyList<Guid> Operands => [repeat.BodyId];

    public override IReadOnlyList<Guid> Names => [repeat.FeatureId];

    // Item 12: the values in effect, with the names of the parameters of SetRepeat. A value that the row does not give is not there.
    public override IReadOnlyDictionary<string, double>? Sizes => Given(
        ("width", repeat.Width), ("height", repeat.Height), ("directionX", repeat.DirectionX), ("directionY", repeat.DirectionY), ("directionZ", repeat.DirectionZ),
        ("pitch", repeat.Pitch), ("count", repeat.Count), ("margin", repeat.Margin), ("marginLow", repeat.MarginLow), ("marginHigh", repeat.MarginHigh), ("clearance", repeat.Clearance),
        ("pitch2", repeat.Pitch2), ("count2", repeat.Count2));

    public RepeatShapeCommand Values => repeat;

    public IReadOnlyDictionary<string, string> Words
        => new[] { ("shape", repeat.Shape), ("section", repeat.Section), ("mode", repeat.Mode), ("skip", repeat.Skip) }
            .Where(word => word.Item2 is not null).ToDictionary(word => word.Item1, word => word.Item2!, StringComparer.Ordinal);

    private static Dictionary<string, double> Given(params (string Name, double? Value)[] values)
        => values.Where(item => item.Value is not null).ToDictionary(item => item.Name, item => item.Value!.Value, StringComparer.Ordinal);

    // Item 11: the row takes each value of the command, and it keeps its body and its face.
    public override Command? Resized(Command size) => size is not SetRepeatCommand set ? null : repeat with
    {
        Shape = set.Shape,
        Section = set.Section,
        Width = set.Width,
        Height = set.Height,
        DirectionX = set.DirectionX,
        DirectionY = set.DirectionY,
        DirectionZ = set.DirectionZ,
        Mode = set.Mode,
        Pitch = set.Pitch,
        Count = set.Count,
        Margin = set.Margin,
        MarginLow = set.MarginLow,
        MarginHigh = set.MarginHigh,
        Clearance = set.Clearance,
        Pitch2 = set.Pitch2,
        Count2 = set.Count2,
        Skip = set.Skip,
    };

    public override IEnumerable<Guid> Copies => [];

    public override Guid? Source => null;

    public override bool Freezes => false;

    public override (Guid? Body, BodyPlacement Placement) Start(FeatureList list, Guid handle) => (repeat.BodyId, BodyPlacement.Identity);

    // A rib can cover a whole face, so the step can remove a face, as a union does.
    public override ChainPart Chain => ChainPart.Cuts;

    public override StepMove? Move => null;

    public override bool Turns(Guid operand) => false;

    public override Func<KernelSolid, KernelSolid, KernelSolid?>? Combine
        => repeat.Shape == RepeatShapeCommand.Rib ? PlanarBoolean.Union : PlanarBoolean.Subtract;

    // Item 10: the row, its pieces and the two checks again in the state after the edit.
    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
    {
        var (source, changed, failure) = run.Evaluate(repeat.BodyId);
        if (failure is not null)
            return (handle, false, failure);
        if (!changed && !run.HasNewSize(handle))
            return (handle, false, null);
        if (run.Backend.TryGet<ISolidMeshOps>() is not { } mesh || run.Backend.TryGet<IBooleanOps>() is not { } boolean)
            return (handle, false, "the active backend does not implement ISolidMeshOps and IBooleanOps");
        var (body, reason) = run.Kernel(repeat.BodyId);
        if (body is null)
            return (handle, false, $"the RepeatShape '{handle}': {reason}");
        var (ribs, _, _, message) = RaisedRibs.Made(repeat, body, run.After);
        if (ribs is null)
            return (handle, false, $"the RepeatShape '{handle}': {message}");
        if (ribs.CutWarning(handle) is { } cut)
            run.Diagnostics.Add(cut);
        return Regeneration.Solids.Call(handle, key, () => ribs.Run(mesh, boolean, body, source, key));
    }

    // The engine accepted the step before, so its checks do not run again.
    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle)
    {
        var (body, reason) = KernelProjection.Solid(walk, repeat.BodyId);
        if (body is null)
            return (null, reason);
        var (ribs, _, message) = RaisedRibs.Of(repeat, body);
        if (ribs is null)
            return (null, $"The RepeatShape '{repeat.CommandId}': {message}");
        var result = KernelProjection.Boolean(walk.Document, repeat, body, ribs.Kernel);
        return result is null ? (null, $"The RepeatShape '{repeat.CommandId}' leaves no solid in the owned kernel.") : (result, null);
    }

    // The faces of a rib are flat, so the curves are those of the body.
    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle) => KernelProjection.CurvesOf(walk, repeat.BodyId);

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    public override CutMass.Removal? Removal => null;
}
